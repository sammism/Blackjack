using demo;

Console.WriteLine(Greeter.greet("CLR"));

var g = new Greeter();
Console.WriteLine(g.next());   // 1
Console.WriteLine(g.next());   // 2

// Java's standard library is available too ("out" is a C# keyword, hence @)
java.lang.System.@out.println("Printed by java.lang.System");

// The punchline: it's just a .NET type in a .NET assembly
Console.WriteLine(typeof(Greeter).Assembly.FullName);
Console.WriteLine(typeof(Greeter).Assembly.Location);