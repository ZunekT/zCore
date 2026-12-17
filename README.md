# zCore 2.1.0-preview.3

Plugin do SCP: Secret Laboratory. Kompilacja Release dla .NET Framework 4.8, EXILED 10.0 i LabAPI 2.0. Interfejs na ekranie gracza rysuje DisplayKit z LabAPI, bez hintów i bez RueI. Testy automatyczne obejmują logikę poza grą. Przed włączeniem na głównym serwerze sprawdź wygląd i sterowanie z dwoma klientami.

[API dla autorów pluginów](docs/API.md) jest częścią `zCore.dll`. Kod pluginu znajdziesz w `src/zCore`. Folder `Api` zawiera interfejs rozszerzeń, `Commands` komendy, `Configuration` ustawienia, `Data` zapis, `Features` systemy gry, `Runtime` obsługę zdarzeń i `UI` interfejsy. Testy są w `tests`, stare plany w `docs/archive`.

## Zakres wersji testowej

Wersja 2.1.0-preview.3 udostępnia wyłącznie API 2.0. Zainstaluj jedną bibliotekę `zCore.dll` w wersji 2.1.0.3. Rozszerzenia skompiluj ponownie z referencją do nowego zestawu 2.1.0.0. Instrukcję migracji i przykład znajdziesz w [dokumentacji API](docs/API.md).

- **Aplikacje** grupują przedmioty, podklasy, relikty i minigry z zainstalowanych rozszerzeń. **Sklep → Dodatki** pokazuje ich waluty i zakupy na stałe. Pozycje pojawiają się po rejestracji przez inny plugin.
- Rozszerzenia mogą dodawać nagrody do Battle Passa, osiągnięcia, elementy rozszerzonego HUD i zakładki w panelu Admin. Mogą też anulować zakup, przyznanie XP, przyjęcie zaproszenia do gildii lub ukończenie kontraktu.

- Przy pierwszym starcie plugin przenosi gildie z `guilds.yml` do osobnych plików `guilds/guild-TAG.yml`. Oryginał pozostaje jako kopia sprzed migracji. Od tego momentu źródłem danych jest katalog `guilds/`. Nie usuwaj go, nawet po rozwiązaniu ostatniej gildii.
- Przy wczytywaniu profilu stare klucze nagród API przechodzą do `receipts/`. Zachowaj katalog razem z profilami. W razie braku wymaganych kluczy plugin wstrzymuje kolejne wypłaty API dla danego gracza.
- `season.yml` w katalogu danych zawiera też pozostałe wypłaty. Po restarcie plugin wznawia kolejkę. Kwota wynika z ustawień z chwili zakończenia sezonu. Kolejny sezon można zakończyć po rozliczeniu poprzedniego.
- Co minutę aktywnej rundy plugin kolejkuje zmienione profile. Każdy przebieg pętli świata rozpoczyna najwyżej jeden nowy zapis w tle. Transakcje, wyjście, koniec rundy i wyłączenie pluginu synchronizują potrzebne zapisy. Oddzielny profil DNT pozostaje tymczasowy także po błędzie zapisu poprzedniej sesji.
- W **Admin → Wydajność** wybierz moduł, aby zobaczyć P95, P99 oraz maksimum z ostatnich 600 próbek w milisekundach. Pomiary kolejki pokazują czas zajęcia głównego wątku. Nie obejmują pracy dysku w tle ani ruchu sieciowego.

## Wdrożenie i aktualizacja

1. Zatrzymaj serwer. Zachowaj poprzednią DLL, konfigurację EXILED oraz kopię całego katalogu danych `zCore`.
2. Zastąp poprzednią kopię. Wgraj `zCore.dll` do `EXILED/Plugins`. Wymagane są EXILED 10 z modułami Events i Permissions. RueI nie jest już potrzebne.
3. Uruchom serwer. Plugin zachowuje format profili YAML i dotychczasowe salda. Przy pierwszym starcie pobiera istniejące wartości z konfiguracji EXILED. Nowe limity obowiązują też stare profile. Zakupione wcześniej ulepszenia pozostają w zapisie.
4. Od tej pory edytuj pliki w `<Paths.Configs>/zCore/systems/`. Mają pierwszeństwo przed odpowiadającymi im polami EXILED. W głównym konfigu działają `is_enabled`, `debug` i `console_colors`. Po zmianach zrestartuj serwer. Brakujące klucze i produkty są dopisywane podczas ładowania, co może zmienić formatowanie YAML i usunąć komentarze.

