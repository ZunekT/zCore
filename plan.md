# Plan rozwoju zCore 2.1–3.5

Punktem wyjścia jest [zCore 2.0.0](README.md) i [lokalne API w zCore.dll](docs/API.md). Poniższe zadania są propozycjami do realizacji. Podane wartości bonusów i nagród są punktem wyjścia do testów balansu.

Osobny [plan zFramework](docs/zFramework.md) opisuje fork ExMod-Team/EXILED, patchowanie, transpilery, własne zdarzenia pluginów i proponowany podział odpowiedzialności z zCore.

| Wersja | Zakres | Punkty planu |
| --- | --- | --- |
| 2.1 | Tablet 3.0, profil gracza, API 2.0 i optymalizacja | 1, 9, 11, 12 |
| 2.2 | Własne przedmioty, podklasy i relikty | 2, 3, 5 |
| 2.3 | Gildie 2.0, rynek graczy i Battle Pass 2.0 | 4, 7, 8 |
| 2.4 | Wydarzenia fabularne, minigry i nagrody za aktywność | 6, 10 |
| 3.0 | Integracja wszystkich systemów i obsługa sieci serwerów | 1–12 |

## 1. Tablet 3.0

- [x] Dodać ekran blokady z godziną, nickiem i herbem gildii.
- [x] Pozwolić graczowi ustawić kolejność aplikacji.
- [ ] Animować przejścia między aplikacjami.
- [x] Dodać centrum powiadomień oraz skrzynkę wiadomości od administracji.
- [x] Rozbudować sklep o wyszukiwarkę produktów i koszyk.
- [x] Umożliwić podgląd kosmetyków przed zakupem.
- [ ] Dodać interaktywną mapę placówki, na której gracz odkrywa kolejne pomieszczenia.
- [x] Przebudować obsługę tabletu na klikalny interfejs w grze, opisany w sekcji „Klikalny tablet”.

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

- [x] Zaprojektować kartę identyfikacyjną pracownika placówki z numerem, wybranym symbolem lub emblematem oraz animowaną ramką.
- [x] Pokazywać ulubioną specjalizację i statystyki każdej roli.
- [x] Rozszerzyć historię z 10 do 30 ostatnich rund.
- [x] Wyróżnić najrzadsze osiągnięcia i dodać gablotkę na pięć wybranych odznak.
- [x] Umożliwić podgląd profilu innego gracza.

## 10. Nagrody za aktywność

- [ ] Nagradzać aktywną grę po 30, 60, 120 i 180 minutach.
- [ ] Wprowadzić 30-dniowy kalendarz logowania.
- [ ] Przygotować sezonowe kolekcje.
- [ ] Dodać tajemniczego handlarza pojawiającego się o losowych godzinach.
- [ ] Przyznawać nagrody społecznościowe za wspólne osiągnięcia całego serwera.

## 11. API 2.0

Wdrożono w 2.1.0-preview.3. [Dokumentacja i przykład](docs/API.md) opisują jedyny interfejs API 2.0. Mechanikę przedmiotów, podklas, reliktów i minigier dostarczają rozszerzenia. Wbudowana zawartość z kolejnych etapów pozostaje osobnym zadaniem.

- [x] Zachować lokalne API EXILED w jednej bibliotece `zCore.dll`.
- [x] Udostępnić innym pluginom rejestrację własnych przedmiotów, podklas i reliktów.
- [x] Dodać rejestrację walut, produktów sklepowych i nagród Battle Passa.
- [x] Udostępnić rejestrację elementów HUD i zakładek administracyjnych.
- [x] Umożliwić dodawanie osiągnięć i minigier.
- [x] Dodać zdarzenia, które rozszerzenie może anulować przed wykonaniem operacji, w tym `BuyingProduct`, `GrantingXp`, `JoiningGuild` i `CompletingContract`.

## 12. Optymalizacja i infrastruktura

- [ ] Dodać opcjonalną obsługę SQLite lub MySQL oraz automatyczną migrację profili YAML.
- [x] Przenieść okresowy zapis zmienionych profili do kolejki z kopiami danych. Zachować synchroniczne zatwierdzanie transakcji.
- [ ] Rozbudować pamięć podręczną rankingów.
- [ ] Ograniczyć ruch sieciowy generowany przez tablet.
- [ ] Umożliwić przeładowywanie konfiguracji bez restartu i automatycznie wykrywać błędy ustawień.
- [x] Rozbudować pomiary wydajności o wbudowany profiler.
- [ ] Wydzielić tłumaczenia polskie i angielskie do osobnych plików.
- [ ] Automatycznie kompilować DLL w GitHub Actions.

## Wersja 3.0

- [ ] Zintegrować wszystkie systemy z tabletem, profilem gracza i lokalnym API.
- [ ] Dodać obsługę sieci serwerów.

Wstępny szacunek wielkości projektu po realizacji planu do wersji 3.0 wynosi 30–45 tys. linii C#. Rzeczywista liczba zależy od przyjętej implementacji.

## Wybrane dodatki po wersji 3.0

Numery poniżej odpowiadają drugiej liście propozycji. Wersje oznaczają proponowaną kolejność realizacji.

### 2. Talenty rundowe (3.1)

- [ ] Przyznawać tymczasowe poziomy doświadczenia w trakcie rundy. Przy każdym awansie dać graczowi 15 sekund na wybór jednego z trzech wylosowanych talentów.
- [ ] Przygotować ponad 100 talentów, pięć poziomów rzadkości i osobne pule dla ludzi oraz SCP.
- [ ] Dodać synergie między talentami. Przykładowy wybór to Wytrzymałość (+5 HP), Szczęściarz (+3% szans) lub Adrenalina (+4% prędkości ruchu).
- [ ] Po zakończeniu rundy usunąć tymczasowe poziomy i efekty talentów.

### 8. Drużyny Party (3.2)

- [ ] Umożliwić zapraszanie przez tablet do drużyn liczących maksymalnie pięć osób, niezależnie od członkostwa w gildii.
- [ ] Dodać prywatny czat, oznaczanie gotowości i automatyczny powrót do drużyny po ponownym połączeniu.
- [ ] Wyświetlać stan członków drużyny tylko sojusznikom z tej samej frakcji.
- [ ] Wprowadzić wspólne zadania, statystyki drużyny i historię rozegranych rund.

### 10. Znajomi i społeczność (3.2)

- [ ] Dodać zaproszenia do znajomych, listę znajomych i oznaczanie ulubionych graczy.
- [ ] Pokazywać status dostępności gracza (online, offline lub zajęty).
- [ ] Umożliwić prywatne wiadomości, wysyłanie prezentów i blokowanie graczy.
- [ ] Zapisywać historię wspólnych rund, poziomy przyjaźni i rocznice znajomości.

### 13. Osiągnięcia globalne (3.5)

- [ ] Tworzyć wieloetapowe cele dla całego serwera. Pokazywać wspólny postęp, pozostały czas i nagrody.
- [ ] Dodać ranking uczestników według wkładu, głosowanie nad nagrodą i archiwum wydarzeń społecznościowych.
- [ ] Przygotować przykładowe wydarzenie „Projekt Odrodzenie”. Społeczność ma ukończyć 10 000 kontraktów przed upływem terminu. Proponowane nagrody obejmują limitowany motyw tabletu, odznakę uczestnika i weekend z premią 25% XP.

### 14. Ascencja po maksymalnym prestiżu (3.5)

