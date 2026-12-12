using System.Windows;
using Edremy.PicSorter.Domain;
using Edremy.PicSorter.Infrastructure;

namespace Edremy.PicSorter;

public partial class App : Application
{
    private SingleInstance? instance;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            instance = new SingleInstance();
            var source = e.Args.FirstOrDefault();
            if (!instance.IsPrimary)
            {
                await instance.ForwardAsync(source); Shutdown(); return;
            }
            var store = new PortableStore(AppContext.BaseDirectory);
            var session = new SortingSession(new EverythingIndex(), store);
            var window = new MainWindow(session, store);
            MainWindow = window;
            if (source is not null && System.IO.Directory.Exists(source))
            {
                PathRules.EnsureAvailableFolder(source);
                session.Settings.SourceFolder = source;
            }
            window.Show();
            instance.Listen(folder => Dispatcher.BeginInvoke(async () =>
            {
                if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
                window.Activate();
                if (folder is not null && System.IO.Directory.Exists(folder)) await window.OpenSource(folder);
            }));
            DispatcherUnhandledException += (_, args) =>
            {
                try { store.Log(args.Exception.ToString()); } catch (Exception) { }
                MessageBox.Show("发生未处理错误，操作记录已保留。请重新启动后核对。\n" + args.Exception.Message, "edremy's Pic Sorter", MessageBoxButton.OK, MessageBoxImage.Error);
            };
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + "\n启动已停止，原数据保留。", "edremy's Pic Sorter", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e) { instance?.Dispose(); base.OnExit(e); }
}
