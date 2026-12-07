
using Microsoft.EntityFrameworkCore;
using Blackjack.Players;

namespace Blackjack.Data;

public class BlackjackContext : DbContext
{
    public DbSet<GameRound> Rounds => Set<GameRound>();
    public DbSet<PlayerHandRecord> PlayerHands => Set<PlayerHandRecord>();
    public DbSet<DealtCard> Cards => Set<DealtCard>();
    protected override void OnConfiguring(
        DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=blackjack.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameRound>()
            .HasMany(r => r.PlayerHands)
            .WithOne(p => p.GameRound)
            .HasForeignKey(p => p.GameRoundID);

        modelBuilder.Entity<GameRound>()
            .HasMany(r => r.DealerCards)
            .WithOne(c => c.GameRound)
            .HasForeignKey(c => c.GameRoundID);

        modelBuilder.Entity<PlayerHandRecord>()
            .HasIndex(p => new { p.PlayerID, p.GameRoundID })
            .IsUnique();

        modelBuilder.Entity<PlayerHandRecord>()
            .HasMany(p => p.Cards)
            .WithOne(c => c.PlayerHandRecord)
            .HasForeignKey(c => c.PlayerHandRecordID)
            .IsRequired(false);
    }
}
