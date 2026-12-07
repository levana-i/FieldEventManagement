namespace FieldEvents.Api.Hubs;

/// <summary>In-memory, thread-safe record of active connection IDs per user.</summary>
public class PresenceTracker
{
    private readonly Dictionary<Guid, HashSet<string>> _connections = [];
    private readonly Lock _lock = new();

    /// <summary>Returns true if the user was offline before this connection.</summary>
    public bool Connected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var ids))
                _connections[userId] = ids = [];

            var wasOffline = ids.Count == 0;
            return ids.Add(connectionId) && wasOffline;
        }
    }

    /// <summary>Returns true if this was the user's last active connection.</summary>
    public bool Disconnected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var ids) || !ids.Remove(connectionId))
                return false;

            if (ids.Count > 0)
                return false;

            _connections.Remove(userId);
            return true;
        }
    }
}