- [ ] Po osiągnięciu maksymalnego prestiżu odblokować 50 poziomów ascencji.
- [ ] Przygotować osobne oznaczenia poziomów, animowane symbole prestiżu, ekskluzywne kosmetyki i gablotkę.
- [ ] Wprowadzić specjalne wyzwania, walutę prestiżową i ranking najbardziej doświadczonych graczy.

### 15. Powtórki statystyczne (3.5)

- [ ] Po zakończeniu rundy udostępnić w tablecie oś czasu z najważniejszymi momentami, takimi jak przydział specjalizacji, ukończenie kontraktu, zdobycie osiągnięcia i ucieczka.
- [ ] Pokazać wykres zdobywanego XP, historię zmian salda oraz statystyki współpracy.
- [ ] Porównać wynik z poprzednimi rundami i przyznać ocenę od D do S+.

## Dodatki z trzeciej listy propozycji

Zachowano numery wybranych punktów. Zakres obejmuje sześć dodatków bez przypisanej wersji wydania. Nazwy rzadkości, szanse poziomów 1–9, progi zakładów i układ sal są propozycjami do testów.

### 6. Album kart kolekcjonerskich

- [ ] Udostępnić karty z paczek i za aktywność w grze. Podzielić album na SCP, personel, pomieszczenia, przedmioty, wydarzenia i edycje limitowane.
- [ ] Wprowadzić warianty holograficzne. Przechowywać wariant osobno od rzadkości, aby nie zmieniał szansy na poziom 10.
- [ ] Pokazywać brakujące karty i postęp zestawów. Komplet nagradzać kosmetykiem, animacją lub tytułem. Duplikaty można wymieniać lub rozłożyć na fragmenty.
- [ ] Losować rzadkość każdej karty z dokładnie 10 poziomów. Poziom 10 ma szansę **0,001%** na pojedyncze losowanie karty. To średnio jedno trafienie na 100 000 losowań, bez gwarancji trafienia po określonej liczbie prób.

| Poziom | Rzadkość | Szansa na kartę | Waga |
| ---: | --- | ---: | ---: |
| 1 | Zwykła | 50% | 50000 |
| 2 | Niezwykła | 25% | 25000 |
| 3 | Rzadka | 13% | 13000 |
| 4 | Bardzo rzadka | 7% | 7000 |
| 5 | Epicka | 3% | 3000 |
| 6 | Legendarna | 1,4% | 1400 |
| 7 | Mityczna | 0,45% | 450 |
| 8 | Anomalna | 0,13% | 130 |
| 9 | Transcendentna | 0,019% | 19 |
| 10 | Absolutna | 0,001% | 1 |
| | **Razem** | **100%** | **100000** |

- [ ] Walidować sumę wag przy wczytywaniu konfiguracji. Przetestować wszystkie 100 000 możliwych wyników losowania, w tym dokładnie jeden wynik poziomu 10. Dla każdej puli zapewnić dostępność kart z każdego poziomu.

### 7. Prywatne schowki

- [ ] Zapewnić magazyn poza rundą na materiały do tworzenia przedmiotów i kolekcje. Umożliwić rozbudowę pojemności, sortowanie, filtrowanie kategorii i wyszukiwanie.
- [ ] Dodać blokadę przypadkowej sprzedaży i historię wpłat, wypłat oraz zmian liczby przedmiotów.
- [ ] Udostępnić osobne schowki drużynowe z uprawnieniami do wpłat i wypłat.
- [ ] Konfigurować osobno, które przedmioty można zabrać do rundy i w jakiej liczbie. Zabezpieczyć przenoszenie stosów przed podwójnym odbiorem przy rozłączeniu.

### 11. Hologramy administracyjne

- [ ] Rozmieszczać w świecie obiekty TextToy z rankingami na żywo, informacjami o serwerze i rundzie, ogłoszeniami, licznikami graczy oraz opisami wydarzeń.
- [ ] Dodać animowane logo, przyciski interaktywne i automatyczną zmianę stron. Powiązać pozycje hologramów z lokalnymi współrzędnymi schematu ProjectMER.
- [ ] Udostępnić w Remote Admin polecenia `zcore hologram create`, `edit`, `move`, `rotate`, `delete` i `list`. Zapisywać ustawienia oraz przywracać je po odtworzeniu pomieszczenia.
- [ ] Oddzielić uprawnienia administratorów od personalizacji własnej postaci na podium z punktu 16.

### 12. Interaktywny samouczek z lektorem

- [ ] Przygotować w ProjectMER osobną salę szkoleniową z brył, stanowisk, oznaczeń TextToy i przejść między etapami. Wejście ma być dostępne w nowym lobby oraz przy pierwszym dołączeniu.
- [ ] Nagrać polskie kwestie lektora i odtwarzać je przy stanowiskach przez SpeakerToy z obsługą strumienia audio. Zsynchronizować tekst i podświetlenia z nagraniem. Dodać napisy, wyciszenie i powtórzenie kwestii. Ćwiczenie ma działać także bez dostępnego audio.
- [ ] Sprawdzać rzeczywiste działania uczestnika. W razie pomyłki pokazać wskazówkę i umożliwić ponowienie kroku. Oddzielić postępy i dźwięk równolegle szkolących się osób.

| Stanowisko | Zadanie uczestnika | Warunek przejścia |
| --- | --- | --- |
| Recepcja | Otwórz tablet poleceniem `.tablet` i znajdź sklep | Otwarcie właściwej aplikacji |
| Sklep | Kup przedmiot za szkoleniowe środki | Potwierdzony zakup i odebranie przedmiotu |
| Specjalizacje | Wybierz specjalizację i użyj przykładowej zdolności | Zarejestrowany wybór oraz poprawne użycie |
| Sala zadań | Przyjmij i wykonaj kontrakt szkoleniowy | Realizacja celu na stanowisku |
| Profil | Odbierz i załóż odznakę | Odznaka widoczna na karcie uczestnika |
| Gildie | Przyjmij próbne zaproszenie i otwórz cele tygodnia | Wejście do przykładowej gildii i sprawdzenie celów |
| Wyjście | Odbierz podsumowanie i wróć do lobby | Zapis ukończenia oraz jednorazowa nagroda |

- [ ] Użyć odrębnego stanu szkoleniowego, aby próby nie obciążały portfela, nie zmieniały prawdziwego członkostwa w gildii i nie wpływały na rankingi. Po wyjściu odtworzyć profil i ekwipunek.
- [ ] Zapisać ostatni ukończony etap. Obsłużyć przerwanie, powtórkę, rozłączenie i rozpoczęcie rundy w czasie szkolenia.
- [ ] Dodać mentorów z nagrodami kosmetycznymi za pomoc nowym graczom.

### 13. Zakłady obserwatorów

- [ ] Udostępnić obserwatorom dokładnie 30 typów zakładów. Stosować wyłącznie punkty obserwatora bez wartości pieniężnej. Można je wymieniać tylko na kosmetyki obserwatora, bez transferu na zCoiny.
- [ ] Wyświetlać pytania, dla których istnieje jeszcze nierozstrzygnięty wynik. Pokazać stawkę, możliwą nagrodę i czas zamknięcia. Moment zamknięcia wyznacza początek pomiaru dla pytań o przyszłe zdarzenia.
- [ ] Zamrozić typy przed zdarzeniem. Zwrócić punkty przy anulowaniu rundy lub braku warunków do ustalenia wyniku. Rozliczać każdy zakład tylko raz, także po ponownym połączeniu.

