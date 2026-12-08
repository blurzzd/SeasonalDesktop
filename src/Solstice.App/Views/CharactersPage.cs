using System.Windows.Controls;
using Solstice.Core.Models;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Solstice.App.Views;

public sealed class CharactersPage : UserControl
{
    public CharactersPage(AppServices services)
    {
        var scroll = UiHelpers.CreatePageScroll(out var root, "Characters & Snowmen", "Customize Ember the Desktop Fox and manage your desktop snowmen.");
        var fox = services.Settings.Current.Fox;

        var foxPanel = new StackPanel();
        foxPanel.Children.Add(UiHelpers.SectionHeader("Ember — Desktop Fox"));
        foxPanel.Children.Add(new TextBlock
        {
            Text = "Ember walks along your Windows 11 taskbar, sits, naps, stretches, inspects snowmen, and loves being petted—click or drag over Ember to see hearts!",
            TextWrapping = System.Windows.TextWrapping.Wrap,
            Opacity = 0.76,
            Margin = new System.Windows.Thickness(0, 0, 0, 10)
        });
        foxPanel.Children.Add(UiHelpers.CreateToggleRow("Show Desktop Fox", "Display Ember on your primary monitor taskbar", fox.Visible, v => { fox.Visible = v; services.Settings.Save(); }));
        foxPanel.Children.Add(UiHelpers.CreateToggleRow("Follow Mouse Occasionally", "Ember trots toward your cursor when nearby", fox.FollowMouse, v => { fox.FollowMouse = v; services.Settings.Save(); }));
        foxPanel.Children.Add(UiHelpers.CreateToggleRow("Seasonal Animations", "Enable playful idle stretches, naps, and snowman curiosity", fox.SeasonalAnimations, v => { fox.SeasonalAnimations = v; services.Settings.Save(); }));
        foxPanel.Children.Add(UiHelpers.CreateComboRow("Seasonal Accessory", fox.Accessory, v => { fox.Accessory = v; services.Settings.Save(); }));
        foxPanel.Children.Add(UiHelpers.CreateSliderRow("Walk Speed", 0.5, 2.0, fox.WalkSpeed, "F2", v => { fox.WalkSpeed = (float)v; services.Settings.Save(); }));
        foxPanel.Children.Add(UiHelpers.CreateSliderRow("Character Scale", 0.7, 1.5, fox.Scale, "F2", v => { fox.Scale = (float)v; services.Settings.Save(); }));
        root.Children.Add(UiHelpers.CreateCard(foxPanel));

        var snowPanel = new StackPanel();
        snowPanel.Children.Add(UiHelpers.SectionHeader("Desktop Snowmen"));
        snowPanel.Children.Add(new TextBlock
        {
            Text = "Tip: Scoop snow from the taskbar and stack 3 snowballs to build a snowman—or place one immediately below. Click a snowman to cycle hats & scarves, drag to move, right-click to remove.",
            TextWrapping = System.Windows.TextWrapping.Wrap,
            Opacity = 0.76,
            Margin = new System.Windows.Thickness(0, 0, 0, 12)
        });

        var countText = new TextBlock { FontWeight = System.Windows.FontWeights.Medium, Margin = new System.Windows.Thickness(0, 0, 0, 10) };
        void RefreshCount() => countText.Text = $"Active Snowmen on Desktop: {services.WorldState.Current.Snowmen.Count}";
        RefreshCount();
        snowPanel.Children.Add(countText);

        var btns = new WrapPanel();
        btns.Children.Add(UiHelpers.ActionButton("Build Snowman", () =>
        {
            services.Overlays.BuildSnowman();
            RefreshCount();
        }, ControlAppearance.Primary));
        btns.Children.Add(UiHelpers.ActionButton("Remove All Snowmen", () =>
        {
            services.WorldState.Current.Snowmen.Clear();
            services.WorldState.Save();
            RefreshCount();
        }));
        snowPanel.Children.Add(btns);
        root.Children.Add(UiHelpers.CreateCard(snowPanel));

        Content = scroll;
    }
}
