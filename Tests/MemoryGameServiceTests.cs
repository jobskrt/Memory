using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Business.Enums;
using Business.Exceptions;
using Business.Interfaces;
using Business.Models;
using Business.Services;
using Moq;
using Xunit;

namespace Tests;

public class MemoryGameServiceTests
{
    private readonly Mock<IHighScoreRepository> _mockRepository;
    private readonly MemoryGameService _gameService;

    public MemoryGameServiceTests()
    {
        _mockRepository = new Mock<IHighScoreRepository>();
        _gameService = new MemoryGameService(_mockRepository.Object);
    }

    [Fact]
    public void Constructor_WithNullRepository_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new MemoryGameService(null));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    public void StartNewGame_ShouldCreateCorrectNumberOfCards(int numberOfPairs)
    {
        // Act
        _gameService.StartNewGame(numberOfPairs);
        var cards = _gameService.GetCards();
        
        // Assert
        Assert.Equal(numberOfPairs * 2, cards.Count);
        Assert.Equal(GameState.Playing, _gameService.GetGameState());
    }

    [Fact]
    public void StartNewGame_WithInvalidPairs_ShouldThrowArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _gameService.StartNewGame(0));
        Assert.Throws<ArgumentException>(() => _gameService.StartNewGame(-1));
    }

    [Fact]
    public void StartNewGame_ShouldCreateMatchingPairs()
    {
        // Arrange
        var numberOfPairs = 5;
        
        // Act
        _gameService.StartNewGame(numberOfPairs);
        var cards = _gameService.GetCards();
        
        // Assert
        var valueGroups = cards.GroupBy(c => c.Value);
        Assert.Equal(numberOfPairs, valueGroups.Count());
        Assert.All(valueGroups, group => Assert.Equal(2, group.Count()));
    }
    
    [Fact]
    public void StartNewGame_ShouldShuffleCards()
    {
        // Arrange
        bool wasShuffled = false;
    
        // Act
        for (int attempt = 0; attempt < 10 && !wasShuffled; attempt++)
        {
            _gameService.StartNewGame(5);
            var cards1 = _gameService.GetCards().Select(c => c.Value).ToList();
        
            _gameService.StartNewGame(5);
            var cards2 = _gameService.GetCards().Select(c => c.Value).ToList();
        
            var differentPositions = cards1.Where((value, index) => value != cards2[index]).Count();
            if (differentPositions > 0)
            {
                wasShuffled = true;
            }
        }
    
        // Assert
        Assert.True(wasShuffled, "Cards should be shuffled after multiple attempts");
    }

    [Fact]
    public async Task SelectCardAsync_WithInvalidCardId_ShouldReturnFalse()
    {
        // Arrange
        _gameService.StartNewGame(5);
        
        // Act
        var result = await _gameService.SelectCardAsync(999);
        
        // Assert
        Assert.False(result);
    }
    
    [Fact]
    public async Task SelectedCardAsync_WithValidCardId_ShouldReturnTrue()
    {
        // Arrange
        _gameService.StartNewGame(5);
        
        // Act
        var result = await _gameService.SelectCardAsync(0);
        
        // Assert
        Assert.True(result);
        Assert.Equal(GameState.WaitingForSecondCard, _gameService.GetGameState());
    }
    
    [Fact]
    public async Task SelectCardAsync_AlreadyMatchedCard_ShouldReturnFalse()
    {
        // Arrange
        _gameService.StartNewGame(5);
        var cards = _gameService.GetCards();
        cards[0].IsMatched = true;
        
        // Act
        var result = await _gameService.SelectCardAsync(0);
        
        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetHighScoresAsync_ShouldCallRepository()
    {
        // Arrange
        var expectedScores = new List<GameResult>
        {
            new GameResult { PlayerName = "Player1", Score = 1000 }
        };
        _mockRepository.Setup(r => r.GetTopScoresAsync(10))
                        .ReturnsAsync(expectedScores);
        
        // Act
        var result = await _gameService.GetHighScoresAsync();
        
        // Assert
        Assert.Single(result);
        Assert.Equal("Player1", result[0].PlayerName);
        _mockRepository.Verify(r => r.GetTopScoresAsync(10), Times.Once);
    }

    [Fact]
    public async Task SaveScoreAsync_WithHighScore_ShouldSaveAndReturnTrue()
    {
        // Arrange
        var gameResult = new GameResult { PlayerName = "Player1", Score = 1000 };
        _mockRepository.Setup(r => r.IsHighScoreAsync(1000))
                        .ReturnsAsync(true);
        _mockRepository.Setup(r => r.AddScoreAsync(gameResult))
                        .ReturnsAsync(true);
        
        // Act
        var result = await _gameService.SaveScoreAsync(gameResult);
        
        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.IsHighScoreAsync(1000), Times.Once);
        _mockRepository.Verify(r => r.AddScoreAsync(gameResult), Times.Once);
    }

    [Fact]
    public async Task SaveScoreAsync_WithLowScore_ShouldNotSaveAndReturnFalse()
    {
        // Arrange
        var gameResult = new GameResult { PlayerName = "Player1", Score =100 };
        _mockRepository.Setup(r => r.IsHighScoreAsync(100))
                        .ReturnsAsync(false);
        
        // Act
        var result = await _gameService.SaveScoreAsync(gameResult);
        
        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.IsHighScoreAsync(100), Times.Once);
        _mockRepository.Verify(r => r.AddScoreAsync(It.IsAny<GameResult>()), Times.Never);
    }

    [Fact]
    public async Task SaveScoreAsync_WithEmptyPlayerName_ShouldThrowArgumentException()
    {
        // Arrange
        var gameResult = new GameResult { PlayerName = "", Score = 1000 };
        
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _gameService.SaveScoreAsync(gameResult));
    }
}