using Blackjack.Cards;

namespace Blackjack.Network
{
    public static class CardConverter
    {
        public static Card FromServer(int value, string suit)
        {
            string rank = value switch
            {
                1 => "A",
                11 => "J",
                12 => "Q",
                13 => "K",
                >= 2 and <= 10 => value.ToString(),
                _ => throw new ArgumentException("Invalid card value")
            };

            return new Card(rank, suit);
        }
    }
}