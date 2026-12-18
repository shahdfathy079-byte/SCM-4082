
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace BookingService.Services;

public class BookingNotificationService
{
    private class ClientConnection
    {
        public WebSocket Socket { get; }
        public string? ResourceId { get; set; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);

        public ClientConnection(WebSocket socket)
        {
            Socket = socket;
        }
    }

    private readonly ConcurrentDictionary<Guid, ClientConnection> _clients = new();

    public void AddClient(Guid id, WebSocket socket)
    {
        _clients.TryAdd(id, new ClientConnection(socket));
    }

    public bool Subscribe(Guid id, string resourceId)
    {
        if (!_clients.TryGetValue(id, out var client))
            return false;

        client.ResourceId = resourceId;
        return true;
    }

    public void RemoveClient(Guid id)
    {
        // لا نتخلص من SendLock هنا لتجنب مشاكل التزامن
        _clients.TryRemove(id, out _);
    }

    public async Task SendToClientAsync(Guid id, string message)
    {
        if (!_clients.TryGetValue(id, out var client))
            return;

        await SendAsync(client, message);
    }

    public async Task BroadcastAsync(string resourceId, string message)
    {
        var tasks = _clients
            .Where(c => c.Value.ResourceId == resourceId)
            .Select(c => SendAsync(c.Value, message));

        await Task.WhenAll(tasks);
    }

    private async Task SendAsync(ClientConnection client, string message)
    {
        if (client.Socket.State != WebSocketState.Open)
            return;

        var bytes = Encoding.UTF8.GetBytes(message);

        await client.SendLock.WaitAsync();

        try
        {
            if (client.Socket.State == WebSocketState.Open)
            {
                await client.Socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
        catch
        {
            // The receive loop will remove disconnected clients.
        }
        finally
        {
            client.SendLock.Release();
        }
    }
}
