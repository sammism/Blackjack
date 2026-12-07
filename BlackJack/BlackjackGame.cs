
using Blackjack.Data;
using Blackjack.Network;

namespace Blackjack;

public class BlackjackGame
{
    private const int DEFAULT_PORT = 4253;
    private const string DEFAULT_IP = "127.0.0.1";


    private readonly NetworkClient client;
    private readonly ServerEventHandler eventHandler;
    private readonly BlackjackContext context;

    private bool gameOver;

    public BlackjackGame()
    {
        context = new BlackjackContext();
        client = new NetworkClient();
        eventHandler = new ServerEventHandler(context, client.SendQuizAnswerAsync);
    }

    public async Task StartAsync(
        string ip = DEFAULT_IP,
        int port = DEFAULT_PORT)
    {
        Console.WriteLine("==============================");
        Console.WriteLine("           BLACKJACK          ");
        Console.WriteLine("==============================");

        try
        {
            await client.ConnectAsync(ip, port);
            Console.WriteLine("Connected to server!");
            Task receiveTask = ReceiveLoopAsync();
            Console.Write("Enter your name: ");
            string name = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(name) || name.Contains(','))
            {
                Console.WriteLine("Invalid name.");
                gameOver = true;
                return;
            }

            await client.RegisterNameAsync(name);
            Console.WriteLine("Registration request sent.");
            await InputLoopAsync();

            await receiveTask;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        finally
        {
            gameOver = true;
            client.Disconnect();

            Console.WriteLine("Disconnected from server.");
        }
    }

    private async Task ReceiveLoopAsync()
    {
        while (!gameOver)
        {
            string? message = await client.ReceiveEventAsync();

            if (message == null)
            {
                Console.WriteLine("Server disconnected.");
                gameOver = true;
                break;
            }

            try
            {
                eventHandler.HandleEvent(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Error handling server event: {ex.Message}");
            }
        }
    }

    private async Task InputLoopAsync()
    {
        while (!gameOver)
        {
            string? input = Console.ReadLine();

            if (input == null)
                break;

            await ProcessInputAsync(input);
        }
    }

    private async Task ProcessInputAsync(string input)
    {
        switch (input.Trim().ToLower())
        {
            case "1":
            case "hit":
                await client.HitAsync();
                Console.WriteLine("Hit request sent.");
                break;

            case "2":
            case "stand":
                await client.StandAsync();
                Console.WriteLine("Stand request sent.");
                break;

            default:
                if (int.TryParse(input, out int bet))
                {
                    if (bet < 10)
                    {
                        Console.WriteLine(
                            "Minimum bet is $10.");
                        return;
                    }

                    await client.PlaceBetAsync(bet);

                    Console.WriteLine(
                        $"Bet request sent: ${bet}");
                }
                else
                {
                    Console.WriteLine(
                        "Enter a bet amount, 1 to Hit, or 2 to Stand.");
                }

                break;
        }
    }

    public async Task AnswerQuizAsync(int answer)
    {
        await client.SendQuizAnswerAsync(answer.ToString());
    }

    public void Stop()
    {
        gameOver = true;
        client.Disconnect();
    }
}

internal class NetworkClient
{
}