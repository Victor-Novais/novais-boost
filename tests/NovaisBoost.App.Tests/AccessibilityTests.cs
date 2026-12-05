using Avalonia.Automation;
using Avalonia.Controls;
using NovaisBoost.Core;
using NovaisBoost.Gui;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class AccessibilityTests
{
    [Fact]
    public void EveryEmbeddedScreenHasKeyboardFocusNameAndWordPlusGlyphState()
    {
        Assert.True(GuiScreens.All.Count >= 13);
        foreach (var screen in GuiScreens.All)
        {
            Assert.Equal(GuiAccess.Embedded, screen.Access);
            var title = Strings.In(Strings.Portuguese, screen.MenuKey);
            var state = Strings.In(Strings.Portuguese, "gui.screen.available");
            var button = AccessibleButtonFactory.Create(title, state);

            Assert.True(button.Focusable, screen.Id);
            Assert.Equal($"{title}, {state} ✓", AutomationProperties.GetName(button));
            var content = Assert.IsType<StackPanel>(button.Content);
            Assert.Equal(title, Assert.IsType<TextBlock>(content.Children[0]).Text);
            Assert.Equal($"✓ {state}", Assert.IsType<TextBlock>(content.Children[1]).Text);
        }
    }
}
