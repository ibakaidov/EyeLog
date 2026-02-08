using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using EyeServer.Core;
using EyeServer.Models;

namespace EyeServer.Services
{
    public sealed class SessionRegistry
    {
        private readonly ConcurrentDictionary<Guid, SessionState> _sessions =
            new ConcurrentDictionary<Guid, SessionState>();
        private readonly ConcurrentDictionary<string, Guid> _appSessions =
            new ConcurrentDictionary<string, Guid>(StringComparer.Ordinal);
        private readonly SessionOptions _options;
        private readonly ISessionClock _clock;

        public SessionRegistry(SessionOptions options, ISessionClock clock)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public SessionCreateResult Create(SessionCreateRequest request)
        {
            if (request == null)
            {
                throw new ArgumentException("Session request is required.");
            }

            if (string.IsNullOrWhiteSpace(request.AppId))
            {
                throw new ArgumentException("AppId is required.");
            }

            var settings = SessionSettings.FromCreate(request);
            if (settings.Bounds.Length == 0)
            {
                throw new ArgumentException("Bounds are required.");
            }

            var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
            var sessionId = Guid.NewGuid();
            var state = new SessionState(request.AppId.Trim(), settings, nowMs);

            Guid? replaced = null;
            if (_appSessions.TryGetValue(state.AppId, out var existing))
            {
                RemoveSession(existing);
                replaced = existing;
            }

            _sessions[sessionId] = state;
            _appSessions[state.AppId] = sessionId;

            return new SessionCreateResult(sessionId, replaced);
        }

        public bool TryUpdate(Guid sessionId, SessionUpdateRequest request)
        {
            if (request == null)
            {
                return false;
            }

            if (!TryGetActiveSession(sessionId, out var current))
            {
                return false;
            }

            var settings = SessionSettings.FromUpdate(current.Settings, request);
            var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
            var next = current.WithSettings(settings, nowMs);
            _sessions[sessionId] = next;
            return true;
        }

        public bool TryHeartbeat(Guid sessionId)
        {
            if (!TryGetActiveSession(sessionId, out var session))
            {
                return false;
            }

            session.Touch(_clock.UtcNow.ToUnixTimeMilliseconds());
            return true;
        }

        public bool IsActive(Guid sessionId)
        {
            return TryGetActiveSession(sessionId, out _);
        }

        public IReadOnlyList<Guid> ExpireStale()
        {
            var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
            var expired = new List<Guid>();
            foreach (var entry in _sessions)
            {
                if (!IsExpired(entry.Value, nowMs))
                {
                    continue;
                }

                if (_sessions.TryRemove(entry.Key, out var removed))
                {
                    RemoveAppSessionIfMatches(removed.AppId, entry.Key);
                    expired.Add(entry.Key);
                }
            }

            return expired;
        }

        public IEnumerable<TrackUpdateDto> ProcessGaze(GazePointDto gaze)
        {
            var nowMs = _clock.UtcNow.ToUnixTimeMilliseconds();
            foreach (var entry in _sessions)
            {
                if (IsExpired(entry.Value, nowMs))
                {
                    continue;
                }

                foreach (var update in entry.Value.Tracker.ProcessGaze(gaze))
                {
                    update.Uuid = entry.Key;
                    yield return update;
                }
            }
        }

        private bool TryGetActiveSession(Guid sessionId, out SessionState session)
        {
            if (_sessions.TryGetValue(sessionId, out session))
            {
                if (!IsExpired(session, _clock.UtcNow.ToUnixTimeMilliseconds()))
                {
                    return true;
                }

                RemoveSession(sessionId, session);
            }

            session = null;
            return false;
        }

        private bool IsExpired(SessionState session, long nowMs)
        {
            var ageMs = nowMs - session.LastSeenMs;
            return ageMs > (long)_options.SessionTtl.TotalMilliseconds;
        }

