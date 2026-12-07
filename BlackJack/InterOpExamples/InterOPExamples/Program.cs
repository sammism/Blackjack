using System.Runtime.InteropServices;

Console.WriteLine(Native.add(2, 3));
var cb = new Native.Callback(x => Console.WriteLine($"got {x}"));
Native.for_each(new[] { 1, 2, 3 }, 3, cb);
GC.KeepAlive(cb);   // GC doesn't know native code holds a reference to the delegate

static class Native
{
    [DllImport("mathlib")]                 // runtime probes libmathlib.so / .dylib / mathlib.dll
    public static extern int add(int a, int b);

    public delegate void Callback(int x);  // C function pointer ⇄ C# delegate (week 6!)
    [DllImport("mathlib")]
    public static extern void for_each(int[] a, int n, Callback cb);
}
