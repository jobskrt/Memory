using System;
using System.Runtime.InteropServices.JavaScript;
using Business.Models;
using Xunit;

namespace Tests;

public class GameResultTests
{
    [Fact]
    public void Constructor_ShouldSetDatePlayed()
    {
        // Act
        var gameResult = new GameResult();
        
        // Assert
        Assert.True(gameResult.DatePlayed <= DateTime.Now);
        Assert.True(gameResult.DatePlayed >= DateTime.Now.AddSeconds(-5));
    }

    [Theory]
    [InlineData(4, 10, 2, 800)]
    [InlineData(10, 20, 5, 1000)]
    [InlineData(4, 20, 2, 400)]
    [InlineData(4, 10, 3, 533)]
    public void CalculateScore_ShouldCalculateCorrectlyAccordingToFormula(int numberOfCards, int timeInSeconds,
        int attempts, double expectedScore)
    {
        // Arrange
        var gameResult = new GameResult
        {
            NumberOfCards = numberOfCards,
            Duration = TimeSpan.FromSeconds(timeInSeconds),
            Attempts = attempts
        };
        
        // Act
        gameResult.CalculateScore();
        
        // Assert
        Assert.Equal(expectedScore, gameResult.Score);
    }

    [Fact]
    public void CalculateScore_WithZeroTime_ShouldResultInZeroScore()
    {
        // Arrange
        var gameResult = new GameResult
        {
            NumberOfCards = 4,
            Duration = TimeSpan.Zero,
            Attempts = 1
        };
        
        // Act
        gameResult.CalculateScore();
        
        // Assert
        Assert.Equal(0, gameResult.Score);
    }

    [Fact]
    public void CalculateScore_WithZeroAttempts_ShouldResultInZeroScore()
    {
        // Arrange
        var gameResult = new GameResult
        {
            NumberOfCards = 4,
            Duration = TimeSpan.FromSeconds(10),
            Attempts = 0
        };
        
        // Act
        gameResult.CalculateScore();
        
        // Assert
        Assert.Equal(0, gameResult.Score);
    }
    
    [Fact]
    public void CalculateScore_ShouldRoundToNearestInteger()
    {
        // Arrange
        var gameResult = new GameResult
        {
            NumberOfCards = 4,
            Duration = TimeSpan.FromSeconds(10),
            Attempts = 3
        };
        
        // Act
        gameResult.CalculateScore();
        
        // Assert
        Assert.Equal(533, gameResult.Score);
        Assert.IsType<double>(gameResult.Score);
    }
}