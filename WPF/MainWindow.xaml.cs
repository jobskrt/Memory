using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Business.Models;
using Business.Services;
using DataAccess;

namespace WPF;

public partial class MainWindow : Window
    {
        private MemoryGameService _gameService;
        private DispatcherTimer _gameTimer;
        private DateTime _gameStartTime;

        public MainWindow()
        {
            InitializeComponent();
            InitializeGame();
            InitializeTimer();
        }

        private void InitializeGame()
        {
            var repository = new HighScoreRepository();
            _gameService = new MemoryGameService(repository);
            
            _gameService.CardRevealed += OnCardRevealed;
            _gameService.CardsMatched += OnCardsMatched;
            _gameService.CardsNotMatched += OnCardsNotMatched;
            _gameService.GameCompleted += OnGameCompleted;
        }

        private void InitializeTimer()
        {
            _gameTimer = new DispatcherTimer();
            _gameTimer.Interval = TimeSpan.FromSeconds(1);
            _gameTimer.Tick += UpdateTimer;
        }

        private void PairsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateCardsLabel();
        }

        private void UpdateCardsLabel()
        {
            if (PairsComboBox.SelectedItem != null && CardsLabel != null)
            {
                var pairs = int.Parse(((ComboBoxItem)PairsComboBox.SelectedItem).Content.ToString());
                CardsLabel.Text = (pairs * 2).ToString();
            }
        }

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            StartNewGame();
        }

        private void StartNewGame()
        {
            var selectedPairs = int.Parse(((ComboBoxItem)PairsComboBox.SelectedItem).Content.ToString());
            
            _gameService.StartNewGame(selectedPairs);
            CreateGameBoard(selectedPairs * 2);
            
            _gameStartTime = DateTime.Now;
            _gameTimer.Start();
            
            AttemptsLabel.Text = "0";
            TimeLabel.Text = "00:00";
            UpdateCardsLabel();
            StatusLabel.Text = "Game started! Click cards to find matching pairs.";
        }

        private void CreateGameBoard(int totalCards)
        {
            GameBoard.Children.Clear();
            
            var columns = (int)Math.Ceiling(Math.Sqrt(totalCards));
            var rows = (int)Math.Ceiling((double)totalCards / columns);
            
            GameBoard.Columns = columns;
            GameBoard.Rows = rows;
            
            var cards = _gameService.GetCards();
            
            foreach (var card in cards)
            {
                var button = new Button
                {
                    Content = "?",
                    FontSize = 24,
                    FontWeight = FontWeights.Bold,
                    Tag = card.Id,
                    Margin = new Thickness(2),
                    MinHeight = 60,
                    MinWidth = 60,
                    Background = Brushes.LightBlue,
                    BorderBrush = Brushes.DarkBlue,
                    BorderThickness = new Thickness(2)
                };
                
                button.Click += Card_Click;
                GameBoard.Children.Add(button);
            }
        }

        private async void Card_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var cardId = (int)button.Tag;
    
            if (_gameService.GetGameState() == Business.Enums.GameState.CheckingMatch)
                return;
    
            button.IsEnabled = false; 
            var success = await _gameService.SelectCardAsync(cardId);
    
            if (_gameService.GetGameState() == Business.Enums.GameState.CheckingMatch)
            {
                DisableAllButtons();
            }
        }
        
        private void DisableAllButtons()
        {
            foreach (Button button in GameBoard.Children.OfType<Button>())
            {
                var cardId = (int)button.Tag;
                var card = _gameService.GetCards().FirstOrDefault(c => c.Id == cardId);
                if (card != null && !card.IsMatched)
                {
                    button.IsEnabled = false;
                }
            }
        }
        
        private void EnableAvailableButtons()
        {
            foreach (Button button in GameBoard.Children.OfType<Button>())
            {
                var cardId = (int)button.Tag;
                var card = _gameService.GetCards().FirstOrDefault(c => c.Id == cardId);
                if (card != null && !card.IsMatched && !card.IsRevealed)
                {
                    button.IsEnabled = true;
                }
            }
        }

        private void OnCardRevealed(object sender, Card card)
        {
            Dispatcher.Invoke(() =>
            {
                var button = GameBoard.Children.Cast<Button>().First(b => (int)b.Tag == card.Id);
                button.Content = card.Value;
                button.Background = Brushes.LightYellow;
            });
        }

        private void OnCardsMatched(object sender, (Card first, Card second) cards)
        {
            Dispatcher.Invoke(() =>
            {
                var firstButton = GameBoard.Children.Cast<Button>().First(b => (int)b.Tag == cards.first.Id);
                var secondButton = GameBoard.Children.Cast<Button>().First(b => (int)b.Tag == cards.second.Id);
        
                firstButton.Background = Brushes.LightGreen;
                secondButton.Background = Brushes.LightGreen;
                firstButton.IsEnabled = false;
                secondButton.IsEnabled = false;
        
                EnableAvailableButtons();
        
                UpdateAttemptsDisplay();
                StatusLabel.Text = $"Match found! {cards.first.Value} = {cards.second.Value}";
            });
        }

        private void OnCardsNotMatched(object sender, (Card first, Card second) cards)
        {
            Dispatcher.Invoke(() =>
            {
                var firstButton = GameBoard.Children.Cast<Button>().First(b => (int)b.Tag == cards.first.Id);
                var secondButton = GameBoard.Children.Cast<Button>().First(b => (int)b.Tag == cards.second.Id);
                
                firstButton.Content = "?";
                firstButton.Background = Brushes.LightBlue;
                firstButton.IsEnabled = true;
                
                secondButton.Content = "?";
                secondButton.Background = Brushes.LightBlue;
                secondButton.IsEnabled = true;
                
                EnableAvailableButtons();
                
                UpdateAttemptsDisplay();
                StatusLabel.Text = $"No match: {cards.first.Value} ≠ {cards.second.Value}";
            });
        }

        private async void OnGameCompleted(object sender, GameResult gameResult)
        {
            _gameTimer.Stop();
            
            var playerName = ShowInputDialog(
                $"You completed the game!\n\n" +
                $"Score: {gameResult.Score:F0}\n" +
                $"Cards: {gameResult.NumberOfCards}\n" +
                $"Time: {gameResult.Duration:mm\\:ss}\n" +
                $"Attempts: {gameResult.Attempts}\n\n" +
                "Enter your name:", 
                "Game Completed");
            
            if (!string.IsNullOrEmpty(playerName))
            {
                gameResult.PlayerName = playerName;
                var isHighScore = await _gameService.SaveScoreAsync(gameResult);
                
                var message = isHighScore ? 
                    "New high score! Your score has been saved." : 
                    "No new high score this time.";
                
                MessageBox.Show(message, "Score Result", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            
            StatusLabel.Text = $"Game completed! Final score: {gameResult.Score:F0}";
        }

        private void UpdateAttemptsDisplay()
        {
            AttemptsLabel.Text = _gameService.GetAttempts().ToString();
        }

        private void UpdateTimer(object sender, EventArgs e)
        {
            var elapsed = _gameService.GetElapsedTime();
            TimeLabel.Text = elapsed.ToString(@"mm\:ss");
        }

        private async void ShowHighScores_Click(object sender, RoutedEventArgs e)
        {
            var highScores = await _gameService.GetHighScoresAsync();
            var highScoreWindow = new HighScoreWindow(highScores);
            highScoreWindow.Owner = this;
            highScoreWindow.ShowDialog();
        }

        private string ShowInputDialog(string text, string caption)
        {
            var dialog = new Window()
            {
                Title = caption,
                Width = 400,
                Height = 250,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize
            };

            var stackPanel = new StackPanel { Margin = new Thickness(15) };
            
            var textBlock = new TextBlock 
            { 
                Text = text, 
                Margin = new Thickness(0, 0, 0, 15),
                TextWrapping = TextWrapping.Wrap
            };
            stackPanel.Children.Add(textBlock);
            
            var textBox = new TextBox { Margin = new Thickness(0, 0, 0, 15) };
            stackPanel.Children.Add(textBox);
            
            var buttonPanel = new StackPanel 
            { 
                Orientation = Orientation.Horizontal, 
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0)
            };
            
            var okButton = new Button 
            { 
                Content = "OK", 
                Width = 70, 
                Height = 25,
                Margin = new Thickness(5),
                IsDefault = true
            };
            var cancelButton = new Button 
            { 
                Content = "Cancel", 
                Width = 70, 
                Height = 25,
                Margin = new Thickness(5),
                IsCancel = true
            };
            
            okButton.Click += (s, e) => dialog.DialogResult = true;
            cancelButton.Click += (s, e) => dialog.DialogResult = false;
            
            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            stackPanel.Children.Add(buttonPanel);
            
            dialog.Content = stackPanel;
            textBox.Focus();
            
            return dialog.ShowDialog() == true ? textBox.Text : string.Empty;
        }
    }