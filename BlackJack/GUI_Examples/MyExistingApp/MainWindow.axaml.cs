using System.Net.Sockets;
using Avalonia.Threading;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Blackjack;
using Blackjack.Network;

namespace CounterDemo;

public partial class MainWindow : Window, IDisposable
{
    private readonly BlackjackGame game = new();
    private readonly HashSet<int> players = [];
    private readonly Dictionary<int, List<string>> hands = [];
    private readonly Dictionary<int, List<int>> handValues = [];
    private readonly List<string> dealerHand = [];
    private readonly List<int> dealerValues = [];
    private readonly List<string> activity = [];
    private int playerId = -1;
    private int dealerTotal;
    private bool dealerHoleRevealed;

    public MainWindow()
    {
        InitializeComponent();
        game.ServerEventReceived += HandleServerEvent;
        game.ConnectionStatusChanged += HandleConnectionStatusChanged;
        UpdateControls();
    }

    private async void ConnectClick(object? sender, RoutedEventArgs e)
    {
        if (int.TryParse(PortInput.Text, out int port) is false ||
            string.IsNullOrWhiteSpace(NameInput.Text) ||
            string.IsNullOrWhiteSpace(HostInput.Text))
        {
            AddActivity("Enter a name, server address, and valid port.");
            return;
        }

        ConnectButton.IsEnabled = false;
        ConnectionDetails.IsVisible = false;
        ConnectionStatus.Text = "●  CONNECTING";
        ConnectionStatus.Foreground = Avalonia.Media.Brushes.Goldenrod;
        try
        {
            await game.InitializeDatabaseAsync();
            await game.ConnectToServerAsync(NameInput.Text, HostInput.Text, port);
            AddActivity($"Connected to {HostInput.Text}:{port}.");
        }
        catch (SocketException ex)
        {
            ConnectionStatus.Text = "●  DISCONNECTED";
            ConnectionStatus.Foreground = Avalonia.Media.Brushes.Salmon;
            AddActivity($"Connection failed: {ex.Message}");
            ConnectionDetails.Text = ex.ToString();
            ConnectionDetails.IsVisible = true;
            ConnectButton.IsEnabled = true;
        }
        catch (IOException ex)
        {
            ConnectionStatus.Text = "●  DISCONNECTED";
            ConnectionStatus.Foreground = Avalonia.Media.Brushes.Salmon;
            AddActivity($"Network error: {ex.Message}");
            ConnectionDetails.Text = ex.ToString();
            ConnectionDetails.IsVisible = true;
            ConnectButton.IsEnabled = true;
        }
        catch (InvalidDataException ex)
        {
            ConnectionStatus.Text = "●  SERVER ERROR";
            ConnectionStatus.Foreground = Avalonia.Media.Brushes.Salmon;
            AddActivity(ex.Message);
            ConnectionDetails.Text = ex.ToString();
            ConnectionDetails.IsVisible = true;
            ConnectButton.IsEnabled = true;
        }
        catch (FormatException ex)
        {
            ConnectionStatus.Text = "●  SERVER ERROR";
            ConnectionStatus.Foreground = Avalonia.Media.Brushes.Salmon;
            AddActivity($"Malformed server event: {ex.Message}");
            ConnectionDetails.Text = ex.ToString();
            ConnectionDetails.IsVisible = true;
            ConnectButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            ConnectionStatus.Text = "●  CONNECTION ERROR";
            ConnectionStatus.Foreground = Avalonia.Media.Brushes.Salmon;
            ConnectButton.IsEnabled = true;
            AddActivity($"Connection failed ({ex.GetType().Name}): {ex.Message}");
            ConnectionDetails.Text = ex.ToString();
            ConnectionDetails.IsVisible = true;
            Console.Error.WriteLine($"Connection failed: {ex}");
        }
    }

    private async void BetClick(object? sender, RoutedEventArgs e)
    {
        if (!int.TryParse(BetInput.Text, out int bet) || bet <= 0)
        {
            BetStatus.Text = "Enter a positive whole-number bet.";
            return;
        }

        try
        {
            await game.PlaceBetAsync(bet);
            BetStatus.Text = $"Bet submitted: ${bet}.";
            BetButton.IsEnabled = false;
        }
        catch (IOException ex)
        {
            AddActivity($"Could not place bet: {ex.Message}");
        }
    }

