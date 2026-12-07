namespace Cards;

public class Deck
{
    private readonly List<Card> _cards = new();

    public Deck()
    {
        foreach (var suit in Helpers.Suits)
            foreach(var rank in Helpers.Ranks)
                _cards.Add(new Card(rank, suit));
    }

    public int Count => _cards.Count;
}

internal static class Helpers
{
    public static readonly string[] Suits = { "Hearts", "Spades", "Diamonds", "Clubs" };
    public static readonly string[] Ranks =
        { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
}