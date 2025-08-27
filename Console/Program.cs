using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Business.Models;
using Business.Services;
using DataAccess;

namespace Console;

class Program
{
    private static MemoryGameService _gameService;
    private static List<Card> _gameCards;
    private static bool _gameCompleted = false;

    static async Task Main(string[] args)
    {
        System.Console.WriteLine("=== MEMORY GAME - CONSOLE VERSION ===");
        System.Console.WriteLine("Find matching pairs of cards!");
        System.Console.WriteLine();

        var repository = new HighScoreRepository();
        _gameService = new MemoryGameService(repository);
        
        _gameService.CardRevealed += OnCardRevealed;
        _gameService.CardsMatched += OnCardsMatched;
        _gameService.CardsNotMatched += OnCardsNotMatched;
        _gameService.GameCompleted += OnGameCompleted;

        await PlayGame();
    }

    private static async Task PlayGame()
    {
        _gameService.StartNewGame(5); 
        _gameCards = _gameService.GetCards();

        System.Console.WriteLine("Game started!");
        System.Console.WriteLine("Enter card positions (0-9) to reveal cards.");
        System.Console.WriteLine();

        while (!_gameCompleted)
        {
            ClearAndDisplayHeader();
            DisplayBoard();
            DisplayGameInfo();
            
            int firstCardId;
            do
            {
                firstCardId = GetCardSelection("Select the first card (0-9): ");
            } while (firstCardId == -1);
            
            await _gameService.SelectCardAsync(firstCardId);

            ClearAndDisplayHeader();
            DisplayBoard();
            DisplayGameInfo();
            
            int secondCardId;
            do
            {
                secondCardId = GetCardSelection("Select the second card (0-9): ");
            } while (secondCardId == -1);
            
            await _gameService.SelectCardAsync(secondCardId);

            if (!_gameCompleted)
            {
                System.Console.WriteLine("\nPress Enter to continue...");
                System.Console.ReadLine();
            }
        }
    }

    private static void ClearAndDisplayHeader()
    {
        System.Console.Clear();
        System.Console.WriteLine("=== MEMORY GAME - CONSOLE VERSION ===");
        System.Console.WriteLine("Find matching pairs of cards!");
        System.Console.WriteLine();
    }

    private static void DisplayBoard()
    {
        System.Console.WriteLine("Current Board:");
        System.Console.WriteLine("Pos: 0 1 2 3 4");
        System.Console.WriteLine("     ");

        for (int i = 0; i < 5; i++)
        {
            var card = _gameCards[i];
            var display = GetCardDisplay(card);
            System.Console.Write($"{display} ");
        }

        System.Console.WriteLine();
        System.Console.WriteLine("Pos: 5 6 7 8 9");
        System.Console.WriteLine("     ");
        
        for (int i = 5; i < 10; i++)
        {
            var card = _gameCards[i];
            var display = GetCardDisplay(card);
            System.Console.Write($"{display} ");
        }

        System.Console.WriteLine();
        System.Console.WriteLine();
    }
    
    private static string GetCardDisplay(Card card)
    {
        if (card.IsMatched)
            return $"[{card.Value}]".PadLeft(3);
        else if (card.IsRevealed)
            return $" {card.Value}";
        else
            return " ? ";
    }

    private static int GetCardSelection(string prompt)
    {
        System.Console.WriteLine(prompt);
        var input = System.Console.ReadLine();

        if (int.TryParse(input, out int cardId) && cardId >= 0 && cardId <= 9)
        {
            var card = _gameCards[cardId];
            if (card.IsMatched || card.IsRevealed)
            {
                System.Console.WriteLine("Card already revealed or matched. Choose another card.");
                return -1;
            }

            return cardId;
        }

        System.Console.WriteLine("Invalid input. Please enter a number between 0 and 9.");
        return -1;
    }

    private static void DisplayGameInfo()
    {
        var elapsed = _gameService.GetElapsedTime();
        var attempts = _gameService.GetAttempts();

        System.Console.WriteLine($"Elapsed Time: {elapsed:mm\\:ss} | Attempts: {attempts}");
        System.Console.WriteLine();
    }

    private static void OnCardRevealed(object sender, Card card)
    {
        // Toon het bord opnieuw na het onthullen van een kaart
        ClearAndDisplayHeader();
        DisplayBoard();
        DisplayGameInfo();
        
        var position = _gameCards.IndexOf(card);
        System.Console.WriteLine($"Card {position} revealed: {card.Value}");
    }
    
    private static void OnCardsMatched(object sender, (Card first, Card second) cards)
    {
        System.Console.WriteLine();
        System.Console.WriteLine($"Match found! {cards.first.Value} = {cards.second.Value}");
    }
    
    private static void OnCardsNotMatched(object sender, (Card first, Card second) cards)
    {
        System.Console.WriteLine();
        System.Console.WriteLine($"No match. {cards.first.Value} != {cards.second.Value}");
    }

    private static async void OnGameCompleted(object sender, GameResult gameResult)
    {
        _gameCompleted = true;

        System.Console.WriteLine();
        System.Console.WriteLine("=== CONGRATULATIONS! YOU COMPLETED THE GAME! ===");
        System.Console.WriteLine($"Final Score: {gameResult.Score:F0}");
        System.Console.WriteLine($"Cards: {gameResult.NumberOfCards}");
        System.Console.WriteLine($"Time: {gameResult.Duration:mm\\:ss}");
        System.Console.WriteLine($"Attempts: {gameResult.Attempts}");
        System.Console.WriteLine();
        
        System.Console.Write("Enter your name for the high score: ");
        var playerName = System.Console.ReadLine();

        if (!string.IsNullOrEmpty(playerName))
        {
            gameResult.PlayerName = playerName;
            var isHighScore = await _gameService.SaveScoreAsync(gameResult);

            if (isHighScore)
            {
                System.Console.WriteLine("New High Score!");
            }
            else
            {
                System.Console.WriteLine("Not a high score this time.");
            }
        }

        await ShowHighScores();

        System.Console.WriteLine("Press any key to exit...");
        System.Console.ReadKey();
    }

    private static async Task ShowHighScores()
    {
        var highScores = await _gameService.GetHighScoresAsync();

        System.Console.WriteLine("=== HIGH SCORES ===");
        System.Console.WriteLine("Rank | Player    | Score | Cards | Time  | Attempts | Date");
        System.Console.WriteLine("-".PadRight(65, '-'));

        for (int i = 0; i < highScores.Count; i++)
        {
            var score = highScores[i];
            System.Console.WriteLine($"{i + 1,4} | {score.PlayerName,-10} | {score.Score,5:F0} | {score.NumberOfCards,5} | {score.Duration:mm\\:ss} | {score.Attempts,8} | {score.DatePlayed:dd-MM}");
        }

        if (highScores.Count == 0)
        {
            System.Console.WriteLine("No high scores yet.");
        }
    }
}