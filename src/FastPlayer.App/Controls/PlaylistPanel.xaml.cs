using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FastPlayer.App.Models;

namespace FastPlayer.App.Controls;

public partial class PlaylistPanel : System.Windows.Controls.UserControl
{
    public event EventHandler<string>? FileSelected;
    public event EventHandler? FolderRequested;

    public PlaylistPanel()
    {
        InitializeComponent();
        LstPlaylist.ItemsSource = Items;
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
        Items.Clear();
    }

    private void LstPlaylist_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LstPlaylist.SelectedItem is PlaylistItem item)
            FileSelected?.Invoke(this, item.Path);
    }
}
