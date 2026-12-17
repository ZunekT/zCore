# Panele ADMIN / DEV / VIP + system rang — projekt

Status: **projekt, bez kodu**. Ustalenia z rozmowy z właścicielem (grudzień 2026).

## Ustalone decyzje

- Panele to nowe zakładki istniejącego menu zCore (lobby + K w rundzie): **ADMIN**, **DEV**, **VIP**.
- Wejście do panelu przez **ekran blokady + „FaceID”**. Uprawnienia sprawdzane **raz, przy logowaniu**; potem panel ma tylko dozwolone przyciski i akcje nie sprawdzają uprawnień przy każdym kliku (klik rozstrzyga serwer — gracz nie kliknie przycisku, którego serwer nie narysował).
- **config_remoteadmin wyrzucony całkiem** — rangi, kolory, badge i dostęp do RA trzyma zCore (do potwierdzenia w dekompilacji, patrz „Do sprawdzenia”).
- Rangi **nadawane graczom w grze**; uprawnienia rang też edytowane w grze.
- **Pełne SteamID** w panelu admina (cele moderacyjne).
- **Jeden serwer na start**, baza od razu pod kilka serwerów.
- Zakładka **VIP widoczna dla wszystkich** jako wystawa (dla nie-VIP: kłódki + darmowa klasa tygodnia).
- Docelowo **~30 klas specjalnych**, wdrażane partiami po 5–6. Otwarte: czy też warianty SCP.

## Wspólne zasady

- Wszystkie akcje administracyjne lądują w **audycie** (kto, komu, co, kiedy, powód, przed/po) — rozszerzenie istniejącego `.zc audyt`.
- Akcje nieodwracalne (ban, wipe profilu, restart, odebranie rangi) — **potwierdzenie drugim kliknięciem w 3 s** (przycisk czerwony + odliczanie).
- Wpisywanie tekstu: gotowe powody z configu + pole tekstowe SSS (Server-specific) na własny powód.

## Logowanie „FaceID”

1. **Ekran blokady**: ciemne tło z rozmyciem, logo zCore, zegar u góry, napis „ZABLOKOWANE”.
2. **Ładowanie**: shimmer na kafelkach panelu za blokadą.
3. **Przycisk FaceID**: ikona twarzy w narożnikach → zwężenie, linia skanu, pulsujące narożniki (~0,8 s). W tym czasie serwer czyta rangę i buduje listę uprawnień.
4. **Sukces**: ✓ ze sprężynką, u góry rozwija się **Dynamic Island**: „Zalogowano · <ranga> · <nick>” w kolorze rangi; po 2 s zwija się, blokada odjeżdża w górę.
   **Odmowa**: shake ikony, czerwona pigułka „Brak dostępu”, powrót blokady.
5. **Sesja**: raz na rundę; ponowne otwarcie menu = od razu odblokowane. Koniec sesji: koniec rundy, wyjście z serwera, **odebranie rangi (natychmiast — pigułka „Sesja zakończona”)**.
6. DEV: opcjonalnie PIN (0–9) po FaceID, na wypadek przejętego konta Steam — do decyzji.

## System rang i uprawnień

### Model
- **Uprawnienie (węzeł)**: `zcore.admin.ban`, `zcore.dev.reload`, `zcore.vip.class`…, wildcard `zcore.admin.*`, negacja `-zcore.admin.ban`.
- **Ranga**: nazwa, kolor, tag/badge, **waga** (np. Właściciel 100, Head Admin 80, Admin 60, Moderator 40, Sponsor 20, VIP 10, Gracz 0), węzły, dziedziczenie, dostęp do RA.
- **Przypisanie**: gracz ↔ ranga, stałe lub **czasowe** (7/30 dni, do końca sezonu), kto nadał, kiedy, powód. Kilka rang naraz = suma uprawnień + najwyższa waga.
- **Wyjątki per gracz**: dodatkowy węzeł albo zakaz bez tworzenia rangi.

### Zasada wagi
- Nie edytujesz / banujesz / degradujesz kogoś z wagą ≥ twojej.
- Nie nadajesz rangi ≥ twojej.
- Nie dajesz węzła, którego sam nie masz.

### Zabezpieczenie
- **SteamID właścicieli w configu** — zawsze mają wszystko, niezależnie od bazy.
- Komenda konsoli serwera `zc perms reset <steamid>`.

### Nadawanie rangi (karta gracza → „Ranga”)
- Lista tylko niższych rang, czas, powód z gotowych („rekrutacja”, „zakup VIP”, „awans”, „okres próbny”).
- Efekt od razu (badge, kolor, uprawnienia) bez rejoina + powiadomienie dla gracza.
- Odebranie / degradacja / przedłużenie w tym samym miejscu (odebranie z potwierdzeniem).
- Ranga czasowa sama spada; dzień wcześniej informacja „wygasa jutro”.
- **Okres próbny** (np. „Moderator (próba)” 14 dni) → przypomnienie w ADMIN „zatwierdź / odrzuć”.

