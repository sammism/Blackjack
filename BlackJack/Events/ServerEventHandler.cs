using Blackjack.Data; 
using Microsoft.EntityFrameworkCore; 
using Stats;

namespace Blackjack.Network;

public class ServerEventHandler 
{ 
    private readonly BlackjackContext db; 
    private readonly Func<int, Task> sendQuizAnswer; 
    private readonly Statistics statistics; 
    private GameRound? currentRound; 
    private int playerId {get; set;}= -1; 
    private int currentQuizId = -1; 
    private bool gameOver;

    public int PlayerID => playerId;
    public bool GameOver => gameOver;
    private readonly Action<bool> setBettingAvailable;
    private readonly Action<bool> setTurnAvailable;

    public ServerEventHandler( BlackjackContext context,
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
        if (parts.Length == 0 || !int.TryParse(parts[0], out int eventId)) return;

        switch ((ServerEventType)eventId)
        {
            case ServerEventType.ClientConnection:
                Console.WriteLine("Connected to server.");
                break;
            case ServerEventType.OnClientRegistration:
                playerId = int.Parse(parts[1]);
                Console.WriteLine($"Registered player ID: {playerId}");
                break;
            case ServerEventType.PlayerJoined:
                Console.WriteLine($"Player {parts[1]} joined.");
                break;
            case ServerEventType.PlayerLeft:
                Console.WriteLine($"Player {parts[1]} left.");
                break;
            case ServerEventType.RoundStarted:
                setBettingAvailable(true);
                await HandleRoundStarted(parts);
                break;
            case ServerEventType.RoundEnded:
                setBettingAvailable(false);
                setTurnAvailable(false);
                await HandleRoundEnded();
                break;
            case ServerEventType.CardDealt:
                await HandleCardDealt(parts);
                break;
            case ServerEventType.TurnStarted:
                int turnPlayerId = int.Parse(parts[1]);

                Console.WriteLine($"DEBUG: Your ID = {playerId}");
                Console.WriteLine($"DEBUG: Turn player ID = {turnPlayerId}");

                setTurnAvailable(turnPlayerId == playerId);

                Console.WriteLine($"DEBUG: Is your turn = {turnPlayerId == playerId}");
                break;
            case ServerEventType.TurnEnded:
                int endedPlayerId = int.Parse(parts[1]);
                if (endedPlayerId == playerId)
                    setTurnAvailable(false);
                Console.WriteLine($"Player {endedPlayerId}'s turn ended.");
                break;
            case ServerEventType.PlayerBusted:
                Console.WriteLine($"Player {parts[1]} busted!");
                await UpdatePlayerResult(int.Parse(parts[1]), "Bust");
                break;
            case ServerEventType.PlayerStood:
                Console.WriteLine($"Player {parts[1]} stood.");
                break;
            case ServerEventType.DealerHoleCardRevealed:
                Console.WriteLine("Dealer revealed their hidden card.");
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

    private async Task HandleRoundEnded()
    {
        if (currentRound == null) return;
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
        Console.WriteLine($"Player {recipientId} received {value} of {suit}.");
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
                answer = Convert.ToInt32(statistics.DealerBustPercentage(int.Parse(parts[2])));
                break;
            default:
                Console.WriteLine($"Unknown quiz ID: {quizId}");
                return;
        }

        currentQuizId = quizId;
        Console.WriteLine($"Quiz {quizId}: Answer = {answer}");
        await sendQuizAnswer(answer);
        currentQuizId = -1;
    }


}