# Sessions

EyeServer uses sessions to isolate bounds and events per application.

## Rules

- Exactly one active session per `appId`.
- Creating a new session for the same `appId` replaces the old one.
- Sessions expire after 2 minutes without heartbeat.
- A cleanup worker runs every 1 minute and closes stale sessions.

## Lifecycle

1. App sends `POST /sessions` with `appId` and initial settings.
2. App keeps the session alive with `POST /sessions/{sessionId}/heartbeat` every minute.
3. App updates bounds or timeouts with `PUT /sessions/{sessionId}` when needed.
4. If heartbeat stops for more than 2 minutes, the session is removed and WebSockets are closed.

## Replacement Behavior

When a new session is created for an existing `appId`:

- The old session is removed immediately.
- All WebSocket connections associated with the old session are closed.
