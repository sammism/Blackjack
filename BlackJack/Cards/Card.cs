
namespace Blackjack.Cards;

public class Card
{
    public string Suit {get;}
    public string Rank {get;}
    public int Value {get;}

    public Card(string rank, string suit) {Suit = suit; Rank = rank;}

    public override string ToString() {return $"{Rank} of {Suit}";}
}
