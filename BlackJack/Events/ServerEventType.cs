
namespace Blackjack;

public enum ServerEventType
{
    ClientConnection = 1,
    OnClientRegistration = 2,
    PlayerJoined = 3,
    PlayerLeft = 4,
    RoundStarted = 5,
    RoundEnded = 6,
    CardDealt = 7,
    TurnStarted = 8,
    TurnEnded = 9,
    PlayerBusted = 10,
    PlayerStood = 11,
    DealerHoleCardRevealed = 12,
    BetPlaced = 13,
    BetResolved = 14,
    QuizEvent = 15,
    GameOverEvent = 16,
    ShoeReshuffled = 17
}