1. Która strona wygra rundę? Fundacja, Chaos, SCP lub remis.
2. Czy runda przekroczy 15 minut?
3. Ile osób pozostanie przy życiu na koniec rundy? 0–2, 3–5 lub co najmniej 6.
4. Czy na końcu rundy przynajmniej jeden SCP będzie nadal aktywny?
5. Czy co najmniej jedna osoba przetrwa od otwarcia typowania do końca rundy bez śmierci?
6. Czy liczba żywych ludzi na końcu rundy przewyższy liczbę aktywnych SCP?
7. Kto ucieknie jako następny? Klasa D, naukowiec lub nikt.
8. Ile osób ucieknie do końca rundy? 0, 1, 2 lub co najmniej 3.
9. Czy w ciągu następnych dwóch minut ktoś ucieknie?
10. Czy od zamknięcia typowania ucieknie więcej naukowców niż osób klasy D?
11. Czy do końca rundy dojdzie do kolejnej udanej eskorty?
12. Czy dwie kolejne ucieczki nastąpią w odstępie najwyżej 30 sekund?
13. Które posiłki przybędą jako następne? MTF, Chaos lub żadne.
14. Czy kolejna fala posiłków będzie liczyła co najmniej pięć osób?
15. Czy przed końcem rundy pojawią się jeszcze co najmniej dwie fale posiłków?
16. Czy obie strony otrzymają jeszcze posiłki w tej rundzie?
17. Czy w ciągu najbliższych 90 sekund pojawi się fala posiłków?
18. Czy kolejna fala będzie należeć do tej samej strony co poprzednia?
19. Który incydent z dostępnej puli rozpocznie się jako następny? Dodać odpowiedź „żaden”.
20. Czy gracze naprawią łączność przed końcem awarii?
21. Czy ktoś odbierze tajemniczą przesyłkę przed jej zniknięciem?
22. Czy choć jeden uczestnik „Ostatniej nadziei” dotrwa do końca wydarzenia?
23. Czy podczas „Złotej godziny” zostanie zaliczona przynajmniej jedna asysta?
24. Czy podczas kryzysu ekonomicznego gracze kupią łącznie przynajmniej trzy produkty?
25. Czy w ciągu najbliższych trzech minut ktoś ukończy kontrakt?
26. Której rzadkości będzie następny ukończony kontrakt? Zwykły, rzadki, epicki lub żaden.
27. Czy co najmniej trzech różnych graczy ukończy jeszcze kontrakt w tej rundzie?
28. Czy ktoś odblokuje sekretne osiągnięcie przy podsumowaniu tej rundy?
29. Czy gracze przywrócą sojusznikom łącznie co najmniej 100 HP do końca rundy?
30. Czy na koniec rundy zostanie wyłoniony jeden zwycięzca MVP wsparcia bez remisu?

### 16. Własne lobby 3D i galeria trofeów

- [ ] Po poprawnym załadowaniu własnego lobby usunąć domyślny ekran oczekiwania (Lobby Screen) na czas pobytu w lobby. Odtworzyć standardowy widok przy wyłączeniu modułu lub awarii ładowania.
- [ ] Zbudować całe lobby z primitives w ProjectMER. Połączyć punkt przybycia, centrum ogłoszeń, interaktywne hologramy, wejście do sali szkoleniowej, galerię i podium. Przenieść odliczanie oraz liczbę graczy na widoczną tablicę TextToy.
- [ ] Umieścić podium TOP 3, posągi liderów sezonu, puchary gildii, gabloty rzadkich przedmiotów, tablice rekordzistów, ścianę zasłużonych i galerię historycznych zwycięzców. Dodać opisy TextToy, oświetlenie i animacje.
- [ ] Nad każdym stopniem podium umieścić unoszący się w powietrzu półprzezroczysty model Dummy z rolą gracza. Pod nim pokazać nick, miejsce, nazwę rankingu i wynik. Wykluczyć Dummy z liczby graczy, przydziału ról, statystyk i warunków startu rundy.
- [ ] Pozwolić osobom zajmującym eksponowane miejsca edytować własny hologram. Udostępnić wybór roli z listy, kolor poświaty i animację unoszenia, podgląd, zapis oraz przywrócenie ustawień domyślnych.
- [ ] Sprawdzać uprawnienie do konkretnego miejsca przy zapisie i po każdej zmianie rankingu. Preferencje przypisać do osoby, aby nowy lider nie dziedziczył wyglądu poprzednika. Edycja hologramu nie zmienia roli w grze.
- [ ] Na dwóch klientach sprawdzić, czy wersja gry obsługuje ukrycie Lobby Screen i półprzezroczystość Dummy bez modyfikacji klienta. Zweryfikować dźwięk SpeakerToy, widok po późnym dołączeniu i usuwanie brył, Dummy, tekstów oraz źródeł audio przy starcie rundy.

## Dodatki z czwartej listy propozycji

Wybrane moduły zachowują numery z listy. Oba mają być częścią `zCore.dll`, z osobnymi ustawieniami. Termin wydania pozostaje otwarty.

### 2. zInstances — prywatne instancje

- [ ] Tworzyć na żądanie osobne przestrzenie dla określonych graczy poza główną mapą placówki, wykorzystując schematy ProjectMER.
- [ ] Obsłużyć prywatne pokoje graczy, siedziby gildii, sale treningowe i tutorialowe, scenariusze fabularne, escape roomy oraz prywatne minigry.
- [ ] Dla każdej instancji ustalać limit uczestników, czas działania, zasady rozgrywki i punkt powrotu. Utrzymywać osobny stan postępu, zestaw obiektów, oświetlenie i źródła dźwięku.
- [ ] Po wyjściu ostatniego uczestnika, upływie czasu lub zakończeniu rundy usunąć utworzone obiekty, zatrzymać audio i zwolnić zasoby. Obsłużyć rozłączenie i bezpieczny powrót pozostałych uczestników.
- [ ] Sprawdzić na dwóch równoległych kopiach tego samego schematu, czy działania, dźwięki i postępy jednej grupy nie wpływają na drugą. Zamknięcie jednej instancji ma pozostawić drugą aktywną.

### 17. zCustomRoles — autorskie role

- [ ] Umożliwić definiowanie samodzielnych ról z własną logiką, umiejętnościami, interfejsem, animacjami, efektami audio i warunkami zwycięstwa.
- [ ] Dla każdej roli udostępnić konfigurację YAML. Określić warunki przydziału i rozstrzygania wyniku w zwykłej rundzie lub w instancji.
- [ ] Przygotować osiem proponowanych ról.

| Rola | Główna zdolność |
| --- | --- |
| Chronolog | Wraca do swojej wcześniejszej pozycji. |
| Iluzjonista | Tworzy iluzoryczne kopie własnej postaci. |
| Podróżnik | Uzyskuje dostęp do wymiarów kieszonkowych. |
| Kurator | Odszukuje anomalne artefakty. |
| Obserwator | Zdobywa informacje o wydarzeniach w placówce. |
| Architekt | Tworzy tymczasowe platformy i przejścia. |
| Echo | Pozostawia hologramy odtwarzające jego ruchy. |
| Kolekcjoner wspomnień | Odczytuje historię wybranych przedmiotów. |

- [ ] Sprawdzić, czy zmiana roli, wyjście z instancji, rozłączenie i zakończenie rundy usuwają aktywne efekty, obiekty oraz interfejs poprzedniej roli.

## Mapa 3D i dron zwiadowczy

Moduł ma być częścią `zCore.dll`, z ustawieniami w `systems/drone.yml`. Termin wydania pozostaje otwarty. Odległości, rozmiary i limity są punktem wyjścia do testów.

