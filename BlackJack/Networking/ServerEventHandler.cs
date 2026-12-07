namespace Blackjack;

public class ServerEventHandler
{
    public void HandleEvent(string message)
    {
        string[] parts = message.Split(',');
        int eventId = int.Parse(parts[0]);

        switch((ServerEventType)eventId)
        {
            case ServerEventType.ClientConnection:
                HandleClientConnection(parts);
                break;

            case ServerEventType.OnClientRegistration:
                HandleRegistration(parts);
                break;

            case ServerEventType.PlayerJoined:
                HandlePlayerJoined(parts);
                break;

            case ServerEventType.PlayerLeft:
                HandlePlayerLeft(parts);
                break;

            case ServerEventType.RoundStarted:
                HandleRoundStarted(parts);
                break;

            case ServerEventType.RoundEnded:
                HandleRoundEnded(parts);
                break;

            case ServerEventType.CardDealt:
                HandleCardDealt(parts);
                break;

            case ServerEventType.TurnStarted:
                HandleTurnStarted(parts);
                break;

            case ServerEventType.TurnEnded:
                HandleTurnEnded(parts);
                break;

            case ServerEventType.PlayerBusted:
                HandlePlayerBusted(parts);
                break;

            case ServerEventType.PlayerStood:
                HandlePlayerStood(parts);
                break;

            case ServerEventType.DealerHoleCardRevealed:
                HandleDealerHoleCard(parts);
                break;

            case ServerEventType.BetPlaced:
                HandleBetPlaced(parts);
                break;

            case ServerEventType.BetResolved:
                HandleBetResolved(parts);
                break;

            case ServerEventType.QuizEvent:
                HandleQuiz(parts);
                break;

            case ServerEventType.GameOverEvent:
                HandleGameOver();
                break;
        }
    }

    
    private void HandleClientConnection(string[] parts)
    {
        Console.WriteLine("Connected to server.");
    }

    private void HandleRegistration(string[] parts)
    {
        int playerId = int.Parse(parts[1]);

        Console.WriteLine($"Your ID: {playerId}");
    }

    private void HandlePlayerJoined(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]} joined.");
    }

    private void HandlePlayerLeft(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]} left.");
    }

    private void HandleRoundStarted(string[] parts)
    {
        Console.WriteLine($"Round {parts[1]} started.");
    }

    private void HandleRoundEnded(string[] parts)
    {
        Console.WriteLine($"Round {parts[1]} ended.");
    }

    private void HandleCardDealt(string[] parts)
    {
        int playerId = int.Parse(parts[1]);
        int value = int.Parse(parts[2]);
        string suit = parts[3];

        Console.WriteLine(
            $"Player {playerId} received {value} of {suit}.");
    }

    private void HandleTurnStarted(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]}'s turn started.");
    }

    private void HandleTurnEnded(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]}'s turn ended.");
    }

    private void HandlePlayerBusted(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]} busted!");
    }

    private void HandlePlayerStood(string[] parts)
    {
        Console.WriteLine($"Player {parts[1]} stood.");
    }

    private void HandleDealerHoleCard(string[] parts)
    {
        Console.WriteLine(
            $"Dealer revealed {parts[1]} of {parts[2]}.");
    }

    private void HandleBetPlaced(string[] parts)
    {
        Console.WriteLine(
            $"Player {parts[1]} bet ${parts[2]}.");
    }

    private void HandleBetResolved(string[] parts)
    {
        Console.WriteLine(
            $"Player {parts[1]} received ${parts[2]}.");
    }

    private void HandleQuiz(string[] parts)
    {
        Console.WriteLine("Server sent a quiz!");
    }

    private void HandleGameOver()
    {
        Console.WriteLine("Game over!");
    }
}