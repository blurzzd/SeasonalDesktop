using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Solstice.Core.Models;
using Solstice.Engine.Simulation;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Solstice.App.Views;

public sealed class MiniGamesPage : UserControl
{
    private readonly AppServices _services;
    private readonly TextBlock _statsText = new();
    private readonly StackPanel _achievementsHost = new();

    public MiniGamesPage(AppServices services)
    {
        _services = services;
        var s = _services.Settings.Current;
        var scroll = UiHelpers.CreatePageScroll(out var root, "Mini-Games & Seasonal Discoveries", "Play lightweight interactive games directly on your desktop and unlock achievements.");

        // Game Selector Card
        var gamePanel = new StackPanel();
        gamePanel.Children.Add(UiHelpers.SectionHeader("Active Desktop Mini-Game"));
        gamePanel.Children.Add(UiHelpers.CreateComboRow("Mini-Game Mode", s.ActiveMiniGame, v =>
        {
            s.ActiveMiniGame = v;
            _services.Settings.Save();
        }));
        gamePanel.Children.Add(new TextBlock
        {
            Text = "• Snowball Game: Click & drag near the taskbar to scoop and throw snowballs. Stack 3 gentle snowballs to build a Snowman!\n" +
                   "• Slingshot Game: Pull back the wooden slingshot in the bottom-left corner, aim using the trajectory arc, and hit the swinging festive bells!",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.78,
            Margin = new Thickness(0, 6, 0, 10)
        });

        var btns = new WrapPanel();
        btns.Children.Add(UiHelpers.ActionButton("Play Snowball Game", () => { s.ActiveMiniGame = MiniGameMode.Snowball; _services.Settings.Save(); }, ControlAppearance.Primary));
        btns.Children.Add(UiHelpers.ActionButton("Play Slingshot Game", () => { s.ActiveMiniGame = MiniGameMode.Slingshot; _services.Settings.Save(); _services.Overlays.ResetSlingshot(); }, ControlAppearance.Primary));
        btns.Children.Add(UiHelpers.ActionButton("Reset Slingshot Targets", () => _services.Overlays.ResetSlingshot()));
        btns.Children.Add(UiHelpers.ActionButton("Turn Off Mini-Game", () => { s.ActiveMiniGame = MiniGameMode.None; _services.Settings.Save(); }));
        gamePanel.Children.Add(btns);

        gamePanel.Children.Add(UiHelpers.CreateToggleRow("Seasonal Discoveries & Collectibles", "Occasionally spawn glowing collectible charms across your desktop", s.CollectiblesEnabled, v =>
        {
            s.CollectiblesEnabled = v;
            _services.Settings.Save();
        }));
        root.Children.Add(UiHelpers.CreateCard(gamePanel));

        // Stats Card
        var statsCard = new StackPanel();
        statsCard.Children.Add(UiHelpers.SectionHeader("Your Statistics"));
        _statsText.FontSize = 13;
        _statsText.LineHeight = 22;
        statsCard.Children.Add(_statsText);
        root.Children.Add(UiHelpers.CreateCard(statsCard));

        // Achievements Card
        var achCard = new StackPanel();
        achCard.Children.Add(UiHelpers.SectionHeader("Achievements"));
        achCard.Children.Add(_achievementsHost);
        root.Children.Add(UiHelpers.CreateCard(achCard));

        Content = scroll;
        Loaded += (_, _) => RefreshStats();
        _services.WorldState.StateChanged += _ => Dispatcher.Invoke(RefreshStats);
        RefreshStats();
    }

    private void RefreshStats()
    {
        var st = _services.WorldState.Current.MiniGames;
        _statsText.Text =
            $"Snowballs Thrown: {st.SnowballsThrown}   |   Snowmen Built: {st.SnowmenBuilt}\n" +
            $"Slingshot High Score: {st.SlingshotHighScore}   |   Festive Bells Hit: {st.SlingshotBellsHit}\n" +
            $"Times Ember Petted: {st.FoxPetCount}   |   Collectibles Found: {st.CollectiblesFound}";

        _achievementsHost.Children.Clear();
        foreach (var (id, title, desc) in AchievementCatalog.All)
        {
            bool unlocked = st.UnlockedAchievements.Contains(id);
            var row = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 6),
                Background = new SolidColorBrush(unlocked ? Color.FromArgb(46, 72, 199, 142) : Color.FromArgb(18, 255, 255, 255))
            };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = unlocked ? $"★ {title} (Unlocked)" : $"☆ {title}",
                FontWeight = FontWeights.SemiBold,
                FontSize = 13
            });
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 12, Opacity = 0.72 });
            row.Child = sp;
            _achievementsHost.Children.Add(row);
        }
    }
}
