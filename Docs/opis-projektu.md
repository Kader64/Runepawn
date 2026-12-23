# Runepawn: opis projektu i wymagania modułów

Stan na 23 grudnia 2026. Dokument do edycji: https://claude.ai/artifact/RySLg6rFnkMzT9gLnQhEKh

## Cel i zakres MVP

Runepawn to mobilna gra wieloosobowa na Androida (później iOS), która łączy zasady Ludo ze strategią. Każdy pionek ma własną umiejętność, a gracz przed meczem układa zestaw: 4 pionki i dowódcę. Umiejętności i decyzje mają ważyć więcej niż sam rzut kostką.

**W MVP:**

- ekran ładowania i logowanie jako gość,
- ekran główny z przyciskiem Graj, w stylu nawigacji Clash Royale: dolny pasek i zakładki przesuwane palcem,
- loadout: przeglądanie i wybór pionków oraz dowódcy,
- matchmaking z możliwością anulowania,
- mecz 1v1 online z powrotem do gry po rozłączeniu,
- prosty bot, który zastępuje nieaktywnego gracza,
- ustawienia: głośność, język (polski, angielski), wylogowanie.

**Po MVP:** sklep i waluty, logowanie Google i e-mail, ranking Fame, pełny profil, kolejne tryby, modyfikatory meczu, pozostałe pionki i dowódcy, powiadomienia, iOS.

**Styl:** kolorowe fantasy 3D, ekran pionowy, kamera pod kątem. Postacie, ikony, układ i kolory są własne. Nie wolno kopiować zasobów ani wyglądu Clash Royale.

## Słownik

| Pojęcie | Nazwa w kodzie | Znaczenie |
| --- | --- | --- |
| Baza startowa | `StartBase` | Miejsce pionków poza planszą |
| Pole startowe | `StartTile` | Pole, na które pionek wychodzi z bazy startowej |
| Trasa | `Track` | 52 wspólne pola planszy |
| Ścieżka końcowa | `HomeLane` | Pola tylko dla jednego gracza, przed metą |
| Baza końcowa | `Home` | Meta pionka |
| Zbicie | `Capture` | Pionek wraca do bazy startowej |
| Zestaw | `Loadout` | 4 pionki i dowódca |
| Dowódca | `Commander` | Efekt dla całego gracza |

## Zasady gry 1v1

Wygrywa gracz, który pierwszy wprowadzi wszystkie 4 pionki do bazy końcowej.

### Plansza

- Klasyczny krzyż: 52 pola trasy o indeksach 0–51, ruch zgodnie z ruchem wskazówek zegara.
- W 1v1 pola startowe to 0 i 26, czyli gracze stoją naprzeciwko siebie.
- Pionek przechodzi 51 pól trasy, licząc pole startowe, potem 5 pól ścieżki końcowej i wchodzi do bazy końcowej.
- Do bazy końcowej trzeba trafić dokładnym rzutem. Ruch, który przekracza metę, jest niedozwolony.

### Przebieg tury

1. Serwer losuje, kto zaczyna. Potem gracze grają na zmianę.
2. Przed rzutem gracz może użyć umiejętności. `ACTIVE_TURN` kończy turę, `ACTIVE` jej nie zużywa.
3. Gracz rzuca kostką (1–6) i wybiera pionek do ruchu.
4. Wyjście z bazy startowej wymaga 6. Po wyjściu gracz dostaje dodatkowy rzut. Szóstka użyta do zwykłego ruchu go nie daje.
5. Pionek, który właśnie wyszedł, nie może użyć umiejętności do końca tury.
6. Po ruchu gracz może jeszcze użyć umiejętności `ACTIVE`, a potem kończy turę.
7. Gdy gracz nie ma żadnej możliwej akcji, tura przechodzi dalej automatycznie.

### Bicie

