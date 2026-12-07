using Blackjack.Data;
using Microsoft.EntityFrameworkCore;
using Stats;

namespace Blackjack.Network;

public class ServerEventHandler
{
    private readonly BlackjackContext db;
    private readonly Func<int, Task> sendQuizAnswer;
    private readonly Statistics statistics;
    private readonly HashSet<int> connectedPlayerIds = [];
    private GameRound? currentRound;
    private int playerId { get; set; } = -1;
    private bool gameOver;

    public int PlayerID => playerId;
    public bool GameOver => gameOver;
    public IReadOnlyCollection<int> ConnectedPlayerIds => connectedPlayerIds.ToArray();
    private readonly Action<bool> setBettingAvailable;
    private readonly Action<bool> setTurnAvailable;

    public ServerEventHandler(
        BlackjackContext context,
        Func<int, Task> answerCallback,
        Action<bool> bettingCallback,
        Action<bool> turnCallback)
    {
        db = context;
        sendQuizAnswer = answerCallback;
        statistics = new Statistics(context);
        setBettingAvailable = bettingCallback;
        setTurnAvailable = turnCallback;
    }

    public async Task InitializeAsync()
    {
        await db.Database.MigrateAsync();
    }

    public async Task HandleEventAsync(string message)
    {
        string[] parts = message.Split(',');
        int eventId = int.Parse(parts[0]);

        switch ((ServerEventType)eventId)
        {
            case ServerEventType.ClientConnection:
                connectedPlayerIds.Clear();
                for (int i = 1; i < parts.Length; i++)
                {
                    connectedPlayerIds.Add(int.Parse(parts[i]));
                }
                Console.WriteLine(
                    $"Connected to server. {connectedPlayerIds.Count} player(s) are already connected.");
                break;
            case ServerEventType.OnClientRegistration:
                playerId = int.Parse(parts[1]);
                connectedPlayerIds.Add(playerId);
                Console.WriteLine($"Registered player ID: {playerId}");
                break;
            case ServerEventType.PlayerJoined:
                int joinedPlayerId = int.Parse(parts[1]);
                connectedPlayerIds.Add(joinedPlayerId);
                Console.WriteLine($"Player {joinedPlayerId} joined.");
                break;
            case ServerEventType.PlayerLeft:
                int leftPlayerId = int.Parse(parts[1]);
                connectedPlayerIds.Remove(leftPlayerId);
                Console.WriteLine($"Player {leftPlayerId} left.");
                break;
            case ServerEventType.RoundStarted:
                setBettingAvailable(true);
                await HandleRoundStarted(parts);
                break;
            case ServerEventType.RoundEnded:
                setBettingAvailable(false);
                setTurnAvailable(false);
                await HandleRoundEnded(int.Parse(parts[1]));
                break;
            case ServerEventType.CardDealt:
                await HandleCardDealt(parts);
                break;
            case ServerEventType.TurnStarted:
                int turnPlayerId = int.Parse(parts[1]);
                setTurnAvailable(turnPlayerId == playerId);
                Console.WriteLine($"Player {turnPlayerId}'s turn started.");
                break;
            case ServerEventType.TurnEnded:
                int endedPlayerId = int.Parse(parts[1]);
                if (endedPlayerId == playerId)
                    setTurnAvailable(false);
                Console.WriteLine($"Player {endedPlayerId}'s turn ended.");
                break;
            case ServerEventType.PlayerBusted:
                int bustedPlayerId = int.Parse(parts[1]);
                Console.WriteLine($"Player {bustedPlayerId} busted!");
                await UpdatePlayerResult(bustedPlayerId, "Bust");
                break;
            case ServerEventType.PlayerStood:
                int stoodPlayerId = int.Parse(parts[1]);
                Console.WriteLine($"Player {stoodPlayerId} stood.");
                break;
            case ServerEventType.DealerHoleCardRevealed:
                int holeCardValue = int.Parse(parts[1]);
                Console.WriteLine($"Dealer revealed a {holeCardValue} of {parts[2]}.");
                break;
            case ServerEventType.BetPlaced:
                await HandleBetPlaced(parts);
                break;
            case ServerEventType.BetResolved:
                await HandleBetResolved(parts);
                break;
            case ServerEventType.QuizEvent:
                await HandleQuiz(parts);
                break;
            case ServerEventType.GameOverEvent:
                gameOver = true;
                Console.WriteLine("Game over!");
                break;
            case ServerEventType.ShoeReshuffled:
                Console.WriteLine("The dealer reshuffled the shoe.");
                break;
            default:
                throw new InvalidDataException($"Unknown server event ID: {eventId}.");
        }
    }

    private async Task HandleRoundStarted(string[] parts)
    {
        int roundNumber = int.Parse(parts[1]);
        currentRound = await db.Rounds.FirstOrDefaultAsync(r => r.RoundNumber == roundNumber);
        if (currentRound == null)
        {
            currentRound = new GameRound { RoundNumber = roundNumber };
            db.Rounds.Add(currentRound);
        }
        await db.SaveChangesAsync();
        Console.WriteLine($"Round {roundNumber} started.");
    }

