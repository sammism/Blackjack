using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

await new BlackjackTestServer().RunAsync(args);

internal sealed class BlackjackTestServer
{
    private sealed class PlayerConnection(StreamWriter writer)
    {
        private readonly SemaphoreSlim writeLock = new(1, 1);
        public StreamWriter Writer { get; } = writer;
        public int Id { get; set; }
        public string? Name { get; set; }
        public int Bet { get; set; }
        public List<int> Hand { get; } = [];
        public bool IsRegistered => Name != null;

        public async Task SendAsync(string message)
        {
            await writeLock.WaitAsync();
            try
            {
                await Writer.WriteLineAsync(message);
            }
            finally
            {
                writeLock.Release();
            }
        }
    }

    private readonly ConcurrentDictionary<int, PlayerConnection> clients = new();
    private readonly SemaphoreSlim gameLock = new(1, 1);
    private readonly Random random = new();
    private readonly string[] suits = ["Hearts", "Diamonds", "Clubs", "Spades"];
    private readonly List<PlayerConnection> roundPlayers = [];
    private readonly List<int> dealerHand = [];
    private readonly List<string> dealerSuits = [];
    private TcpListener? listener;
    private int nextPlayerId;
    private int roundId;
    private int currentTurnIndex = -1;
    private bool roundActive;

    public async Task RunAsync(string[] args)
    {
        int port = args.Length == 0 ? 4254 : int.Parse(args[0]);
        listener = new TcpListener(IPAddress.Any, port);

        try
        {
            listener.Start();
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            Console.Error.WriteLine($"Port {port} is already in use. Choose another port, for example: dotnet run -- {port + 1}");
            return;
        }

        Console.WriteLine($"Blackjack test server listening on port {port}.");
        Console.WriteLine("Commands: start, status, reshuffle, quiz <id> [arguments], quit");
        _ = AcceptClientsAsync();
        await ConsoleLoopAsync();
        listener.Stop();
    }

    private async Task AcceptClientsAsync()
    {
        while (listener?.Server.IsBound == true)
        {
            TcpClient tcp;
            try
            {
                tcp = await listener.AcceptTcpClientAsync();
            }
            catch (SocketException) when (listener?.Server.IsBound != true)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            _ = HandleClientAsync(tcp);
        }
    }

    private async Task HandleClientAsync(TcpClient tcp)
    {
        using (tcp)
        using (var reader = new StreamReader(tcp.GetStream()))
        using (var writer = new StreamWriter(tcp.GetStream()) { AutoFlush = true })
        {
            PlayerConnection player = new(writer)
            {
                Id = Interlocked.Increment(ref nextPlayerId)
            };
            int[] connectedIds = clients.Keys.ToArray();
            clients[player.Id] = player;
            await player.SendAsync(connectedIds.Length == 0
                ? "1"
                : $"1,{string.Join(",", connectedIds)}");
            Console.WriteLine($"Player {player.Id} connected from {tcp.Client.RemoteEndPoint}.");

            try
            {
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    await HandleClientMessageAsync(player, line);
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Player {player.Id} connection ended: {ex.Message}");
            }
            finally
            {
                clients.TryRemove(player.Id, out _);
                if (player.IsRegistered)
                    await BroadcastAsync($"4,{player.Id}");
                Console.WriteLine($"Player {player.Id} disconnected.");
            }
        }
    }

    private async Task HandleClientMessageAsync(PlayerConnection player, string line)
    {
        string[] fields = line.Split(',');
        if (!int.TryParse(fields[0], out int eventId))
        {
            Console.WriteLine($"Ignored malformed client message: {line}");
            return;
        }

        await gameLock.WaitAsync();
        try
        {
            switch (eventId)
            {
                case 1 when fields.Length == 2 && !player.IsRegistered:
                    player.Name = fields[1];
                    await player.SendAsync($"2,{player.Id}");
                    await BroadcastAsync($"3,{player.Id}", player.Id);
                    Console.WriteLine($"{player.Name} registered as Player {player.Id}.");
                    break;
                case 2 when fields.Length == 2 &&
                            int.TryParse(fields[1], out int bet) &&
                            bet > 0 &&
                            roundActive &&
                            roundPlayers.Contains(player) &&
                            player.Bet == 0:
                    player.Bet = bet;
                    await BroadcastAsync($"13,{player.Id},{bet}");
                    Console.WriteLine($"{player.Name} bet ${bet}.");
                    if (roundPlayers.All(roundPlayer => roundPlayer.Bet > 0))
                        await DealOpeningCardsAsync();
                    break;
                case 3 when fields.Length == 1 && IsPlayersTurn(player):
                    await HitAsync(player);
                    break;
                case 4 when fields.Length == 1 && IsPlayersTurn(player):
                    await StandAsync(player);
                    break;
                case 5 when fields.Length == 2 && int.TryParse(fields[1], out int answer):
                    Console.WriteLine($"Player {player.Id} answered the quiz: {answer}.");
                    break;
                default:
                    Console.WriteLine($"Ignored out-of-turn or invalid message from Player {player.Id}: {line}");
                    break;
            }
        }
        finally
        {
            gameLock.Release();
        }
    }