Aktualizacja z 1.9 rozszerza katalog `systems` z 24 do 28 plików. Zachowuje własne wartości i uzupełnia brakujące ID nowych kosmetyków. Przy powrocie do starszej wersji przywróć również kopię danych i konfiguracji.

Każda instancja serwera powinna mieć własny katalog danych. Plik `pending.yml` zawiera zatwierdzoną operację do dokończenia przy starcie. Zachowaj go przy odzyskiwaniu danych.

## Tablet 3.0

1. W menu ustawień serwera w sekcji **Tablet 3.0** przypisz przycisk **Tablet • Kliknij**. Sugerowany klawisz to **F7**. Gra może wymagać ręcznego przypisania.
2. Jako żywa postać podczas rundy wpisz `.tablet` w konsoli gracza. Wskaż **Odblokuj** celownikiem i kliknij albo naciśnij Enter. Blokada to ekran powitalny. Można ją wyłączyć w aplikacji Ustawienia.
3. Po lewej wybierz aplikację, po prawej wiersz. Strzałki przy napisie APKI zmieniają aplikację. Pionowy pasek po prawej przewija listę. Przycisk **×** i ponowne `.tablet` chowają panel.

Panel zostaje w świecie na wysokości oczu. Po odejściu o ponad 1,5 m, dużym obrocie lub podejściu zbyt blisko wraca przed gracza. Przy przeszkodzie otwiera się bliżej albo zgłasza brak miejsca. Zmiana roli, śmierć, wyjście i koniec rundy usuwają panel. W `systems/tablet.yml` ustawienie `tablet_pointer_enabled: false` przywraca podążanie za kamerą i sterowanie klawiszami. Kliknięcia korzystają z prywatnego SpeakerToy i sygnału zastępczego w razie błędu audio. Dźwięki można wyłączyć w tablecie.

| Funkcja | Sugerowany klawisz | Konsola |
|---|---|---|
| Kliknięcie wskazanego przycisku | F7 | — |
| Aplikacja | ← lub → | `.tablet lewo` lub `.tablet prawo` |
| Poprzedni lub następny wiersz | ↑ lub ↓ | `.tablet gora` lub `.tablet dol` |
| Odblokowanie, wybór, potwierdzenie | Enter | `.tablet wybierz` lub `.tablet kup` |
| Powrót lub anulowanie | Backspace | `.tablet wstecz` |
| Ulubione | F6 | `.tablet ulubione` |
| Dodanie lub usunięcie produktu w oknie zakupu | — | `.tablet koszyk` |
| Klawiatura ekranowa lub bezpośredni wpis | — | `.tablet tekst` lub `.tablet wpisz TAG Nazwa gildii` |

### Wpisywanie tekstu

**Wpisz** albo **Szukaj** otwiera klawiaturę. Możesz też otworzyć ustawienia serwera i zmienić pole **Tablet • Tekst**, gdy edytor jest otwarty. Wróć do tabletu i wybierz **Zapisz**. Limit wynosi 80 znaków. Lista `tablet_blocked_words` w `systems/tablet.yml` dotyczy wpisów tabletu, w tym `.tablet wpisz`. Nazwa gildii, kod i kwota przechodzą dodatkowo walidację własnego systemu.

### Sklep i aplikacje

- **Sklep** wyszukuje po nazwie i ID. W oknie produktu wybierz **Potwierdź** dla pojedynczego zakupu lub **Do koszyka**. Koszyk mieści osiem różnych pozycji i znika po zamknięciu tabletu. Wiersz produktu w koszyku służy do usunięcia go z listy.
- **Kup kolejno** zatwierdza wycenę całej listy. Zmiana ceny przed rozpoczęciem zakupów wymaga nowej wyceny. Operacje odbywają się kolejno. Przy pierwszym błędzie albo zmianie ceny w trakcie, np. po zużyciu rabatu, już wydane produkty pozostają u gracza, a reszta w koszyku.
- **Wygląd** pokazuje podgląd tekstowy kosmetyku przed potwierdzeniem. **Battle Pass** wyświetla obie ścieżki bieżącego sezonu, oferuje odbiór dostępnych nagród i zakup premium.
- **Ustawienia → Kolejność aplikacji** przesuwa wybraną pozycję w górę. Pulpit i Admin mają stałe miejsca. Ustawienia i poczta są zapisywane tylko w trwałych profilach.
- **Skrzynka** mieści 20 wiadomości od administracji. Osobno przechowuje w pamięci 20 ostatnich powiadomień z rundy. **Admin → Gracze → Profil → Napisz wiadomość** pozwala wysłać tekst do gracza online z trwałym profilem. Dziennik audytu rejestruje odbiorcę i wynik operacji bez treści.