- [ ] Dodać do tabletu aplikację **Mapa** z płaską makietą okolicy z brył. Pokoje przedstawić paskami według kształtu (skrzyżowanie, rozwidlenie, zakręt, prosty korytarz, ślepy koniec), a graczy, przedmioty i drzwi kolorowymi znacznikami. Model pokoi liczyć raz na starcie rundy. Przeliczanie pokoi i obiektów na pozycje w makiecie wydzielić do logiki testowanej w `tests/`.
- [ ] Zasady widoczności: sojusznicy z tej samej frakcji zawsze, wrogowie tylko w tym samym pomieszczeniu lub w linii wzroku, przedmioty w obecnym i sąsiednich pokojach. Ukryć mapę w wymiarze kieszonkowym, u obserwatorów i dla graczy niewidzialnych przez SCP-268.
- [ ] Opcją „Wypuść drona” zamknąć tablet i przenieść pomniejszoną mapę łukiem w lewy górny róg ekranu w około 0,5 s, tym samym mechanizmem animacji co wysuwanie tabletu. „Przywołaj drona” odwraca animację. Zawartość drona obraca się zgodnie z kierunkiem patrzenia gracza, a sam dron pozostaje w rogu.
- [ ] Wyznaczyć stały offset drona w układzie kamery z pionowego FOV, proporcji 16:9, odległości od kamery, rozmiaru w pikselach i marginesu. Dodać ramkę diagnostyczną dla administratora i skalibrować wartości na zrzucie ekranu 1920×1080. Odległość ustawić bliżej niż ściany, ale dalej niż płaszczyzna przycinania kamery.
- [ ] Podpiąć schemat drona lub jego bryły pod gracza (parenting) i dostroić wygładzanie ruchu. Na dwóch klientach z pingiem powyżej 50 ms sprawdzić, czy dron nadąża za obrotem kamery w pionie i w poziomie. Jeżeli przy szybkim obrocie nadal widać opóźnienie, przygaszać drona do czasu zatrzymania kamery.
- [ ] Chować drona podczas celowania przez lunetę i przy innych zmianach FOV. Ograniczyć drona do około 40 brył i pokazywać ruch sieciowy w panelu Admin. Usuwać drona przy przywołaniu, śmierci, zmianie roli, wyjściu i końcu rundy.
- [ ] Po wypuszczeniu drona odtwarzać przez SpeakerToy zapętlony dźwięk bzyczenia z punktu nad głową gracza. Użyć dźwięku przestrzennego z pełną głośnością do 1–2 m i zanikiem do 20 m. Sprawdzić krzywą zaniku na 5, 10, 15 i 20 m.
- [ ] Przygotować własną lub udostępnioną na licencji CC0 pętlę 1–3 s (mono, 48 kHz) bez trzasku na styku. Dekodować ją raz przy starcie pluginu. Zdecydować między własnym odtwarzaczem Opus a biblioteką audio, którą wykorzysta też lektor samouczka.
- [ ] Wszystkim głośnikom dronów nadać to samo ID kontrolera, aby serwer kodował jeden strumień. Zatrzymywać strumień, gdy żaden dron nie jest aktywny. Wysyłać dźwięk tylko graczom w promieniu około 25 m. Domyślnie nie wysyłać go właścicielowi i dodać w ustawieniach gracza opcjonalny cichy sygnał.
- [ ] Dźwięk ma zdradzać pozycję gracza w zamian za podgląd mapy. Dodać w `drone.yml` czas odnowienia ponownego wypuszczenia i opcjonalne wyciszenie drona podczas kucania, przy którym mapa również gaśnie.
- [ ] Przed wdrożeniem potwierdzić w EXILED 9.15.3 i LabAPI 1.1.7 właściwości SpeakerToy, wysyłkę audio do wybranych graczy, domyślne FOV i płaszczyznę przycinania kamery.

## Dodatki z szóstej listy propozycji

Wybrane punkty dotyczą zwykłej rozgrywki non-RP i zachowują numery z listy. Nie dają bonusów do statystyk. Progi czasowe są punktem wyjścia do testów. Zmiany zasad rundy sprawdzić na dwóch klientach przed włączeniem na głównym serwerze.

### 1. Zastępstwo za AFK i rozłączenia

- [ ] Wykrywać AFK po braku ruchu i obrotu kamery przez około 60 s. Najpierw ostrzec gracza hintem, a dopiero potem przekazać jego postać.
- [ ] Po rozłączeniu lub AFK przekazać rolę, HP, ekwipunek i pozycję losowemu obserwatorowi. Dotyczy przede wszystkim SCP i ról, które decydują o balansie drużyn.
- [ ] Nie przekazywać postaci w ostatnich sekundach rundy ani gdy brak obserwatorów. Zapisać zastępstwo w audycie.

### 2. Dołączanie w trakcie rundy

- [ ] Graczom dołączającym w pierwszych około 90 s rundy przydzielać rolę klasy D lub naukowca zamiast obserwatora.
- [ ] Sprawdzać przed przydziałem, czy nowa postać nie zaburzy balansu drużyn. Czas i dostępne role ustawić w YAML.

### 3. Wykrywanie przeciągania rundy

- [ ] Gdy przez około 3 minuty nikt nie zada obrażeń przeciwnikowi, a pozostało niewielu graczy, pokazać SCP strefę z ostatnimi ocalałymi.
- [ ] Jeżeli w kolejnych minutach nikt nie zginie, uruchomić głowicę lub kolejno zamykać strefy. Progi i reakcję ustawić w YAML.

### 4. Zamiana SCP i ochotnicy

- [ ] W lobby i w pierwszych 20 s rundy umożliwić zamianę roli SCP przez `.scpswap [numer]` z potwierdzeniem drugiej strony.
- [ ] Gdy gracz zrezygnuje z roli SCP, zaproponować ją ochotnikom spośród ludzi. Każdą zamianę rozliczyć tylko raz.

### 7. Podsumowanie śmierci

- [ ] Po śmierci pokazać hint z nickiem i rolą zabójcy, użytą bronią lub zdolnością, pozostałym HP zabójcy oraz obrażeniami zadanymi przez gracza w tym życiu i ich odbiorcami.
- [ ] Nie ujawniać danych, których ofiara nie mogła poznać, np. pozycji niewidzialnego zabójcy.

### 9. Panel dla SCP

- [ ] Pokazywać graczom SCP w hincie rolę, HP i pomieszczenie pozostałych SCP, np. „SCP-096 · 1200 HP · Zbrojownia HCZ”.
- [ ] Przypisać każdemu typowi pomieszczenia czytelną polską nazwę i dopiero ją wyświetlać. Słownik nazw zapisać w YAML z domyślnymi wartościami. Brak wpisu zastąpić nazwą strefy, nigdy surowym identyfikatorem. Test ma sprawdzać, że każdy typ pomieszczenia z gry ma nazwę.
- [ ] Udostępnić te same nazwy pomieszczeń podsumowaniu śmierci, mapie 3D z dronem i innym modułom.

### 10. Kolejka i podgląd fali dla obserwatorów

- [ ] Pokazywać obserwatorom czas do następnej fali, liczbę czekających i własne miejsce w kolejce.
- [ ] Opcjonalnie dawać pierwszeństwo graczom, którzy najdłużej nie grali.

### 13. Arena dla obserwatorów

