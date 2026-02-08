# Troubleshooting

## HTTPS Certificate Issues

EyeServer creates a self-signed certificate at first run and installs it into CurrentUser certificate stores. If HTTPS requests fail:

1. Remove the old certificate from CurrentUser Personal and Root stores.
2. Restart EyeServer to regenerate.
3. Use tooling that trusts the cert or ignores verification for local testing.

## Port Conflicts

The server listens on `8120`. If it fails to start:

1. Stop the process using the port.
2. Restart EyeServer.

## No Gaze Data

- Ensure Tobii services are running.
- Confirm the device is connected.
- Check that the app is running under the expected architecture.

## Session Expiring Unexpectedly

- Ensure the client sends `POST /sessions/{sessionId}/heartbeat` every minute.
- Verify system time is accurate.