W ustawieniach serwera dostępna jest też osobna lista produktów z cenami bazowymi i przyciskiem wyceny. Potwierdź zakup w ciągu 8 s. Cena końcowa uwzględnia rabaty, ulepszenia i darmowy zakup. Wszystkie drogi korzystają ze wspólnego sklepu, również `.sklep` i `.kup [id]`.

## Profil i rozgrywka

- W tablecie wybierz **Statystyki → Moja karta** lub **Gracze online**. W konsoli wpisz `.profil` albo `.profil [ID gracza online]`. Karta trwałego profilu jest domyślnie publiczna. Ukryjesz ją w **Ustawienia → Karta profilu**. Gracze z DNT nie pojawiają się w katalogu. Saldo i prywatna historia rund są dostępne tylko we własnym widoku.
- **Statystyki → Gablotka** pozwala przypiąć maksymalnie pięć posiadanych odznak. Karta pokazuje trzy najrzadsze zdobyte osiągnięcia według liczby profili w indeksie. Wybierz rolę na karcie, aby zobaczyć szczegóły. Statystyki ról i najczęściej wybieranej specjalizacji zbierane są od aktualizacji.
- `.umiejetnosci reset` pokazuje aktualny koszt. Pierwszy pełny reset w sezonie jest darmowy, kolejne kosztują tyle, ile wynosi `skill_reset_price`. Wczytywanie zapisanych zestawów pozostaje bezpłatne.

- `.spec` wyświetla 25 specjalizacji. W lobby albo jako obserwator wybierz jedną przez `.spec [id]`. Przykładowo `.spec ratownik` daje aurę leczenia. `.spec brak` wyłącza specjalizację.
- `.styl` pokazuje kolekcję. Użyj `.styl kup mieta`, aby kupić i założyć kolor, `.styl [id]`, aby zmienić wybrany element, albo `.styl reset`, aby zdjąć wszystkie. Tytuły, kolory i odznaki widać w profilu, rankingu i raporcie rundy. Rangi administracji pozostają bez zmian.
- `.osiagniecia` zawiera też 6 ukrytych osiągnięć. Warunki dotyczą jednej rundy, a po odkryciu można założyć nagrodę przez `.styl`.
- `.misje` pokazuje cele dnia i tygodnia. Tydzień zaczyna się w poniedziałek o północy czasu serwera. Nagrody są automatyczne.
- `.pojedynek [gracz] [stawka]` wysyła zaproszenie na 30 sekund. Użyj `.pojedynek przyjmij`, `.pojedynek odrzuc` lub `.pojedynek anuluj`. Domyślnie 2–30 zCoin, do 3 rozliczeń dziennie na gracza, szansa 50%, podatek 5% od puli zaokrąglony w górę. Salda sprawdzane ponownie przy akceptacji. Wymaga trwałego profilu obu graczy.
- `.kod [nazwa]` odbiera nagrodę jeden raz na profil dla danego aktywnego kodu. Usunięcie kodu i ponowne utworzenie tej samej nazwy rozpoczyna nową promocję.
- Po 14 dniach przerwy gracz otrzymuje ×2 XP przez 3 rundy, najwyżej raz na 30 dni. Runda zużywa się przy pierwszym XP z gry. Po aktualizacji pomiar przerwy zaczyna się przy pierwszej wizycie.
- W ustawieniach serwera można zmienić układ, położenie, akcent i poszczególne elementy HUD. Tryb minimalny ukrywa drugą linię statystyk. Wytrych i Fala leczenia odnawiają się po 300 s. Wartość 0 przywraca limit jednego użycia w rundzie. Darmowy zakup i Nieśmiertelny mają limit rundy. Szał bojowy pokazuje postęp w danym życiu.
- Raport rundy rozdziela wpływy i wydatki, pokazuje XP z rozgrywki, postęp misji, serię i współpracę. Wyróżnienie MVP wsparcia przyznawane jest za 20 pkt za asystę, 40 za eskortę i do 150 pkt za przywrócone HP. Remis wyróżnia wszystkich liderów.

## Mistrzostwo i kontrakty

