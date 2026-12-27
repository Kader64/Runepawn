# Identity

Creates guest accounts, keeps the names of players, issues and refreshes tokens, and logs players out. Google and email login come after the MVP.

## Behavior

- **Guest login:** an unknown `DeviceId` creates an account named `Guest` and six random digits. A known one requires the same secret, otherwise the answer is `InvalidDeviceCredentials`. Names are not unique.
- **Name:** the player can change it for free, for the first time at once and then once in 24 hours, otherwise the answer is `NameChangeBlocked`. It has 3 to 14 Latin or Polish letters, digits and single spaces inside, otherwise the answer is `InvalidName`. There is no filter of offensive names yet. A match in progress keeps the old name.
- **Limit of new accounts:** all players together can create 100 in an hour. After that a new device gets `ServerUnavailable`, and devices with an account still log in.
- **Access token:** a JWT valid for 15 minutes. The Host checks it without asking this module, so it works until it expires, even after a logout.
- **Refresh token:** valid for 30 days and only once. Using it again ends that login, because the token may have been stolen.
- **Logout:** ends one login. Repeating it is not an error. The account stays, and the device can log in to it again.
- **Secrets:** the database holds only SHA-256 hashes of device secrets and refresh tokens. Both are long random values, so they do not need a slow password hash. Passwords will need one.

A client that gets `InvalidRefreshToken`, for example because it lost the previous answer, logs in as a guest again and returns to the same account.

## Database

The module owns the schema `identity` and creates it at start: `players`, `guest_devices` (ways to log in) and `sessions` (one row per login).

## Contracts used

| Implements | Calls | Publishes |
| --- | --- | --- |
| `IIdentityService`, `IPlayerDirectory` | `IServerEventBus` | `PlayerRegistered` |

It also reads `JwtSettings` and the connection string `Runepawn`.

`PlayerRegistered` is published at least once. When the server stops before its handlers finish, the next login publishes it again, so handlers must be safe to repeat.

## Tests

```
dotnet test Tests/Identity.Tests
```

The tests need Docker, which starts a temporary PostgreSQL. To use an existing server instead, set `RUNEPAWN_TEST_POSTGRES` to its connection string. The tests create their own database there and delete it afterwards.
