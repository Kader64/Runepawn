# GameSession

Runs a match from `MatchFound` to the saved result: whose decision it is, dice rolls, turn time, inactivity, returning players, and what each player may see. The rules are in GameRules and the choices of an absent player in Bot, both behind contract interfaces.

## Behavior

- **Creating:** fetches the names and loadouts, draws who starts and sends `MatchReady`. Every failure ends with `MatchCreationFailed`, because Matchmaking holds the players until then.
- **Bots:** `MatchFound` says how many bots play. They take the seats after the players, get a random loadout from Loadout and are named `Bot`, or `Bot 1` to `Bot 3`. Nobody waits for them to join, they get no messages, and `MatchCompleted` does not list them.
- **Start:** the first turn begins when all players have joined, or 10 s after the match was created. Until then a snapshot has no prompt and `LastEventNumber` 0. `GameStarted` then arrives in the first `MatchUpdate`. The first turn is 4 s longer, because the client first shows the players and who starts.
- **Decisions:** the active player gets a numbered prompt. Only decisions the player was asked for have a number, so the bot's do not. A repeated number is not run twice.
- **Turn time:** 15 s for every decision: each accepted action of the player starts it again. When it runs out, the server rolls, moves the most advanced pawn that can move and ends the turn. If the server rolls an extra roll for the player, the player gets it with new time.
- **Inactivity:** a turn without any action by the player brings an `InactivityWarning`. After 30 s the bot takes the seat. `JoinMatch`, `ConfirmPresence` or an accepted action cancels the warning and takes the seat back until the time to return passes. The return button also counts as an action in the turn in progress.
- **Taking control back:** all players get `SeatControlChanged`. If it is the returning player's turn, they get new turn time and a `MatchSnapshot` with the prompt.
- **Time to return:** 2 minutes from the moment the bot takes over (`MatchTiming.Return`), counted anew for every absence. `SeatControlChanged` and the snapshot say how much is left. Then the player is taken out as if they had called `LeaveMatch`, and the others get `SeatControlChanged` without a time. The player gets no message, so the client asks for the active match. A player whose last pawn the bot brought home has nothing more to miss.
- **Leaving:** `LeaveMatch` takes the player out for good: no more messages, no return, and they can search again. The bot plays on for them. The match ends as `PlayersLeft` when at most one player who has not left still has pawns to bring home, unless that player is the last one, see below. Players who left with all pawns home keep their result. A match against bots ends when the player leaves.
- **Last player:** when everybody else has left after the start and nobody who stayed has finished, the only player left has won and may play on against the bots. The match ends as `PlayersLeft`, with a win and without a penalty, when they call `LeaveMatch` or let an inactivity warning run out, and also when a bot or the turn limit ends it. The client knows about it from the seats: every other player has `Controller` Bot and no time to return. When the player left alone is away, the match ends at once.
- **Announcing a leave:** `PlayerLeftMatch` is published before the reply to `LeaveMatch`, so the penalty already counts in the next search. It is also published for players whose seat the bot still holds when the match is played to the end. Coming back before that prevents it.
- **Disconnection:** has no effect of its own. The turn time, the inactivity rules and the time to return cover it.
- **Hidden events:** no rule hides an event now. If one does, the others get no message at all when nothing in it is visible to them, and event numbers are counted for each player separately.
- **Turn limit:** when the rules end the match after its last round, the reason is `RoundLimit`, and the rules place those who still had pawns on the way.
- **Places:** first those who brought their pawns home, then those who stayed, then those who left earlier, the first of them last. The last ones stay last also when the bot brings their pawns home. A player who has finished has no more turns, so they get no warning.
- **End:** players get `MatchEnded`, then the result is saved, then `MatchCompleted` is published with the places and with those who forfeited and get no reward: they left before bringing their pawns home, or the bot was playing for them at the end, also when it won or when the others left. If saving fails or takes over 5 s, the result goes to the log and the players are released anyway.
- **Results:** `MatchCompleted` also has the mode, the rounds, and for each player the loadout and the pawns captured, lost and brought home. Counting stops when the player leaves for good, so what the bot does later is not theirs.
- **Archive:** `IMatchArchive` gives the saved matches, which have only the players, places and times.
- **Errors:** an exception in the rules ends the match as `Aborted`, without a winner. When the bot fails, the server plays as for a player whose time ran out.

Matches in progress are kept in memory. A server restart ends them without a result, and `JoinMatch` then returns `MatchNotFound`. A finished match returns `MatchAlreadyEnded` to its players.

## Structure

| File | Contents |
| --- | --- |
| `MatchFlow`, `Seat` | the course of one match, without a clock, network or threads |
| `LiveMatch` | runs a `MatchFlow` in real time: one call at a time, timer, sending |
| `LiveMatches` | all matches in progress, and saving the finished ones |
| `MatchCreator` | handles `MatchFound` |
| `MatchResults` | the `game_session` database schema |
| `MatchTiming` | all times |

## Contracts used

| Implements | Calls | Publishes | Handles |
| --- | --- | --- | --- |
| `IGameSessionService`, `IMatchArchive` | `IGameRules`, `IBotPlayer`, `ILoadoutService`, `IPlayerDirectory`, `IPlayerNotifier`, `IServerEventBus` | `MatchCreationFailed`, `PlayerLeftMatch`, `MatchCompleted` | `MatchFound` |

It sends `MatchReady`, `MatchSnapshot`, `MatchUpdate`, `InactivityWarning`, `SeatControlChanged` and `MatchEnded`.

## Tests

```
dotnet test Tests/GameSession.Tests
dotnet test Tests/GameSession.Matches.Tests
```

`GameSession.Tests` uses fakes for other modules and a clock moved by the test. `GameSession.Matches.Tests` plays whole matches on the real server with all modules: two clients over SignalR, one of which keeps losing the connection, four players of whom one leaves, a player against bots, and a match abandoned to the bots.

Both need PostgreSQL. They start it in Docker, or use the server from `RUNEPAWN_TEST_POSTGRES`.