- Pionek, który kończy ruch na polu przeciwnika, zbija wszystkie jego pionki na tym polu.
- Na polu startowym bije tylko pionek, który właśnie wychodzi na nie z bazy startowej. Każdy inny pionek staje tam obok przeciwnika bez bicia.
- W 1v1 ta ochrona dotyczy pól 0 i 26.
- Na ścieżce końcowej i w bazie końcowej nie ma bicia.
- Własne pionki mogą stać na jednym polu. Nie tworzą blokady i można je przeskakiwać.
- Zbity pionek traci aktywne efekty. Zużyte użycia umiejętności nie wracają.

### Czas i brak aktywności

- Tura trwa 20 s. Dodatkowy rzut odnawia ten czas.
- Po upływie czasu serwer sam rzuca i rusza najdalszym możliwym pionkiem.
- Po turze bez żadnej akcji gracz widzi ostrzeżenie z przyciskiem powrotu i odliczaniem 30 s. Gra w tym czasie toczy się dalej.
- Po 30 s sterowanie przejmuje bot, a przeciwnik dostaje informację.
- Gracz może wrócić i odzyskać kontrolę do końca meczu.

### Czas trwania efektów

Efekt liczy się w turach właściciela pionka, na którym działa. Licznik zmniejsza się na końcu jego tury.

## Pionki i dowódca w MVP

MVP ma 6 pionków i jednego dowódcę. Kolumna „Doprecyzowanie” uzupełnia oryginalne opisy umiejętności.

| Pionek | Umiejętność | Typ | Użycia | Działanie | Doprecyzowanie |
| --- | --- | --- | --- | --- | --- |
| Wolf | Scent | PASSIVE | bez limitu | +1 do ruchu, gdy najbliższy pionek przed nim jest wrogi | Linia wzroku bez limitu odległości, na całą trasę przed nim |
| Jester | Fool’s Immunity | PASSIVE | bez limitu | Odporny na negatywne efekty, sam nie zbija | Zwykłe bicie na niego działa; na polu wroga staje obok |
| Wizard | Teleport | ACTIVE_TURN | 2 | Zamienia się miejscem z własnym pionkiem | Oba pionki muszą być na trasie |
| Poisoner | Toxic Shot | ACTIVE | 1 | Zatruwa wrogi pionek; po 6 turach zostaje on zbity | Cel musi być na trasie. Po wyrzuceniu 6 właściciel może wyleczyć pionek zamiast ruszyć i kończy turę. Wejście na ścieżkę końcową usuwa truciznę |
| Trapper | Place trap | ACTIVE | 3 | Stawia ukrytą pułapkę na swoim polu; wróg, który na nie wejdzie, zostaje zbity, a Trapper odzyskuje użycie | Działa, gdy wróg kończy ruch na polu. Nie wolno jej stawiać na polu startowym. Znika, gdy Trapper zostanie zbity lub wejdzie do bazy |
| Assassin | Backstab | ACTIVE | 1 | Gdy Assassin jest w linii wzroku wroga do 3 pól, może teleportować się na pole tuż za nim | Liczy się linia wzroku wroga, a nie Assassina. Pole 1 za wrogiem musi być wolne, inaczej umiejętności nie da się użyć. Nie zużywa tury. Sam teleport nie zbija |

**Zasady wspólne:** pasywne umiejętności działają tylko na trasie. Umiejętności pionków w bazach są nieaktywne. Linia wzroku biegnie trasą do przodu od pionka, który patrzy, i kończy się na pierwszym pionku w zasięgu. Pionek stojący pomiędzy zasłania dalsze.

**Dowódca (nazwa robocza: Oracle):** raz na mecz pozwala powtórzyć rzut kostką, zanim gracz wybierze ruch. Drugi wynik jest ostateczny.

**Po MVP:** Inferno, Soul Collector, Chivalry, Famine, Siren oraz typy Special i Reaction.

## Architektura i zasady modułów

Moduły znają tylko wspólne kontrakty, nigdy siebie nawzajem. O rzutach, zasadach i wyniku decyduje wyłącznie serwer, a klient wysyła zamiary i pokazuje zdarzenia.

**Technologie:** Godot 4.8 z C# (bez GDScript), ASP.NET Core na .NET 10, SignalR w meczu i matchmakingu, REST poza meczem, PostgreSQL, Blender.

