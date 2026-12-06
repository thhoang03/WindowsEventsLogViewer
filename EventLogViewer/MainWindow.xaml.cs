using System.Windows;
using Microsoft.Win32;
using EventLogViewer.ViewModels;

namespace EventLogViewer;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    private async void Load_Click(object sender, RoutedEventArgs e)
    {
        var tag = (RangeBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag?.ToString() ?? "24h";
        _vm.SetRange(tag);
        _vm.FilterType = (FilterBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Tất cả";
        await _vm.LoadAsync();
    }

    private void Search_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        _vm.SearchText = SearchBox.Text;
        _vm.ApplyFilter();
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "CSV|*.csv" };
        if (dlg.ShowDialog() == true) _vm.ExportCsv(dlg.FileName);
    }

    private void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "JSON|*.json" };
        if (dlg.ShowDialog() == true) _vm.ExportJson(dlg.FileName);
    }
}