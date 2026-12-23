# Contracts

Wspólny język modułów Runepawn: identyfikatory, komunikaty, zdarzenia, kody błędów i interfejsy. Bez logiki gry i bez pakietów zewnętrznych. Każdy moduł odwołuje się tylko do tego projektu.

| Folder | Zawartość |
| --- | --- |
| `Common` | identyfikatory, `Error` i `Result`, wersja protokołu, adresy REST, nazwy metod huba |
| `Identity`, `Loadout`, `Matchmaking`, `Match` | komunikaty i interfejs serwerowy modułu (`Match` to GameSession) |
| `Game` | stan gry, akcje, zdarzenia, `IGameRules`, `IBotPlayer` |
| `Server` | szyna i zdarzenia serwera, `IPlayerNotifier` |
| `Client` | szyna klienta, ekrany, ustawienia, interfejsy Network |
| `Assets` | foldery i stałe nazwy modeli, efektów, ikon i dźwięków |
| `Json` | `ContractsJson`, jedyne ustawienia JSON |

## Kto co implementuje

| Interfejs | Implementuje | Używa |
| --- | --- | --- |
| `IServerEventBus`, `IPlayerNotifier` | Host | moduły serwera |
| `IIdentityService` | Identity | Host |
| `IPlayerDirectory` | Identity | GameSession |
| `ILoadoutService` | Loadout | Host, Matchmaking, GameSession |
| `IMatchmakingService` | Matchmaking | Host |
| `IGameSessionService` | GameSession | Host |
| `IGameRules` | GameRules | GameSession |
| `IBotPlayer` | Bot | GameSession |
| `IClientEventBus`, `IScreenNavigator`, `ILocalizer` | App | moduły klienta |
| `ISettingsStore` | Menu | App, moduły klienta |
| `ISessionClient`, `ILoadoutClient`, `IMatchmakingClient`, `IMatchClient` | Network | moduły klienta |
| `IScreen` | Menu, LoadoutView, MatchView | App |

## Od przycisku Graj do końca meczu

1. Klient woła `JoinQueue`. Matchmaking sprawdza zestaw i wysyła `SearchStarted`.
2. Matchmaking dobiera parę i publikuje `MatchFound`.
3. GameSession pobiera zestawy, tworzy mecz przez `IGameRules` i wysyła `MatchReady`. Przy błędzie publikuje `MatchCreationFailed`, a Matchmaking wysyła `SearchFailed`.
4. Klient woła `JoinMatch` i dostaje `MatchSnapshot`. Tak samo wraca po rozłączeniu.
5. Aktywny gracz dostaje `ActionPrompt` z numerem i listą dozwolonych akcji. Odsyła `SubmitAction` z tym numerem.
6. Obaj dostają `MatchUpdate`: zdarzenia do odtworzenia i stan po nich.
7. GameSession wysyła `MatchEnded` i publikuje `MatchCompleted`.

## Zasady dla modułów

- **JSON:** Host i Network ustawiają SignalR oraz REST przez `ContractsJson.Configure`. Nie tworzymy własnych opcji.
- **SignalR:** serwer wysyła wyłącznie `ServerEnvelope`. Bez koperty SignalR gubi pole `type`.
- **Tajność:** `GameState` nigdy nie opuszcza serwera. Gracz i bot dostają `GameView`, a zdarzenia z `OnlyVisibleToSeat` trafiają tylko do wskazanego miejsca. Zdarzenia i decyzje numerujemy osobno dla każdego gracza.
- **Nazwy:** moduł serwera to projekt i przestrzeń `Runepawn.Server.<Moduł>`, a moduł klienta to przestrzeń `Runepawn.Client.<Moduł>`. Folder w `Modules/` nazywa się tak samo jak moduł. Na tym opiera się test architektury.
- **Rejestracja:** moduł serwera udostępnia metodę `Add<Moduł>(this IServiceCollection)`, którą woła Host.

## Zmiana kontraktu

Robimy ją w osobnym pull requeście, przed zmianą w modułach. Nowy komunikat dopisz do `ContractsJsonContext` i `Samples.cs`, a klasę pochodną także do `[JsonDerivedType]`. Testy wykryją brak. Gdy starsza wersja nie zrozumie zmiany, podnieś `ProtocolVersion.Current`.

## Testy

```
dotnet test Runepawn.slnx
```

`Tests/Contracts.Tests` zapisuje i odczytuje każdy komunikat, także protokołem SignalR. `Tests/Architecture.Tests` przerywa build, gdy moduł używa innego modułu.