```
Client/     projekt Godot: App/ oraz Modules/<Nazwa>/
Server/     Host/ oraz Modules/<Nazwa>/ (osobny projekt na moduł)
Shared/     Contracts/ (interfejsy, DTO, zdarzenia, identyfikatory)
Assets/     źródła .blend i eksporty .glb
Tests/      testy modułów, architektury i całego przepływu
Docs/       opis projektu i wymagania
```

### Zasady niezależności

1. Moduł odwołuje się tylko do `Shared/Contracts` i bibliotek zewnętrznych.
2. Prośba o wynik idzie przez interfejs z kontraktów, a informacja o fakcie przez zdarzenie.
3. Tylko `Server/Host` i `Client/App` znają implementacje i je łączą.
4. `Contracts` nie zawiera logiki. Zmienia się go w osobnym pull requeście, przed zmianą w modułach.
5. Każdy moduł ma własny schemat w bazie. Nie czyta tabel innego modułu i nie ma do nich kluczy obcych.
6. Moduł da się zbudować i przetestować sam, z atrapami zamiast innych modułów.
7. Test architektury przerywa build, gdy moduł odwołuje się do innego modułu.

### Bezpieczeństwo rozgrywki

- Serwer sprawdza każdą akcję i odrzuca niedozwolone.
- Stan wysyłany do gracza nie zawiera ukrytych pułapek przeciwnika.
- Silnik zasad jest deterministyczny: rzuty dostaje z zewnątrz, więc mecz można odtworzyć w teście.
- Akcje mają numer kolejny, żeby powtórzona wiadomość nie wykonała się dwa razy.

### Git

- `main` to produkcja, `develop` to stabilna wersja rozwojowa.
- Każdy moduł powstaje na `features/<moduł>` i trafia do `develop` przez pull request.
- Do `develop` zatwierdza Kader.

## Wymagania modułów

MVP dzieli się na 15 modułów. Najpierw powstają Contracts oraz szkielety Host i App, bo reszta od nich zależy. Potem pozostałe moduły mogą powstawać równolegle.

Każdy moduł jest gotowy, gdy: buduje się bez innych modułów, jego testy przechodzą, test architektury przechodzi, a krótki README opisuje użyte kontrakty.

### Fundament

**1. Contracts** (`features/contracts`)

- Identyfikatory, DTO, zdarzenia, kody błędów i interfejsy wszystkich modułów.
- Komunikaty REST i SignalR z numerem wersji.
- Gotowe, gdy każdy komunikat przechodzi test zapisu i odczytu JSON.

**2. Host** (`features/server-host`)

- Uruchamia serwer, łączy moduły, wystawia REST i SignalR, sprawdza JWT.
- Docker Compose z PostgreSQL, logi i adres `/health`.
- Gotowe, gdy serwer startuje jedną komendą, a żądanie bez tokenu jest odrzucane.

**3. App** (`features/client-app`)

- Uruchamia klienta, łączy moduły, przełącza ekrany, dostarcza szynę zdarzeń, wspólny motyw UI i teksty PL/EN.
- Pierwszy krok to próbny eksport na Androida z połączeniem SignalR, żeby wcześnie wykryć problemy.
- Gotowe, gdy APK łączy się z serwerem na prawdziwym telefonie.

### Serwer

**4. Identity** (`features/identity`)

- Tworzy konto gościa, wydaje i odświeża JWT, wylogowuje.
- Sekret urządzenia trzymany jest w bazie tylko jako skrót.
- Gotowe, gdy gość po ponownym uruchomieniu wraca na to samo konto, a wygasły token nie działa.

**5. Loadout** (`features/loadout`)

- Katalog pionków i dowódców, posiadane elementy, zapis zestawu.
- Nowy gracz dostaje całą zawartość MVP i gotowy zestaw. Zestaw musi mieć 4 różne pionki i dowódcę.
- Gotowe, gdy niepełny zestaw albo zestaw z nieposiadanym pionkiem jest odrzucany.

**6. Matchmaking** (`features/matchmaking`)

