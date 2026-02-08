# Data Contracts

## SessionCreateRequest

```json
{
  "AppId": "com.acme.app",
  "Bounds": [{ "X": 0, "Y": 0, "Width": 200, "Height": 200 }],
  "ClickTimeoutMs": 1000,
  "ExitTimeoutMs": 50
}
```

## SessionUpdateRequest

```json
{
  "Bounds": [{ "X": 10, "Y": 10, "Width": 250, "Height": 250 }],
  "ClickTimeoutMs": 1500,
  "ExitTimeoutMs": 50
}
```

All fields are optional, but at least one must be provided. If `bounds` is present it must contain at least one item.

## SessionResponse

```json
{ "SessionId": "00000000-0000-0000-0000-000000000000" }
```

## BoundDto

```json
{ "X": 0, "Y": 0, "Width": 200, "Height": 200 }
```

## GazePointDto

```json
{ "X": 123.45, "Y": 456.78, "Timestamp": 1234567890 }
```

## TrackUpdateDto

```json
{ "Uuid": "00000000-0000-0000-0000-000000000000", "Event": "enter", "Index": 0, "Timestamp": 1234567890 }
```

Event values:

`enter` when gaze enters a bound.
`exit` when gaze exits a bound.
`click` when gaze stays inside long enough to trigger a click. `Clicks` is provided.
