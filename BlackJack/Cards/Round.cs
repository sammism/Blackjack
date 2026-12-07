using Blackjack.Cards;
using Blackjack.Players;

namespace Blackjack.Rounds;

public class Round
{
    public int ID {get; set;}
    public int RoundNumber {get; set;}
    public bool DealerBust {get; set;}
    public int DealerVisibleCard {get; set;}
    public List<Player> PlayerHands {get; set;} = [];
    public List<Card> DealerCards {get; set;} = [];
}