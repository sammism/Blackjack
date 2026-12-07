
using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

// Usage:
// dotnet run <port> (defaults to 4253)
// Afterwards simply type what you want to send to your connected client(s).

namespace Blackjack.Network;

class BlackjackClient
{
    class ClientConnection
    {
        private readonly StreamWriter writer;
        private readonly SemaphoreSlim writeLock = new(1, 1);

        public ClientConnection(StreamWriter writer)
        {
            this.writer = writer;
        }

        public async Task SendAsync(string message)
        {
            await writeLock.WaitAsync();

            try
            {
                await writer.WriteLineAsync(message);
            }
            finally
            {
                writeLock.Release();
            }
        }
    }

    static readonly ConcurrentDictionary<int, ClientConnection> clients = new();

    static int nextId = 0;

    public static async Task Main(string[] args)
    {
        int port = 4253;

        try
        {
            if (args.Length == 1)
                port = int.Parse(args[0]);

            await RunServerAsync(port);
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"Network error: {ex.Message}");
        }
    }

    static async Task RunServerAsync(int port)
    {
        TcpListener listener = new(IPAddress.Any, port);

        listener.Start();

        Console.WriteLine($"Server listening on port {port}. Ctrl+C to quit.");

        while (true)
        {
            TcpClient tcp = await listener.AcceptTcpClientAsync();

            _ = HandleClientAsync(tcp);
        }
    }

    static async Task HandleClientAsync(TcpClient tcp)
    {
        int id = Interlocked.Increment(ref nextId);

        string endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";

        using (tcp)
        using (var reader = new StreamReader(tcp.GetStream()))
        using (var writer = new StreamWriter(tcp.GetStream())
        {
            AutoFlush = true
        })
        {
            // In the real version the registered name will determine the ID,
            // rather than just the connection.

            clients[id] = new ClientConnection(writer);

            Console.WriteLine($"Client {id} connected from {endpoint}");

            try
            {
                Task recv = ReceiveLoopAsync(id, reader);
                Task send = SendLoopAsync(id);

                await Task.WhenAny(recv, send);
            }
            catch (IOException)
            {
            }
            finally
            {
                clients.TryRemove(id, out _);
            }

            Console.WriteLine($"Client {id} disconnected");
        }
    }

    static async Task ReceiveLoopAsync(int clientId, StreamReader reader)
    {
        while (true)
        {
            string? line = await reader.ReadLineAsync();

            if (line == null)
                return; // Something went wrong

            Console.WriteLine($"[Client {clientId}]: {line}");

            if (ParseClientCommand(line))
                await SendAsnyc("Sent a valid message!", clientId);
            else
                await SendAsnyc("Sent an invalid message!", clientId);
        }
    }

    static bool ParseClientCommand(string line)
    {
        string[] args = line.Split(',');

        if (args.Length == 0)
        {
            // Shouldn't ever happen, but might as well check.
            Console.WriteLine("Expected at least one element in the list.");

            return false;
        }

        if (int.TryParse(args[0], out int key))
        {
            switch (key)
            {
                case 1:
                    if (args.Length == 2)
                    {
                        Console.WriteLine(
                            $"RegisterName event, with a name of \"{args[1]}\".");
                    }
                    else
                    {
                        Console.WriteLine(
                            "For a RegisterName event, 1 payload argument is expected of type string.");

                        return false;
                    }

                    break;

                case 2:
                    if (args.Length == 2 &&
                        int.TryParse(args[1], out int bet))
                    {
                        Console.WriteLine(
                            $"PlaceBet event, with bet of {bet}.");
                    }
                    else
                    {
                        Console.WriteLine(
                            "For a PlaceBet event, 1 payload argument is expected of type int.");

                        return false;
                    }

                    break;

                case 3:
                    if (args.Length == 1)
                    {
                        Console.WriteLine("Hit Event.");
                    }
                    else
                    {
                        Console.WriteLine(
                            "For a Hit event, there should be no payload.");

                        return false;
                    }

                    break;

                case 4:
                    if (args.Length == 1)
                    {
                        Console.WriteLine("Stand Event.");
                    }
                    else
                    {
                        Console.WriteLine(
                            "For a Stand event, there should be no payload.");

                        return false;
                    }

                    break;

                case 5:
                    if (args.Length == 2 &&
                        int.TryParse(args[1], out int answer))
                    {
                        Console.WriteLine(
                            $"QuizAnswer event, with answer of {answer}.");
                    }
                    else
                    {
                        Console.WriteLine(
                            "For a QuizAnswer event, 1 payload argument is expected of type int.");

                        return false;
                    }

                    break;

                default:
                    Console.WriteLine("Unknown Event ID");

                    return false;
            }

            return true;
        }
        else
        {
            Console.WriteLine(
                $"Expected an int for the event ID, got \"{args[0]}\"");

            return false;
        }
    }

    static async Task SendLoopAsync(int clientId)
    {
        while (true)
        {
            string? line = await Task.Run(() => Console.ReadLine());

            if (line == null)
                return;

            await BroadcastAsync(line);
        }
    }

    static async Task SendAsnyc(string message, int id)
    {
        try
        {
            await clients[id].SendAsync(message);
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    static async Task BroadcastAsync(string message)
    {
        foreach (var pair in clients)
        {
            try
            {
                await pair.Value.SendAsync(message);
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