    private async Task HandleRoundEnded(int roundNumber)
    {
        if (currentRound == null)
            return;

        if (currentRound.RoundNumber != roundNumber)
        {
            throw new InvalidDataException(
                $"Round-ended event for round {roundNumber} received while round {currentRound.RoundNumber} is active.");
        }

        await db.SaveChangesAsync();
        Console.WriteLine("Round completed.");
        currentRound = null;
    }

    private async Task HandleCardDealt(string[] parts)
    {
        if (currentRound == null) return;
        int recipientId = int.Parse(parts[1]);
        int value = int.Parse(parts[2]);
        string suit = parts[3];
        bool isDealer = recipientId == 0;

        var card = new DealtCard { Value = value, Suit = suit, GameRoundID = currentRound.ID, PlayerID = recipientId, IsDealer = isDealer };
        db.Cards.Add(card);

        if (isDealer)
        {
            currentRound.DealerCards.Add(card);
            if (currentRound.DealerVisibleCard == 0) currentRound.DealerVisibleCard = value;

            int aceCount = currentRound.DealerCards.Count(dealerCard => dealerCard.Value == 1);
            int dealerTotal = currentRound.DealerCards.Sum(dealerCard => dealerCard.Value switch
            {
                1 => 11,
                11 or 12 or 13 => 10,
                _ => dealerCard.Value
            });
            while (dealerTotal > 21 && aceCount > 0)
            {
                dealerTotal -= 10;
                aceCount--;
            }
            currentRound.DealerBust = dealerTotal > 21;
        }
        else
        {
            var hand = await db.PlayerHands.FirstOrDefaultAsync(h => h.PlayerID == recipientId && h.GameRoundID == currentRound.ID);
            if (hand == null)
            {
                hand = new PlayerHandRecord { PlayerID = recipientId, GameRoundID = currentRound.ID };
                db.PlayerHands.Add(hand);
            }
            card.PlayerHandRecord = hand;
            hand.Cards.Add(card);
        }

        await db.SaveChangesAsync();
        Console.WriteLine(isDealer
            ? $"Dealer received {value} of {suit}."
            : $"Player {recipientId} received {value} of {suit}.");
    }

    private async Task HandleBetPlaced(string[] parts)
    {
        int id = int.Parse(parts[1]);
        int bet = int.Parse(parts[2]);
        if (currentRound == null) return;
        var hand = await GetOrCreateHand(id);
        hand.Bet = bet;
        await db.SaveChangesAsync();
        Console.WriteLine($"Player {id} bet ${bet}.");
    }

    private async Task HandleBetResolved(string[] parts)
    {
        int id = int.Parse(parts[1]);
        int winnings = int.Parse(parts[2]);
        if (currentRound == null) return;
        var hand = await GetOrCreateHand(id);
        hand.Winnings = winnings;
        if (hand.Result == "Pending") hand.Result = winnings > hand.Bet ? "Win" : winnings == hand.Bet ? "Tie" : "Loss";
        await db.SaveChangesAsync();
        Console.WriteLine($"Player {id} received ${winnings}.");
    }

    private async Task<PlayerHandRecord> GetOrCreateHand(int id)
    {
        if (currentRound == null) throw new InvalidOperationException("No active round.");
        var hand = await db.PlayerHands.FirstOrDefaultAsync(h => h.PlayerID == id && h.GameRoundID == currentRound.ID);
        if (hand != null) return hand;
        hand = new PlayerHandRecord { PlayerID = id, GameRoundID = currentRound.ID };
        db.PlayerHands.Add(hand);
        return hand;
    }

    private async Task UpdatePlayerResult(int id, string result)
    {
        if (currentRound == null) return;
        var hand = await GetOrCreateHand(id);
        hand.Result = result;
        await db.SaveChangesAsync();
    }

    private async Task HandleQuiz(string[] parts)
    {
        int quizId = int.Parse(parts[1]);
        int answer = 0;

        switch (quizId)
        {
            case 1:
                answer = statistics.DidAnyoneBust(int.Parse(parts[2])) ? 1 : 0;
                break;
            case 2:
                answer = statistics.CountCards(int.Parse(parts[2]));
                break;
            case 3:
                answer = statistics.PlayerWithMostWins();
                break;
            case 4:
                answer = statistics.PlayerCardTotal(int.Parse(parts[2]), int.Parse(parts[3]));
                break;
            case 5:
                answer = statistics.LongestWinningStreak(int.Parse(parts[2]));
                break;
            case 6:
                answer = Convert.ToInt32(
                    statistics.DealerBustPercentage(int.Parse(parts[2])));
                break;
            default:
                Console.WriteLine($"Unknown quiz ID: {quizId}");
                return;
        }

        Console.WriteLine($"Quiz {quizId}: Answer = {answer}");
        await sendQuizAnswer(answer);
    }
}