- Każda z 25 specjalizacji ma własny poziom od M1 do M50. Za rundę zdobędziesz do 30 pkt w specjalizacji przypisanej przy pierwszym kontrakcie. Liczą się aktywne minuty i czynności związane ze specjalizacją, np. leczenie lub eskorty. Awans kosztuje domyślnie 40 pkt.
- `.mistrzostwo` pokazuje postęp. Na M5 dostajesz odznakę, na M10 wzmocnienie pasywki, na M15 tytuł. Na M20 możesz zamienić wzmocnienie na +8% XP z misji przez `.mistrzostwo zmien` w lobby lub jako obserwator. M30 i M40 odblokowują wspólny motyw HUD i animację. M50 daje legendarny tytuł specjalizacji.
- `.kontrakt` przedstawia osobisty cel przydzielony do pierwszej roli, np. ucieczkę klasy D bez eliminacji, eskortę naukowca lub niedopuszczenie do ucieczek przez SCP. Pomoc w ucieczce wymaga obecności w promieniu 25 m. Możesz raz w rundzie wylosować zastępczy cel aktywności przez `.kontrakt losuj` albo zrezygnować przez `.kontrakt odrzuc`.
- Zwykły, rzadki i epicki kontrakt mają odpowiednio 60%, 30% i 10% szans. Domyślna nagroda to 3, 6 lub 9 zCoin i 40, 80 lub 120 bazowych XP. Limit wynosi jedną wypłatę w rundzie.
- Kolekcja 2.0 dodaje 50 tytułów, 30 odznak, 20 kolorów profilu, po 15 motywów kolorystycznych tabletu i HUD oraz po 10 animacji awansu i ramek. Oferta tygodnia zmienia się w poniedziałek. Część przedmiotów jest dostępna na zmianę w parzystych i nieparzystych sezonach. Kupione przedmioty można nosić po zakończeniu oferty.

## Gildie i honor

Załóż gildię przez `.gildia utworz TAG Nazwa tak` za 150 zCoin. Gildia mieści 20 graczy. Właściciel zaprasza przez `.gildia zapros [ID]`. Wpisz `.gildia dolacz` w ciągu 60 s. Wybierz herb przez `.gildia herb #78DFC8 ◆`. Dostępne są też `.gildia historia`, `.gildia top` i `.gildia opusc tak`. Po wyjściu właściciela jego miejsce zajmuje najstarszy pozostały członek. Opuszczenie gildii przez ostatnią osobę rozwiązuje ją.

Kontrakt daje 10 XP gildii i punkty w rankingu sezonowym. Za 15 kontraktów w tygodniu gildia otrzymuje dodatkowe 100 XP i kolejny z czterech elementów wspólnej kolekcji. Członkowie korzystają z tych przedmiotów do momentu opuszczenia gildii. Poziom wzrasta co 250 XP. Ludzkie postacie otrzymują 1% premii do obrażeń i odporności przeciw przeciwnikom na poziomie 1, 2% na poziomie 6 i 3% od poziomu 11. Premie wliczają się do limitów z `balance.yml`. Ustaw `guild_combat_cap: 0` w `social.yml`, aby je wyłączyć.

Po wspólnej rundzie użyj `.honor [ID] [1–5]`. Wpisz `.honor`, aby wyświetlić kategorie. Jedna osoba może oddać jeden głos w ciągu 10 minut. Obie osoby muszą mieć trwały profil, przynajmniej minutę aktywnej gry i być obecne przy końcu rundy. Kolejny głos pomiędzy nimi, także w drugą stronę, jest dostępny po 72 godzinach.

## Incydenty i administracja

Losowanie rozpoczyna się po 120 s rundy i powtarza co 300 s, gdy nie trwa inny incydent. Każdy scenariusz ma własny czas i minimalną liczbę graczy w `incidents.yml`.

| ID | Efekt |
|---|---|
| `Blackout` | Oświetlenie kolejnych stref gaśnie co 10 s. |
| `Anomaly` | Pozytywne efekty monet mają podwójną wagę. |
| `Crisis` | Ceny sklepu rosną o 25% przed rabatami. |
| `Radio` | Przywróć łączność przez `.napraw` w dwóch różnych strefach. |
| `GoldenHour` | Podwójne XP za wsparcie. |
| `TimeShift` | Nowe okresy odnowienia umiejętności ostatecznych są o połowę krótsze. |
| `Parcel` | W Entrance podejdź na 3 m do przesyłki i użyj `.paczka`. |
| `LastHope` | Ostatni członek strony obecny przy rozpoczęciu wydarzenia zdobywa 75 bazowych XP za przetrwanie. |