### Edycja uprawnień (ekran RANGI, węzeł `zcore.perms.edit`)
- Lewa kolumna: rangi (kolor, waga, liczba członków). Środek: drzewo uprawnień w kategoriach (Moderacja, Ban, Runda, Ekonomia, Dev, VIP) z przełącznikami i polskimi opisami; odziedziczone przygaszone („z: Moderator”). Prawa: członkowie, wygaśnięcia, Przedłuż/Odbierz.
- Tworzenie rangi: nazwa, kolor, tag, waga, dziedziczy po + **szablony** (Pomocnik, Moderator, Admin, VIP, Sponsor).
- Podgląd wynikowych uprawnień gracza z informacją, skąd każde pochodzi.

## ADMIN

### Lista graczy
- Kafelki: nick (mały), rola w kolorze drużyny, ranga, ping, czas na serwerze.
- Ikony ostrzegawcze: świeże konto, wcześniejsze bany, teamkille w rundzie, zgłoszenia.
- Sortowanie (drużyna, ping, zgłoszenia, ranga), filtry (żywi, spectatorzy, podejrzani).

### Karta gracza
- Nick, **pełne SteamID** (kopiuj), ranga, poziom/prestiż, saldo, czas gry.
- Historia kar (bany, kicki, ostrzeżenia, muty — powód, admin, data).
- Statystyki rundy: zabójstwa, teamkille, obrażenia sojusznikom, ucieczki.
- Notatki adminów (niewidoczne dla gracza).
- Akcje: ostrzeżenie (3 → auto-kick, konfigurowalne), mute / mute interkomu, kick, ban (1h/1d/7d/30d/perm — perm osobny węzeł), zmiana roli (siatka ról, w miejscu / na spawnie), teleport do/do mnie/do pokoju z minimapy, heal/godmode/noclip (oznaczone w audycie), daj przedmiot (siatka z kategoriami), ekonomia (wrapper na `.zc dodaj/usun/ustaw/xp/przywroc`), spectate, freeze, ranga.

### Runda
- Czas, żywi po drużynach, następny respawn, warhead, dekontaminacja.
- Blokada rundy / lobby, wymuszony respawn MTF/CI, restart rundy (potwierdzenie), CASSIE / broadcast z szablonów, event (`.zc event`).
- Minimapa admina: zawsze tier 5, wszyscy gracze, klik w kropkę = karta gracza.

### Zgłoszenia
- Gracz: przycisk „Zgłoś” w swoim menu → gracz + gotowy powód.
- Admini: `Ui.Notify` + licznik na zakładce. Kolejka: „Biorę” (widać kto przejął), „Teleport do”, „Zamknij: zasadne / niezasadne”. Wiele zgłoszeń na jednego gracza = wyższy priorytet.
- Opcjonalnie webhook Discord, gdy brak adminów online.

### Audyt
- Oś czasu akcji ekipy z filtrami (admin, gracz, typ).

### Tryb służby
- NA SŁUŻBIE / POZA SŁUŻBĄ: poza służbą bez badge i bez akcji `admin.cheat`, reporty wyciszone.
- Licznik godzin na służbie w statystykach ekipy.

## DEV

### Dashboard
- TPS / tickrate + sparkline 5 min.
- Czas klatki (średni, najgorszy) i koszt naszych pętli: menu, minimapa, HUD GPS, hinty (liczniki Stopwatch w kodzie).
- GC heap, uptime, gracze / limit, wersje (gra, Exiled, zCore + hash commita).
- Baza: kolejka `ProfileQueue`, czas ostatniego zapisu, błędy zapisu (czerwona lampka).

### Przełączniki modułów zCore
- Minimapa, GPS, hacking, monety, skrzynki, loteria, misje, battle pass, kill streaki, eventy rundy, intro, menu lobby…
- Tryby: WŁ / WYŁ / TYLKO EKIPA / PROCENT GRACZY. Działa od razu (moduł odpina eventy i chowa UI), stan w bazie.
- **Panic**: wyłącza wszystko poza rdzeniem (profile, zapis).

### Live config
- Mnożniki XP/monet, progi tierów minimapy, ceny sklepu, szanse skrzynek — suwaki bez restartu.
- Audyt każdej zmiany, „cofnij do wartości z pliku”, „zapisz do pliku”.

### Pluginy
- Lista pluginów Exiled: nazwa, wersja, autor, włączony, wyjątki z ostatniej godziny.
- Cudze pluginy tylko „wyłącz przy następnym restarcie” (`is_enabled: false`) + „restart po rundzie” — wyłączanie w locie jest ryzykowne. Natychmiastowo tylko moduły zCore.

### Konsola i logi
- Ostatnie ~50 linii z filtrem poziomu i „tylko zCore”.
- Licznik wyjątków pogrupowany po miejscu.
- Przyciski: restart po rundzie, zapisz wszystkie profile, przeładuj config, wyczyść cache rankingu.

