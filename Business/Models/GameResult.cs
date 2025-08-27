using System.Globalization;

namespace Business.Models;

public class GameResult
{
    public string PlayerName { get; set; }
    public int NumberOfCards { get; set; }
    public TimeSpan Duration { get; set; }
    public int Attempts { get; set; }
    public double Score { get; set; }
    public DateTime DatePlayed { get; set; }

    public GameResult()
    {
        DatePlayed = DateTime.Now;
    }
    
    
    // Score = (Aantal kaarten)² / (Tijd in seconden * aantal pogingen) * 1000
    public void CalculateScore()
    {
        var timeInSeconds = Duration.TotalSeconds;
        if (timeInSeconds <= 0 || Attempts <= 0)
        {
            Score = 0;
            return;
        }
        
        Score = Math.Round((Math.Pow(NumberOfCards, 2) / (timeInSeconds * Attempts)) * 1000, 0);
    }
}