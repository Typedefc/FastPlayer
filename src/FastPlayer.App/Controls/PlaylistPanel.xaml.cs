using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FastPlayer.App.Models;

namespace FastPlayer.App.Controls;

public partial class PlaylistPanel : System.Windows.Controls.UserControl
{
    public event EventHandler<string>? FileSelected;
    public event EventHandler? FolderRequested;
    public event EventHandler<int>? ItemRemoveRequested;
    public event EventHandler? ClearRequested;
    public event EventHandler? ExportRequested;
    public event EventHandler? ImportRequested;
    public event EventHandler? PlaylistOrderChanged;
    private System.Windows.Point _dragStart;
    private int _dragIndex = -1;
    private const double ExpandedWidth = 240;
    private const double CollapsedWidth = 16;
    private bool _collapsed;

    public IEnumerable<string> GetPaths()
    {
        return Items.Select(i => i.Path);
    }

    public PlaylistPanel()
    {
        InitializeComponent();
        LstPlaylist.ItemsSource = Items;
        LstPlaylist.AllowDrop = true;
        LstPlaylist.PreviewMouseLeftButtonDown += (s, e) =>
        {
            var item = ItemsContainerAt(e.GetPosition(LstPlaylist));
            if (item >= 0)
                LstPlaylist.SelectedIndex = item;
            _dragStart = e.GetPosition(null);
            _dragIndex = LstPlaylist.SelectedIndex;
        };
        LstPlaylist.PreviewMouseMove += (s, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || _dragIndex < 0)
                return;
            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _dragStart.X) + Math.Abs(pos.Y - _dragStart.Y) > 6)
            {
                _ = DragDrop.DoDragDrop(LstPlaylist, _dragIndex, System.Windows.DragDropEffects.Move);
            }
        };
        LstPlaylist.Drop += LstPlaylist_Drop;
    }

    private void LstPlaylist_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (_dragIndex < 0 || !e.Data.GetDataPresent(typeof(int)))
        {
            _dragIndex = -1;
            return;
        }
        var dropIndex = GetDropIndex(e.GetPosition(LstPlaylist));
        if (dropIndex < 0)
        {
            _dragIndex = -1;
            return;
        }
        var target = dropIndex;
        if (_dragIndex < target)
            target--;
        if (target != _dragIndex)
        {
            Items.Move(_dragIndex, target);
            PlaylistOrderChanged?.Invoke(this, EventArgs.Empty);
        }
        _dragIndex = -1;
        e.Handled = true;
    }

    private int ItemsContainerAt(System.Windows.Point pos)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (LstPlaylist.ItemContainerGenerator.ContainerFromIndex(i) is not System.Windows.Controls.ListBoxItem container)
                continue;
            var top = container.TransformToAncestor(LstPlaylist).Transform(new System.Windows.Point(0, 0)).Y;
            if (pos.Y >= top && pos.Y < top + container.ActualHeight)
                return i;
        }
        return -1;
    }

    private int GetDropIndex(System.Windows.Point pos)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (LstPlaylist.ItemContainerGenerator.ContainerFromIndex(i) is not System.Windows.Controls.ListBoxItem container)
                continue;
            var top = container.TransformToAncestor(LstPlaylist).Transform(new System.Windows.Point(0, 0)).Y;
            if (pos.Y < top + container.ActualHeight / 2)
                return i;
        }
        return Items.Count - 1;
    }

    public Playlist Items { get; } = new();

    public void SetCurrent(int index)
    {
        if (index >= 0 && index < Items.Count)
            LstPlaylist.SelectedIndex = index;
    }

    private void BtnAddFolder_Click(object sender, RoutedEventArgs e)
    {
        FolderRequested?.Invoke(this, EventArgs.Empty);
    }

private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        ClearRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        ExportRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        ImportRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnArrow_Click(object sender, RoutedEventArgs e)
    {
        _collapsed = !_collapsed;
        Width = _collapsed ? CollapsedWidth : ExpandedWidth;
        ContentGrid.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
        TxtArrow.Text = _collapsed ? "\uE76C" : "\uE76B";
    }

    private void LstPlaylist_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LstPlaylist.SelectedItem is PlaylistItem item)
            FileSelected?.Invoke(this, item.Path);
    }

    private void MenuPlay_Click(object sender, RoutedEventArgs e)
    {
        if (LstPlaylist.SelectedItem is PlaylistItem item)
            FileSelected?.Invoke(this, item.Path);
    }

    private void MenuRemove_Click(object sender, RoutedEventArgs e)
    {
        var index = LstPlaylist.SelectedIndex;
        if (index >= 0 && index < Items.Count)
            ItemRemoveRequested?.Invoke(this, index);
    }

    private void MenuClear_Click(object sender, RoutedEventArgs e)
    {
        ClearRequested?.Invoke(this, EventArgs.Empty);
    }
}
