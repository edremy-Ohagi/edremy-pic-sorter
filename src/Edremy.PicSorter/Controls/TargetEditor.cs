using System.Windows;
using System.Windows.Controls;
using Edremy.PicSorter.Domain;
using Microsoft.Win32;

namespace Edremy.PicSorter.Controls;

public sealed class TargetEditor : Window
{
    public List<TargetFolder> Result { get; private set; }
    private readonly ListBox list = new() { MinHeight = 150 };
    private readonly TextBox name = new();
    private readonly TextBox path = new();
    private readonly ComboBox digit = new();
    public TargetEditor(IEnumerable<TargetFolder> targets)
    {
        Title = "管理目标文件夹"; Width = 700; Height = 550; MinWidth = 550; MinHeight = 430;
        Result = targets.ToList();
        var root = new DockPanel { Margin = new(14) }; Content = root;
        var edits = new StackPanel(); DockPanel.SetDock(edits, Dock.Bottom);
        edits.Children.Add(new TextBlock { Text = "名称" }); edits.Children.Add(name);
        edits.Children.Add(new TextBlock { Text = "本机路径（不自动创建目录）", Margin = new(0, 6, 0, 0) });
        var row = new DockPanel(); var browse = new Button { Content = "浏览…", Padding = new(8) };
        browse.Click += (_, _) => { var dialog = new OpenFolderDialog(); if (dialog.ShowDialog(this) == true) path.Text = dialog.FolderName; };
        DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(path); edits.Children.Add(row);
        edits.Children.Add(new TextBlock { Text = "数字快捷键（排序不改变绑定）", Margin = new(0, 6, 0, 0) });
        digit.Items.Add("无"); for (var i = 1; i <= 9; i++) digit.Items.Add(i.ToString()); digit.SelectedIndex = 0; edits.Children.Add(digit);
        var actions = new WrapPanel(); edits.Children.Add(actions);
        Add(actions, "新增", () => SaveItem(false)); Add(actions, "更新所选", () => SaveItem(true));
        Add(actions, "删除所选", () => { if (list.SelectedIndex is var i && i >= 0) { Result.RemoveAt(i); Refresh(); } });
        Add(actions, "上移", () => Reorder(-1)); Add(actions, "下移", () => Reorder(1));
        Add(actions, "保存并关闭", () => { DialogResult = true; });
        Add(actions, "取消", () => { DialogResult = false; });
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex is var i && i >= 0 && i < Result.Count) { var target = Result[i]; name.Text = target.Name; path.Text = target.Path; digit.SelectedIndex = target.Digit ?? 0; }
        };
        root.Children.Add(edits); root.Children.Add(list); Refresh();
    }
    private static void Add(Panel panel, string label, Action action)
    {
        var button = new Button { Content = label, Padding = new(9, 6, 9, 6), Margin = new(3, 8, 3, 0) };
        button.Click += (_, _) => action(); panel.Children.Add(button);
    }
    private void Refresh(int select = -1)
    {
        list.ItemsSource = Result.Select(t => $"{(t.Digit is { } d ? d.ToString() : "—")} · {t.Name} · {t.Path}").ToArray();
        list.SelectedIndex = select;
    }
    private void SaveItem(bool update)
    {
        try
        {
            var index = update ? list.SelectedIndex : -1;
            if (update && index < 0) return;
            if (string.IsNullOrWhiteSpace(name.Text)) throw new ArgumentException("请填写目标名称。");
            var folder = PathRules.NormalizeLocal(path.Text);
            int? key = digit.SelectedIndex > 0 ? digit.SelectedIndex : null;
            if (key is not null && Result.Where((_, i) => i != index).Any(t => t.Digit == key)) throw new ArgumentException("数字快捷键已被其他目标使用。");
            var target = new TargetFolder(index >= 0 ? Result[index].Id : Guid.NewGuid(), name.Text.Trim(), folder, key);
            if (index >= 0) Result[index] = target; else { Result.Add(target); index = Result.Count - 1; }
            Refresh(index);
        }
        catch (Exception ex) when (ex is ArgumentException or System.IO.IOException) { MessageBox.Show(this, ex.Message, Title); }
    }
    private void Reorder(int offset)
    {
        var from = list.SelectedIndex; var to = from + offset;
        if (from < 0 || to < 0 || to >= Result.Count) return;
        (Result[from], Result[to]) = (Result[to], Result[from]); Refresh(to);
    }
}
