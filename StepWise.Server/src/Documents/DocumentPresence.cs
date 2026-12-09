namespace StepWise.Documents;

public record PresenceParticipant(string SessionId, string UserId, string Name);
public record PresenceRoster(long Revision, List<PresenceParticipant> Participants);
public record PresenceSelection(int Version, int Anchor, int Head);
public record PresenceUpdate(string SessionId, PresenceSelection? Selection);

public class DocumentPresence {
    private readonly object _lock = new();
    private readonly Dictionary<Guid, Dictionary<string, PresenceParticipant>> _rooms = [];
    private long _revision;

    public PresenceRoster Join(Guid docId, PresenceParticipant participant) {
        lock (_lock) {
            if (!_rooms.TryGetValue(docId, out var participants)) {
                participants = [];
                _rooms.Add(docId, participants);
            }
            participants[participant.SessionId] = participant;
            return new(++_revision, [.. participants.Values]);
        }
    }

    public bool Contains(Guid docId, string sessionId) {
        lock (_lock) {
            return _rooms.TryGetValue(docId, out var participants) && participants.ContainsKey(sessionId);
        }
    }

    public PresenceRoster? Leave(Guid docId, string sessionId) {
        lock (_lock) {
            if (!_rooms.TryGetValue(docId, out var participants) || !participants.Remove(sessionId)) return null;
            if (participants.Count == 0) _rooms.Remove(docId);
            return new(++_revision, [.. participants.Values]);
        }
    }
}
