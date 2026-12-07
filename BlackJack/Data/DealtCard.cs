
namespace Blackjack.Data;

public class DealtCard
{
    public int ID { get; set; }

    public int Value { get; set; }

    public string Suit { get; set; } = "";

    public int GameRoundID { get; set; }

    public int? PlayerHandRecordID { get; set; }

    public int PlayerID { get; set; }

    public bool IsDealer { get; set; }

    public GameRound GameRound { get; set; } = null!;

    public PlayerHandRecord? PlayerHandRecord { get; set; }
}
