# Windows Event Log Viewer

Ứng dụng desktop WPF (.NET 8) đọc và hiển thị lịch sử đăng nhập, mở khóa, tắt/mở máy và dấu hiệu hoạt động từ Windows Event Log.

## Yêu cầu
- Windows 10/11
- .NET 8 SDK (để build)
- Chạy với quyền Administrator để đọc log Security

## Build
```
cd EventLogViewer
dotnet build
```

## Publish (1 file .exe)
```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:IncludeNativeLibrariesForSelfExtract=true
```
Kết quả: `bin\Release\net8.0-windows\win-x64\publish\EventLogViewer.exe`

## Chạy
Chạy `EventLogViewer.exe` với quyền Administrator (manifest đã requireAdministrator).

## Tính năng
- Đọc log Security (4624, 4625, 4634, 4647, 4800, 4801) và System (6005, 6006, 41, 1074)
- Kiểm tra Prefetch và Recent shortcuts
- Lọc theo thời gian, loại sự kiện, tìm kiếm
- Cảnh báo bất thường (đăng nhập khuya, nhiều 4625)
- Xuất CSV/JSON