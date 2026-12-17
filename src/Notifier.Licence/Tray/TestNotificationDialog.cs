using System.Windows;
using System.Windows.Controls;
using Notifier.Licence.Logic;
using Button = System.Windows.Controls.Button;
using Label = System.Windows.Controls.Label;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za prilagođeni broj test notifikacija (1-50).
/// </summary>
internal sealed class TestNotificationDialog : Window
{
    private readonly TextBox _countBox;

    public int? Count { get; private set; }

    public TestNotificationDialog()
    {
        Title = "Test notifikacije: prilagođeno";
        Icon = AppIcon.Load();
        Width = 390;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.SystemColors.WindowBrush;
        Foreground = System.Windows.SystemColors.ControlTextBrush;

        var grid = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var panel = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var label = new Label
        {
            Content = $"Broj notifikacija (1-{InputValidation.MaxTestNotifications}):",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 10, 0)
        };
        _countBox = new TextBox
        {
            Text = "10",
            Width = 70,
            Padding = new Thickness(4, 3, 4, 3)
        };
        label.Target = _countBox;
        panel.Children.Add(label);
        panel.Children.Add(_countBox);
        Grid.SetRow(panel, 0);
        grid.Children.Add(panel);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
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
        Loaded += (_, _) =>
        {
            _countBox.Focus();
            _countBox.SelectAll();
        };
    }

    private void OnSendClick(object sender, RoutedEventArgs e)
    {
        if (!InputValidation.TryParseNotificationCount(_countBox.Text, out var count, out var error))
        {
            MessageBox.Show(
                this,
                error!,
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
