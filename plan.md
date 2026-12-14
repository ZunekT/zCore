# Plan rozwoju zCore 2.1–3.5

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
