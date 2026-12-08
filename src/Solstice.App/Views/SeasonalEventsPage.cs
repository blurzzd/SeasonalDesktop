using System.Windows;
using System.Windows.Controls;
using Solstice.Core.Models;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Solstice.App.Views;

public sealed class SeasonalEventsPage : UserControl
{
    private readonly AppServices _services;
    private readonly StackPanel _treesHost = new();
    private readonly TextBlock _giftStatus = new();

    public SeasonalEventsPage(AppServices services)
    {
        _services = services;
        var c = services.Settings.Current.Christmas;
        var scroll = UiHelpers.CreatePageScroll(out var root, "Seasonal Events — Christmas Mode", "Santa's sleigh, customizable Christmas trees, daily taskbar gifts, and the snowplough.");

        // Master Christmas & Santa Card
        var santaPanel = new StackPanel();
        santaPanel.Children.Add(UiHelpers.SectionHeader("Christmas Mode & Santa Claus"));
        santaPanel.Children.Add(UiHelpers.CreateToggleRow("Enable Christmas Mode", "Activate festive trees, daily gifts, Santa flights, and snowplough", c.Enabled, v => { c.Enabled = v; _services.Settings.Save(); }));
        santaPanel.Children.Add(UiHelpers.CreateToggleRow("Scheduled Santa Appearances", "Santa and his reindeer fly across your desktop periodically", c.SantaAutoAppear, v => { c.SantaAutoAppear = v; _services.Settings.Save(); }));
        santaPanel.Children.Add(UiHelpers.CreateSliderRow("Santa Interval (min)", 2, 60, c.SantaIntervalMinutes, "F0", v => { c.SantaIntervalMinutes = (int)v; _services.Settings.Save(); }));
        santaPanel.Children.Add(UiHelpers.CreateToggleRow("Sleigh Bells Sound", "Play festive bells when Santa appears (requires audio enabled)", c.SantaBellsSound, v => { c.SantaBellsSound = v; _services.Settings.Save(); }));
        santaPanel.Children.Add(UiHelpers.ActionButton("Summon Santa Sleigh Now", () => _services.Overlays.SummonSanta(), ControlAppearance.Primary));
        root.Children.Add(UiHelpers.CreateCard(santaPanel));

        // Christmas Trees Card (up to 3)
        var treeCard = new StackPanel();
        treeCard.Children.Add(UiHelpers.SectionHeader("Desktop Christmas Trees (Up to 3 — Drag on Desktop to Reposition)"));
        treeCard.Children.Add(UiHelpers.CreateToggleRow("Show Christmas Trees", "Display placed trees along your taskbar", c.ShowTrees, v => { c.ShowTrees = v; _services.Settings.Save(); }));
        treeCard.Children.Add(UiHelpers.ActionButton("Add Christmas Tree", () =>
        {
            var trees = _services.WorldState.Current.ChristmasTrees;
            if (trees.Count >= 3) return;
            trees.Add(new ChristmasTreeState { XRatio = 0.25f + trees.Count * 0.28f });
            _services.WorldState.Save();
            _services.WorldState.UnlockAchievement("tree_decorator");
            RefreshTrees();
        }, ControlAppearance.Primary));
        treeCard.Children.Add(_treesHost);
        root.Children.Add(UiHelpers.CreateCard(treeCard));

        // Daily Gifts & Snowplough Card
        var extraPanel = new StackPanel();
        extraPanel.Children.Add(UiHelpers.SectionHeader("Daily Christmas Gifts & Snowplough"));
        extraPanel.Children.Add(UiHelpers.CreateToggleRow("Show Daily Gift Near Taskbar", "Open one festive gift card per day", c.DailyGiftEnabled, v => { c.DailyGiftEnabled = v; _services.Settings.Save(); }));
        _giftStatus.Margin = new Thickness(0, 4, 0, 8);
        extraPanel.Children.Add(_giftStatus);

        var giftWrap = new WrapPanel();
        giftWrap.Children.Add(UiHelpers.ActionButton("Open Today's Gift", () =>
        {
            var reward = _services.Overlays.OpenDailyGiftFromUi();
            if (reward is not null)
                RefreshGiftStatus();
        }, ControlAppearance.Primary));
        giftWrap.Children.Add(UiHelpers.ActionButton("Drive Snowplough Now", () => _services.Overlays.TriggerSnowplough()));
        extraPanel.Children.Add(giftWrap);
        extraPanel.Children.Add(UiHelpers.CreateToggleRow("Automatic Taskbar Snowplough", "Automatically clears deep taskbar snow", c.SnowploughEnabled, v => { c.SnowploughEnabled = v; _services.Settings.Save(); }));
        root.Children.Add(UiHelpers.CreateCard(extraPanel));

        Content = scroll;
        RefreshTrees();
        RefreshGiftStatus();
    }

    private void RefreshGiftStatus()
    {
        var gifts = _services.WorldState.Current.DailyGifts;
        bool opened = gifts.IsOpenedToday(DateTime.Now);
        _giftStatus.Text = opened
            ? $"Today's gift has been opened! Total gifts opened: {gifts.TotalOpened}"
            : $"A new Daily Gift is waiting near your taskbar! Total gifts opened: {gifts.TotalOpened}";
    }

    private void RefreshTrees()
    {
        _treesHost.Children.Clear();
        var trees = _services.WorldState.Current.ChristmasTrees;
        for (int i = 0; i < trees.Count; i++)
        {
            var tree = trees[i];
            int idx = i;
            var box = new StackPanel();
            box.Children.Add(new TextBlock { Text = $"Tree #{idx + 1}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
            box.Children.Add(UiHelpers.CreateComboRow("Tree Style", tree.Style, v => { tree.Style = v; _services.WorldState.Save(); }));

            var decos = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
            void AddCheck(string label, bool val, Action<bool> set)
            {
                var cb = new CheckBox { Content = label, IsChecked = val, Margin = new Thickness(0, 0, 14, 6) };
                cb.Checked += (_, _) => { set(true); _services.WorldState.Save(); _services.WorldState.UnlockAchievement("tree_decorator"); };
                cb.Unchecked += (_, _) => { set(false); _services.WorldState.Save(); };
                decos.Children.Add(cb);
            }

            AddCheck("Blinking Lights", tree.HasLights, v => tree.HasLights = v);
            AddCheck("Baubles", tree.HasBaubles, v => tree.HasBaubles = v);
            AddCheck("Bells", tree.HasBells, v => tree.HasBells = v);
            AddCheck("Star Topper", tree.HasStar, v => tree.HasStar = v);
            AddCheck("Garlands", tree.HasGarland, v => tree.HasGarland = v);
            box.Children.Add(decos);

            box.Children.Add(UiHelpers.ActionButton("Remove Tree", () =>
            {
                trees.Remove(tree);
                _services.WorldState.Save();
                RefreshTrees();
            }));

            _treesHost.Children.Add(UiHelpers.CreateCard(box, new Thickness(0, 8, 0, 4)));
        }
    }
}
