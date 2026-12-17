using System.Windows;
using System.Windows.Controls;
using Notifier.Licence.Logic;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using Label = System.Windows.Controls.Label;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za zakazivanje simulacije nove licence: posle X minuta i Y sekundi
/// (opciono ponavljanje) aplikacija doda licencu u mock i osveži proveru.
/// </summary>
internal sealed class ScheduleLicenceDialog : Window
{
    private readonly TextBox _minutesBox;
    private readonly TextBox _secondsBox;
    private readonly CheckBox _repeatBox;

    public TimeSpan? Delay { get; private set; }
    public bool Repeat { get; private set; }

    public ScheduleLicenceDialog()
    {
        Title = "Test notifikacije: više";
        Icon = AppIcon.Load();
        Width = 450;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.SystemColors.WindowBrush;
        Foreground = System.Windows.SystemColors.ControlTextBrush;

        var grid = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var fields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10)
        };

        var hintLabel = new Label
        {
            Content = "Nova licenca posle:",
            VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 10, 5)
        };
        fields.Children.Add(hintLabel);
        fields.Children.Add(CreateField("Minuta", "1", out _minutesBox));
        fields.Children.Add(CreateField("Sekundi", "0", out _secondsBox));
        hintLabel.Target = _minutesBox;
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
            Foreground = System.Windows.SystemColors.GrayTextBrush,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(note, 2);
        grid.Children.Add(note);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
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
        Loaded += (_, _) =>
        {
            _minutesBox.Focus();
            _minutesBox.SelectAll();
        };
    }

    private static StackPanel CreateField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 90, Margin = new Thickness(0, 0, 8, 0) };
        box = new TextBox { Text = defaultValue, Padding = new Thickness(4, 3, 4, 3) };
        var fieldLabel = new Label
        {
            Content = label,
            Target = box,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 0, 4)
        };
        panel.Children.Add(fieldLabel);
        panel.Children.Add(box);
        return panel;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (!InputValidation.TryParseScheduleDelay(
                _minutesBox.Text,
                _secondsBox.Text,
                out var delay,
                out var error))
        {
            ShowWarning(error!);
            return;
        }

        Delay = delay;
        Repeat = _repeatBox.IsChecked == true;
        DialogResult = true;
        Close();
    }

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
