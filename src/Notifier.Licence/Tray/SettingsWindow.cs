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
/// WPF prozor za podešavanje URL-a servisa, intervala provere (sati/minuta/sekundi),
/// auto-start-a i jutarnjeg pregleda.
/// </summary>
public sealed class SettingsWindow : Window
{
    private readonly TextBox _urlBox;
    private readonly TextBox _hoursBox;
    private readonly TextBox _minutesBox;
    private readonly TextBox _secondsBox;
    private readonly CheckBox _autoStartBox;
    private readonly CheckBox _morningSummaryBox;
    private readonly CheckBox _notificationsBox;
    private readonly CheckBox _soundBox;

    public AppSettings? Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        Title = "Licence Notifier: Podešavanja";
        Icon = AppIcon.Load();
        Width = 520;
        Height = 470;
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
            Text = "Interval provere (sati, minuta, sekundi):",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 8, 12)
        };

        var totalSeconds = current.IntervalSeconds;
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;

        var intervalFields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };
        intervalFields.Children.Add(CreateIntervalField("Sati", hours.ToString(), out _hoursBox));
        intervalFields.Children.Add(CreateIntervalField("Minuta", minutes.ToString(), out _minutesBox));
        intervalFields.Children.Add(CreateIntervalField("Sekundi", seconds.ToString(), out _secondsBox));

        Grid.SetRow(intervalLabel, 1);
        Grid.SetColumn(intervalLabel, 0);
        Grid.SetRow(intervalFields, 1);
        Grid.SetColumn(intervalFields, 1);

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

        _notificationsBox = new CheckBox
        {
            Content = "Prikazuj notifikacije (Windows toast)",
            IsChecked = current.NotificationsEnabled,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(_notificationsBox, 4);
        Grid.SetColumn(_notificationsBox, 0);
        Grid.SetColumnSpan(_notificationsBox, 2);

        _soundBox = new CheckBox
        {
            Content = "Zvuk notifikacija (Windows toast)",
            IsChecked = current.SoundEnabled,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(_soundBox, 5);
        Grid.SetColumn(_soundBox, 0);
        Grid.SetColumnSpan(_soundBox, 2);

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

        Grid.SetRow(buttons, 6);
        Grid.SetColumnSpan(buttons, 2);
        grid.Children.Add(urlLabel);
        grid.Children.Add(_urlBox);
        grid.Children.Add(intervalLabel);
        grid.Children.Add(intervalFields);
        grid.Children.Add(_autoStartBox);
        grid.Children.Add(_morningSummaryBox);
        grid.Children.Add(_notificationsBox);
        grid.Children.Add(_soundBox);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private static StackPanel CreateIntervalField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 100, Margin = new Thickness(0, 0, 10, 0) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4), FontSize = 12 });
        box = new TextBox { Text = defaultValue, Padding = new Thickness(4, 3, 4, 3) };
        panel.Children.Add(box);
        return panel;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!TryReadNonNegative(_hoursBox, out var hours) ||
            !TryReadNonNegative(_minutesBox, out var minutes) ||
            !TryReadNonNegative(_secondsBox, out var seconds))
        {
            ShowWarning("Sati, minuta i sekundi moraju biti nenegativni celi brojevi.");
            return;
        }

        if (minutes > 59 || seconds > 59)
        {
            ShowWarning("Minuta i sekundi moraju biti između 0 i 59.");
            return;
        }

        if (hours > 24)
        {
            ShowWarning("Sati mogu biti najviše 24.");
            return;
        }

        var interval = hours * 3600 + minutes * 60 + seconds;
        if (interval < SettingsStore.MinIntervalSeconds || interval > SettingsStore.MaxIntervalSeconds)
        {
            ShowWarning(
                $"Interval mora biti između {SettingsStore.MinIntervalSeconds} sekundi i 24 sata.");
            return;
        }

        var candidate = new AppSettings
        {
            BaseUrl = _urlBox.Text.Trim(),
            IntervalSeconds = interval,
            StartWithWindows = _autoStartBox.IsChecked == true,
            MorningSummaryEnabled = _morningSummaryBox.IsChecked == true,
            NotificationsEnabled = _notificationsBox.IsChecked == true,
            SoundEnabled = _soundBox.IsChecked == true
        };

        if (!SettingsStore.TryValidate(candidate, out var errors))
        {
            ShowWarning(string.Join(Environment.NewLine, errors));
            return;
        }

        var warnings = SettingsStore.GetWarnings(candidate);
        if (warnings.Count > 0)
        {
            var answer = MessageBox.Show(
                this,
                string.Join(Environment.NewLine, warnings) +
                Environment.NewLine + Environment.NewLine +
                "Da li želiš da sačuvaš ipak?",
                Title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
                return;
        }

        Result = SettingsStore.Normalize(candidate);
        DialogResult = true;
        Close();
    }

    private static bool TryReadNonNegative(TextBox box, out int value)
    {
        var text = box.Text.Trim();
        if (text.Length == 0)
        {
            value = 0;
            return true;
        }

        return int.TryParse(text, out value) && value >= 0;
    }

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