### Narzędzia testowe
- Spawn dummy (sprawdzić `Npc` w Exiled na naszej wersji).
- Podgląd menu jako gracz X (poziom / tier / ranga).
- Wymuś event, ustaw czas rundy, przeskocz do dekontaminacji.
- Debug mapy: obrysy i ID pokoi, ścieżki GPS.

### Konserwacja
- Przerwa techniczna (whitelist ekipy, kick z komunikatem).
- Backup bazy teraz + lista backupów.
- Ogłoszenie restartu z odliczaniem.

## VIP

Zasada: **fajny, nie pay-to-win** — wygoda, kosmetyka, wybór.
Poziomy: **VIP**, **Sponsor**, opcjonalnie **Patron**. Wszystkie to rangi czasowe (możliwe podpięcie pod `.zc kod`).

### Klasy specjalne (~30 docelowo, partiami po 5–6)
- Wariant roli bazowej: **jedna zaleta + jedna wada**. Wybór w lobby, działa, jeśli wylosujesz rolę bazową.
- Na eventach i efektach, bez patchy.
- Limit N klas na rundę (np. 1 na 5 graczy); nadmiar chętnych = losowanie z wagą rangi.
- **Klasa tygodnia** dla wszystkich (rotacja).
- Przykłady startowe:
  - **Szczur** (D): ciszej, szybciej przez otwory / 80 HP.
  - **Złodziej** (D): karta Janitor lub moneta, szansa „podwędzić” pickup / bez ciężkiej broni przez 2 min.
  - **Kierownik projektu** (Naukowiec): lepsza karta, SCP-500 na minimapie / wolniejszy.
  - **Saper** (Naukowiec): granat, rozbrojenie tesli na 10 s / bez apteczki.
  - **Strażnik bramy** (Ochrona): bonus w swojej strefie / traci go poza nią.
  - **Radiooperator** (MTF/CI): ping pozycji SCP dla drużyny co 60 s (znaczniki/GPS) / lżejsza broń.
  - **Medyk polowy** (MTF/CI): szybsze leczenie innych / mniej amunicji.
  - SCP: preferencja SCP (waga przy losowaniu, nie gwarancja). Otwarte: czy warianty SCP.

### Kosmetyka
- Kolor/tag nicku, animowany gradient (Sponsor).
- Efekty przy zabójstwie/ucieczce.
- Motyw menu (akcent) i tło lobby.
- Pasek „Sponsor X dołączył” (z cooldownem).
- Styl na minimapie: strzałka gracza, kolor trasy GPS.

### Wygoda
- Rezerwowany slot, priorytet w kolejce (zakładka Queue), pominięcie intro.
- +1 misja dzienna albo reroll misji raz dziennie.
- Mały bonus XP/monet (+10–15%).
- Głosowanie na następny event rundy (VIP 2 głosy).

### Patron
- Współprojektowana klasa specjalna z nazwą Patrona, dostępna dla wszystkich VIP.
- Nazwa pokoju na minimapie na sezon.
- Ściana sponsorów w lobby.

### Ekran
- Status: „VIP · wygasa za N dni” + pasek, info jak przedłużyć (link z configu jako tekst).
- KLASA: karuzela kart (ikona, zaleta, wada, rola bazowa), wybór zapisany w profilu.
- WYGLĄD: podgląd nicku na żywo, motyw zmienia akcent na hover.
- KORZYŚCI: checklista, wyższe poziomy przygaszone z kłódką.
- Nie-VIP: Dynamic Island „Brak VIP” + wystawa.

## Kolejność wdrożenia

1. Rangi i uprawnienia (rdzeń): węzły, rangi, wagi, czasowe przypisania, właściciele z configu, migracja `zcore.admin`, audyt, nadawanie grup RA.
2. Logowanie FaceID + Dynamic Island + sesje.
3. ADMIN v1: lista graczy, karta gracza, warn/kick/ban/mute/rola/tp, audyt.
4. ADMIN → RANGI (nadawanie + edycja uprawnień z gry).
5. DEV v1: dashboard, przełączniki modułów, licznik wyjątków.
6. VIP v1: kosmetyka i wygoda.
7. Klasy specjalne (partie po 5–6).
8. Zgłoszenia, live config, narzędzia testowe, tryb służby, webhooki.

## Do sprawdzenia przed kodem

- Czy grupy RA (`UserGroup`) da się tworzyć i nadawać w locie bez config_remoteadmin (dekompilacja + źródła Exiled). Od tego zależy wyrzucenie pliku.
- Czy Exiled.Permissions da się karmić z naszej bazy (inne pluginy).
- Czy DisplayKit płynnie zrobi Dynamic Island (skala + zaokrąglenia); fallback: przesunięcie + przenikanie.
- `Npc`/dummy w naszej wersji Exiled.
- Zasady Northwood (VSR) dot. płatnych korzyści przed sprzedażą VIP.
