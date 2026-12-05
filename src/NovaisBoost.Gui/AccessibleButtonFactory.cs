using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

namespace NovaisBoost.Gui;

internal static class AccessibleButtonFactory
{
    public static Button Create(string text, string? state = null)
    {
        object content = text;
        var accessibleName = text;
        if (state is not null)
        {
            var stack = new StackPanel { Spacing = 2 };
            stack.Children.Add(new TextBlock { Text = text });
            stack.Children.Add(new TextBlock { Text = $"✓ {state}" });
            content = stack;
            accessibleName = $"{text}, {state} ✓";
        }

        var button = new Button
        {
            Content = content,
            Margin = new Avalonia.Thickness(0, 0, 8, 8),
            Padding = new Avalonia.Thickness(14, 8),
            BorderBrush = new SolidColorBrush(Color.Parse("#A855F7")),
            Focusable = true
        };
        AutomationProperties.SetName(button, accessibleName);
        return button;
    }
}