- [ ] Umożliwić martwym graczom czekającym na falę dołączenie komendą do pojedynków 1v1 lub 2v2 na arenie poza mapą, zbudowanej z prymitywów ProjectMER. Arenę oprzeć na zInstances lub przygotować jako jedną stałą arenę.
- [ ] Używać stałych zestawów broni. Wyniki nie wpływają na rundę, portfel ani rankingi.
- [ ] Przy fali odrodzenia przenieść uczestnika z powrotem do kolejki i usunąć jego ekwipunek z areny. Obsłużyć rozłączenie i koniec rundy w trakcie pojedynku.

### 14. Rozgrzewka w lobby

- [ ] Przed startem rundy umieszczać graczy na małej arenie z bronią i walką bez konsekwencji dla profilu.
- [ ] Przy starcie rundy usunąć arenę, ekwipunek i efekty, a następnie przydzielić role normalnie. Rozgrzewkę połączyć z własnym lobby 3D z punktu 16, jeżeli będzie gotowe.

## Dodatki z siódmej listy propozycji

Zachowano numery wybranych punktów. Oba dotyczą zwykłej rozgrywki non-RP i nie zmieniają statystyk postaci.

### 9. Statystyki broni

- [ ] Zbierać dla każdej broni i roli celność, procent trafień w głowę, eliminacje, śmierci, K/D i zadane obrażenia.
- [ ] Pokazywać statystyki w profilu i w tablecie, z podziałem na broń i rolę. Wykorzystać istniejącą historię rund.
- [ ] Sprawdzić, czy zdarzenia EXILED rozróżniają trafienie w głowę. Jeżeli nie, pominąć tę statystykę zamiast ją szacować.

### 11. Sprzątanie ciał i przedmiotów

- [ ] Usuwać ciała i przedmioty leżące na ziemi dłużej niż ustawiony czas. Pomijać obiekty w pobliżu żywych graczy.
- [ ] Wprowadzić limit liczby leżących obiektów na strefę. Po jego przekroczeniu usuwać najstarsze.
- [ ] Czas, promień ochrony, limity i wyjątki, np. karty dostępu i przedmioty SCP, ustawić w YAML. Liczbę usuniętych obiektów pokazywać w pomiarach wydajności panelu Admin.

## Dodatki z ósmej listy propozycji

Zachowano numery wybranych punktów. Progi, czasy i wagi są punktem wyjścia do testów.

### 5. Rotacja zestawów startowych

- [ ] Ochronie oraz falom MTF i Chaosu losować jeden z kilku równoważnych zestawów broni i dodatków zdefiniowanych w YAML.
- [ ] Przed włączeniem sprawdzić na dwóch klientach, że żaden zestaw nie daje wyraźnie większej siły. Zestawy mają mieć tę samą łączną wartość.

### 6. Sprawiedliwy przydział SCP

- [ ] Najpierw sprawdzić, jak gra losuje SCP i czy już coś równoważy. Dopiero potem dodawać własną logikę, aby jej nie dublować.
- [ ] Zwiększać szansę na SCP z liczbą rund bez tej roli i obniżać ją po grze SCP. Krzywa i limity w YAML.

### 7. Rekordy serwera

- [ ] Prowadzić tablicę rekordów wszech czasów: najszybsza ucieczka, najwięcej eliminacji w rundzie, najdłuższe przetrwanie jako SCP.
- [ ] Ogłaszać pobicie rekordu na serwerze. Dane brać z historii rund i statystyk broni z punktu 9 (siódma lista).

### 11. Monitor wydajności z alertami

- [ ] Gdy liczba ticków serwera (TPS) spadnie poniżej progu, pokazać hint administratorom online i zapisać wpis z modułem zużywającym najwięcej czasu.
- [ ] Rozbudować istniejące pomiary pętli UI i mapy. Próg i czas reakcji w YAML.

### 12. Automatyczny restart w pustym okresie

- [ ] Po zakończeniu rundy, gdy serwer działa dłużej niż ustawiony czas i graczy jest mniej niż ustawiony próg, zaplanować restart.
- [ ] Przed restartem zapisać dane i ostrzec ostatnich graczy. Restart nie może zgubić zapisu profili ani `pending.yml`.

## Dodatek z dziesiątej listy propozycji

Zachowano numer wybranego punktu.

### 6. Graffiti w edytorze

- [ ] Rysunki graczy zapisywane w pliku i wczytywane w każdej rundzie, malowane przedmiotem Paint Gun w trybie edycji, z limitami i moderacją.

## Dodatek z jedenastej listy propozycji

Zachowano numer wybranego punktu.

### 5. Tryb turniejowy

- [ ] Administrator uruchamia drabinkę 1v1 albo drużynową z wynikami, rundami, przerwami i widokiem dla widzów.
- [ ] Zasady rozgrywki takie jak na zwykłym serwerze, ale bez wpływu na profile, portfele i rankingi.

## Dodatek z dwudziestej pierwszej listy propozycji

Zachowano numery wybranych punktów. Punkt 3 zmieniono na wersję codzienną dla gildii.

### 3. Kody rozrzucone po mapie (codziennie, dla gildii)

- [ ] Każdego dnia losować nowy zestaw fragmentów kodu w placówce. Składają się one w hasło do sejfu gildii, a nie całego serwera.
- [ ] Nagroda z sejfu trafia do członków gildii, którzy złożyli kod w danym dniu, z limitem na gildię i na osobę.
- [ ] Zestaw zmienia się o północy czasu serwera, a stare fragmenty znikają.

### 10. Tygodniowy rywal serwera

- [ ] Tablica pokazuje lidera wyzwań tygodnia i graczy najbliżej jego wyniku.
- [ ] Wynik zapisuje się po zakończeniu rundy. Tytuł tygodnia przyznawany po poniedziałkowym resecie.

## Dodatek z dwudziestej drugiej listy propozycji

Zachowano numer wybranego punktu.

### 5. Sezon frakcji

- [ ] Przez cały sezon zbierać punkty frakcji dla ludzi i SCP za wygrane rundy, ucieczki, eliminacje i ukończone kontrakty.
- [ ] Co tydzień strona z większą liczbą punktów dostaje drobną przewagę w jednej strefie, np. dodatkową kartę w szafce. Przewaga nie zmienia statystyk postaci i mieści się w limitach `balance.yml`.
- [ ] Na koniec sezonu wszyscy członkowie zwycięskiej frakcji dostają tytuł sezonowy. Stan sezonu pokazywać w tablecie i w lobby.

## Licznik broni zTrack

Kosmetyczny licznik eliminacji w stylu StatTrak, pod własną nazwą. Nie zmienia statystyk broni. Ustawienia w `systems/stattrack.yml`. Ceny i limity są punktem wyjścia do testów.