        private void RemoveSession(Guid sessionId)
        {
            if (_sessions.TryRemove(sessionId, out var removed))
            {
                RemoveAppSessionIfMatches(removed.AppId, sessionId);
            }
        }

        private void RemoveSession(Guid sessionId, SessionState known)
        {
            _sessions.TryRemove(sessionId, out _);
            RemoveAppSessionIfMatches(known.AppId, sessionId);
        }

        private void RemoveAppSessionIfMatches(string appId, Guid sessionId)
        {
            if (_appSessions.TryGetValue(appId, out var current) && current == sessionId)
            {
                _appSessions.TryRemove(appId, out _);
            }
        }

        private sealed class SessionState
        {
            private long _lastSeenMs;

            public SessionState(string appId, SessionSettings settings, long lastSeenMs)
            {
                AppId = appId;
                Settings = settings;
                Tracker = settings.CreateTracker();
                _lastSeenMs = lastSeenMs;
            }

            public string AppId { get; }
            public SessionSettings Settings { get; }
            public BoundsTracker Tracker { get; }

            public long LastSeenMs => System.Threading.Interlocked.Read(ref _lastSeenMs);

            public void Touch(long nowMs)
            {
                System.Threading.Interlocked.Exchange(ref _lastSeenMs, nowMs);
            }

            public SessionState WithSettings(SessionSettings settings, long nowMs)
            {
                return new SessionState(AppId, settings, nowMs);
            }
        }

        private sealed class SessionSettings
        {
            public SessionSettings(Bound[] bounds, int clickTimeoutMs, int exitTimeoutMs)
            {
                Bounds = bounds ?? Array.Empty<Bound>();
                ClickTimeoutMs = clickTimeoutMs;
                ExitTimeoutMs = exitTimeoutMs;
            }

            public Bound[] Bounds { get; }
            public int ClickTimeoutMs { get; }
            public int ExitTimeoutMs { get; }

            public BoundsTracker CreateTracker()
            {
                return new BoundsTracker(Bounds, ClickTimeoutMs, ExitTimeoutMs);
            }

            public static SessionSettings FromCreate(SessionCreateRequest request)
            {
                var bounds = request.Bounds?
                    .Select(bound => new Bound(bound.X, bound.Y, bound.Width, bound.Height))
                    .ToArray() ?? Array.Empty<Bound>();

                var clickTimeout = NormalizeTimeout(request.ClickTimeoutMs, 1000);
                var exitTimeout = NormalizeTimeout(request.ExitTimeoutMs, 50);

                return new SessionSettings(bounds, clickTimeout, exitTimeout);
            }

            public static SessionSettings FromUpdate(SessionSettings current, SessionUpdateRequest request)
            {
                var bounds = current.Bounds;
                if (request.Bounds != null)
                {
                    bounds = request.Bounds
                        .Select(bound => new Bound(bound.X, bound.Y, bound.Width, bound.Height))
                        .ToArray();
                    if (bounds.Length == 0)
                    {
                        throw new ArgumentException("Bounds are required.");
                    }
                }

                var clickTimeout = NormalizeTimeout(request.ClickTimeoutMs, current.ClickTimeoutMs);
                var exitTimeout = NormalizeTimeout(request.ExitTimeoutMs, current.ExitTimeoutMs);

                return new SessionSettings(bounds, clickTimeout, exitTimeout);
            }

            private static int NormalizeTimeout(int? value, int fallback)
            {
                if (!value.HasValue)
                {
                    return fallback;
                }

                if (value.Value <= 0)
                {
                    return fallback;
                }

                return value.Value;
            }
        }
    }

    public sealed class SessionCreateResult
    {
        public SessionCreateResult(Guid sessionId, Guid? replacedSessionId)
        {
            SessionId = sessionId;
            ReplacedSessionId = replacedSessionId;
        }

        public Guid SessionId { get; }
        public Guid? ReplacedSessionId { get; }
    }
}
