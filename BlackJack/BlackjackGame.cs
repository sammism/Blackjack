using Blackjack.Data;
using Blackjack.Network;

namespace Blackjack;

public class BlackjackGame
{
    private readonly NetworkClient client;
    private readonly ServerEventHandler eventHandler;
    private readonly BlackjackContext context;
    private bool connected;

    public BlackjackGame()
    {
        context = new BlackjackContext();
        client = new NetworkClient();
        eventHandler = new ServerEventHandler(context, client.SendQuizAnswerAsync);
    }

    public async Task InitializeDatabaseAsync()
    {
        await eventHandler.InitializeAsync();
        Console.WriteLine("Database initialized.");
    }

    public async Task ConnectToServerAsync(string name, string ip = "127.0.0.1", int port = 4253)
    {
        await client.ConnectAsync(ip, port);
        connected = true;
        Console.WriteLine("Connected to server.");
        _ = Task.Run(ReceiveServerEventsAsync);
        await client.RegisterNameAsync(name);
        Console.WriteLine($"Registered as {name}.");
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
            }
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Network connection error: {ex.Message}");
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
        if (connected)
            await client.PlaceBetAsync(bet);
    }

    public async Task HitAsync()
    {
        if (connected)
            await client.HitAsync();
    }

    public async Task StandAsync()
    {
        if (connected)
            await client.StandAsync();
    }

    public async Task SendQuizAnswerAsync(int answer)
    {
        if (connected)
            await client.SendQuizAnswerAsync(answer);
    }

    public void Disconnect()
    {
        connected = false;
        client.Disconnect();
        Console.WriteLine("Disconnected from server.");
    }

    public void Dispose()
    {
        Disconnect();
        context.Dispose();
    }
}