# Network

Connects the client to the server: REST, SignalR, tokens and reconnection. It knows only `Shared/Contracts`.

## Contracts

| Contract | How Network uses it |
| --- | --- |
| `ISessionClient`, `ILoadoutClient`, `IEconomyClient`, `IProfileClient`, `IMatchmakingClient`, `IRoomClient`, `IMatchClient` | Implements |
| `IClientEventBus` | Publishes only |
| `ServerMessage` | Publishes every message from the server unchanged, under its own type |
| `ConnectionStateChanged`, `SessionExpired` | Publishes |
| `NameChanged` | Publishes after the server has accepted a new name. `CurrentPlayer` and the file already have it |
| `SearchFailed`, `MatchReady` | Also publishes them itself after a break during a search, see below |
| `ApiRoutes`, `GameHub`, `ContractsJson` | Addresses and JSON settings |

## Session

- The device id and secret are in `user://account.json`, readable only by the app. Losing the file means losing the guest account, so a damaged file is renamed to `account.json.damaged`. Tokens stay in memory.
- `CurrentPlayer` is remembered between launches until a logout. The first request then logs in by itself.
- A token is refreshed when the server rejects it, not by its expiry time, because a phone's clock can be wrong. If the refresh is refused too, Network logs in with the device secret. `SessionExpired` means that the server refused both.
- `LogoutAsync` also works offline. The account stays on the device, so the next guest login returns to it.

## Connection

The hub connection opens after the login and stays open until the logout, so a break is noticed also in the menu.

| When the connection breaks | What happens |
| --- | --- |
| Always | `Reconnecting`, then attempts after 0.5, 1, 2 and every 5 seconds, then `Connected` |
| During a match | Network calls `JoinMatch` before `Connected`, so a new `MatchSnapshot` arrives |
| The match ended in the meantime | No snapshot. After `Connected`, `GetActiveMatchAsync` returns no match |
| During a search | `SearchFailed` with `NoConnection`. After reconnecting, Network leaves the queue. If the server had already paired the player, it publishes `MatchReady` |

- A call without a reply for 10 s counts as a broken connection. With no calls, a silent break is noticed after 12 s without a ping from the Host, which pings every 5 s. The Host's interval must stay below half of that limit. The client also pings every 5 s.
- After `LeaveMatchAsync` Network no longer returns to that match. When the reply is lost, it asks the server again after reconnecting: the player is either back in the match and can leave again, or already out.
- An action is never sent again. The new snapshot has the current prompt.
- Network does not check `FirstEventNumber`. The module that plays the events does.
- Cancelling a call works until it is sent. Calls about the queue and the room wait for each other, so `LeaveQueueAsync` cannot overtake `JoinQueueAsync`.
- Network keeps nothing about a room. The server sends `RoomChanged` after every connection.

## Tests

```
dotnet test Tests/Client.Tests -p:OnlyModule=Network
```

They run the whole module against `FakeServer`, a real HTTP and SignalR server with scripted answers that can disappear and come back.
