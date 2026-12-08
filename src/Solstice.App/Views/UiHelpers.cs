using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Solstice.App.Views;

internal static class UiHelpers
{
    public static ScrollViewer CreatePageScroll(out StackPanel root, string title, string subtitle)
    {
        root = new StackPanel { Margin = new Thickness(0, 0, 12, 24) };
        root.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        });
        root.Children.Add(new TextBlock
        {
            Text = subtitle,
            FontSize = 13,
            Opacity = 0.72,
            Margin = new Thickness(0, 0, 0, 16)
        });
        return new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = root
        };
    }

    public static Border CreateCard(UIElement content, Thickness? margin = null)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 14, 16, 14),
            Margin = margin ?? new Thickness(0, 0, 0, 12),
            Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Child = content
        };
    }

    public static TextBlock SectionHeader(string text) => new()
    {
        Text = text,
        FontSize = 15,
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(0, 0, 0, 10)
    };

    public static Grid CreateToggleRow(string title, string description, bool initialValue, Action<bool> onChanged)
    {
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        labels.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium });
        if (!string.IsNullOrEmpty(description))
            labels.Children.Add(new TextBlock { Text = description, FontSize = 12, Opacity = 0.68, TextWrapping = TextWrapping.Wrap });

        var toggle = new ToggleSwitch { IsChecked = initialValue, VerticalAlignment = VerticalAlignment.Center };
        toggle.Checked += (_, _) => onChanged(true);
        toggle.Unchecked += (_, _) => onChanged(false);

        Grid.SetColumn(labels, 0);
        Grid.SetColumn(toggle, 1);
        grid.Children.Add(labels);
        grid.Children.Add(toggle);
        return grid;
    }

    public static Grid CreateSliderRow(string label, double min, double max, double value, string format, Action<double> onChanged)
    {
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });

        var title = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
        var valText = new TextBlock
        {
            Text = value.ToString(format),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            FontSize = 12,
            Opacity = 0.8
        };

        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0)
        };
        slider.ValueChanged += (_, e) =>
        {
            valText.Text = e.NewValue.ToString(format);
            onChanged(e.NewValue);
        };

        Grid.SetColumn(title, 0);
        Grid.SetColumn(slider, 1);
        Grid.SetColumn(valText, 2);
        grid.Children.Add(title);
        grid.Children.Add(slider);
        grid.Children.Add(valText);
        return grid;
    }

    public static Grid CreateComboRow<TEnum>(string label, TEnum current, Action<TEnum> onChanged) where TEnum : struct, Enum
    {
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });

        var title = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
        var combo = new ComboBox { ItemsSource = Enum.GetValues<TEnum>(), SelectedItem = current };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is TEnum val)
                onChanged(val);
        };

        Grid.SetColumn(title, 0);
        Grid.SetColumn(combo, 1);
        grid.Children.Add(title);
        grid.Children.Add(combo);
        return grid;
    }

    public static Button ActionButton(string text, Action onClick, ControlAppearance appearance = ControlAppearance.Secondary)
    {
        var btn = new Button
        {
            Content = text,
            Appearance = appearance,
            Margin = new Thickness(0, 0, 8, 8),
            Padding = new Thickness(14, 8, 14, 8)
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }
}
