namespace Blackjack.Data;

public class GameRound
{
    public int ID { get; set; }

    public int RoundNumber { get; set; }

    public bool DealerBust { get; set; }

    public int DealerVisibleCard { get; set; }

    public List<PlayerHandRecord> PlayerHands { get; set; } = new();

    public List<DealtCard> DealerCards { get; set; } = new();
}