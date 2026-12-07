using System.Net.Sockets;

namespace Blackjack.Network;

public class NetworkClient
{
    private TcpClient? tcpClient;
    private StreamReader? reader;
    private StreamWriter? writer;
    private readonly SemaphoreSlim writeLock = new(1, 1);

    public async Task ConnectAsync(string ip = "127.0.0.1", int port = 4253)
    {
        tcpClient = new TcpClient();
        await tcpClient.ConnectAsync(ip, port);

        NetworkStream stream = tcpClient.GetStream();

        reader = new StreamReader(stream);
        writer = new StreamWriter(stream)
        {
            AutoFlush = true
        };
    }

    public async Task<string?> ReceiveEventAsync()
    {
        if (reader == null)
            throw new InvalidOperationException("Not connected.");

        return await reader.ReadLineAsync();
    }

    public async Task SendAsync(string message)
    {
        if (writer == null)
            throw new InvalidOperationException("Not connected.");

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

    public Task RegisterNameAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Contains(',') ||
            name.Contains('\r') || name.Contains('\n'))
        {
            throw new ArgumentException(
                "Name must be non-empty and cannot contain commas or line breaks.",
                nameof(name));
        }

        return SendAsync($"1,{name}");
    }
    public Task PlaceBetAsync(int bet) => SendAsync($"2,{bet}");
    public Task HitAsync() => SendAsync("3");
    public Task StandAsync() => SendAsync("4");
    public Task SendQuizAnswerAsync(int answer) => SendAsync($"5,{answer}");
    public void Disconnect()
    {
        reader?.Dispose();
        writer?.Dispose();
        tcpClient?.Close();

        reader = null;
        writer = null;
        tcpClient = null;
    }
}
