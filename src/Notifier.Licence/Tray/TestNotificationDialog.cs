using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za prilagođeni broj test notifikacija (1-50).
/// </summary>
internal sealed class TestNotificationDialog : Window
{
    private const int MaxCount = 50;

    private readonly TextBox _countBox;

    public int? Count { get; private set; }

    public TestNotificationDialog()
    {
        Title = "Test notifikacije: prilagođeno";
        Icon = AppIcon.Load();
        Width = 370;
        Height = 185;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var panel = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var label = new TextBlock
        {
            Text = $"Broj notifikacija (1-{MaxCount}):",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };
        _countBox = new TextBox
        {
            Text = "10",
            Width = 70,
            Padding = new Thickness(4, 3, 4, 3)
        };
        panel.Children.Add(label);
        panel.Children.Add(_countBox);
        Grid.SetRow(panel, 0);
        grid.Children.Add(panel);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom
        };

        var sendButton = new Button
        {
            Content = "Pošalji",
            Width = 90,
            Height = 30,
            IsDefault = true,
            Margin = new Thickness(0, 0, 8, 0)
        };
        sendButton.Click += OnSendClick;

        var cancelButton = new Button
        {
            Content = "Otkaži",
            Width = 90,
            Height = 30,
            IsCancel = true
        };
        cancelButton.Click += (_, _) => Close();

        buttons.Children.Add(sendButton);
        buttons.Children.Add(cancelButton);

        Grid.SetRow(buttons, 1);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private void OnSendClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(_countBox.Text.Trim(), out var count) || count < 1 || count > MaxCount)
        {
            MessageBox.Show(
                this,
                $"Broj notifikacija mora biti između 1 i {MaxCount}.",
                Title,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        Count = count;
        DialogResult = true;
        Close();
    }
}
