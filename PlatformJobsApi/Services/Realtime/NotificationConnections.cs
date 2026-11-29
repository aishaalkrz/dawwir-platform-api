using System.Collections.Concurrent;

namespace PlatformJobsApi.Services.Realtime;

// Local transport metadata only: never store JWTs or trust a SignalR group as authorization.
public sealed class NotificationConnections
{
    public sealed record Connection(string Id, int UserId, Guid Stamp, DateTimeOffset ExpiresAt, Action Abort)
    {
        public ConcurrentDictionary<int, byte> Companies { get; } = new();
    }

    private readonly ConcurrentDictionary<string, Connection> _connections = new();
    public Connection[] Snapshot() => _connections.Values.ToArray();
    public bool TryGet(string id, out Connection connection) => _connections.TryGetValue(id, out connection!);
    public void Add(Connection connection) => _connections[connection.Id] = connection;
    public void Remove(string id) => _connections.TryRemove(id, out _);
    public void Reject(Connection connection)
    {
        Remove(connection.Id);
        connection.Abort();
    }
}
