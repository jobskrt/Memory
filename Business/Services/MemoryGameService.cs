using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Business.Enums;
using Business.Exceptions;
using Business.Interfaces;
using Business.Models;


namespace Business.Services;

public class MemoryGameService
{
    private readonly IHighScoreRepository _highScoreRepository;
    private List<Card> _cards;
    private Card _firstSelectedCard;
    private Card _secondSelectedCard;
    private DateTime _gameStartTime;
    private int _attempts;
    private GameState _gameState;
    
    public event EventHandler<Card> CardRevealed;
    public event EventHandler<(Card first, Card second)> CardsMatched;
    public event EventHandler<(Card first, Card second)> CardsNotMatched;
    public event EventHandler<GameResult> GameCompleted;

    public MemoryGameService(IHighScoreRepository highScoreRepository)
    {
        _highScoreRepository = highScoreRepository ?? throw new ArgumentNullException(nameof(highScoreRepository));
        _gameState = GameState.Notstarted;
    }
    
    public void StartNewGame(int numberOfPairs)
    {
        if (numberOfPairs < 1)
            throw new ArgumentException("Number of pairs must be at least 1.", nameof(numberOfPairs));
        
        _cards = GenerateCards(numberOfPairs);
        ShuffleCards();
        _gameStartTime = DateTime.Now;
        _attempts = 0;
        _gameState = GameState.Playing;
        _firstSelectedCard = null;
        _secondSelectedCard = null;
    }
    
    public List<Card> GetCards()
    {
        return _cards?.ToList() ?? new List<Card>();
    }
    
    public GameState GetGameState()
    {
        return _gameState;
    }
    
    public int GetAttempts()
    {
        return _attempts;
    }

    public TimeSpan GetElapsedTime()
    {
        if (_gameState == GameState.Notstarted)
            return TimeSpan.Zero;
        
        return DateTime.Now - _gameStartTime;
    }

    public async Task<bool> SelectCardAsync(int cardId)
    {
        if (_gameState != GameState.Playing && _gameState != GameState.WaitingForSecondCard)
            return false;
        
        var card = _cards?.FirstOrDefault(c => c.Id == cardId);
        if (card == null || card.IsRevealed || card.IsMatched)
            return false;
        
        card.IsRevealed = true;
        CardRevealed?.Invoke(this, card);

        if (_firstSelectedCard == null)
        {
            _firstSelectedCard = card;
            _gameState = GameState.WaitingForSecondCard;
        }
        else if (_secondSelectedCard == null)
        {
            _secondSelectedCard = card;
            _gameState = GameState.CheckingMatch;
            await ProcessCardPairAsync();
        }
        
        return true;
    }

    private async Task ProcessCardPairAsync()
    {
        await Task.Delay(1000);
        _attempts++;

        if (_firstSelectedCard.Value == _secondSelectedCard.Value)
        {
            _firstSelectedCard.IsMatched = true;
            _secondSelectedCard.IsMatched = true;
            CardsMatched?.Invoke(this, (_firstSelectedCard, _secondSelectedCard));

            if (IsGameCompleted())
            {
                await CompleteGameAsync();
            }
            else
            {
                _gameState = GameState.Playing;
            }
        }
        else
        {
            _firstSelectedCard.IsRevealed = false;
            _secondSelectedCard.IsRevealed = false;
            CardsNotMatched?.Invoke(this, (_firstSelectedCard, _secondSelectedCard));
            _gameState = GameState.Playing;
        }
        
        _firstSelectedCard = null;
        _secondSelectedCard = null;
    }

    private bool IsGameCompleted()
    {
        return _cards.All(c => c.IsMatched);
    }
    
    private async Task CompleteGameAsync()
    {
        _gameState = GameState.Completed;
        var duration = DateTime.Now - _gameStartTime;
        
        var gameResult = new GameResult
        {
            NumberOfCards = _cards.Count,
            Duration = duration,
            Attempts = _attempts
        };
        gameResult.CalculateScore();
        
        GameCompleted?.Invoke(this, gameResult);
    }

    public async Task<List<GameResult>> GetHighScoresAsync()
    {
        return await _highScoreRepository.GetTopScoresAsync();
    }
    
    public async Task<bool> SaveScoreAsync(GameResult gameResult)
    {
        if (string.IsNullOrWhiteSpace(gameResult.PlayerName))
            throw new ArgumentException("Player name cannot be empty.", nameof(gameResult));
        
        if (await _highScoreRepository.IsHighScoreAsync(gameResult.Score))
        {
            return await _highScoreRepository.AddScoreAsync(gameResult);
        }

        return false;
    }
    
    private List<Card> GenerateCards(int numberOfPairs)
    {
        var cards = new List<Card>();
        var cardValues = new[]
            { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T" };
        
        if (numberOfPairs > cardValues.Length)
            throw new ArgumentException($"Cannot create more than {cardValues.Length} pairs.", nameof(numberOfPairs));

        for (int i = 0; i < numberOfPairs; i++)
        {
            var value = cardValues[i];
            cards.Add(new Card(cards.Count, value));
            cards.Add(new Card(cards.Count, value));
        }

        return cards;
    }

    private void ShuffleCards()
    {
        var random = new Random();
        for (int i = _cards.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
            
            _cards[i].Id = i;
            _cards[j].Id = j;
        }
    }
}