using Blackjack.Cards;
using Blackjack.Rounds;

namespace Blackjack.Players;

public class Player
{
    public int ID {get;}
    public Hand Hand {get;}
    public int Money {get; set;}
    public Round Round {get; set;} = null!;
    public int RoundID {get; set;}
    public string Result {get; set;} = "";

    public Player(int id, int starting_money) {ID = id; Money = starting_money; Hand = new Hand(); Round = new Round();}

}