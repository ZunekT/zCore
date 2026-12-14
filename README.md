# zCore 1.9.0

Plugin do SCP: Secret Laboratory. Kompilacja Release dla .NET Framework 4.8, EXILED 9.15.3, LabAPI 1.1.7 i RueI 3.1.2. Testy automatyczne obejmują logikę poza grą. Przed włączeniem na głównym serwerze sprawdź wygląd i sterowanie z dwoma klientami.

## Wdrożenie i aktualizacja

1. Zatrzymaj serwer. Zachowaj poprzednią DLL, konfigurację EXILED oraz kopię całego katalogu danych `zCore`.
2. Wgraj `zCore.dll` do `EXILED/Plugins`. Wymagane są EXILED z modułami Events i Permissions oraz działające RueI w `LabAPI/plugins/global` z zależnościami dla tej wersji.
3. Uruchom serwer. Plugin zachowuje format profili YAML i dotychczasowe salda. Przy pierwszym starcie pobiera istniejące wartości z konfiguracji EXILED. Nowe limity obowiązują też stare profile. Zakupione wcześniej ulepszenia pozostają w zapisie.
4. Od tej pory edytuj pliki w `<Paths.Configs>/zCore/systems/`. Mają pierwszeństwo przed odpowiadającymi im polami EXILED. W głównym konfigu działają `is_enabled`, `debug` i `console_colors`. Po zmianach zrestartuj serwer. Brakujące klucze i produkty są dopisywane podczas ładowania, co może zmienić formatowanie YAML i usunąć komentarze.

Każda instancja serwera powinna mieć własny katalog danych. Plik `pending.yml` zawiera zatwierdzoną operację do dokończenia przy starcie. Zachowaj go przy odzyskiwaniu danych.

## Sklep i tablet

W konsoli gracza wpisz `.tablet` podczas rundy jako żywa postać. Ponowne wpisanie chowa panel. W ustawieniach serwera w sekcji **Sklep 3D** przypisz pięć klawiszy. Gra może zostawić sugerowane klawisze nieprzypisane.

| Funkcja | Sugerowany klawisz | Konsola |
|---|---|---|
| Kategoria | ← lub → | `.tablet lewo` lub `.tablet prawo` |
| Poprzedni lub następny produkt | ↑ lub ↓ | `.tablet gora` lub `.tablet dol` |
| Wycena i potwierdzenie | Enter dwa razy w ciągu 5 s | `.tablet kup` dwa razy |
| Schowanie | | `.tablet` |

Panel z brył bez kolizji oraz TextToy podąża za kamerą. Otwórz go w wolnej przestrzeni, bo ściana może zasłonić obiekt 3D. Zmiana produktu lub ceny unieważnia wycenę. Zmiana roli, śmierć, wyjście i koniec rundy usuwają panel.

W ustawieniach serwera dostępna jest też osobna lista produktów z cenami bazowymi i przyciskiem wyceny. Potwierdź zakup w ciągu 8 s. Cena końcowa uwzględnia rabaty, ulepszenia i darmowy zakup. Wszystkie drogi korzystają ze wspólnego sklepu, również `.sklep` i `.kup [id]`.

## Profil i rozgrywka

- `.spec` wyświetla 25 specjalizacji. W lobby albo jako obserwator wybierz jedną przez `.spec [id]`. Przykładowo `.spec ratownik` daje aurę leczenia. `.spec brak` wyłącza specjalizację.
- `.styl` pokazuje kolekcję. Użyj `.styl kup mieta`, aby kupić i założyć kolor, `.styl [id]`, aby zmienić wybrany element, albo `.styl reset`, aby zdjąć wszystkie. Tytuły, kolory i odznaki widać w profilu, rankingu i raporcie rundy. Rangi administracji pozostają bez zmian.
- `.osiagniecia` zawiera też 6 ukrytych osiągnięć. Warunki dotyczą jednej rundy, a po odkryciu można założyć nagrodę przez `.styl`.
- `.misje` pokazuje cele dnia i tygodnia. Tydzień zaczyna się w poniedziałek o północy czasu serwera. Nagrody są automatyczne.
- `.pojedynek [gracz] [stawka]` wysyła zaproszenie na 30 sekund. Użyj `.pojedynek przyjmij`, `.pojedynek odrzuc` lub `.pojedynek anuluj`. Domyślnie 2–30 zCoin, do 3 rozliczeń dziennie na gracza, szansa 50%, podatek 5% od puli zaokrąglony w górę. Salda sprawdzane ponownie przy akceptacji. Wymaga trwałego profilu obu graczy.
- `.kod [nazwa]` odbiera nagrodę jeden raz na profil dla danego aktywnego kodu. Usunięcie kodu i ponowne utworzenie tej samej nazwy rozpoczyna nową promocję.
- Po 14 dniach przerwy gracz otrzymuje ×2 XP przez 3 rundy, najwyżej raz na 30 dni. Runda zużywa się przy pierwszym XP z gry. Po aktualizacji pomiar przerwy zaczyna się przy pierwszej wizycie.
- W ustawieniach serwera można zmienić układ, położenie, akcent i poszczególne elementy HUD. Tryb minimalny ukrywa drugą linię statystyk. Wytrych i Fala leczenia odnawiają się po 300 s. Wartość 0 przywraca limit jednego użycia w rundzie. Darmowy zakup i Nieśmiertelny mają limit rundy. Szał bojowy pokazuje postęp w danym życiu.
- Raport rundy rozdziela wpływy i wydatki, pokazuje XP z rozgrywki, postęp misji, serię i współpracę. Wyróżnienie MVP wsparcia przyznawane jest za 20 pkt za asystę, 40 za eskortę i do 150 pkt za przywrócone HP. Remis wyróżnia wszystkich liderów.

