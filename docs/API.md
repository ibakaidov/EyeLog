# API

Base URL: `https://localhost:8120`

The server uses a self-signed certificate created on first run and installed into the CurrentUser store. For local tools, you may need to disable certificate verification or trust the cert.

## Endpoints

### `GET /health`

Returns a simple health object.

Response `200`:
```json
{ "Status": "ok", "Version": "1.1.1.0" }
```

### `POST /sessions`

Create a session for an application and set bounds/timeouts.

Request body: `SessionCreateRequest`

Response `201`:
```json
{ "SessionId": "00000000-0000-0000-0000-000000000000" }
```

Errors:
`400` invalid JSON or missing `appId` or bounds.

### `PUT /sessions/{sessionId}`

Update session settings.

Request body: `SessionUpdateRequest`

Response `204` on success.

Errors:
`400` invalid JSON or sessionId format.
`404` session not found or expired.

### `POST /sessions/{sessionId}/heartbeat`

Refresh session TTL. Call every minute.

Response `204` on success.

Errors:
`400` invalid sessionId format.
`404` session not found or expired.

## Status Codes

`200` OK
`201` Created
`204` No Content
`400` Bad Request
`404` Not Found
`405` Method Not Allowed

## Examples

Create session:
```powershell
$body = @{
  appId = "com.acme.app"
  bounds = @(@{ x = 0; y = 0; width = 200; height = 200 })
  clickTimeoutMs = 1000
  exitTimeoutMs = 50
} | ConvertTo-Json -Depth 3

Invoke-RestMethod -Method Post -Uri https://localhost:8120/sessions -Body $body -ContentType "application/json"
```

Heartbeat:
```powershell
Invoke-RestMethod -Method Post -Uri https://localhost:8120/sessions/<sessionId>/heartbeat
```

Update settings:
```powershell
$body = @{
  bounds = @(@{ x = 10; y = 10; width = 250; height = 250 })
  clickTimeoutMs = 1500
} | ConvertTo-Json -Depth 3

Invoke-RestMethod -Method Put -Uri https://localhost:8120/sessions/<sessionId> -Body $body -ContentType "application/json"
```
