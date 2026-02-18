using System.Windows;
using FarkleOne.Models;

namespace FarkleOne.Views;

public partial class GameOverDialog : Window
{
    public bool PlayAgain { get; private set; } = false;

    public GameOverDialog(GameState state)
    {
        InitializeComponent();

        var winner = state.Winner;
        var human = state.HumanPlayer;
        var computer = state.ComputerPlayer;

        if (winner?.Type == PlayerType.Human)
        {
            TrophyText.Text = "🏆";
            WinnerText.Text = "You Win!\nCongratulations!";
            WinnerText.Foreground = FindResource("GoldLightBrush") as System.Windows.Media.Brush;
        }
        else
        {
            TrophyText.Text = "🤖";
            WinnerText.Text = "Computer Wins!\nBetter luck next time.";
            WinnerText.Foreground = System.Windows.Media.Brushes.LightCoral;
        }

        ScoresText.Text = $"You: {human.TotalScore:N0}  |  Computer: {computer.TotalScore:N0}";
    }

    private void PlayAgainButton_Click(object sender, RoutedEventArgs e)
    {
        PlayAgain = true;
        Close();
    }

    private void QuitButton_Click(object sender, RoutedEventArgs e)
    {
        PlayAgain = false;
        System.Windows.Application.Current.Shutdown();
    }
}
