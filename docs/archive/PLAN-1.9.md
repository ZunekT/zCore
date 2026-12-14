# zCore: plan wersji

Wersja 1.9.0 jest gotowa do prób na serwerze. [Instrukcja, zmiany balansu i lista testów](../../README.md). Wartości z poprzednich wersji opisują ich ówczesne ustawienia.

## 1.7 (zrobione)
- Drzewko: 50 ulepszeń, po 10 w gałęzi, 3 poziomy za 1 + 2 + 3 punkty. Lista i liczby są w `Features/SkillCatalog.cs`, a na serwerze w sekcji `skill_tree`. Stare punkty wracają graczom.
- Zmiany względem szkicu: „Szybkie opatrunki” to teraz „Dobry opatrunek” (+3 AHP po lekach), a „Negocjator” to „Zwycięzca” (+10% XP za wygraną).
- 3 zestawy umiejętności i 5 umiejętności ostatecznych (od 20 punktów w gałęzi).
- Moneta działa dopiero po SCP-914 na Fine.
- Łagodniejszy XP: 18 LVL wymaga 2777 XP, 100 LVL wymaga 19 953 XP.
- 20 osiągnięć po 4 poziomy, każde ewoluuje w trudniejsze.
- Battle pass premium oddaje 150 zCoin przy cenie 250.
- XP za czas gry tylko dla żywych, którzy się ruszają.
- Naprawiony niewidoczny terminal hakowania.

## 1.8.0 • Hakowanie i współpraca

### Sterowanie

W konsoli gracza wpisz `.hakuj`, żeby zobaczyć cele, liczbę zabezpieczeń i aktualny poziom trudności. Ustaw klawisz **Hakowanie** w ustawieniach serwera w sekcji zCore. Jako CI trzymaj kartę Chaosu. Pozostali ludzie mogą kupić jednorazowe urządzenie przez `.kup haker`. Podczas próby stój w miejscu i trzymaj ten sam przedmiot.

| Cel | Jak rozpocząć | Trudność domyślna | Skutek |
|---|---|---|---|
| Oświetlenie | Kucnij i naciśnij klawisz hakowania w LCZ, HCZ albo Entrance | Łatwy | Ciemność w bieżącej strefie na 20 s |
| Winda | Użyj panelu nieruchomej windy z kartą lub urządzeniem w dłoni | Normalny | Blokada na 15 s. Schowaj kartę, żeby zwyczajnie wezwać windę |
| Tesla | Stań do 7 m od Tesli w tym samym pomieszczeniu i naciśnij klawisz hakowania | Trudny | Wyłączenie na 30 s, także dla SCP-079 |
| Mina | Spójrz na wrogą minę i naciśnij klawisz hakowania lub użyj interakcji E | Trudny | Dwa zabezpieczenia. Sukces przenosi własność, przegrana powoduje wybuch |
| Bramy A, B i na powierzchni | Użyj czytnika | Normalny | Otwarcie drzwi |
| Przejścia SCP i GR-18 | Użyj czytnika | Trudny | Otwarcie drzwi |
| Micro HID, wejście do głowicy i panel głowicy | Użyj czytnika | Ekstremalny | Otwarcie drzwi lub odblokowanie panelu |

### Trudność

| Poziom | Liczba zielonych pól | Czas na zabezpieczenie | Porażka przy błędzie nr | Mnożnik szybkości |
|---|---|---|---|---|
| Easy | 7 → 4 | 10 s | 3 | ×1,00 |
| Normal | 5 → 3 | 9 s | 3 | ×1,35 |
| Hard | 4 → 2 | 7 s | 2 | ×1,80 |
| Extreme | 2 → 1 | 5 s | 1 | ×2,30 |

Liczby dotyczą postaci bez ulepszeń i ustawień domyślnych. Po każdym trafieniu znacznik przyspiesza. Ulepszenia z drzewka i sklepu wciąż działają. `hacking_door_difficulties` określa poziomy poszczególnych drzwi, a `hacking_target_difficulties` pozostałych celów. Dotychczasowe `hacking_difficulty` działa dla celów pominiętych w tabelach. Ustawienie `hacking_mode` dotyczy tylko drzwi. `hacking_speed` mnoży szybkość na wszystkich poziomach, a `hacking_max_misses` może obniżyć limit błędów przed doliczeniem premii.

### Mina