- [ ] Dodać licznik do sklepu jako produkt dostępny przez tablet, `.sklep` i `.kup`. Zakup i nałożenie przechodzą przez obecne potwierdzenie i `pending.yml`.
- [ ] Nakładać licznik na trzymaną broń przez tablet lub komendę. Licznik przypisać w profilu do typu broni, jeden licznik na typ. Gracz może mieć liczniki na kilku typach.
- [ ] Przy odrodzeniu, po wydaniu ekwipunku startowego roli, automatycznie nałożyć zapisane liczniki na bronie tych typów w ekwipunku gracza i zapamiętać ich numery seryjne. Gracz nie musi niczego robić ponownie.
- [ ] Jeżeli gracz nie dostał broni danego typu przy odrodzeniu, nałożyć licznik automatycznie na pierwszy podniesiony egzemplarz tego typu. Licznik kontynuuje wartość zapisaną w profilu.
- [ ] Przechowywać liczniki (typ broni, nazwa, opis, wartość, moduły) w profilu gracza. Po wprowadzeniu bazy SQLite lub MySQL z punktu 12 przenieść je razem z profilem przez automatyczną migrację.
- [ ] Gdy właściciel trzyma swoją broń, pokazywać w HUD nazwę i liczbę eliminacji.
- [ ] Nazwa do 24 znaków i opis do 80 znaków ustawiane przez `.tablet wpisz`. Pierwsza nazwa bez opłaty, kolejne zmiany płatne. Filtr zakazanych słów przy zapisie, wpis w audycie i reset nazwy w zakładce Admin.
- [ ] Po podniesieniu cudzej broni z licznikiem pokazać hint z nazwą, opisem, właścicielem i licznikiem. Eliminacje innych graczy tą bronią nie są liczone.
- [ ] Liczyć tylko eliminacje wrogów zadane tym egzemplarzem przez właściciela. Pomijać zabójstwa sojuszników, Dummy, rozgrzewkę, arenę obserwatorów, turniej i samouczek. Tę samą ofiarę liczyć najwyżej raz lub dwa razy w rundzie.
- [ ] Przeniesienie licznika na inny typ broni zeruje go albo wymaga dodatkowej opłaty. Wartość zapisywać w profilu przy zapisie rundy.
- [ ] Opcjonalnie: dodatkowe moduły licznika, np. eliminacje SCP lub trafienia w głowę, o ile EXILED rozróżnia trafienie w głowę.
- [ ] Sprawdzić na dwóch klientach przypisanie broni po numerze seryjnym przy upuszczeniu, podniesieniu przez inną osobę, śmierci właściciela i rozłączeniu.

## Dodatki z dwudziestej piątej listy propozycji

Zachowano numery wybranych punktów. Schematy i bryły można podpinać pod gracza (parenting) i ustawiać im wygładzanie ruchu, więc nie wymagają przesuwania przez serwer co tick.

### 2. Ewolucja licznika zTrack

- [ ] Na progach 100, 500 i 1000 eliminacji zmieniać poziom broni z licznikiem: kolor nazwy w HUD i w hincie po podniesieniu.
- [ ] Na najwyższym progu pokazywać przy eliminacji krótki efekt świetlny (LightSourceToy) w miejscu ofiary.
- [ ] Co tydzień przyznawać tytuł, np. „Mistrz Crossveca”, graczowi z największym przyrostem licznika na danym typie broni. Progi i tytuły w `systems/stattrack.yml`.

### 3. Strefy gildii

- [ ] Każdej strefie placówki (LCZ, HCZ, Entrance, Surface) przypisywać na tydzień gildię-właściciela według punktów zdobytych w tej strefie za eliminacje, ucieczki i kontrakty.
- [ ] Pokazywać herb i nazwę gildii-właściciela na tablicach TextToy w strefie oraz w hincie przy wejściu do strefy.
- [ ] Przeliczać właścicieli w poniedziałek o północy czasu serwera. Wynik zapisać w historii gildii.

### 7. Ozdoby na postaci

- [ ] Przygotować kosmetyczne ozdoby z brył lub schematów (czapki, anteny, aureole, rogi dla SCP), do zdobycia w sezonie i do kupienia w sklepie.
- [ ] Podpinać ozdobę pod gracza (parenting) i ustawiać wygładzanie ruchu. Nie przesuwać ozdób przez serwer co tick.
- [ ] Ograniczyć liczbę brył jednej ozdoby i sprawdzić na dwóch klientach, czy ozdoba nie zasłania widoku właściciela w pierwszej osobie. Usuwać ozdobę przy śmierci, zmianie roli, wyjściu i końcu rundy.
- [ ] Sprawdzić wydajność przy pełnym serwerze, na którym każdy gracz ma ozdobę.

### 9. Motywy sezonowe placówki

- [ ] Przygotować pakiety dekoracji z brył, oświetlenia i TextToy na święta, Halloween i rocznicę serwera.
- [ ] Włączać pakiet automatycznie według dat w YAML. Dodać jedną sezonową zmianę zasad, np. prezenty w losowych pomieszczeniach w grudniu.
- [ ] Wczytywać dekoracje przy starcie rundy partiami, aby uniknąć spadku TPS, i usuwać je po końcu sezonu.

## Dodatki z dwudziestej szóstej listy propozycji

Zachowano numery wybranych punktów. Oba korzystają z podpinania schematów i brył pod gracza z ustawionym wygładzaniem ruchu. Nie zmieniają statystyk postaci.

### 2. Towarzysze

- [ ] Przygotować około 100 towarzyszy w kategoriach: miniatury SCP, drony i roboty, zwierzęta, kule i kształty świetlne, edycje sezonowe oraz edycje gildii i rankingu.
- [ ] Nadać towarzyszom rzadkość i źródła zdobycia: sklep, skrzynki, Battle Pass, wydarzenia sezonowe, osiągnięcia i nagrody rankingowe.
- [ ] Każdy towarzysz ma 20 poziomów rozwoju. Doświadczenie zdobywa w rundach rozegranych z nim jako aktywnym. Co 5 poziomów odblokowuje zmianę wyglądu, np. kolor, rozmiar, dodatkowy element lub poświatę. Poziom 20 daje unikalny efekt i ramkę w profilu.
- [ ] Gracz wybiera jednego aktywnego towarzysza w tablecie, może nadać mu nazwę (filtr zakazanych słów) i oglądać podgląd przed zakupem.
- [ ] Budować towarzysza z najwyżej około 6 brył podpiętych pod gracza. Animację (krążenie, unoszenie) ograniczyć do jednego obracanego elementu z niską częstotliwością aktualizacji.
- [ ] Towarzysz nie może zasłaniać widoku właściciela ani blokować przejść. Usuwać go przy śmierci, zmianie roli, wyjściu i końcu rundy. Sprawdzić wydajność przy pełnym serwerze, na którym każdy ma towarzysza.
- [ ] Katalog towarzyszy, progi poziomów i wygląd na poziomach zapisać w YAML, aby dodawać nowych bez rekompilacji.

### 3. Aura prestiżu

- [ ] Podpinać pod gracza światło (LightSourceToy) w kolorze jego poziomu prestiżu lub ascencji.
- [ ] Aurę można wyłączyć w ustawieniach gracza. Jest widoczna dla wszystkich, także w ciemności podczas Blackoutu, co jest świadomym kosztem.
- [ ] Ograniczyć zasięg i jasność światła w YAML, aby nie oślepiało innych graczy i nie rozjaśniało ciemnych stref.

## Dodatek z dwudziestej ósmej listy propozycji

Zachowano numer wybranego punktu.

### 6. Alternatywne wyjścia

- [ ] Zbudować w ProjectMER kilka nowych dróg ucieczki, np. kanał w HCZ i szyb w Entrance, jako schematy wczytywane przy starcie rundy.
- [ ] Otwierać wyjście dopiero po wieloetapowym zadaniu, np. odkręceniu trzech zaworów w różnych strefach. Postęp zadania pokazywać w hincie wszystkim ludziom.
- [ ] Co tydzień aktywować inne wyjście. Harmonogram i lista wyjść w YAML.
- [ ] Ucieczka alternatywnym wyjściem liczy się jak zwykła ucieczka: zmiana roli, statystyki, kontrakty i warunki końca rundy. Sprawdzić na dwóch klientach, że schemat nie blokuje istniejących przejść i jest usuwany przy końcu rundy.

## Ulepszenia istniejących systemów i planu (trzydziesta lista)

Zachowano numery wybranych punktów.

### 1. Tablet podpięty pod gracza

