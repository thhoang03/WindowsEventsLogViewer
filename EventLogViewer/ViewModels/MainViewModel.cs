using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using EventLogViewer.Models;
using EventLogViewer.Services;

namespace EventLogViewer.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    public ObservableCollection<LogEvent> Events { get; } = new();
    private List<LogEvent> _all = new();

    public string Status { get; set; } = "Sẵn sàng";
    public int Progress { get; set; }

    public string SearchText { get; set; } = "";
    public string FilterType { get; set; } = "Tất cả";
    public DateTime FromDate { get; set; } = DateTime.Today.AddDays(-7);
    public DateTime ToDate { get; set; } = DateTime.Now;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public async Task LoadAsync()
    {
        try
        {
            Status = "Đang đọc log...";
            OnPropertyChanged(nameof(Status));
            var svc = new EventLogReaderService();
            var prog = new Progress<int>(v => { Progress = v; OnPropertyChanged(nameof(Progress)); });
            _all = await svc.ReadAsync(FromDate, ToDate, prog);
            AnomalyDetector.Flag(_all);
            ApplyFilter();
            Status = $"Đã tải {_all.Count} sự kiện.";
        }
        catch (UnauthorizedAccessException)
        {
            Status = "Thiếu quyền Administrator. Chạy lại với quyền Admin.";
            MessageBox.Show("Ứng dụng cần quyền Administrator để đọc log Security. Hãy chạy lại với quyền Admin.", "Quyền truy cập", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            Status = "Lỗi: " + ex.Message;
        }
        OnPropertyChanged(nameof(Status));
    }

    public void ApplyFilter()
    {
        var q = _all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.ToLower();
            q = q.Where(e => (e.Account + " " + e.Detail + " " + e.Type).ToLower().Contains(s));
        }
        if (FilterType != "Tất cả")
        {
            q = FilterType switch
            {
                "Đăng nhập/Mở khóa" => q.Where(e => e.EventId == 4624 || e.EventId == 4801),
                "Đăng nhập lỗi" => q.Where(e => e.EventId == 4625),
                "Tắt/Mở máy" => q.Where(e => new[] { 6005, 6006, 41, 1074 }.Contains(e.EventId)),
                "Prefetch/Recent" => q.Where(e => e.Source == EventSourceKind.Prefetch || e.Source == EventSourceKind.Recent),
                _ => q
            };
        }
        Events.Clear();
        foreach (var e in q) Events.Add(e);
    }

    public void SetRange(string range)
    {
        ToDate = DateTime.Now;
        FromDate = range switch
        {
            "1h" => DateTime.Now.AddHours(-1),
            "today" => DateTime.Today,
            "24h" => DateTime.Now.AddHours(-24),
            "7d" => DateTime.Now.AddDays(-7),
            "30d" => DateTime.Now.AddDays(-30),
            _ => FromDate
        };
        OnPropertyChanged(nameof(FromDate));
        OnPropertyChanged(nameof(ToDate));
    }

    public void ExportCsv(string path) => ExportService.ToCsv(Events, path);
    public void ExportJson(string path) => ExportService.ToJson(Events, path);
}