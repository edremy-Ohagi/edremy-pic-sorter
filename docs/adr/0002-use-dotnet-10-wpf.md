# 使用 .NET 10 与 WPF 构建 Windows 客户端

edremy's Pic Sorter 使用 C#、.NET 10 LTS 和 WPF 构建单一 Windows 桌面客户端，以成熟的 XAML/MVVM 开发模型和直接的 Win32、COM 互操作支持，换取需要定制虚拟化缩略图布局及现代主题的成本。相较 WinUI 3，这一选择减少 Windows App SDK 的部署复杂度；相较 Tauri、Avalonia 和 Electron，它避免为跨平台或 Web UI 引入额外运行时边界；相较纯 C++，它降低文件操作与界面开发风险。
