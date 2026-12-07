
using Blackjack.Data;
using Stats;
using Microsoft.EntityFrameworkCore;

namespace Blackjack.Network;

public class ServerEventHandler
{
    private readonly BlackjackContext context;
    private readonly Statistics statistics;
    private readonly Func<int, Task> sendQuizAnswer;

    private GameRound? currentRound;

    public ServerEventHandler(BlackjackContext context, Func<int, Task> sendQuizAnswer)
    {
        this.context = context;
        statistics = new Statistics(context);
        this.sendQuizAnswer = sendQuizAnswer;
    }

    public async Task InitializeAsync()
    {
        await context.Database.MigrateAsync();
    }

    public async Task HandleEventAsync(string message)
    {
        string[] parts = message.Split(',');

        if (parts.Length == 0 || !int.TryParse(parts[0], out int eventId))
            return;

        switch ((ServerEventType)eventId)
        {
            case ServerEventType.ClientConnection:
                HandleClientConnection(parts);
                break;

            case ServerEventType.OnClientRegistration:
                HandleRegistration(parts);
                break;

            case ServerEventType.PlayerJoined:
                HandlePlayerJoined(parts);
                break;

            case ServerEventType.PlayerLeft:
                HandlePlayerLeft(parts);
                break;

            case ServerEventType.RoundStarted:
                await HandleRoundStartedAsync(parts);
                break;

            case ServerEventType.RoundEnded:
                await HandleRoundEndedAsync(parts);
                break;

            case ServerEventType.CardDealt:
                await HandleCardDealtAsync(parts);
                break;

            case ServerEventType.TurnStarted:
                HandleTurnStarted(parts);
                break;

            case ServerEventType.TurnEnded:
                HandleTurnEnded(parts);
                break;

            case ServerEventType.PlayerBusted:
                await HandlePlayerBustedAsync(parts);
                break;

            case ServerEventType.PlayerStood:
                await HandlePlayerStoodAsync(parts);
                break;

            case ServerEventType.DealerHoleCardRevealed:
                await HandleDealerHoleCardAsync(parts);
                break;

            case ServerEventType.BetPlaced:
                await HandleBetPlacedAsync(parts);
                break;

            case ServerEventType.BetResolved:
                await HandleBetResolvedAsync(parts);
                break;

            case ServerEventType.QuizEvent:
                await HandleQuizAsync(parts);
                break;

            case ServerEventType.GameOverEvent:
                HandleGameOver();
                break;
        }
    }
    private void HandleClientConnection(string[] parts)
    {
        Console.WriteLine("Connected to server.");

        for (int i = 1; i < parts.Length; i++)
        {
            Console.WriteLine($"Connected player: {parts[i]}");
        }
    }

    private void HandleRegistration(string[] parts)
    {
        if (parts.Length < 2)
            return;

        Console.WriteLine($"Your ID: {parts[1]}");
    }

    private void HandlePlayerJoined(string[] parts)
    {
        if (parts.Length < 2)
            return;

        Console.WriteLine($"Player {parts[1]} joined.");
    }

    private void HandlePlayerLeft(string[] parts)
    {
        if (parts.Length < 2)
            return;

        Console.WriteLine($"Player {parts[1]} left.");
    }

    private async Task HandleRoundStartedAsync(string[] parts)
    {
        if (parts.Length < 2 || !int.TryParse(parts[1], out int roundId))
            return;

        currentRound = new GameRound
        {
            RoundNumber = roundId,
            DealerBust = false,
            DealerVisibleCard = 0
        };

        context.Rounds.Add(currentRound);
        await context.SaveChangesAsync();

        Console.WriteLine($"Round {roundId} started.");
    }

    private async Task HandleRoundEndedAsync(string[] parts)
    {
        if (currentRound == null)
            return;

        currentRound.DealerBust = CalculateDealerBust(currentRound.DealerCards);

        await context.SaveChangesAsync();
        Console.WriteLine($"Round {currentRound.RoundNumber} ended.");

        currentRound = null;
    }

    private async Task HandleCardDealtAsync(string[] parts)
    {
        if (parts.Length < 4 || currentRound == null)
            return;

        if (!int.TryParse(parts[1], out int playerId) || !int.TryParse(parts[2], out int value))
            return;

        string suit = parts[3];

        DealtCard card = new()
        {
            Value = value,
            Suit = suit,
            GameRoundID = currentRound.ID,
            PlayerID = playerId,
            IsDealer = playerId == 0
        };

        if (playerId == 0)
        {
            currentRound.DealerCards.Add(card);

            if (currentRound.DealerVisibleCard == 0)
                currentRound.DealerVisibleCard = value;
        }
        else
        {
            PlayerHandRecord hand = await GetOrCreatePlayerHandAsync(playerId);

            hand.Cards.Add(card);
        }

        await context.SaveChangesAsync();

        Console.WriteLine($"Player {playerId} received {value} of {suit}.");
    }

    private void HandleTurnStarted(string[] parts)
    {
        if (parts.Length < 2)
            return;

        Console.WriteLine(
            $"Player {parts[1]}'s turn started.");
    }

    private void HandleTurnEnded(string[] parts)
    {
        if (parts.Length < 2)
            return;

        Console.WriteLine(
            $"Player {parts[1]}'s turn ended.");
    }

