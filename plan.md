# Plan rozwoju zCore 2.1–3.0

Punktem wyjścia jest [zCore 2.0.0](README.md) i [lokalne API w zCore.dll](docs/API.md). Poniższe zadania są propozycjami do realizacji. Podane wartości bonusów i nagród są punktem wyjścia do testów balansu.

| Wersja | Zakres | Punkty planu |
| --- | --- | --- |
| 2.1 | Tablet 3.0, profil gracza, API 2.0 i optymalizacja | 1, 9, 11, 12 |
| 2.2 | Własne przedmioty, podklasy i relikty | 2, 3, 5 |
| 2.3 | Gildie 2.0, rynek graczy i Battle Pass 2.0 | 4, 7, 8 |
| 2.4 | Wydarzenia fabularne, minigry i nagrody za aktywność | 6, 10 |
| 3.0 | Integracja wszystkich systemów i obsługa sieci serwerów | 1–12 |

## 1. Tablet 3.0

- [ ] Dodać ekran blokady z godziną, nickiem i herbem gildii.
- [ ] Animować przejścia między aplikacjami i pozwolić graczowi ustawić ich kolejność.
- [ ] Dodać centrum powiadomień oraz skrzynkę wiadomości od administracji.
- [ ] Rozbudować sklep o wyszukiwarkę produktów i koszyk.
- [ ] Umożliwić podgląd kosmetyków przed zakupem.
- [ ] Dodać interaktywną mapę placówki, na której gracz odkrywa kolejne pomieszczenia.

## 2. Własne przedmioty

- [ ] Przygotować katalog przedmiotów z opisami, rzadkością i unikalnymi właściwościami.

| Przedmiot | Działanie w grze |
| --- | --- |
| Karta widmo | Jednorazowe otwarcie drzwi |
| Stabilizator | Skrócenie czasu działania negatywnych efektów |
| Portfel szczęścia | Dodatkowa szansa na zdobycie zCoinów |
| Skaner anomalii | Wykrywanie pobliskich wydarzeń |
| Awaryjny teleporter | Przeniesienie do losowego bezpiecznego pomieszczenia |
| Nadajnik ratunkowy | Oznaczenie pozycji gracza dla sojuszników |

## 3. Klasy i podklasy

- [ ] Losować wariant postaci z puli przypisanej do podstawowej roli.
- [ ] Dla każdej podklasy określić pasywkę, wyposażenie początkowe, mocną stronę i wadę.

| Rola | Proponowane warianty |
| --- | --- |
| Class-D | Złodziej, Przemytnik, Uciekinier, Szczęściarz |
| Naukowiec | Profesor, Inżynier, Biolog, Informatyk |
| Ochrona | Dowódca, Medyk, Zwiadowca, Technik |
| MTF | Ratownik, Weteran, Specjalista, Oficer |
| Chaos | Infiltrator, Sabotażysta, Łowca |
| SCP | Warianty anomalne z własnymi pasywkami |

## 4. Gildie 2.0

- [ ] Wprowadzić wojny gildii rozstrzygane punktami, sojusze i rywalizacje.
- [ ] Dodać skarbiec oraz historię wpłat, awansów i aktywności członków.
- [ ] Wprowadzić rangi z edytowalnymi uprawnieniami i prywatny czat.
- [ ] Rozbudować wspólne cele tygodniowe o misje gildii.
- [ ] Dodać drzewko ulepszeń i rozwijać wspólne bonusy bojowe z zachowaniem limitów.
- [ ] Rozszerzyć ranking sezonowy o ligi od Brązu do Legendy.

## 5. Relikty

- [ ] Umożliwić wyposażenie maksymalnie trzech reliktów przed rundą.
- [ ] Przygotować około 50 reliktów w pięciu poziomach rzadkości.
- [ ] Umożliwić ulepszanie reliktów za pomocą duplikatów.

| Relikt | Proponowany efekt |
| --- | --- |
| Serce Feniksa | Jednorazowe przetrwanie śmiertelnego trafienia z minimalnym HP |
| Zegar Chronosa | Czas odnowienia umiejętności krótszy o 5% |
| Medal Weterana | +3% odporności |
| Moneta Fortuny | +4% szansy na pozytywny efekt monety |
| Kryształ Wiedzy | +5% XP |
| Amulet Drużyny | Premia do leczenia sojuszników |

## 6. Dynamiczne wydarzenia fabularne

