using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Business.Models;

namespace WPF;

public partial class HighScoreWindow : Window
{
    public HighScoreWindow(List<GameResult> highScores)
    {
        InitializeComponent();
        LoadHighScores(highScores);
    }
    
    private void LoadHighScores(List<GameResult> highScores)
    {
        var rankedScores = highScores.Select((score, index) => new
        {
            Rank = index + 1,
            score.PlayerName,
            score.Score,
            score.NumberOfCards,
            score.Duration,
            score.Attempts,
            score.DatePlayed
        }).ToList();
        
        HighScoreDataGrid.ItemsSource = rankedScores;

        if (rankedScores.Count == 0)
        {
            var emptyMessage = new
            {
                Rank = "-",
                PlayerName = "No high scores yet",
                Score = 0.0,
                NumberOfCards = 0,
                Duration = System.TimeSpan.Zero,
                Attempts = 0,
                DatePlayed = System.DateTime.MinValue
            };
            HighScoreDataGrid.ItemsSource = new[] { emptyMessage };
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}