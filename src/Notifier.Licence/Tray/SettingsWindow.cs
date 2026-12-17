using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Notifier.Licence.Settings;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// WPF prozor za podešavanje URL-a servisa, intervala provere, auto-start-a
/// i jutarnjeg pregleda.
/// </summary>
public sealed class SettingsWindow : Window
{
    private readonly TextBox _urlBox;
    private readonly TextBox _intervalBox;
    private readonly CheckBox _autoStartBox;
    private readonly CheckBox _morningSummaryBox;

    public AppSettings? Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        Title = "Licence Notifier: Podešavanja";
        Icon = AppIcon.Load();
        Width = 480;
        Height = 330;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var urlLabel = new TextBlock
        {
            Text = "Adresa servisa (URL):",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 12)
        };
        _urlBox = new TextBox
        {
            Text = current.BaseUrl,
            Margin = new Thickness(0, 0, 0, 12),
            Padding = new Thickness(4, 3, 4, 3)
        };
        Grid.SetRow(urlLabel, 0);
        Grid.SetColumn(urlLabel, 0);
        Grid.SetRow(_urlBox, 0);
        Grid.SetColumn(_urlBox, 1);

        var intervalLabel = new TextBlock
        {
            Text = $"Interval provere (sekunde, {SettingsStore.MinIntervalSeconds}-{SettingsStore.MaxIntervalSeconds}):",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 8, 12)
        };
        _intervalBox = new TextBox
        {
            Text = current.IntervalSeconds.ToString(),
            Margin = new Thickness(0, 0, 0, 12),
            Padding = new Thickness(4, 3, 4, 3)
        };
        Grid.SetRow(intervalLabel, 1);
        Grid.SetColumn(intervalLabel, 0);
        Grid.SetRow(_intervalBox, 1);
        Grid.SetColumn(_intervalBox, 1);

        _autoStartBox = new CheckBox
        {
            Content = "Pokreni automatski sa Windows-om",
            IsChecked = current.StartWithWindows,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        };
        Grid.SetRow(_autoStartBox, 2);
        Grid.SetColumn(_autoStartBox, 0);
        Grid.SetColumnSpan(_autoStartBox, 2);

        _morningSummaryBox = new CheckBox
        {
            Content = "Jutarnji pregled (prva provera posle 08:00)",
            IsChecked = current.MorningSummaryEnabled,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(_morningSummaryBox, 3);
        Grid.SetColumn(_morningSummaryBox, 0);
        Grid.SetColumnSpan(_morningSummaryBox, 2);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom
        };

        var saveButton = new Button
        {
            Content = "Sačuvaj",
            Width = 90,
            Height = 30,
            IsDefault = true,
            Margin = new Thickness(0, 0, 8, 0)
        };
        saveButton.Click += OnSaveClick;

        var cancelButton = new Button
        {
            Content = "Otkaži",
            Width = 90,
            Height = 30,
            IsCancel = true
        };
        cancelButton.Click += (_, _) => Close();

        buttons.Children.Add(saveButton);
        buttons.Children.Add(cancelButton);

        Grid.SetRow(buttons, 4);
        Grid.SetColumnSpan(buttons, 2);
        grid.Children.Add(urlLabel);
        grid.Children.Add(_urlBox);
        grid.Children.Add(intervalLabel);
        grid.Children.Add(_intervalBox);
        grid.Children.Add(_autoStartBox);
        grid.Children.Add(_morningSummaryBox);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(_intervalBox.Text.Trim(), out var interval))
        {
            ShowWarning("Interval mora biti ceo broj sekundi.");
            return;
        }

        var candidate = new AppSettings
        {
            BaseUrl = _urlBox.Text.Trim(),
            IntervalSeconds = interval,
            StartWithWindows = _autoStartBox.IsChecked == true,
            MorningSummaryEnabled = _morningSummaryBox.IsChecked == true
        };

        if (!SettingsStore.TryValidate(candidate, out var errors))
        {
            ShowWarning(string.Join(Environment.NewLine, errors));
            return;
        }

        Result = SettingsStore.Normalize(candidate);
        DialogResult = true;
        Close();
    }

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
