
using Blackjack.Data;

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
        return db.PlayerHands
                .Any(h => 
                    h.Round.RoundNumber == roundNumber && h.Hand.GetValue() > 21);
    }

    public int CountCards(int value)
    {
        String ToRank;
        switch(value)
        {
            case 1:
                ToRank = "A";
                break;
            case 11:
                ToRank = "J";
                break;
            case 12:
                ToRank = "Q";
                break;
            case 13:
                ToRank = "K";
                break;
            default:
                ToRank = value.ToString();
                break;
        }
        return db.Cards.Count(c => string.Equals(c.Rank, ToRank, StringComparison.OrdinalIgnoreCase));
    }

    public int PlayerWithMostWins()
    {
        return db.PlayerHands
                .Where(h => h.Result == "Win")
                .GroupBy(h => h.ID)
                .Select(g => new {ID = g.Key, Wins = g.Count()})
                .OrderByDescending(g => g.Wins)
                .Select(g => g.ID)
                .FirstOrDefault();
    }

    public int PlayerCardTotal(int playerId, int rounds)
    {
        var recentRounds = db.Rounds
                            .OrderByDescending(r => r.RoundNumber)
                            .Take(rounds)
                            .Select(r => r.ID);

        return db.PlayerHands
                .Where(h => 
                            h.Hand != null &&
                            h.ID == playerId &&
                            recentRounds.Contains(h.RoundID))
                .Sum(h => h.Hand.GetValue());
    }

    public int LongestWinningStreak(int playerId)
    {
        var results = db.PlayerHands
                        .Where(h => h.ID == playerId)
                        .OrderBy(h => h.Round.RoundNumber)
                        .Select(h => new {h.Round.RoundNumber, h.Result})
                        .AsEnumerable();
        
        int currentStreak = 0;
        int longestStreak = 0;

        foreach(var hand in results)
        {
            if(hand.Result == "Win")
            {
                currentStreak++;
                longestStreak = Math.Max(longestStreak, currentStreak);
            } else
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

        if(total == 0)
            return 0;

        int busts = rounds.Count(r => r.DealerBust);
        return (double)busts/ total;
    }
}