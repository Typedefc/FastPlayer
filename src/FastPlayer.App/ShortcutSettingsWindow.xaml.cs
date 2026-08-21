using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FastPlayer.App.Shortcuts;

namespace FastPlayer.App;

public sealed class ShortcutSettingRow
{
    public ShortcutAction Action { get; set; }
    public string Name { get; set; } = "";
    public string Binding { get; set; } = "";
}

public partial class ShortcutSettingsWindow : Window
{
    private readonly ShortcutManager _manager;
    private readonly List<ShortcutBinding> _original;
    private readonly ObservableCollection<ShortcutSettingRow> _rows = new();
    private ShortcutAction? _listeningAction;

    private static readonly Key[] ModifierKeysToSkip =
    {
        Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift, Key.LeftAlt, Key.RightAlt,
        Key.System
    };

    public ShortcutSettingsWindow(ShortcutManager manager)
    {
        InitializeComponent();
        _manager = manager;
        _original = manager.Bindings.ToList();
        LstShortcuts.ItemsSource = _rows;
        PreviewKeyDown += ShortcutSettingsWindow_PreviewKeyDown;
        RefreshRows();
    }

    private void RefreshRows()
    {
        _rows.Clear();
        foreach (var action in Enum.GetValues<ShortcutAction>())
        {
            var bindings = _manager.GetBindings(action);
            var display = bindings.Count > 0
                ? string.Join(", ", bindings.Select(b => b.Display))
                : "—";
            _rows.Add(new ShortcutSettingRow
            {
                Action = action,
                Name = ShortcutActionNames.Display(action),
                Binding = display
            });
        }
    }

    private void BtnBinding_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: ShortcutSettingRow row })
        {
            _listeningAction = row.Action;
            TxtStatus.Text = $"按下新快捷键设定「{row.Name}」…（Esc 取消）";
        }
    }

    private void ShortcutSettingsWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_listeningAction is not ShortcutAction action)
            return;

        if (e.Key == Key.Escape)
        {
            _listeningAction = null;
            TxtStatus.Text = "";
            e.Handled = true;
            return;
        }

        if (ModifierKeysToSkip.Contains(e.Key))
        {
            e.Handled = true;
            return;
        }

        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);

        if (_manager.SetBinding(action, e.Key, ctrl, shift, alt, out var conflict))
        {
            _listeningAction = null;
            var shown = new ShortcutBinding
            {
                Action = action, Key = e.Key, Ctrl = ctrl, Shift = shift, Alt = alt
            }.Display;
            TxtStatus.Text = $"已设置「{ShortcutActionNames.Display(action)}」= {shown}";
            RefreshRows();
        }
        else
        {
            _listeningAction = null;
            var conflictAction = conflict ?? action;
            System.Windows.MessageBox.Show(this,
                $"快捷键冲突：「{ShortcutActionNames.Display(conflictAction)}」已占用 {_manager.GetBindings(conflictAction).FirstOrDefault()?.Display}，请选择其他按键。",
                "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        e.Handled = true;
    }

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        _manager.ResetAll();
        _listeningAction = null;
        TxtStatus.Text = "已恢复默认快捷键";
        RefreshRows();
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        _manager.ReplaceBindings(_original);
        Close();
    }
}