## Ustawienia administratora

| Pliki w `systems/` | Przeznaczenie |
|---|---|
| `hud.yml`, `tablet.yml`, `shop.yml` | HUD, raport, odległość tabletu w metrach, menu sklepu, ceny i limity. Użyj `disabled_products`, żeby ukryć produkt mimo automatycznego uzupełniania. |
| `progression.yml`, `balance.yml`, `economy.yml` | XP, limity łączonych bonusów, checkpointy, nagrody i podatki |
| `specializations.yml`, `skills.yml`, `cosmetics.yml`, `achievements.yml` | Pasywki, drzewko, odnowienie, kolekcja i osiągnięcia |
| `missions.yml`, `daily.yml`, `return.yml`, `pass.yml`, `season.yml` | Cele, odbiory i postęp sezonu |
| `coin.yml`, `duel.yml`, `lottery.yml`, `crate.yml` | Moneta, pojedynki, losowania i skrzynki |
| `killstreak.yml`, `roundevent.yml`, `hacking.yml`, `mines.yml`, `backups.yml` | Serie, wydarzenia, systemy rundy i retencja kopii |

Domyślnie akcje w grze dają 75% bazowego XP przed bonusami. Kolejne eliminacje tej samej osoby w rundzie dają 100%, 40%, potem 0% bazowego XP za eliminację. Dla ludzi limity bonusów ze sklepu i rozwoju wynoszą +15 HP, 25% oszczędności staminy, +7% stałej szybkości i +15% po doliczeniu czasowych bonusów zCore. Modyfikatory obrażeń i odporności z drzewka są ograniczone do 20% każdy.

`reward_percent` domyślnie wynosi 50. Obejmuje podstawę nagrody dziennej, misje, osiągnięcia, nagrody rankingu sezonu, dodatnie wypłaty monetki i podstawę checkpointów. Dodatnia nagroda po przeliczeniu wynosi co najmniej 1 zCoin przy niezerowym mnożniku. Checkpointy dają maksymalnie 35 zCoin. Kwoty z kodów, skrzynek, battle passa, transferów, zakupów, puli loterii i pojedynków mają własne reguły.

Komendy wymagają uprawnienia `zcore.admin`. W konsoli Remote Admin użyj poniższej składni.

```text
zcore kod dodaj START 15 100 7
zcore kod lista
zcore kod usun START
zcore przywroc 2026-01-04 123456789@steam tak
```

Przykład kodu przyznaje 15 zCoin, maksymalnie 100 użyć przez 7 dni. Kopie obejmują profile, domyślnie z ostatnich 7 dni. Tworzą się przy pierwszym starcie danego dnia albo podczas zapisu w rundzie. Przywracanie działa tylko dla gracza offline i zachowuje wcześniejszy plik jako `.bak`. Przywraca też saldo z dnia kopii. Oddzielne pliki kodów, sezonów i losowań zachowują aktualny stan, więc przed operacją sprawdź historię transakcji.

## Kompilacja i testy

Ustaw `SL_MANAGED`, `LABAPI_DEPENDENCIES` i `EXILED_PLUGINS` zgodnie z `zCode/zCode.csproj`. Potrzebujesz bibliotek serwera, pakietu deweloperskiego .NET Framework 4.8 i kompilatora C# 9. Testy konsolowe wymagają dodatkowo SDK .NET 9.

```sh
dotnet msbuild zCode/zCode.csproj -p:Configuration=Release
dotnet run --project tests/Checks.csproj
```

Na serwerze testowym otwórz tablet na jednym z dwóch klientów. Sprawdź prywatność panelu także przy dołączeniu drugiej osoby po otwarciu, skalę tekstu, nawigację, blokadę po zmianie ceny i pełnym ekwipunku, pojedyncze potrącenie, sprzątanie obiektów i zmianę roli. Przetestuj oba układy HUD przy różnych rozdzielczościach, awans, odnowienie, ponowne połączenie w trakcie rundy oraz raport końcowy.
