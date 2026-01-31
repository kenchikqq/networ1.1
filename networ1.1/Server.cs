using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace networ1._1;

public static class Server
{
    private const int Port = 8080;
    private static readonly ConcurrentDictionary<Stream, object> Clients = new();

    public static void Run()
    {
        TcpListener listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();

        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            NetworkStream stream = client.GetStream();
            Clients.TryAdd(stream, null!);

            var thread = new Thread(() => HandleClient(stream))
            {
                IsBackground = true
            };
            thread.Start();
        }
    }

    private static void HandleClient(Stream stream)
    {
        try
        {
            while (true)
            {
                string? msg = MessageHelper.ReceiveMessage(stream);
                if (msg == null) break;

                foreach (var s in Clients.Keys.ToList())
                {
                    if (s == stream) continue;
                    try
                    {
                        MessageHelper.SendMessage(s, msg);
                    }
                    catch { Clients.TryRemove(s, out _); }
                }
            }
        }
        catch { }
        finally
        {
            Clients.TryRemove(stream, out _);
            stream.Close();
        }
    }
}