- [ ] Złożyć tablet w jeden obiekt-rodzica z bryłami i TextToy jako dziećmi, zamiast przesuwać każdą część w `Tablet.Tick` co tick. Przy animacji wysuwania i chowania podpinać go pod gracza. W trakcie obsługi kotwiczyć go w świecie zgodnie z punktem „Klikalny tablet”, bo celowanie w przyciski wymaga panelu, który nie obraca się razem z kamerą.
- [ ] Sprawdzić na dwóch klientach z pingiem powyżej 50 ms, czy panel nadąża za obrotem kamery w pionie i poziomie, oraz porównać ruch sieciowy przed i po zmianie w panelu Admin.
- [ ] Ten sam mechanizm wykorzystać w dronie z mapą 3D.

### 2. Kontrakty: wybór 1 z 3

- [ ] Przy pierwszej roli w rundzie pokazać trzy kontrakty o różnej rzadkości. Gracz wybiera jeden w tablecie lub komendą `.kontrakt [1–3]`. Bez wyboru w ciągu 30 s przydzielić losowy z trzech.
- [ ] Zastąpić obecne przelosowanie wyborem. Zachować rezygnację przez `.kontrakt odrzuc` i limit jednej wypłaty w rundzie.

### 3. Skrzynki: animacja, gwarancja i nowe nagrody

- [ ] Pokazywać otwieranie jako przewijany pasek nagród z użyciem `HintAnimation`, zakończony podświetleniem wylosowanej pozycji w kolorze rzadkości. Wynik losować przed animacją, a animacja tylko go pokazuje.
- [ ] Dodać gwarancję rzadkiej nagrody po ustawionej liczbie skrzynek bez niej. Licznik zapisywać w profilu. Pokazywać szanse i stan licznika przed zakupem.
- [ ] Dodać do puli towarzyszy, efekty zTrack, ozdoby i zestawy muzyczne. Rzadki drop ogłaszać na serwerze.

### 4. Moneta: album efektów

- [ ] Zapisywać w profilu efekty monety, które gracz już wylosował. Pokazywać w tablecie album 50 efektów z zakrytymi nieodkrytymi pozycjami.
- [ ] Za odkrycie wszystkich efektów z grupy (pozytywne, neutralne, negatywne) i za cały album przyznawać tytuł. Wylosowanie najrzadszych efektów ogłaszać na serwerze.

### 12. Aplikacja „Wygląd”

- [ ] Zebrać w jednej aplikacji tabletu liczniki zTrack, towarzyszy, aurę prestiżu, ozdoby, zestawy muzyczne oraz obecne tytuły, kolory i odznaki.
- [ ] Umożliwić zapis zestawów wyglądu osobno dla ludzi i dla SCP, przełączanych automatycznie przy odrodzeniu.
- [ ] Każda pozycja ma podgląd przed zakupem lub założeniem.

### 14. Battle Pass 2.0 na nowych systemach

- [ ] Wyzwania sezonowe korzystają z nowych systemów, np. ucieczka alternatywnym wyjściem, 50 eliminacji bronią z licznikiem zTrack, osiągnięcie 10. poziomu towarzysza lub złożenie kodu gildii.
- [ ] Nagrody obejmują towarzyszy, doświadczenie towarzyszy, efekty zTrack, ozdoby, zestawy muzyczne i sezonowe motywy tabletu, oprócz obecnych zCoinów, XP i przedmiotów.

#### Wygląd aplikacji Battle Pass w tablecie

Projekt korzysta z obecnej budowy tabletu: rama i tło z brył, boczny pasek aplikacji, linia nagłówka i jeden TextToy z treścią. Kolory pochodzą z obecnej palety, z dodatkiem złota dla ścieżki premium.

| Element | Kolor |
| --- | --- |
| Tło panelu / pola | `#0E141C` / `#17232D` |
| Rama | `#26363F` |
| Akcent i postęp | `#55E4C1` lub akcent motywu tabletu |
| Tekst pomocniczy | `#95AABC` |
| Ścieżka premium | `#E8C66A` |
| Rzadkość: zwykła, rzadka, epicka, legendarna, mityczna | `#95AABC`, `#4FA3FF`, `#B07CFF`, `#FFB347`, `#FF5D73` |

- [ ] **Nagłówek:** nazwa i numer sezonu, czas do końca („14 dni 6 h”) oraz poziom gracza w dużej cyfrze. Pod nim pasek postępu do następnego poziomu, wypełniany animacją po powrocie z rundy.
- [ ] **Tor nagród:** pięć poziomów naraz jako karty z brył. Górny rząd to ścieżka darmowa, dolny premium ze złotym obramowaniem. Bieżący poziom jest większy i podświetlony akcentem. Karty są w kolorze rzadkości nagrody, a odebrane mają znacznik i przygaszone tło. Zablokowana ścieżka premium pokazuje kłódkę i cenę.
- [ ] **Poziomy specjalne:** co 10 poziomów szersza karta „kamień milowy”. Na poziomach z wyborem nagrody karta dzieli się na dwie lub trzy opcje.
- [ ] **Podgląd 3D:** po wybraniu karty z towarzyszem, ozdobą lub motywem tabletu obok toru pojawia się mały obracający się model z brył podpiętych pod tablet. Zestaw muzyczny odtwarza krótką próbkę przez SpeakerToy tylko dla gracza.
- [ ] **Sterowanie:** ← i → przewijają tor, ↑ i ↓ przełączają ścieżkę darmową i premium, Enter odbiera nagrodę lub otwiera podgląd. Klawisze takie jak w obecnym tablecie.
- [ ] **Zakładki:** Nagrody, Wyzwania (dzienne, tygodniowe, weekendowe i sezonowe z paskami postępu) oraz Archiwum poprzednich sezonów.
- [ ] **Odebranie nagrody:** krótki rozbłysk w kolorze rzadkości, dźwięk z SpeakerToy i hint z nazwą nagrody. Przy awansie poziomu w trakcie rundy tylko mały hint, bez otwierania tabletu.
- [ ] **Motyw sezonu:** każdy sezon ma własny akcent i grafikę nagłówka. Zakupiony motyw tabletu zmienia kolory całej aplikacji.
- [ ] Sprawdzić czytelność tekstu i kolorów na dwóch klientach oraz liczbę brył całej aplikacji, w tym podglądu 3D.

### 15. Wspólny moduł nagrywania

- [ ] Przygotować jeden moduł zapisu pozycji i kierunku graczy co około 0,1 s z buforem ostatnich minut rundy oraz odtwarzania przez Dummy.
- [ ] Oprzeć na nim ślady poległych, zagranie rundy, ducha rekordzisty i powtórki statystyczne z punktu 15.
- [ ] Ograniczyć pamięć bufora i liczbę jednocześnie odtwarzanych Dummy. Wykluczyć Dummy z liczby graczy, ról, statystyk i warunków rundy.

## Klikalny tablet

W preview.2 zaznaczenia dotyczą implementacji. Kliknięcia, proporcje obrazu, prywatność i audio czekają na weryfikację w grze. Pole SSS można wypełnić po ręcznym otwarciu ustawień serwera. Dostępne są bieżące ścieżki Battle Passa i podgląd tekstowy kosmetyków. Rozszerzenia z kolejnych wersji pozostają do realizacji.

Cała obsługa tabletu ma być możliwa w grze: klikanie przycisków, przełączanie ustawień, edycja tabel i wpisywanie tekstu. Konsola gracza i Remote Admin zostają tylko jako zapas. Obecne klawisze nawigacji nadal działają.