Zakładka **Admin** wymaga `zcore.admin`. Pozwala sprawdzać i zmieniać salda i XP graczy online, obsługiwać wydarzenia i kody, czytać audyt oraz przeglądać wydajność pętli UI i mapy. Przy profilu wpisz `.tablet wpisz 25`, a przy tworzeniu promocji np. `.tablet wpisz START 15 100 7`. Wybierz akcję i potwierdź. W **Admin → Konfiguracja** wybierz tryb **Sesja** (domyślny) lub **YAML** przed zmianą przełącznika. Drugi tryb zapisuje wybraną wartość na dysku. Dotyczy incydentów, raportu rundy, powiadomień XP i rankingu końcowego. Błąd zapisu pozostawia poprzednią wartość.

Raport ekonomii obejmuje ostatnich siedem dni, emisję, wycofane środki, podatki, aktywnych graczy i udział najczęściej kupowanych produktów. Mediana dotyczy bieżących sald wszystkich zapisanych profili. Transfery i pojedynki zmieniają podaż tylko o podatek. Dane zbiorcze trafiają do `economy-stats.yml`, gildie do `guilds/`, operacje administracji do `admin.log`.

## Ustawienia administratora

| Pliki w `systems/` | Przeznaczenie |
|---|---|
| `api.yml`, `career.yml`, `incidents.yml`, `social.yml` | Limit wypłaty API, mistrzostwo, kontrakty, incydenty, gildie i honor |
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
zcore ekonomia
zcore audyt
zcore incydent GoldenHour
zcore incydent stop
zcore kod dodaj START 15 100 7
zcore kod lista
zcore kod usun START
zcore przywroc 2026-01-04 123456789@steam tak
```

Przykład kodu przyznaje 15 zCoin, maksymalnie 100 użyć przez 7 dni. Kopie obejmują profile, domyślnie z ostatnich 7 dni. Tworzą się przy pierwszym starcie danego dnia albo między rundami. Przywracanie działa tylko dla gracza offline i zachowuje wcześniejszy plik jako `.bak`. Przywraca też saldo z dnia kopii. Oddzielne pliki gildii, potwierdzeń API, kodów, sezonów i losowań zachowują aktualny stan, więc przed operacją sprawdź historię transakcji.

## Kompilacja i testy

Ustaw `SL_MANAGED`, `LABAPI_DEPENDENCIES` i `EXILED_PLUGINS` zgodnie z `src/zCore/zCore.csproj`. Potrzebujesz bibliotek serwera, w tym `Northwood.SCPSL.dll`, `DigitalDust.dll`, `UnityEngine.UIElementsModule.dll` i `Unity.TextMeshPro.dll` z katalogu Managed, pakietu deweloperskiego .NET Framework 4.8 i kompilatora C# 10. Testy konsolowe wymagają dodatkowo SDK .NET 9.

```sh
dotnet msbuild src/zCore/zCore.csproj -p:Configuration=Release
dotnet run --project tests/Checks.csproj
```

Na serwerze testowym otwórz tablet na jednym z dwóch klientów. Sprawdź prywatność panelu także przy dołączeniu drugiej osoby po otwarciu, skalę tekstu, nawigację, blokadę po zmianie ceny i pełnym ekwipunku, pojedyncze potrącenie, sprzątanie obiektów i zmianę roli. Przetestuj oba układy HUD przy różnych rozdzielczościach, awans, odnowienie, ponowne połączenie w trakcie rundy oraz raport końcowy.

Sprawdź też warunki kontraktu przy zmianie roli, oddanie głosu po rundzie, odebranie uprawnienia administratorowi przy otwartym panelu i przerwanie każdego z incydentów w połowie czasu.


### Próby w grze dla preview.3

Podłącz [przykład StarClub](docs/examples/StarClub.cs) z własnego pluginu EXILED. Odbierz powitanie w Aplikacjach. Na poziomie 1 sprawdź odrzucenie zakupu odznaki i zachowanie salda. Na poziomie 2 kup ją w Sklepie i porównaj oba tryby HUD. Po ponownym połączeniu sprawdź własność odznaki. Przy otwartym potwierdzeniu wyłącz rozszerzenie i sprawdź, czy akcja została zablokowana. Sprawdź widoczność zakładek administracyjnych z uprawnieniami i po ich cofnięciu.

Sprawdź na dwóch klientach prywatność obiektów i audio, również po późnym dołączeniu. Porównaj środek, narożniki i krawędzie klawiszy na ekranie. Sprawdź sygnały naciśnięcia i puszczenia F7, wpisywanie z ustawień serwera, wysoki ping, przeszkodę, cofnięcie uprawnień w otwartym panelu i przerwanie zakupu po zużyciu rabatu. Porównaj TPS i ruch Mirror dla 0, 1, 5 i 10 otwartych paneli. Po 100 otwarciach i zamknięciach policz pozostałe obiekty i głośniki.
