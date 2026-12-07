using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using NovaisBoost.Core;

namespace NovaisBoost.Gui;

internal sealed class BetaReportReviewWindow : Window
{
    private BetaReportReviewWindow(string summary, string json)
    {
        Title = Strings.T("beta.queue.reviewTitle");
        Width = 980;
        Height = 720;
        MinWidth = 760;
        MinHeight = 520;

        var heading = new TextBlock
        {
            Text = summary,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Avalonia.Thickness(0, 0, 0, 8)
        };
        var prompt = new TextBlock
        {
            Text = Strings.T("beta.queue.confirm"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Avalonia.Thickness(0, 0, 0, 8)
        };
        var jsonView = new TextBox
        {
            Text = json,
            IsReadOnly = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new FontFamily("Consolas")
        };
        var keep = AccessibleButtonFactory.Create(Strings.T("beta.queue.keep"));
        keep.Click += (_, _) => Close(false);
        var send = AccessibleButtonFactory.Create(Strings.T("beta.queue.send"));
        send.Click += (_, _) => Close(true);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 12,
            Children = { keep, send }
        };
        var layout = new DockPanel { Margin = new Avalonia.Thickness(16), LastChildFill = true };
        DockPanel.SetDock(heading, Dock.Top);
        DockPanel.SetDock(prompt, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(heading);
        layout.Children.Add(prompt);
        layout.Children.Add(buttons);
        layout.Children.Add(new ScrollViewer
        {
            Content = jsonView,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
        });
        Content = layout;
    }

    internal static Task<bool> Show(Window owner, string summary, string json) =>
        new BetaReportReviewWindow(summary, json).ShowDialog<bool>(owner);
}