`.kup mina` kosztuje domyślnie 30 zCoin od 10 LVL po 180 sekundach rundy. W ekwipunku wygląda jak granat. Gdy trzymasz minę, widzisz prywatny hologram. Zielony pozwala ją położyć przez LPM. Czerwony oznacza niedozwolone miejsce, np. przy drzwiach, w windzie, na ścianie lub poza zasięgiem.

Po 2 s mina zaczyna migać na czerwono. W grze reaguje na przeciwnika w promieniu 1,5 m. Właściciel i jego strona jej nie uruchamiają. Po przejęciu liczy się nowa strona i nowy właściciel. Zabójstwa przechodzą przez standardowy system XP, serii i misji. Klawisz hakowania działa domyślnie do 4 m, nawet gdy podpowiedź E jest poza zasięgiem.

Domyślny limit to 2 zakupy na rundę i 2 aktywne miny na gracza, łącznie z przejętymi. Po wyjściu właściciela oraz na koniec rundy plugin usuwa jego miny. Opcja `include_hacking_products` uzupełnia starsze listy produktów o brakującą minę i urządzenie hakerskie. Własne ceny i limity można podać jak w `config-dodatki.yml`.

### XP za pomoc

- **Asysta** daje 15 XP za co najmniej 25% obrażeń HP zadanych przez przeciwników w danym życiu ofiary. Zabójca nie dostaje dodatkowej asysty.
- **Leczenie** daje 5 XP za każde pełne 10 HP przywróconych sojusznikowi przez aurę lub Falę leczenia. Kilka mniejszych uzdrowień sumuje się. Limit wynosi 50 bazowych XP na rundę, także po ponownym wejściu. Przy nakładających się aurach liczy się tylko najsilniejsza.
- **Eskorta** daje 40 XP graczowi, który skuł przeciwnika, gdy ten skutecznie ucieknie w kajdankach. Samo skucie nie daje XP.

### Test na serwerze

Z dwiema osobami sprawdź prywatność podglądu, anulowanie nieprawidłowego kliknięcia, przejęcie miny i przypisanie zabójstwa. Na każdym typie obiektu sprawdź też ruch, schowanie karty, wygaśnięcie efektu i reset po rundzie. Wbudowane ustawienia oraz strefy hintów RueI są wspólne z wersją 1.7.1.

## 1.9 • zaimplementowane

### 7. Podsumowanie rundy
- Po rundzie każdy widzi swoje: zdobyte XP, zCoiny, zabójstwa, najlepszą serię, hakowania i postęp misji.
- Hint przez RueI, osobny dla każdego gracza.

### 8. Więcej opcji HUD
- W ustawieniach gry gracz wybiera pozycję HUD i włącza lub wyłącza jego części: pasek XP, zCoiny, misje, battle pass, serię.

### 16. Pojedynki na zCoiny
- `.pojedynek [gracz] [stawka]`, druga osoba przyjmuje w 30 s. Losowanie 50/50, zwycięzca bierze pulę minus podatek 5%.
- Limit stawki i liczby pojedynków dziennie. Niedostępne przy Do Not Track.

### 18. Misje tygodniowe
- 3 trudniejsze misje od poniedziałku do niedzieli, obok dziennych. Widać je w `.misje` i w HUD.

### 19. Kody promocyjne
- Admin: `zcore kod dodaj [nazwa] [zCoin] [limit użyć] [dni]`, lista i usuwanie.
- Gracz: `.kod [nazwa]`, każdy kod raz na gracza.

### 20. Bonus za powrót
- Po 14 dniach przerwy podwójne XP przez 3 rundy, najwyżej raz na 30 dni.

## Dodatkowe funkcje w 1.9
- Limit zCoinów z checkpointów na wysokich LVL.
- Mniej XP za zabijanie w kółko tej samej osoby.
- Sklep w ustawieniach gry i prywatny tablet 3D pod `.tablet`. Komendy konsolowe pozostają dostępne.
- Nowe produkty same trafiają do configu.
- Codzienna kopia profili z przywracaniem.

- 25 specjalizacji, 6 sekretów, 21 elementów kolekcji i kosmetyczne nagrody prestiżowe.
- Tryb minimalistyczny i rozszerzony HUD, animacja, kolory, odnowienie i MVP wsparcia.
- Osobne pliki systemów, wolniejsza ekonomia i dziennik wieloplikowych rozliczeń.
