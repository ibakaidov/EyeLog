# EyeServer

EyeServer is a local eye-tracking companion that streams gaze data and area-of-interest events over HTTPS and WebSockets. It uses the Tobii Interaction SDK to read gaze points and exposes a small API for creating per-application sessions, updating bounds, and receiving events.

## Highlights

- HTTPS API on `https://localhost:8120` (self-signed cert created automatically).
- Session model with heartbeat and TTL cleanup.
- WebSockets for gaze stream and track events scoped to a session.

## Prerequisites

1. Tobii Interaction SDK and services running.
2. Visual Studio or .NET SDK capable of building `net48`.
3. Visual C++ Redistributable (x64) for Tobii native libraries.

## Build

```powershell
dotnet build EyeServer.sln -c Release
```

## Run

```powershell
.\EyeServer\bin\x86\Release\net48\EyeServer.exe
```

Note: The solution is configured for `x86`. If your Tobii SDK requires `x64`, update the solution/platform settings accordingly.

## Quickstart

1. Create a session for your app and get `sessionId`.
2. Send heartbeat every minute.
3. Connect to WebSockets with header `X-EyeServer-Session: <sessionId>` for `wss://localhost:8120/gaze` and `wss://localhost:8120/track`.

```powershell
$body = @{
  appId = "com.acme.app"
  bounds = @(@{ x = 0; y = 0; width = 200; height = 200 })
  clickTimeoutMs = 1000
  exitTimeoutMs = 50
} | ConvertTo-Json -Depth 3

Invoke-RestMethod -Method Post -Uri https://localhost:8120/sessions -Body $body -ContentType "application/json"
```

## Docs

Full API and session documentation is in `docs/README.md`.

## Troubleshooting

- If the server fails to start, ensure port `8120` is free.
- If HTTPS is blocked, remove the generated cert from CurrentUser store and restart the app to regenerate.
- If gaze stream is empty, confirm Tobii services are running and the device is connected.

## License

MIT. See `LICENSE`.
