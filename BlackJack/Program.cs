using System.Reflection;
using Blackjack.Cards;


var deck = new Deck();
Console.WriteLine($"Deck has {deck.Count} cards");

Assembly asm = typeof(Deck).Assembly;
Console.WriteLine($"\nAssembly identity: {asm.GetName()}");

Console.WriteLine("\nPublic types (what other assemblies can see):");
foreach (var t in asm.GetExportedTypes())
    Console.WriteLine($"  {t.FullName}");

Console.WriteLine("\nAll types (including internal):");
foreach (var t in asm.GetTypes())
    Console.WriteLine($"  {t.FullName}");

Console.WriteLine("\nThis program references:");
foreach (var r in Assembly.GetExecutingAssembly().GetReferencedAssemblies())
    Console.WriteLine($"  {r.Name} {r.Version}");

// Uncomment to show the compiler enforcing assembly boundaries:
var suits = Helpers.Suits;
//error CS0122: 'Helpers' is inaccessible due to its protection level