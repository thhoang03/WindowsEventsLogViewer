using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EventLogViewer.Models;

namespace EventLogViewer.Services;

public class EventLogReaderService
{
    public static readonly int[] SecurityIds = { 4624, 4625, 4634, 4647, 4800, 4801 };
    public static readonly int[] SystemIds = { 6005, 6006, 41, 1074 };

    public async Task<List<LogEvent>> ReadAsync(DateTime from, DateTime to, IProgress<int>? progress = null)
    {
        var result = new List<LogEvent>();
        await Task.Run(() =>
        {
            ReadSecurity(result, from, to);
            progress?.Report(50);
            ReadSystem(result, from, to);
            progress?.Report(75);
            ReadPrefetch(result, from, to);
            ReadRecent(result, from, to);
            progress?.Report(100);
        });
        return result.OrderByDescending(e => e.Time).ToList();
    }

    private void ReadSecurity(List<LogEvent> result, DateTime from, DateTime to)
    {
        try
        {
            var query = new EventLogQuery("Security", PathType.LogName,
                "*[System[(EventID=4624 or EventID=4625 or EventID=4634 or EventID=4647 or EventID=4800 or EventID=4801)]]");
            using var reader = new EventLogReader(query);
            EventRecord rec;
            while ((rec = reader.ReadEvent()) != null)
            {
                using (rec)
                {
                    int id = rec.Id;
                    var time = rec.TimeCreated ?? DateTime.Now;
                    if (time < from || time > to) continue;
                    string account = GetProp(rec, "TargetUserName") ?? GetProp(rec, "AccountName") ?? "";
                    int logonType = 0;
                    var lt = GetProp(rec, "LogonType");
                    if (lt != null) int.TryParse(lt, out logonType);

                    string type = id switch
                    {
                        4624 => "Đăng nhập thành công",
                        4625 => "Đăng nhập thất bại",
                        4634 or 4647 => "Logoff / kết thúc phiên",
                        4800 => "Khóa máy",
                        4801 => "Mở khóa máy",
                        _ => $"Event {id}"
                    };
                    string detail = id == 4624 || id == 4625
                        ? LogonTypeMap.ToLabel(logonType)
                        : (rec.FormatDescription() ?? "");
                    result.Add(new LogEvent
                    {
                        Time = time,
                        Type = type,
                        Account = account,
                        Detail = detail,
                        Source = EventSourceKind.Security,
                        EventId = id
                    });
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch { }
    }

    private void ReadSystem(List<LogEvent> result, DateTime from, DateTime to)
    {
        try
        {
            var query = new EventLogQuery("System", PathType.LogName,
                "*[System[(EventID=6005 or EventID=6006 or EventID=41 or EventID=1074)]]");
            using var reader = new EventLogReader(query);
            EventRecord rec;
            while ((rec = reader.ReadEvent()) != null)
            {
                using (rec)
                {
                    var time = rec.TimeCreated ?? DateTime.Now;
                    if (time < from || time > to) continue;
                    string type = rec.Id switch
                    {
                        6005 => "Khởi động Event Log / bật máy",
                        6006 => "Tắt máy bình thường",
                        41 => "Tắt đột ngột / mất nguồn",
                        1074 => "Khởi động lại/tắt máy",
                        _ => $"Event {rec.Id}"
                    };
                    result.Add(new LogEvent
                    {
                        Time = time,
                        Type = type,
                        Account = "",
                        Detail = rec.FormatDescription() ?? "",
                        Source = EventSourceKind.System,
                        EventId = rec.Id
                    });
                }
            }
        }
        catch { }
    }

    private void ReadPrefetch(List<LogEvent> result, DateTime from, DateTime to)
    {
        var dir = @"C:\Windows\Prefetch";
        if (!Directory.Exists(dir)) return;
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir, "*.pf"))
            {
                var fi = new FileInfo(f);
                if (fi.LastWriteTime >= from && fi.LastWriteTime <= to)
                {
                    result.Add(new LogEvent
                    {
                        Time = fi.LastWriteTime,
                        Type = "Hoạt động Prefetch",
                        Account = "",
                        Detail = Path.GetFileName(f),
                        Source = EventSourceKind.Prefetch,
                        EventId = 0
                    });
                }
            }
        }
        catch { }
    }

    private void ReadRecent(List<LogEvent> result, DateTime from, DateTime to)
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent");
        if (!Directory.Exists(dir)) return;
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir))
            {
                var fi = new FileInfo(f);
                if (fi.LastWriteTime >= from && fi.LastWriteTime <= to)
                {
                    result.Add(new LogEvent
                    {
                        Time = fi.LastWriteTime,
                        Type = "Shortcut gần đây",
                        Account = "",
                        Detail = Path.GetFileName(f),
                        Source = EventSourceKind.Recent,
                        EventId = 0
                    });
                }
            }
        }
        catch { }
    }

    private static string? GetProp(EventRecord rec, string name)
    {
        try
        {
            foreach (var p in rec.Properties)
            {
                // match by name not available; try value contains? We'll just return first string-ish
            }
            // Use XPath-like: try Properties by index heuristic
            var xml = rec.ToXml();
            var tag = $"<Data Name='{name}'>";
            var idx = xml.IndexOf(tag);
            if (idx < 0) return null;
            var start = idx + tag.Length;
            var end = xml.IndexOf("</Data>", start);
            if (end < 0) return null;
            return xml.Substring(start, end - start);
        }
        catch { return null; }
    }
}

public static class ExportService
{
    public static void ToCsv(IEnumerable<LogEvent> events, string path)
    {
        var lines = new List<string> { "Time,Type,Account,Detail,Source,EventId,Anomaly" };
        foreach (var e in events)
        {
            lines.Add($"\"{e.Time:yyyy-MM-dd HH:mm:ss}\",\"{e.Type}\",\"{e.Account}\",\"{e.Detail}\",\"{e.Source}\",{e.EventId},{e.Anomaly}");
        }
        File.WriteAllLines(path, lines);
    }

    public static void ToJson(IEnumerable<LogEvent> events, string path)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(events, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }
}

public static class AnomalyDetector
{
    public static void Flag(List<LogEvent> events)
    {
        var failedByTime = events.Where(e => e.EventId == 4625).ToList();
        foreach (var e in events.Where(e => e.EventId == 4624))
        {
            if (e.Time.Hour >= 0 && e.Time.Hour < 5)
                e.Anomaly = true;
        }
        // multiple 4625 in short window
        for (int i = 0; i < failedByTime.Count; i++)
        {
            int count = failedByTime.Count(x => Math.Abs((x.Time - failedByTime[i].Time).TotalMinutes) <= 10);
            if (count >= 5) failedByTime[i].Anomaly = true;
        }
    }
}