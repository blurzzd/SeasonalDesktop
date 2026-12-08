using System.Windows;
using Solstice.Engine.Simulation;
using Wpf.Ui.Controls;

namespace Solstice.App.Views;

public partial class GiftDialog : FluentWindow
{
    public GiftDialog(DailyGiftReward reward)
    {
        InitializeComponent();
        EmojiText.Text = reward.Emoji;
        TitleText.Text = reward.Title;
        MessageText.Text = reward.Message;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