    private async Task ConsoleLoopAsync()
    {
        string? command;
        while ((command = await Task.Run(Console.ReadLine)) != null)
        {
            string[] fields = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0)
                continue;

            await gameLock.WaitAsync();
            try
            {
                switch (fields[0].ToLowerInvariant())
                {
                    case "start":
                        await StartRoundAsync();
                        break;
                    case "status":
                        Console.WriteLine(
                            $"{clients.Values.Count(player => player.IsRegistered)} registered player(s); " +
                            (roundActive ? $"round {roundId} is active." : "no active round."));
                        break;
                    case "reshuffle":
                        await BroadcastAsync("17");
                        Console.WriteLine("Shoe reshuffled (test event).");
                        break;
                    case "quiz" when fields.Length >= 2:
                        await BroadcastAsync(string.Join(',', new[] { "15" }.Concat(fields.Skip(1))));
                        break;
                    case "quit":
                        return;
                    default:
                        Console.WriteLine("Commands: start, status, reshuffle, quiz <id> [arguments], quit");
                        break;
                }
            }
            finally
            {
                gameLock.Release();
            }
        }
    }

    private async Task StartRoundAsync()
    {
        if (roundActive)
        {
            Console.WriteLine("A round is already active.");
            return;
        }

        roundPlayers.Clear();
        roundPlayers.AddRange(clients.Values.Where(player => player.IsRegistered).OrderBy(player => player.Id));
        if (roundPlayers.Count == 0)
        {
            Console.WriteLine("Connect and register at least one client before starting a round.");
            return;
        }

        roundId++;
        roundActive = true;
        currentTurnIndex = -1;
        dealerHand.Clear();
        dealerSuits.Clear();
        foreach (PlayerConnection player in roundPlayers)
        {
            player.Bet = 0;
            player.Hand.Clear();
        }

        await BroadcastAsync($"5,{roundId}");
        Console.WriteLine($"Round {roundId} started. Waiting for bets from {roundPlayers.Count} player(s).");
    }

    private async Task DealOpeningCardsAsync()
    {
        foreach (PlayerConnection player in roundPlayers)
        {
            await DealToPlayerAsync(player);
            await DealToPlayerAsync(player);
        }

        await DealToDealerAsync();
        await DealToDealerAsync();
        await StartNextTurnAsync();
    }

    private async Task DealToPlayerAsync(PlayerConnection player)
    {
        int value = random.Next(1, 14);
        player.Hand.Add(value);
        await BroadcastAsync($"7,{player.Id},{value},{suits[random.Next(suits.Length)]}");
    }

    private async Task DealToDealerAsync()
    {
        int value = random.Next(1, 14);
        string suit = suits[random.Next(suits.Length)];
        dealerHand.Add(value);
        dealerSuits.Add(suit);
        await BroadcastAsync($"7,0,{value},{suit}");
    }

    private bool IsPlayersTurn(PlayerConnection player) =>
        roundActive &&
        currentTurnIndex >= 0 &&
        currentTurnIndex < roundPlayers.Count &&
        ReferenceEquals(roundPlayers[currentTurnIndex], player);

    private async Task HitAsync(PlayerConnection player)
    {
        await DealToPlayerAsync(player);
        if (HandTotal(player.Hand) > 21)
        {
            await BroadcastAsync($"10,{player.Id}");
            await BroadcastAsync($"9,{player.Id}");
            await StartNextTurnAsync();
        }
    }

    private async Task StandAsync(PlayerConnection player)
    {
        await BroadcastAsync($"11,{player.Id}");
        await BroadcastAsync($"9,{player.Id}");
        await StartNextTurnAsync();
    }

    private async Task StartNextTurnAsync()
    {
        currentTurnIndex++;
        if (currentTurnIndex < roundPlayers.Count)
        {
            await BroadcastAsync($"8,{roundPlayers[currentTurnIndex].Id}");
            return;
        }

        await FinishRoundAsync();
    }

    private async Task FinishRoundAsync()
    {
        int holeCard = dealerHand[1];
        await BroadcastAsync($"12,{holeCard},{dealerSuits[1]}");
        while (HandTotal(dealerHand) < 17)
            await DealToDealerAsync();

        int dealerTotal = HandTotal(dealerHand);
        foreach (PlayerConnection player in roundPlayers)
        {
            int playerTotal = HandTotal(player.Hand);
            int winnings = playerTotal > 21
                ? 0
                : dealerTotal > 21 || playerTotal > dealerTotal
                    ? player.Bet * 2
                    : playerTotal == dealerTotal
                        ? player.Bet
                        : 0;
            await BroadcastAsync($"14,{player.Id},{winnings}");
        }

        await BroadcastAsync($"6,{roundId}");
        roundActive = false;
        Console.WriteLine($"Round {roundId} ended. Type start to play another.");
    }

    private static int HandTotal(IEnumerable<int> cards)
    {
        int aces = 0;
        int total = 0;
        foreach (int value in cards)
        {
            if (value == 1)
            {
                total += 11;
                aces++;
            }
            else
            {
                total += Math.Min(value, 10);
            }
        }

        while (total > 21 && aces > 0)
        {
            total -= 10;
            aces--;
        }

        return total;
    }

    private async Task BroadcastAsync(string message, int? exceptPlayerId = null)
    {
        foreach (var pair in clients)
        {
            if (pair.Key == exceptPlayerId)
                continue;

            try
            {
                await pair.Value.SendAsync(message);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Could not send event to Player {pair.Key}: {ex.Message}");
            }
        }
    }
}
