
namespace Blackjack.Data;

public class PlayerHandRecord
{
    public int ID { get; set; }

    public int PlayerID { get; set; }

    public int GameRoundID { get; set; }

    public string Result { get; set; } = "Pending";

    public int Bet { get; set; }

    public int Winnings { get; set; }

    public GameRound GameRound { get; set; } = null!;

    public List<DealtCard> Cards { get; set; } = new();
}
