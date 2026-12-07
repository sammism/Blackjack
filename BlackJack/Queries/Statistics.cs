
using Blackjack.Data;
using Microsoft.EntityFrameworkCore;

namespace Stats;

public class Statistics
{
    private readonly BlackjackContext db;

    public Statistics(BlackjackContext context)
    {
        db = context;
    }

    public bool DidAnyoneBust(int roundNumber)
    {
        return db.PlayerHands.Any(h =>
            h.GameRound.RoundNumber == roundNumber &&
            h.Result == "Bust");
    }

    public int CountCards(int value)
    {
        return db.Cards.Count(c => c.Value == value);
    }

    public int PlayerWithMostWins()
    {
        return db.PlayerHands
            .Where(h => h.Result == "Win")
            .GroupBy(h => h.PlayerID)
            .Select(g => new
            {
                PlayerID = g.Key,
                Wins = g.Count()
            })
            .OrderByDescending(g => g.Wins)
            .ThenBy(g => g.PlayerID)
            .Select(g => g.PlayerID)
            .FirstOrDefault();
    }

    public int PlayerCardTotal(int playerId, int rounds)
    {
        if (rounds <= 0)
            return 0;

        var recentRounds = db.Rounds
            .OrderByDescending(r => r.RoundNumber)
            .Take(rounds)
            .Select(r => r.ID);

        return db.Cards
            .Where(c =>
                c.PlayerID == playerId &&
                !c.IsDealer &&
                recentRounds.Contains(c.GameRoundID))
            .Sum(c => (int?)c.Value) ?? 0;
    }

    public int LongestWinningStreak(int playerId)
    {
        var results = db.PlayerHands
            .Where(h => h.PlayerID == playerId)
            .OrderBy(h => h.GameRound.RoundNumber)
            .Select(h => h.Result)
            .AsEnumerable();

        int currentStreak = 0;
        int longestStreak = 0;

        foreach (var result in results)
        {
            if (result == "Win")
            {
                currentStreak++;
                longestStreak = Math.Max(
                    longestStreak, currentStreak);
            }
            else
            {
                currentStreak = 0;
            }
        }

        return longestStreak;
    }

    public double DealerBustPercentage(int cardValue)
    {
        var rounds = db.Rounds
            .Where(r => r.DealerVisibleCard == cardValue);

        int total = rounds.Count();

        if (total == 0)
            return 0;

        int busts = rounds.Count(r => r.DealerBust);

        return (double)busts / total;
    }
}