    private async Task HandlePlayerBustedAsync(string[] parts)
    {
        if (parts.Length < 2 ||
            !int.TryParse(parts[1], out int playerId))
            return;

        PlayerHandRecord hand =
            await GetOrCreatePlayerHandAsync(playerId);

        hand.Result = "Bust";
        await context.SaveChangesAsync();

        Console.WriteLine($"Player {playerId} busted!");
    }

    private async Task HandlePlayerStoodAsync(string[] parts)
    {
        if (parts.Length < 2 || !int.TryParse(parts[1], out int playerId))
            return;

        PlayerHandRecord hand = await GetOrCreatePlayerHandAsync(playerId);

        if (hand.Result == "Pending")
            hand.Result = "Stand";

        await context.SaveChangesAsync();

        Console.WriteLine($"Player {playerId} stood.");
    }

    private async Task HandleDealerHoleCardAsync(string[] parts)
    {
        if (parts.Length < 3 || currentRound == null || !int.TryParse(parts[1], out int value))
            return;

        string suit = parts[2];
        bool exists = currentRound.DealerCards.Any(
            c => c.Value == value && c.Suit == suit);

        if (!exists)
        {
            currentRound.DealerCards.Add(new DealtCard
            {
                Value = value,
                Suit = suit,
                GameRoundID = currentRound.ID,
                PlayerID = 0,
                IsDealer = true
            });
        }

        await context.SaveChangesAsync();

        Console.WriteLine($"Dealer revealed {value} of {suit}.");
    }

    // EVENT 13
    private async Task HandleBetPlacedAsync(string[] parts)
    {
        if (parts.Length < 3 || !int.TryParse(parts[1], out int playerId) || !int.TryParse(parts[2], out int bet))
            return;

        PlayerHandRecord hand =
            await GetOrCreatePlayerHandAsync(playerId);

        hand.Bet = bet;
        await context.SaveChangesAsync();
        Console.WriteLine($"Player {playerId} bet ${bet}.");
    }

    private async Task HandleBetResolvedAsync(string[] parts)
    {
        if (parts.Length < 3 ||!int.TryParse(parts[1], out int playerId) || !int.TryParse(parts[2], out int winnings))
            return;

        PlayerHandRecord hand = await GetOrCreatePlayerHandAsync(playerId);

        hand.Winnings = winnings;

        if (hand.Result != "Bust")
        {
            if (winnings > hand.Bet)
                hand.Result = "Win";
            else if (winnings == hand.Bet)
                hand.Result = "Push";
            else
                hand.Result = "Loss";
        }

        await context.SaveChangesAsync();

        Console.WriteLine($"Player {playerId} received ${winnings}.");
    }

    private async Task HandleQuizAsync(string[] parts)
    {
        if (parts.Length < 2 || !int.TryParse(parts[1], out int quizId))
            return;

        int answer;

        switch (quizId)
        {
            case 1:
                if (!TryGetInt(parts, 2, out int roundNumber))
                    return;

                answer = statistics.DidAnyoneBust(roundNumber) ? 1 : 0;
                break;

            case 2:
                if (!TryGetInt(parts, 2, out int cardValue))
                    return;

                answer = statistics.CountCards(cardValue);
                break;

            case 3:
                answer = statistics.PlayerWithMostWins();
                break;

            case 4:
                if (!TryGetInt(parts, 2, out int playerId) || !TryGetInt(parts, 3, out int rounds))
                    return;

                answer = statistics.PlayerCardTotal(playerId, rounds);
                break;

            case 5:
                if (!TryGetInt(parts, 2, out int streakPlayer))
                    return;

                answer = statistics.LongestWinningStreak(streakPlayer);
                break;

            case 6:
                if (!TryGetInt(parts, 2, out int dealerCard))
                    return;

                double proportion =statistics.DealerBustPercentage(dealerCard);

                answer = (int)Math.Round(proportion * 100, MidpointRounding.AwayFromZero);
                break;

            default:
                Console.WriteLine($"Unknown quiz ID: {quizId}");
                return;
        }

        Console.WriteLine($"Quiz {quizId} answer: {answer}");

        await sendQuizAnswer(answer);
    }

    private void HandleGameOver()
    {
        Console.WriteLine("Game over!");
    }


    private async Task<PlayerHandRecord> GetOrCreatePlayerHandAsync(int playerId)
    {
        if (currentRound == null)
        {
            throw new InvalidOperationException("Cannot create a player hand without an active round.");
        }

        PlayerHandRecord? hand = currentRound.PlayerHands.FirstOrDefault(p => p.ID == playerId);

        if (hand != null)
            return hand;

        hand = new PlayerHandRecord
        {
            PlayerID = playerId,
            GameRoundID = currentRound.ID,
            Result = "Pending"
        };

        currentRound.PlayerHands.Add(hand);
        await context.SaveChangesAsync();
        return hand;
    }

    private static bool CalculateDealerBust(
        List<DealtCard> cards)
    {
        int total = 0;
        int aces = 0;

        foreach (DealtCard card in cards)
        {
            if (card.Value == 1)
            {
                total += 11;
                aces++;
            }
            else
            {
                total += Math.Min(card.Value, 10);
            }
        }

        while (total > 21 && aces > 0)
        {
            total -= 10;
            aces--;
        }

        return total > 21;
    }

    private static bool TryGetInt(
        string[] parts,
        int index,
        out int value)
    {
        value = 0;

        return parts.Length > index && int.TryParse(parts[index], out value);
    }
}
