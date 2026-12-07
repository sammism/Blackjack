
using Blackjack;

BlackjackGame game = new BlackjackGame();

try
{
    await game.InitializeDatabaseAsync();

    Console.Write("Enter your player name: ");
    string name = Console.ReadLine() ?? "Player";

    await game.ConnectToServerAsync(name);

    Console.WriteLine("\nConnected to Blackjack server!");
    Console.WriteLine("Commands:");
    Console.WriteLine("  bet - Place a bet");
    Console.WriteLine("  hit - Hit");
    Console.WriteLine("  stand - Stand");
    Console.WriteLine("  exit - Disconnect");

    bool running = true;

while (true)
{
    Console.WriteLine("\n1. Place bet");
    Console.WriteLine("2. Hit");
    Console.WriteLine("3. Stand");
    Console.WriteLine("4. Quit");

    string? input = Console.ReadLine();

    switch (input)
    {
        case "1":
            Console.Write("Bet amount: ");
            if (int.TryParse(Console.ReadLine(), out int bet))
                await game.PlaceBetAsync(bet);
            break;

        case "2":
            await game.HitAsync();
            break;

        case "3":
            await game.StandAsync();
            break;

        case "4":
            return;
    }
}
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
finally
{
    game.Dispose();
}
