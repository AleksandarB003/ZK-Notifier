using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace Notifier.Licence.Tray;

/// <summary>
/// Dijalog za prilagođeno trajanje utišavanja notifikacija (minuta ili sati).
/// </summary>
internal sealed class MuteDialog : Window
{
    private const int MaxMinutes = 7 * 24 * 60;
    private const int MaxHours = 7 * 24;

    private readonly TextBox _amountBox;
    private readonly ComboBox _unitBox;

    public TimeSpan? Result { get; private set; }

    public MuteDialog()
    {
        Title = "Utišaj notifikacije: prilagođeno";
        Width = 390;
        Height = 190;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var label = new TextBlock
        {
            Text = "Trajanje:",
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 12)
        };

        _amountBox = new TextBox
        {
            Text = "30",
            Width = 80,
            Margin = new Thickness(0, 0, 8, 12),
            Padding = new Thickness(4, 3, 4, 3)
        };

        _unitBox = new ComboBox
        {
            Width = 100,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _unitBox.Items.Add("minuta");
        _unitBox.Items.Add("sati");
        _unitBox.SelectedIndex = 0;

        Grid.SetColumn(label, 0);
        Grid.SetRow(label, 0);
        Grid.SetColumn(_amountBox, 1);
        Grid.SetRow(_amountBox, 0);
        Grid.SetColumn(_unitBox, 2);
        Grid.SetRow(_unitBox, 0);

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

        Grid.SetRow(buttons, 1);
        Grid.SetColumnSpan(buttons, 3);

        grid.Children.Add(label);
        grid.Children.Add(_amountBox);
        grid.Children.Add(_unitBox);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(_amountBox.Text.Trim(), out var amount) || amount <= 0)
        {
            ShowWarning("Unesi ceo broj veći od 0.");
            return;
        }

        var isHours = _unitBox.SelectedIndex == 1;
        if (isHours && amount > MaxHours)
        {
            ShowWarning("Maksimalno trajanje je 7 dana (168 sati).");
            return;
        }

        if (!isHours && amount > MaxMinutes)
        {
            ShowWarning("Maksimalno trajanje je 7 dana (10080 minuta).");
            return;
        }

        Result = isHours ? TimeSpan.FromHours(amount) : TimeSpan.FromMinutes(amount);
        DialogResult = true;
        Close();
    }

    private void ShowWarning(string message)
    {
        MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
