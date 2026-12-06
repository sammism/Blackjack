
namespace Blackjack.Cards;

public class Deck
{
    private readonly List<Card> cards = new();
    public int Count => cards.Count;
    private int currentCard = 0;

    public Deck()
    {
        foreach(var suit in Helpers.Suits)
            foreach(var rank in Helpers.Ranks)
                cards.Add(new Card(rank, suit));

        Shuffle();
    }

    public void Shuffle()
    {
        Random.Shared.Shuffle(cards.ToArray());

        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }

        currentCard = 0;
    }

    public Card DealCard()
    {
        if (currentCard >= cards.Count) {throw new InvalidOperationException("No cards left in the deck.");}
        return cards[currentCard++];
    }
}

internal static class Helpers
{
    public static readonly string[] Suits = { "Hearts", "Spades", "Diamonds", "Clubs" };
    public static readonly string[] Ranks =
        { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
}
