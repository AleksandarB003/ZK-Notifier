using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za zakazivanje simulacije nove licence: posle X minuta i Y sekundi
/// (opciono ponavljanje) aplikacija doda licencu u mock i osveži proveru.
/// </summary>
internal sealed class ScheduleLicenceDialog : Window
{
    private const int MaxTotalSeconds = 86400;

    private readonly TextBox _minutesBox;
    private readonly TextBox _secondsBox;
    private readonly CheckBox _repeatBox;

    public TimeSpan? Delay { get; private set; }
    public bool Repeat { get; private set; }

    public ScheduleLicenceDialog()
    {
        Title = "Test notifikacije: više";
        Icon = AppIcon.Load();
        Width = 430;
        Height = 245;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var fields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10)
        };

        var hintLabel = new TextBlock
        {
            Text = "Nova licenca posle:",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };
        fields.Children.Add(hintLabel);
        fields.Children.Add(CreateField("Minuta", "1", out _minutesBox));
        fields.Children.Add(CreateField("Sekundi", "0", out _secondsBox));
        Grid.SetRow(fields, 0);
        grid.Children.Add(fields);

        _repeatBox = new CheckBox
        {
            Content = "Ponavljaj (nova licenca svaki put posle ovog vremena)",
            Margin = new Thickness(0, 0, 0, 8)
        };
        Grid.SetRow(_repeatBox, 1);
        grid.Children.Add(_repeatBox);

        var note = new TextBlock
        {
            Text = "Radi sa lokalnim mock serverom (BaseUrl mora biti localhost).",
            Foreground = System.Windows.Media.Brushes.SlateGray,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 8)
        };
        Grid.SetRow(note, 2);
        grid.Children.Add(note);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom
        };

        var okButton = new Button
        {
            Content = "Zakaži",
            Width = 90,
            Height = 30,
            IsDefault = true,
            Margin = new Thickness(0, 0, 8, 0)
        };
        okButton.Click += OnOkClick;

        var cancelButton = new Button
        {
            Content = "Otkaži",
            Width = 90,
            Height = 30,
            IsCancel = true
        };
        cancelButton.Click += (_, _) => Close();

        buttons.Children.Add(okButton);
        buttons.Children.Add(cancelButton);
        Grid.SetRow(buttons, 3);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private static StackPanel CreateField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 90, Margin = new Thickness(0, 0, 8, 0) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4), FontSize = 12 });
        box = new TextBox { Text = defaultValue, Padding = new Thickness(4, 3, 4, 3) };
        panel.Children.Add(box);
        return panel;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (!TryReadNonNegative(_minutesBox, out var minutes) ||
            !TryReadNonNegative(_secondsBox, out var seconds))
        {
            ShowWarning("Minuta i sekundi moraju biti nenegativni celi brojevi.");
            return;
        }

        if (seconds > 59)
        {
            ShowWarning("Sekundi mogu biti između 0 i 59.");
            return;
        }

        if (minutes > MaxTotalSeconds / 60)
        {
            ShowWarning("Vreme mora biti između 1 sekunde i 24 sata.");
            return;
        }

        var totalSeconds = minutes * 60 + seconds;
        if (totalSeconds <= 0 || totalSeconds > MaxTotalSeconds)
        {
            ShowWarning("Vreme mora biti između 1 sekunde i 24 sata.");
            return;
        }

        Delay = TimeSpan.FromSeconds(totalSeconds);
        Repeat = _repeatBox.IsChecked == true;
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
