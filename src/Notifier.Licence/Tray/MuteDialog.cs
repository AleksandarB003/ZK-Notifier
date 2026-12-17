using System.Windows;
using System.Windows.Controls;
using Notifier.Licence.Logic;
using Button = System.Windows.Controls.Button;
using Label = System.Windows.Controls.Label;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za prilagođeno trajanje utišavanja notifikacija.
/// Unose se dani, sati i minuti odjednom i sabiraju se.
/// </summary>
internal sealed class MuteDialog : Window
{
    private readonly TextBox _daysBox;
    private readonly TextBox _hoursBox;
    private readonly TextBox _minutesBox;

    public TimeSpan? Result { get; private set; }

    public MuteDialog()
    {
        Title = "Utišaj notifikacije: prilagođeno";
        Icon = AppIcon.Load();
        Width = 480;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.SystemColors.WindowBrush;
        Foreground = System.Windows.SystemColors.ControlTextBrush;

        var grid = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var fields = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10)
        };
        fields.Children.Add(CreateField("Dani", "0", out _daysBox));
        fields.Children.Add(CreateField("Sati", "0", out _hoursBox));
        fields.Children.Add(CreateField("Minuti", "30", out _minutesBox));
        Grid.SetRow(fields, 0);
        grid.Children.Add(fields);

        var hint = new TextBlock
        {
            Text = $"Dani, sati i minuti se sabiraju. Maksimalno {InputValidation.MaxMuteDays} dana.",
            Foreground = System.Windows.SystemColors.GrayTextBrush,
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(hint, 1);
        grid.Children.Add(hint);

        var buttons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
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
        Loaded += (_, _) =>
        {
            _minutesBox.Focus();
            _minutesBox.SelectAll();
        };
    }

    private static StackPanel CreateField(string label, string defaultValue, out TextBox box)
    {
        var panel = new StackPanel { Width = 130, Margin = new Thickness(0, 0, 10, 0) };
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

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!InputValidation.TryParseMuteDuration(
                _daysBox.Text,
                _hoursBox.Text,
                _minutesBox.Text,
                out var duration,
                out var error))
        {
            ShowWarning(error!);
            return;
        }

        Result = duration;
        DialogResult = true;
        Close();
    }

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
