using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za prilagođeno trajanje utišavanja notifikacija.
/// Unose se dani, sati i minuti odjednom i sabiraju se.
/// </summary>
internal sealed class MuteDialog : Window
{
    private const int MaxTotalDays = 365;

    private readonly TextBox _daysBox;
    private readonly TextBox _hoursBox;
    private readonly TextBox _minutesBox;

    public TimeSpan? Result { get; private set; }

    public MuteDialog()
    {
        Title = "Utišaj notifikacije: prilagođeno";
        Icon = AppIcon.Load();
        Width = 460;
        Height = 235;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var fields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal
        };
        fields.Children.Add(CreateField("Dani", "0", out _daysBox));
        fields.Children.Add(CreateField("Sati", "0", out _hoursBox));
        fields.Children.Add(CreateField("Minuti", "30", out _minutesBox));
        Grid.SetRow(fields, 0);
        grid.Children.Add(fields);

        var hint = new TextBlock
        {
            Text = "Dani, sati i minuti se sabiraju. Maksimalno 365 dana.",
            Foreground = System.Windows.Media.Brushes.SlateGray,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(hint, 1);
        grid.Children.Add(hint);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom
        };

        var saveButton = new Button
        {
            Content = "Utišaj",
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

        Grid.SetRow(buttons, 2);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private static StackPanel CreateField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 130, Margin = new Thickness(0, 0, 10, 0) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4) });
        box = new TextBox { Text = defaultValue, Padding = new Thickness(4, 3, 4, 3) };
        panel.Children.Add(box);
        return panel;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!TryReadNonNegative(_daysBox, out var days) ||
            !TryReadNonNegative(_hoursBox, out var hours) ||
            !TryReadNonNegative(_minutesBox, out var minutes))
        {
            ShowWarning("Dani, sati i minuti moraju biti nenegativni celi brojevi.");
            return;
        }

        if (hours > 23 || minutes > 59)
        {
            ShowWarning("Sati moraju biti između 0 i 23, a minuti između 0 i 59.");
            return;
        }

        if (days > MaxTotalDays)
        {
            ShowWarning($"Maksimalno trajanje je {MaxTotalDays} dana.");
            return;
        }

        var duration = new TimeSpan(days, hours, minutes, 0);
        if (duration <= TimeSpan.Zero)
        {
            ShowWarning("Trajanje mora biti veće od 0.");
            return;
        }

        if (duration > TimeSpan.FromDays(MaxTotalDays))
        {
            ShowWarning($"Maksimalno trajanje je {MaxTotalDays} dana.");
            return;
        }

        Result = duration;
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
