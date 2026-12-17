using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Notifier.Licence.Api;
using Notifier.Licence.Logic;
using Notifier.Licence.Settings;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using Label = System.Windows.Controls.Label;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// WPF prozor za podešavanje URL-a servisa, intervala provere (sati/minuta/sekundi),
/// auto-start-a, notifikacija, zvuka i quiet hours.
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
    private readonly CheckBox _quietHoursBox;
    private readonly TextBox _quietStartBox;
    private readonly TextBox _quietEndBox;
    private readonly Button _testButton;
    private readonly TextBlock _testResult;
    private readonly int _initialQuietStart;
    private readonly int _initialQuietEnd;

    public AppSettings? Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        Title = "Licence Notifier: Podešavanja";
        Icon = AppIcon.Load();
        Width = 640;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.SystemColors.WindowBrush;
        Foreground = System.Windows.SystemColors.ControlTextBrush;

        _initialQuietStart = current.QuietHoursStartMinutes;
        _initialQuietEnd = current.QuietHoursEndMinutes;

        var grid = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var i = 0; i < 10; i++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _urlBox = new TextBox
        {
            Text = current.BaseUrl,
            Margin = new Thickness(0, 0, 0, 10),
            Padding = new Thickness(4, 3, 4, 3)
        };
        var urlLabel = CreateLabel("Adresa servisa (URL):", _urlBox);
        AddRow(grid, 0, urlLabel, _urlBox);

        var totalSeconds = current.IntervalSeconds;
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;

        var intervalFields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10)
        };
        intervalFields.Children.Add(CreateIntervalField("Sati", hours.ToString(), out _hoursBox));
        intervalFields.Children.Add(CreateIntervalField("Minuta", minutes.ToString(), out _minutesBox));
        intervalFields.Children.Add(CreateIntervalField("Sekundi", seconds.ToString(), out _secondsBox));

        var intervalLabel = new Label
        {
            Content = new TextBlock
            {
                Text = "Interval provere (sati, minuta, sekundi):",
                TextWrapping = TextWrapping.Wrap
            },
            Target = _hoursBox,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            VerticalContentAlignment = System.Windows.VerticalAlignment.Center,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 8, 10)
        };
        AddRow(grid, 1, intervalLabel, intervalFields);

        _autoStartBox = CreateCheckBox("Pokreni automatski sa Windows-om", current.StartWithWindows);
        AddWideRow(grid, 2, _autoStartBox);

        _morningSummaryBox = CreateCheckBox(
            "Jutarnji pregled (prva provera posle 08:00)",
            current.MorningSummaryEnabled);
        AddWideRow(grid, 3, _morningSummaryBox);

        _notificationsBox = CreateCheckBox(
            "Prikazuj notifikacije (Windows toast)",
            current.NotificationsEnabled);
        AddWideRow(grid, 4, _notificationsBox);

        _soundBox = CreateCheckBox(
            "Zvuk notifikacija (Windows toast)",
            current.SoundEnabled);
        AddWideRow(grid, 5, _soundBox);

        _quietHoursBox = CreateCheckBox(
            "Ne uznemiravaj (quiet hours) — notifikacije su tada bez zvuka",
            current.QuietHoursEnabled);
        AddWideRow(grid, 6, _quietHoursBox);

        var quietFields = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        quietFields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quietFields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quietFields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quietFields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quietFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var quietLabel = new Label
        {
            Content = "Od",
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 6, 5)
        };
        _quietStartBox = new TextBox
        {
            Text = QuietHoursPolicy.FormatMinutes(ClampMinutes(_initialQuietStart, 22 * 60)),
            Width = 72,
            Padding = new Thickness(4, 3, 4, 3),
            Margin = new Thickness(0, 0, 14, 0)
        };
        quietLabel.Target = _quietStartBox;
        Grid.SetColumn(quietLabel, 0);
        Grid.SetColumn(_quietStartBox, 1);
        quietFields.Children.Add(quietLabel);
        quietFields.Children.Add(_quietStartBox);

        var quietEndLabel = new Label
        {
            Content = "do",
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 6, 5)
        };
        _quietEndBox = new TextBox
        {
            Text = QuietHoursPolicy.FormatMinutes(ClampMinutes(_initialQuietEnd, 7 * 60)),
            Width = 72,
            Padding = new Thickness(4, 3, 4, 3),
            Margin = new Thickness(0, 0, 12, 0)
        };
        quietEndLabel.Target = _quietEndBox;
        Grid.SetColumn(quietEndLabel, 2);
        Grid.SetColumn(_quietEndBox, 3);
        quietFields.Children.Add(quietEndLabel);
        quietFields.Children.Add(_quietEndBox);

        var quietHint = new TextBlock
        {
            Text = "HH:mm (može preko ponoći)",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Foreground = System.Windows.SystemColors.GrayTextBrush,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetColumn(quietHint, 4);
        quietFields.Children.Add(quietHint);
        AddRow(grid, 7, new TextBlock(), quietFields);

        var testPanel = new Grid { Margin = new Thickness(0, 2, 0, 12) };
        testPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        testPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _testButton = new Button
        {
            Content = "Proveri vezu",
            Width = 110,
            Height = 28,
            Margin = new Thickness(0, 0, 10, 0)
        };
        _testButton.Click += OnTestConnectionClick;
        _testResult = new TextBlock
        {
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetColumn(_testButton, 0);
        Grid.SetColumn(_testResult, 1);
        testPanel.Children.Add(_testButton);
        testPanel.Children.Add(_testResult);
        Grid.SetRow(testPanel, 8);
        Grid.SetColumn(testPanel, 1);
        grid.Children.Add(testPanel);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
        };

        var resetButton = new Button
        {
            Content = "Podrazumevano",
            Width = 120,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 0)
        };
        resetButton.Click += OnResetClick;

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

        buttons.Children.Add(resetButton);
        buttons.Children.Add(saveButton);
        buttons.Children.Add(cancelButton);

        Grid.SetRow(buttons, 9);
        Grid.SetColumnSpan(buttons, 2);
        grid.Children.Add(buttons);

        Content = grid;
        Loaded += (_, _) =>
        {
            _urlBox.Focus();
            _urlBox.SelectAll();
        };
    }

    private static int ClampMinutes(int value, int fallback)
    {
        return value is >= 0 and < QuietHoursPolicy.MinutesPerDay ? value : fallback;
    }

    private static Label CreateLabel(string text, TextBox target)
    {
        return new Label
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            Target = target,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            VerticalContentAlignment = System.Windows.VerticalAlignment.Center,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 8, 10)
        };
    }

    private static CheckBox CreateCheckBox(string content, bool isChecked)
    {
        return new CheckBox
        {
            Content = content,
            IsChecked = isChecked,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        };
    }

    private static void AddRow(Grid grid, int row, FrameworkElement label, FrameworkElement field)
    {
        Grid.SetRow(label, row);
        Grid.SetColumn(label, 0);
        Grid.SetRow(field, row);
        Grid.SetColumn(field, 1);
        grid.Children.Add(label);
        grid.Children.Add(field);
    }

    private static void AddWideRow(Grid grid, int row, FrameworkElement element)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, 0);
        Grid.SetColumnSpan(element, 2);
        grid.Children.Add(element);
    }

    private static StackPanel CreateIntervalField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 100, Margin = new Thickness(0, 0, 10, 0) };
        var textBlock = new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4), FontSize = 12 };
        box = new TextBox { Text = defaultValue, Padding = new Thickness(4, 3, 4, 3) };
        System.Windows.Automation.AutomationProperties.SetName(box, label);
        panel.Children.Add(textBlock);
        panel.Children.Add(box);
        return panel;
    }

    private async void OnTestConnectionClick(object sender, RoutedEventArgs e)
    {
        if (!UrlPolicy.TryValidateServiceUrl(_urlBox.Text, out var uri, out var error))
        {
            ShowTestResult(error ?? "URL nije validan.", isError: true);
            return;
        }

        _testButton.IsEnabled = false;
        ShowTestResult("Proveravam vezu...", isError: false);

        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var api = new NotificationApiClient(httpClient);
            var payload = await api.GetLicenceNotificationsAsync(uri!.ToString().TrimEnd('/'));
            ShowTestResult($"Veza radi: {payload.Count} licenci koje ističu danas.", isError: false);
        }
        catch (Exception ex)
        {
            ShowTestResult("Greška: " + ex.Message, isError: true);
        }
        finally
        {
            _testButton.IsEnabled = true;
        }
    }

    private void ShowTestResult(string text, bool isError)
    {
        _testResult.Text = text;
        _testResult.Foreground = isError
            ? System.Windows.Media.Brushes.Firebrick
            : System.Windows.Media.Brushes.DarkGreen;
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        var defaults = new AppSettings();
        _urlBox.Text = defaults.BaseUrl;
        var totalSeconds = defaults.IntervalSeconds;
        _hoursBox.Text = (totalSeconds / 3600).ToString();
        _minutesBox.Text = (totalSeconds % 3600 / 60).ToString();
        _secondsBox.Text = (totalSeconds % 60).ToString();
        _autoStartBox.IsChecked = defaults.StartWithWindows;
        _morningSummaryBox.IsChecked = defaults.MorningSummaryEnabled;
        _notificationsBox.IsChecked = defaults.NotificationsEnabled;
        _soundBox.IsChecked = defaults.SoundEnabled;
        _quietHoursBox.IsChecked = defaults.QuietHoursEnabled;
        _quietStartBox.Text = QuietHoursPolicy.FormatMinutes(defaults.QuietHoursStartMinutes);
        _quietEndBox.Text = QuietHoursPolicy.FormatMinutes(defaults.QuietHoursEndMinutes);
        ShowTestResult("Vraćene su podrazumevane vrednosti. Klikni Sačuvaj da ih primeniš.", isError: false);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!InputValidation.TryParseInterval(
                _hoursBox.Text,
                _minutesBox.Text,
                _secondsBox.Text,
                out var interval,
                out var intervalError))
        {
            ShowWarning(intervalError!);
            return;
        }

        var quietStart = _initialQuietStart;
        var quietEnd = _initialQuietEnd;
        var quietEnabled = _quietHoursBox.IsChecked == true;
        if (quietEnabled &&
            !InputValidation.TryParseQuietHours(
                _quietStartBox.Text,
                _quietEndBox.Text,
                out quietStart,
                out quietEnd,
                out var quietError))
        {
            ShowWarning(quietError!);
            return;
        }

        var candidate = new AppSettings
        {
            BaseUrl = _urlBox.Text.Trim(),
            IntervalSeconds = interval,
            StartWithWindows = _autoStartBox.IsChecked == true,
            MorningSummaryEnabled = _morningSummaryBox.IsChecked == true,
            NotificationsEnabled = _notificationsBox.IsChecked == true,
            SoundEnabled = _soundBox.IsChecked == true,
            QuietHoursEnabled = quietEnabled,
            QuietHoursStartMinutes = quietStart,
            QuietHoursEndMinutes = quietEnd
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

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
