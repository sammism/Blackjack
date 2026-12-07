
using Blackjack;

BlackjackGame game = new BlackjackGame();

try
{
    await game.InitializeDatabaseAsync();

    Console.Write("Enter your player name: ");
    string name = Console.ReadLine() ?? "Player";

    await game.ConnectToServerAsync(name);

    Console.WriteLine("Connected to Blackjack server!");
    Console.WriteLine("Press ENTER to disconnect.");

    Console.ReadLine();
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
finally
{
    game.Dispose();
}
