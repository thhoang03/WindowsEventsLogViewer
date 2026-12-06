using System;

namespace EventLogViewer.Models;

public enum EventSourceKind { Security, System, Prefetch, Recent }

public class LogEvent
{
    public DateTime Time { get; set; }
    public string Type { get; set; } = "";
    public string Account { get; set; } = "";
    public string Detail { get; set; } = "";
    public EventSourceKind Source { get; set; }
    public int EventId { get; set; }
    public bool Anomaly { get; set; }
}

public static class LogonTypeMap
{
    public static string ToLabel(int t) => t switch
    {
        2 => "Interactive (Bàn phím & màn hình)",
        3 => "Network (Mạng)",
        4 => "Batch",
        5 => "Service",
        7 => "Unlock (Mở khóa màn hình)",
        8 => "NetworkCleartext",
        9 => "NewCredentials",
        10 => "RemoteDesktop (RDP)",
        11 => "CachedInteractive",
        _ => $"Loại {t}"
    };
}