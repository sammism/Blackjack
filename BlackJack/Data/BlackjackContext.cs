using Microsoft.EntityFrameworkCore;
using Blackjack.Cards;
using Blackjack.Players;
using Blackjack.Rounds;

namespace Blackjack.Data;

public class BlackjackContext : DbContext
{
    public DbSet<Round> Rounds {get; set;}
    public DbSet<Player> PlayerHands {get; set;}
    public DbSet<Card> Cards {get; set;}

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=blackjack.db");
    }
}