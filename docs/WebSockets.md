# WebSockets

EyeServer exposes two WebSocket endpoints. Both require a session header.

## Header

`X-EyeServer-Session: <sessionId>`

If the header is missing or invalid, the server returns `400`.
If the session is not found or expired, the server returns `404`.

## Endpoints

### `wss://localhost:8120/gaze`

Streams raw gaze points as `GazePointDto`.

### `wss://localhost:8120/track`

Streams events from bounds tracking as `TrackUpdateDto`.

## Close Behavior

When a session expires or is replaced, all WebSocket connections for that session are closed with reason `Session closed`.

## Example

PowerShell does not provide a native WebSocket client. For testing, use a tool that allows custom headers. The required header is:

```
X-EyeServer-Session: <sessionId>
```
