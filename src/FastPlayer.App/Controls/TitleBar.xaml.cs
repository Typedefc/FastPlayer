using System.Windows;
using System.Windows.Controls;

namespace FastPlayer.App.Controls;

public partial class TitleBar : System.Windows.Controls.UserControl
{
    public event EventHandler? MinimizeRequested;
    public event EventHandler? MaximizeToggleRequested;
    public event EventHandler? CloseRequested;

    public TitleBar()
    {
        InitializeComponent();
    }

    public void SetTitle(string title)
    {
        TxtTitle.Text = string.IsNullOrEmpty(title) ? "FastPlayer" : title;
    }

    public void SetMaximized(bool maximized)
    {
        TxtMaxIcon.Text = maximized ? "\uE923" : "\uE922";
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        MinimizeRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnMaximize_Click(object sender, RoutedEventArgs e)
    {
        MaximizeToggleRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}