- Kolejka 1v1 według czasu zgłoszenia. Szukanie trwa do znalezienia przeciwnika, anulowania przez gracza albo błędu, o którym gracz dostaje komunikat.
- Po dobraniu pary publikuje zdarzenie `MatchFound`.
- Gotowe, gdy gracz nie trafia do dwóch meczów naraz, a rozłączenie usuwa go z kolejki.

**7. GameRules** (`features/game-rules`)

- Czysty silnik zasad: stan i akcja na wejściu, nowy stan i zdarzenia na wyjściu. Bez sieci, bazy i zegara.
- Zwraca listę dozwolonych akcji. Każda umiejętność to osobna klasa.
- Gotowe, gdy testy pokrywają każdą zasadę i umiejętność, a 10 000 losowych meczów kończy się bez błędnego stanu.

**8. GameSession** (`features/game-session`)

- Prowadzi mecz: kolejność akcji, rzuty, czas tury, brak aktywności, powrót do gry, zapis wyniku.
- Wysyła każdemu graczowi tylko to, co może widzieć. Zasady i bota wywołuje przez interfejsy.
- Gotowe, gdy pełny mecz dwóch testowych klientów kończy się wynikiem, także po rozłączeniu i powrocie.

**9. Bot** (`features/bot`)

- Wybiera jedną z dozwolonych akcji według wag: meta, bicie, ucieczka, wyjście, postęp. Podobne oceny rozstrzyga losowo.
- Widzi tylko to, co widziałby gracz.
- Gotowe, gdy zawsze zwraca dozwoloną akcję i w 1000 meczów wygrywa częściej niż gracz losowy.

### Klient

**10. Network** (`features/client-network`)

- Klient REST i SignalR, dołączanie tokenu, ponawianie połączenia, zamiana wiadomości na zdarzenia.
- Gotowe, gdy po utracie sieci sam wraca do meczu i pobiera aktualny stan.

**11. Menu** (`features/client-menu`)

- Ładowanie z paskiem postępu, wejście jako gość, ekran główny, dolny pasek, wyszukiwanie z licznikiem czasu i anulowaniem (po 60 s informacja, że szukanie trwa dłużej niż zwykle), ustawienia i dźwięk.
- Gotowe, gdy cała ścieżka od startu do znalezienia meczu działa na atrapach, także przy błędzie serwera.

**12. LoadoutView** (`features/client-loadout`)

- Siatka pionków i dowódców, filtr według typu umiejętności, szczegóły, składanie zestawu.
- Gotowe, gdy nie da się zapisać niepełnego zestawu, a układ działa na ekranach 16:9 i 20:9.

**13. MatchView** (`features/client-match`)

- Plansza 3D, baner graczy, losowanie kolejności, kostka, podświetlenie dozwolonych ruchów, przyciski umiejętności, zegar, ostrzeżenie o nieaktywności, wynik.
- Odtwarza zdarzenia serwera po kolei i nie liczy zasad samodzielnie.
- Gotowe, gdy nagrany mecz odtwarza się poprawnie bez serwera.

### Zasoby

**14. Models** (`features/assets-models`)

- Jedna podstawa pionka na zestaw i 6 wymiennych głów z tym samym punktem mocowania. Do tego plansza, kostka i dowódca.
- Pliki `.blend` i `.glb`, kolor gracza zmieniany materiałem.
- Gotowe, gdy każda głowa pasuje do podstawy bez poprawek i jest rozpoznawalna w widoku z gry.

**15. Effects** (`features/assets-effects`)

- Efekty ruchu, zbicia, wyjścia, wejścia do bazy końcowej i 6 umiejętności oraz ikony i dźwięki.
- Gotowe, gdy każdy efekt działa jako osobna scena i ma stałą nazwę z kontraktów.

## Ustalenia organizacyjne

- Nazwa Runepawn jest robocza do czasu sprawdzenia przed wydaniem. Repo i folder nadal nazywają się Ludo.
- Zestaw ma 4 różne pionki, bez powtórzeń.
- W MVP nowy gracz ma odblokowane wszystkie pionki i dowódcę.
- Serwer działa na początku w Dockerze na komputerze Kadera. Docelowy hosting wybierzemy później.