- [ ] Wprowadzić wydarzenia wieloetapowe, których zakończenie zależy od działań graczy.
- [ ] Pokazywać w tablecie cele, uczestników, pozostały czas i nagrody.
- [ ] Przygotować sześć scenariuszy i powiązane z nimi minigry.

| Scenariusz | Przebieg |
| --- | --- |
| Protokół Omega | Przywracanie zasilania placówki |
| Zaginiony transport | Poszukiwanie przesyłki |
| Kwarantanna | Czasowe zamknięcie wybranej strefy |
| Bunt personelu | Dodatkowe cele dla poszczególnych frakcji |
| Awaria reaktora | Drużynowa minigra naprawcza |
| Anomalia czasowa | Zmienne właściwości pomieszczeń |

## 7. Rynek graczy

- [ ] Umożliwić wystawianie kosmetyków na sprzedaż i organizowanie aukcji czasowych.
- [ ] Pokazywać historię cen i naliczać podatek od sprzedaży.
- [ ] Dodać bezpośrednią wymianę przedmiotów z potwierdzeniem obu stron.
- [ ] Wprowadzić ograniczenia utrudniające przenoszenie majątku między własnymi kontami.

## 8. Battle Pass 2.0

- [ ] Rozbudować sezon do 100 poziomów z darmową i płatną ścieżką nagród.
- [ ] Dodać wyzwania sezonowe oraz specjalne zadania weekendowe.
- [ ] Przygotować ekskluzywne motywy tabletu i animowane odznaki.
- [ ] Na wybranych poziomach pozwolić graczowi wybrać jedną z kilku nagród.
- [ ] Udostępnić archiwum poprzednich sezonów.

## 9. Profil gracza 2.0

- [ ] Zaprojektować kartę identyfikacyjną pracownika placówki z numerem, wybranym symbolem lub emblematem oraz animowaną ramką.
- [ ] Pokazywać ulubioną specjalizację i statystyki każdej roli.
- [ ] Rozszerzyć historię z 10 do 30 ostatnich rund.
- [ ] Wyróżnić najrzadsze osiągnięcia i dodać gablotkę na pięć wybranych odznak.
- [ ] Umożliwić podgląd profilu innego gracza.

## 10. Nagrody za aktywność

- [ ] Nagradzać aktywną grę po 30, 60, 120 i 180 minutach.
- [ ] Wprowadzić 30-dniowy kalendarz logowania.
- [ ] Przygotować sezonowe kolekcje.
- [ ] Dodać tajemniczego handlarza pojawiającego się o losowych godzinach.
- [ ] Przyznawać nagrody społecznościowe za wspólne osiągnięcia całego serwera.

## 11. API 2.0

- [ ] Zachować lokalne API EXILED w jednej bibliotece `zCore.dll`.
- [ ] Udostępnić innym pluginom rejestrację własnych przedmiotów, podklas i reliktów.
- [ ] Dodać rejestrację walut, produktów sklepowych i nagród Battle Passa.
- [ ] Udostępnić rejestrację elementów HUD i zakładek administracyjnych.
- [ ] Umożliwić dodawanie osiągnięć i minigier.
- [ ] Dodać zdarzenia, które rozszerzenie może anulować przed wykonaniem operacji, w tym `BuyingProduct`, `GrantingXp`, `JoiningGuild` i `CompletingContract`.

## 12. Optymalizacja i infrastruktura

- [ ] Dodać opcjonalną obsługę SQLite lub MySQL oraz automatyczną migrację profili YAML.
- [ ] Wprowadzić asynchroniczny zapis danych i pamięć podręczną rankingów.
- [ ] Ograniczyć ruch sieciowy generowany przez tablet.
- [ ] Umożliwić przeładowywanie konfiguracji bez restartu i automatycznie wykrywać błędy ustawień.
- [ ] Rozbudować pomiary wydajności o wbudowany profiler.
- [ ] Wydzielić tłumaczenia polskie i angielskie do osobnych plików.
- [ ] Automatycznie kompilować DLL w GitHub Actions.

## Wersja 3.0

- [ ] Zintegrować wszystkie systemy z tabletem, profilem gracza i lokalnym API.
- [ ] Dodać obsługę sieci serwerów.

Wstępny szacunek wielkości projektu po realizacji całego planu wynosi 30–45 tys. linii C#. Rzeczywista liczba zależy od przyjętej implementacji.