    private async void HitClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await game.HitAsync();
        }
        catch (IOException ex)
        {
            AddActivity($"Could not hit: {ex.Message}");
        }
    }

    private async void StandClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await game.StandAsync();
        }
        catch (IOException ex)
        {
            AddActivity($"Could not stand: {ex.Message}");
        }
    }

    private void HandleServerEvent(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
            string[] parts = message.Split(',');
            if (!int.TryParse(parts[0], out int eventId))
                return;

            switch ((ServerEventType)eventId)
            {
                case ServerEventType.ClientConnection:
                    players.Clear();
                    foreach (int id in game.ConnectedPlayerIds)
                        players.Add(id);
                    AddActivity("Connected to the blackjack table.");
                    break;
                case ServerEventType.OnClientRegistration:
                    playerId = int.Parse(parts[1]);
                    players.Add(playerId);
                    ConnectionStatus.Text = "●  CONNECTED";
                    ConnectionStatus.Foreground = Avalonia.Media.Brushes.LightGreen;
                    ConnectButton.IsEnabled = false;
                    AddActivity($"You joined as Player {playerId}.");
                    break;
                case ServerEventType.PlayerJoined:
                    players.Add(int.Parse(parts[1]));
                    AddActivity($"Player {parts[1]} joined.");
                    break;
                case ServerEventType.PlayerLeft:
                    players.Remove(int.Parse(parts[1]));
                    AddActivity($"Player {parts[1]} left.");
                    break;
                case ServerEventType.RoundStarted:
                    hands.Clear();
                    handValues.Clear();
                    dealerHand.Clear();
                    dealerValues.Clear();
                    dealerTotal = 0;
                    dealerHoleRevealed = false;
                    DealerCards.ItemsSource = Array.Empty<Control>();
                    PlayerCards.ItemsSource = Array.Empty<Control>();
                    RoundLabel.Text = $"ROUND {parts[1]}";
                    PlayerTotal.Text = "Place your bet to join this round";
                    DealerTotal.Text = "Cards are being dealt";
                    BetStatus.Text = "Place your bet.";
                    AddActivity($"Round {parts[1]} started.");
                    break;
                case ServerEventType.CardDealt:
                    int recipientId = int.Parse(parts[1]);
                    int value = int.Parse(parts[2]);
                    string card = $"{value switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => value.ToString() }}\n{parts[3]}";
                    if (recipientId == 0)
                    {
                        dealerHand.Add(card);
                        dealerValues.Add(value);
                        int visibleDealerCards = dealerHoleRevealed ? dealerValues.Count : Math.Min(1, dealerValues.Count);
                        int dealerAces = dealerValues.Take(visibleDealerCards).Count(cardValue => cardValue == 1);
                        dealerTotal = dealerValues.Take(visibleDealerCards)
                            .Sum(cardValue => cardValue switch { 1 => 11, > 10 => 10, _ => cardValue });
                        while (dealerTotal > 21 && dealerAces > 0)
                        {
                            dealerTotal -= 10;
                            dealerAces--;
                        }
                        DealerCards.ItemsSource = dealerHand.Select((dealerCard, index) =>
                            CreateCard(index == 1 && !dealerHoleRevealed ? "HIDDEN\nCARD" : dealerCard)).ToList();
                        DealerTotal.Text = dealerHoleRevealed
                            ? $"Total {dealerTotal}"
                            : $"Showing {dealerTotal}";
                    }
                    else
                    {
                        if (!hands.TryGetValue(recipientId, out List<string>? playerHand))
                        {
                            playerHand = [];
                            hands[recipientId] = playerHand;
                        }
                        playerHand.Add(card);
                        if (!handValues.TryGetValue(recipientId, out List<int>? values))
                        {
                            values = [];
                            handValues[recipientId] = values;
                        }
                        values.Add(value);
                        if (recipientId == playerId)
                        {
                            PlayerCards.ItemsSource = playerHand.Select(CreateCard).ToList();
                            int aces = values.Count(cardValue => cardValue == 1);
                            int total = values.Sum(cardValue => cardValue switch
                            {
                                1 => 11,
                                > 10 => 10,
                                _ => cardValue
                            });
                            while (total > 21 && aces > 0)
                            {
                                total -= 10;
                                aces--;
                            }
                            PlayerTotal.Text = $"Total {total}";
                        }
                    }
                    break;
                case ServerEventType.TurnStarted:
                    if (int.Parse(parts[1]) == playerId)
                    {
                        RoundLabel.Text = "YOUR TURN";
                        AddActivity("Your turn. Hit or stand.");
                    }
                    else
                    {
                        RoundLabel.Text = $"PLAYER {parts[1]}'S TURN";
                    }
                    break;
                case ServerEventType.TurnEnded:
                    if (int.Parse(parts[1]) == playerId)
                        RoundLabel.Text = "TURN COMPLETE";
                    break;
                case ServerEventType.PlayerBusted:
                    AddActivity($"Player {parts[1]} busted.");
                    if (int.Parse(parts[1]) == playerId)
                        RoundLabel.Text = "BUST";
                    break;
                case ServerEventType.PlayerStood:
                    AddActivity($"Player {parts[1]} stood.");
                    break;
                case ServerEventType.DealerHoleCardRevealed:
                    int holeValue = int.Parse(parts[1]);
                    string holeCard = $"{holeValue switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => holeValue.ToString() }}\n{parts[2]}";
                    if (dealerHand.Count > 1)
                        dealerHand[1] = holeCard;
                    dealerHoleRevealed = true;
                    int revealedAces = dealerValues.Count(cardValue => cardValue == 1);
                    dealerTotal = dealerValues.Sum(cardValue => cardValue switch
                    {
                        1 => 11,
                        > 10 => 10,
                        _ => cardValue
                    });
                    while (dealerTotal > 21 && revealedAces > 0)
                    {
                        dealerTotal -= 10;
                        revealedAces--;
                    }
                    DealerCards.ItemsSource = dealerHand.Select(CreateCard).ToList();
                    DealerTotal.Text = $"Total {dealerTotal}";
                    AddActivity("Dealer revealed the hole card.");
                    break;
                case ServerEventType.BetPlaced:
                    AddActivity($"Player {parts[1]} bet ${parts[2]}.");
                    if (int.Parse(parts[1]) == playerId)
                        BetStatus.Text = $"Your bet: ${parts[2]}";
                    break;
                case ServerEventType.BetResolved:
                    AddActivity($"Player {parts[1]} received ${parts[2]}.");
                    if (int.Parse(parts[1]) == playerId)
                        BetStatus.Text = $"Round payout: ${parts[2]}";
                    break;
                case ServerEventType.QuizEvent:
                    AddActivity($"Quiz question {parts[1]} answered.");
                    break;
                case ServerEventType.GameOverEvent:
                    RoundLabel.Text = "GAME OVER";
                    HitButton.IsEnabled = false;
                    StandButton.IsEnabled = false;
                    BetButton.IsEnabled = false;
                    AddActivity("The server ended the game.");
                    break;
                case ServerEventType.ShoeReshuffled:
                    AddActivity("Dealer reshuffled the shoe.");
                    break;
                case ServerEventType.RoundEnded:
                    RoundLabel.Text = "ROUND COMPLETE";
                    AddActivity($"Round {parts[1]} ended.");
                    break;
            }

            PlayersList.ItemsSource = players.OrderBy(id => id).Select(id =>
                id == playerId ? $"Player {id}  •  YOU" : $"Player {id}").ToList();
            PlayerCount.Text = $"{players.Count} player{(players.Count == 1 ? "" : "s")}";
            BetButton.IsEnabled = game.CanBet;
            HitButton.IsEnabled = game.CanPlay;
            StandButton.IsEnabled = game.CanPlay;
            }
            catch (Exception ex)
            {
                string error = $"Could not display server event '{message}': {ex.Message}";
                Console.Error.WriteLine($"{error}{Environment.NewLine}{ex}");
                AddActivity(error);
            }
        });
    }

    private void HandleConnectionStatusChanged(string status)
    {
        Dispatcher.UIThread.Post(() =>
        {
            ConnectionStatus.Text = status;
            ConnectionStatus.Foreground = status.Contains("DISCONNECTED", StringComparison.Ordinal) ||
                                          status.Contains("ERROR", StringComparison.Ordinal)
                ? Avalonia.Media.Brushes.Salmon
                : Avalonia.Media.Brushes.Goldenrod;

            if (status.Contains("DISCONNECTED", StringComparison.Ordinal))
            {
                ConnectButton.IsEnabled = true;
                AddActivity("Disconnected from the server.");
            }
            else if (status.Contains("ERROR", StringComparison.Ordinal))
            {
                ConnectionDetails.Text = status;
                ConnectionDetails.IsVisible = true;
                AddActivity(status);
            }
            else if (status.Contains("RECEIVED SERVER EVENT", StringComparison.Ordinal))
            {
                AddActivity(status);
            }
            else
            {
                AddActivity("TCP connected. Waiting for the server's ClientConnection event.");
            }
        });
    }

    private static Border CreateCard(string label)
    {
        bool redSuit = label.EndsWith("Hearts", StringComparison.OrdinalIgnoreCase) ||
                       label.EndsWith("Diamonds", StringComparison.OrdinalIgnoreCase);
        return new Border
        {
            Width = 78,
            Height = 108,
            CornerRadius = new Avalonia.CornerRadius(8),
            Background = Avalonia.Media.Brushes.White,
            Padding = new Avalonia.Thickness(8),
            Child = new TextBlock
            {
                Text = label,
                Foreground = redSuit ? Avalonia.Media.Brushes.Firebrick : Avalonia.Media.Brushes.DarkSlateGray,
                FontSize = 17,
                FontWeight = Avalonia.Media.FontWeight.Bold,
                TextAlignment = Avalonia.Media.TextAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
            }
        };
    }

    private void AddActivity(string line)
    {
        activity.Add(line);
        ActivityLog.ItemsSource = activity.ToList();
        ActivityLog.ScrollIntoView(activity.Count - 1);
    }

    private void UpdateControls()
    {
        BetButton.IsEnabled = false;
        HitButton.IsEnabled = false;
        StandButton.IsEnabled = false;
    }

    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }

    public void Dispose()
    {
        game.ServerEventReceived -= HandleServerEvent;
        game.ConnectionStatusChanged -= HandleConnectionStatusChanged;
        game.Dispose();
    }
}