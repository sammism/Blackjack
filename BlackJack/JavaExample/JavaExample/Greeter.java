package demo;

public class Greeter {
    private int count;

    public static String greet(String name) {
        return "Hello from Java, " + name + "!";
    }

    public int next() {
        return ++count;
    }
}
