using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Button = System.Windows.Controls.Button;
using Image = System.Windows.Controls.Image;

namespace Notifier.Licence.Tray;

/// <summary>
/// Jednostavan "O aplikaciji" dijalog.
/// </summary>
internal sealed class AboutWindow : Window
{
    public AboutWindow()
    {
        Title = "O aplikaciji: Licence Notifier";
        Icon = AppIcon.Load();
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.White;

        var panel = new StackPanel
        {
            Margin = new Thickness(24, 20, 24, 22),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center
        };

        panel.Children.Add(new Image
        {
            Source = AppIcon.Load(),
            Width = 56,
            Height = 56,
            Margin = new Thickness(0, 0, 0, 10)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Licence Notifier",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Verzija 1.0.0",
            Foreground = System.Windows.Media.Brushes.SlateGray,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Windows tray notifikacije za licence kojima danas ističe važnost.",
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10)
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Autor: Dusan Slankamenac" + Environment.NewLine + "© 2026 Dusan Slankamenac",
            Foreground = System.Windows.Media.Brushes.SlateGray,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });

        var okButton = new Button
        {
            Content = "U redu",
            Width = 100,
            Height = 32,
            IsDefault = true,
            IsCancel = true,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0)
        };
        okButton.Click += (_, _) => Close();
        panel.Children.Add(okButton);

        Content = panel;
    }
}
