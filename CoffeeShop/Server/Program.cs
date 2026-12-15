using System.Net;
using System.Net.Sockets;

namespace Server;

internal class Program
{
    private const int Port = 8888;
    private static int clientCount = 0;

    static void Main()
    {
        // IPAddress.Any accepts clients from this PC and from other devices
        var server = new TcpListener(IPAddress.Any, Port);
        server.Start();
        Console.WriteLine($"Coffee Shop Server started on port {Port}.");
        Console.WriteLine("Waiting for customers...");

        while (true)
        {
            TcpClient client = server.AcceptTcpClient();
            int id = Interlocked.Increment(ref clientCount);

            // Each device gets its own thread, so many can order together
            var thread = new Thread(() => HandleClient(client, id)) { IsBackground = true };
            thread.Start();
        }
    }

    private static void HandleClient(TcpClient client, int id)
    {
        try
        {
            using (client)
            {
                Console.WriteLine($"[Device {id}] Connected from {client.Client.RemoteEndPoint}");

                using NetworkStream stream = client.GetStream();
                using var reader = new StreamReader(stream);
                using var writer = new StreamWriter(stream) { AutoFlush = true };

                var bot = new CoffeeBot(id);
                Send(writer, bot.Start());

                while (reader.ReadLine() is string message)
                {
                    Console.WriteLine($"[Device {id}] Client >> {message}");
                    Send(writer, bot.Reply(message));
                }
            }
        }
        catch (IOException)
        {
            // The client closed the connection suddenly
        }

        Console.WriteLine($"[Device {id}] Disconnected");
    }

    private static void Send(StreamWriter writer, string[] lines)
    {
        foreach (string line in lines)
            writer.WriteLine("Bot >> " + line);
    }
}