### Wskazywanie i klikanie

- [x] Po otwarciu zakotwiczyć tablet w świecie przed graczem, na wysokości oczu. Panel nie obraca się razem z kamerą, więc gracz wskazuje elementy celownikiem jak na prawdziwym ekranie.
- [x] Gdy gracz odejdzie dalej niż około 1,5 m lub odwróci się o więcej niż około 100°, płynnie przenieść panel z powrotem przed niego. Jeżeli przed graczem stoi ściana, ustawić panel bliżej albo zamknąć go z komunikatem.
- [x] Klikać klawiszem z ustawień serwera (SSS), np. „Tablet: kliknij”, który gracz przypisuje w menu ustawień. Po naciśnięciu serwer liczy promień z kamery do płaszczyzny panelu i uruchamia element pod kursorem. Puszczenie klawisza też jest przesyłane, więc przytrzymanie może oznaczać inną akcję, np. szybkie zwiększanie wartości.
- [x] Opisywać każdą stronę jako listę prostokątów elementów w układzie panelu. Wyszukiwanie elementu pod kursorem wydzielić do logiki testowanej w `tests/`. Przyciski nie potrzebują osobnych obiektów w świecie.
- [x] Przyjmować kliknięcia tylko od właściciela otwartego tabletu i tylko wtedy, gdy kursor trafia w panel. Ograniczyć częstotliwość kliknięć, aby przytrzymanie nie zalewało serwera.
- [x] Co tick liczyć promień z kamery właściciela do płaszczyzny panelu i podświetlać wskazywany element zmianą koloru tła. W miejscu trafienia pokazywać mały kursor.
- [x] Odtwarzać krótki dźwięk kliknięcia przez SpeakerToy tylko dla właściciela, z wyłączeniem w ustawieniach gracza.

### Kontrolki

- [ ] Przyciski, przełączniki wł./wył., pola wyboru, listy rozwijane, suwaki z przyciskami − i + oraz zakładki.
- [x] Przewijanie długich list strzałkami na krawędzi panelu i paskiem przewijania, w który można kliknąć.
- [ ] Tabele z klikalnymi wierszami i komórkami. Kliknięcie komórki zaznacza ją, a obok pojawia się edytor zależny od typu: liczba (− i + oraz klawiatura numeryczna), przełącznik, lista wartości, kolor (paleta) albo tekst.
- [x] Okno potwierdzenia z przyciskami „Potwierdź” i „Anuluj” zastępuje obecne powtórne potwierdzenie w ciągu 5 s przy zakupach i operacjach administracyjnych.

### Wpisywanie tekstu

- [x] Klawiatura ekranowa z polskimi znakami, cyframi, spacją, kasowaniem i podglądem tekstu dla wyszukiwania, gildii, kodów, wiadomości i kwot.
- [ ] Podłączyć klawiaturę do nazw i opisów zTrack oraz imion towarzyszy po wdrożeniu tych systemów.
- [ ] Do dłuższych tekstów pole tekstowe w ustawieniach serwera (SSS), otwierane z tabletu z informacją, co jest edytowane. Po zatwierdzeniu wartość wraca do tabletu.
- [ ] Wszystkie wpisy przechodzą przez te same limity długości i filtr zakazanych słów co obecne komendy.

### Zakres

- [ ] Przenieść na klikalny interfejs wszystkie aplikacje: sklep (z koszykiem i wyszukiwarką), rozwój, kontrakty, osiągnięcia, styl i aplikację „Wygląd”, statystyki, gildię, honor, ustawienia, Battle Pass oraz zakładkę Admin.
- [x] W zakładce Admin umożliwić w grze edycję sald i XP, tworzenie kodów, uruchamianie incydentów i wydarzeń oraz zmianę wybranych wartości konfiguracji w tabelach. Zmiany zapisywać w audycie, a trwałe ustawienia w YAML.
- [ ] Ograniczyć liczbę brył na stronę. Zmierzyć ruch sieciowy i TPS przy kilku otwartych tabletach.
- [ ] Sprawdzić w EXILED 9.15.3 i LabAPI 1.1.7, czy klawisz SSS przesyła naciśnięcie i puszczenie oraz czy pola tekstowe SSS są dostępne. Przetestować na dwóch klientach opóźnienie kliknięcia, trafianie w małe przyciski, prywatność panelu przy dołączeniu drugiej osoby oraz zamykanie przy zmianie roli i śmierci.

## Dodatki z trzydziestej pierwszej listy propozycji

Zachowano numery wybranych punktów.

### 3. Powrót po przerwie: polecający

- [ ] Gracz może wskazać w tablecie znajomego nieaktywnego od co najmniej 14 dni. Gdy znajomy wróci i rozegra 5 rund, polecający dostaje nagrodę.
- [ ] Jedno polecenie na wracającego gracza i limit poleceń na tydzień. Obie osoby muszą mieć trwały profil. Wykluczyć polecanie własnych kont, zgodnie z zasadami z punktu 7.

### 4. Drzewko umiejętności: zapisane buildy

- [x] Umożliwić zapis kilku zestawów drzewka umiejętności i przełączanie ich w lobby lub jako obserwator.
- [x] Przyznawać jeden darmowy reset drzewka w sezonie. Kolejne resety płatne.

## Dodatki z piątej listy propozycji

### 3. zArtifacts — unikatowe artefakty serwerowe

- [ ] Ograniczyć łączną liczbę egzemplarzy każdego artefaktu na całym serwerze. Uwzględniać przedmioty graczy offline i przedmioty w schowkach.
- [ ] Każdemu egzemplarzowi przypisać unikalny numer seryjny, datę pierwszego odkrycia, historię właścicieli, listę rozegranych rund i certyfikat autentyczności.
- [ ] Przygotować dla każdego rodzaju artefaktu model 3D, dedykowaną animację prezentacji i opis fabularny.
- [ ] Sprawdzić zachowanie limitów przy jednoczesnym odbiorze ostatniego egzemplarza, przeniesieniu między graczami i restarcie serwera.

| Artefakt | Limit egzemplarzy na serwer |
| --- | ---: |
| Korona Administratora Placówki | 1 |
| Zegarek Pierwszego Dyrektora | 3 |
| Kryształ Rzeczywistości | 5 |
| Księga Zapomnianych | 10 |
| Złota Moneta Fundacji | 25 |
| Fragment Pustki | 50 |

## Audyt danych i wydajności • 2.1.0-preview.1

Zaznaczenie oznacza obecność zmiany w kodzie. Próby wymagające klientów gry wymieniono osobno.

- [x] Oddzielić profil DNT od nieudanego zapisu wcześniejszej sesji i przetestować powrót z DNT po awarii.
- [x] Indeksować członkostwo i zapisywać tylko zmienioną gildię. Zachować migrację z guilds.yml.
- [x] Wznawiać naliczanie punktów gildii po przerwanym rozliczeniu kontraktu.
- [x] Utrwalić listę wypłat sezonowych. Łączyć zmianę salda i wykreślenie nagrody w jednej transakcji.
- [x] Przenieść potwierdzenia API do osobnych plików i zachować jednokrotny odbiór.
- [x] Przenieść kopię dobową poza aktywną rundę. Pominąć zbędne aktualizacje nieruchomego tabletu.
- [ ] Zweryfikować karty, ramkę, prywatność, ustawienia, HUD i ruch Mirror na dwóch klientach.
- [ ] Zmierzyć TPS i pamięć przy 0, 1, 5 i 10 otwartych tabletach i po 100 cyklach otwarcia.
