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

    public event Action<string>? ServerEventReceived;
    public event Action<string>? ConnectionStatusChanged;

    public bool CanBet => canBet;
    public bool CanPlay => canPlay;
    public bool IsRegistered => registered;
    public IReadOnlyCollection<int> ConnectedPlayerIds => eventHandler.ConnectedPlayerIds;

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
        int port = 4254)
    {
        await client.ConnectAsync(ip, port);
        connected = true;
        ConnectionStatusChanged?.Invoke("● TCP CONNECTED · WAITING FOR SERVER");

        bool receiveLoopStarted = false;

        try
        {
            Task<string?> connectionRead = client.ReceiveEventAsync();
            Task handshakeTimeout = Task.Delay(TimeSpan.FromSeconds(30));
            if (await Task.WhenAny(connectionRead, handshakeTimeout) != connectionRead)
                throw new IOException(
                    "Timed out waiting for the server's ClientConnection event. " +
                    "Confirm the server sends event 1 immediately after accepting the connection.");

            string? connectionEvent = await connectionRead;

            if (connectionEvent == null)
                throw new IOException("The server disconnected before sending ClientConnection.");

            Console.WriteLine($"[Server -> Client]: {connectionEvent}");
            ConnectionStatusChanged?.Invoke($"● RECEIVED SERVER EVENT {connectionEvent}");
            string[] parts = connectionEvent.Split(',');
            if (parts.Length == 0 ||
                !int.TryParse(parts[0], out int eventId) ||
                eventId != (int)ServerEventType.ClientConnection)
            {
                throw new InvalidDataException("Expected ClientConnection as the first server event.");
            }

            await eventHandler.HandleEventAsync(connectionEvent);
            ServerEventReceived?.Invoke(connectionEvent);
            await client.RegisterNameAsync(name);

            _ = Task.Run(ReceiveServerEventsAsync);
            receiveLoopStarted = true;
        }
        finally
        {
            if (!receiveLoopStarted)
            {
                connected = false;
                client.Disconnect();
            }
        }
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
                ServerEventReceived?.Invoke(message);

                if (eventHandler.PlayerID >= 0)
                    registered = true;

                if (eventHandler.GameOver)
                    break;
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
        catch (InvalidDataException ex)
        {
            Console.WriteLine($"Invalid server event: {ex.Message}");
            ConnectionStatusChanged?.Invoke($"● SERVER ERROR · {ex.Message}");
        }
        catch (FormatException ex)
        {
            Console.WriteLine($"Invalid server event: {ex.Message}");
            ConnectionStatusChanged?.Invoke($"● SERVER ERROR · {ex.Message}");
        }
        catch (IndexOutOfRangeException ex)
        {
            Console.WriteLine($"Invalid server event: {ex.Message}");
            ConnectionStatusChanged?.Invoke($"● SERVER ERROR · {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Server event processing failed: {ex}");
            ConnectionStatusChanged?.Invoke(
                $"● SERVER ERROR · {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            connected = false;
            client.Disconnect();
            ConnectionStatusChanged?.Invoke("● DISCONNECTED");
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
