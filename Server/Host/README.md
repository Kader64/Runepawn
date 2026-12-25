# Host

Starts the server, connects the modules and exposes them through REST and SignalR. It contains no game logic. Only the Host knows the module implementations.

## Start

Requires Docker. From the repository root:

```
docker compose up --build
```

This starts PostgreSQL and the server on port 8080 of every network interface, so a phone in the same network can connect. `http://localhost:8080/health` answers `Healthy` when the server and the database work.

The first start generates the database password and the JWT key. They stay in a Docker volume, never in the repository. `docker compose down` keeps the data, `docker compose down -v` deletes the database, the password and the key.

## Settings

| Environment variable | Meaning |
| --- | --- |
| `ConnectionStrings__Runepawn` | PostgreSQL connection, shared by all modules. Required. |
| `Jwt__SigningKey` | At least 32 random bytes in Base64. Required. |
| `Jwt__Issuer`, `Jwt__Audience` | `runepawn` by default |
| `TrustedProxy` | IP address of a proxy in front of the server. Only from it the server accepts the address of a player in `X-Forwarded-For`. Off by default. |
| `GameRules__DoubleMoves` | `false` turns off the die that counts twice late in a match. `true` by default, but `false` in `compose.yaml`. |
| `GameRules__TurnLimit` | `false` turns off the end of a match after a number of turns. `true` by default, but `false` in `compose.yaml`. |

The server does not start when a required setting is missing or the key is too short.

### Double moves and the turn limit

Both rules are **off for now** with Docker Compose, which is a temporary choice for version 0.9.1. To turn them on, create a file named `.env` next to `compose.yaml` with the lines you need:

```
DOUBLE_MOVES=true
TURN_LIMIT=true
```

Then run `docker compose up -d`, with the same `-f` files as usual when the tunnel is used. Nothing is built again and the game on phones stays the same, but matches in progress end. Set `false` or delete the file to go back. Git ignores the file.

To turn them on for everybody again, change `false` to `true` in the two lines of `compose.yaml`. The numbers of rounds are in [`Shared/Balance`](../../Shared/Balance/README.md#pace-of-a-match).

## Adding a server module

The Host finds modules by itself. A new module does not edit any file in `Server/Host`.

1. Create `Server/Modules/<Module>/Runepawn.Server.<Module>.csproj`. It references only `Runepawn.Contracts`.
2. Add a public static class in the namespace `Runepawn.Server.<Module>` with the method `Add<Module>(this IServiceCollection services)`. Register the contract implementations and event handlers there. The build fails when this method is missing.
3. Create the tests in `Tests/<Module>.Tests/Runepawn.Server.<Module>.Tests.csproj`.
4. Add both projects to `Runepawn.slnx`, inside the folder that already waits for your module. Parallel branches then do not conflict, and GitHub runs your tests.

What the Host gives a module:

- **Configuration:** inject `IConfiguration` and read the connection string `Runepawn`. Inject `IOptions<JwtSettings>` for the JWT settings, already validated.
- **Start:** a hosted service finishes `StartAsync` before the server accepts requests. Create your own database schema there. PostgreSQL is already running under Docker Compose.
- **Events:** register `IServerEventHandler<TEvent>`. Handlers of one event run one after another in a shared new scope. Publish an event under its own type, not `IServerEvent`.
- **Scopes:** each REST request and hub call has its own scope. A singleton must create a scope to use a scoped service.

The server also starts when modules are missing. It logs a warning for each missing contract, and requests that need it return `ServerUnavailable`.

## Behavior

- Every address needs a valid token except guest login, token refresh and `/health`. The hub also accepts the token in the `access_token` query parameter.
- A token is checked when a hub connection opens. A token that expires later does not interrupt a match.
- Every REST error has the `ErrorResponse` body:

| Status | Error codes |
| --- | --- |
| 400 | `InvalidRequest`, `UnsupportedVersion` |
| 401 | `Unauthorized`, `InvalidDeviceCredentials`, `InvalidRefreshToken` |
| 403 | `NotMatchParticipant` |
| 404 | `MatchNotFound`. An unknown address returns `InvalidRequest`. |
| 409 | all other codes, e.g. `LoadoutIncomplete` |
| 413 | `InvalidRequest`, for a body over 16 KB |
| 429 | `ServerUnavailable`, for more than 120 logins and refreshes a minute from one address. An IPv6 /64 network counts as one address. |
| 500 | `Unknown` |
| 503 | `ServerUnavailable` |

- The server pings each hub connection every 5 s, so a client can treat about 12 s of silence as a lost connection.
- The server closes a connection after 12 s of silence from the client. Clients must ping about every 5 s (`KeepAliveInterval`), because the SignalR default of 15 s is too slow.
- A REST request body can have at most 16 KB. SignalR limits a hub message to 32 KB by itself.
- Hub methods return errors in `HubReply`. Only a message that cannot be read as JSON ends with a SignalR exception instead.
- Calls on one hub connection run one at a time. `PlayerDisconnected` is published after the call in progress ends, and only when the player's last connection closes.

## Contracts used

| Implements | Calls |
| --- | --- |
| `IServerEventBus`, `IPlayerNotifier` | `IIdentityService`, `ILoadoutService`, `IMatchmakingService`, `IGameSessionService`, `IEconomyService` |

It also publishes `PlayerDisconnected`, reads `JwtSettings`, and uses `ApiRoutes`, `GameHub` and `ContractsJson`.

## Tests

```
dotnet test Tests/Host.Tests
```

The tests start the real server on a free port with fakes instead of modules. They need no database.
