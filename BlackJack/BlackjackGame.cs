using Blackjack.Data;
using Blackjack.Network;

namespace Blackjack;

public class BlackjackGame : IDisposable
{
    private readonly NetworkClient client;
    private readonly ServerEventHandler eventHandler;
    private readonly BlackjackContext context;

    private bool connected;
    private bool canBet;
    private bool canPlay;
    private bool registered;

    public BlackjackGame()
    {
        context = new BlackjackContext();
        client = new NetworkClient();

        eventHandler = new ServerEventHandler(
            context,
            client.SendQuizAnswerAsync,
            SetBettingAvailable,
            SetTurnAvailable);
    }

    public async Task InitializeDatabaseAsync()
    {
        await eventHandler.InitializeAsync();
        Console.WriteLine("Database initialized.");
    }

    public async Task ConnectToServerAsync(
        string name,
        string ip = "127.0.0.1",
        int port = 4253)
    {
        await client.ConnectAsync(ip, port);
        connected = true;

        _ = Task.Run(ReceiveServerEventsAsync);

        await client.RegisterNameAsync(name);
    }

    private async Task ReceiveServerEventsAsync()
    {
        try
        {
            while (connected)
            {
                string? message = await client.ReceiveEventAsync();

                if (message == null)
                    break;

                await eventHandler.HandleEventAsync(message);

                if (eventHandler.PlayerID >= 0)
                    registered = true;
            }
        }
        catch (IOException ex)
        {
            if (connected)
                Console.WriteLine($"Network error: {ex.Message}");
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            connected = false;
        }
    }

    public async Task PlaceBetAsync(int bet)
    {
        if (!connected || !registered || !canBet)
        {
            Console.WriteLine("You cannot bet right now.");
            return;
        }

        await client.PlaceBetAsync(bet);
        canBet = false;
    }

    public async Task HitAsync()
    {
        if (!connected || !canPlay)
        {
            Console.WriteLine("It is not your turn.");
            return;
        }

        await client.HitAsync();
    }

    public async Task StandAsync()
    {
        if (!connected || !canPlay)
        {
            Console.WriteLine("It is not your turn.");
            return;
        }

        await client.StandAsync();
        canPlay = false;
    }

    public void SetBettingAvailable(bool available)
    {
        canBet = available;
    }

    public void SetTurnAvailable(bool available)
    {
        canPlay = available;
    }

    public void Disconnect()
    {
        connected = false;
        client.Disconnect();
    }

    public void Dispose()
    {
        Disconnect();
        context.Dispose();
    }
}
