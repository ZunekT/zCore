# zFramework — plan własnego forka EXILED

**Status** · Projekt architektury i API do wdrożenia. Nazwa robocza to zFramework. Przykłady pokazują proponowane kontrakty. Nie są częścią wydanej biblioteki zCore.

Podstawą jest [ExMod-Team/EXILED v9.15.3](https://github.com/ExMod-Team/EXILED/tree/v9.15.3), commit `4b59d10a1fd5d491e9ded4866431cb72512f7b0a`. Zachowano numerację raportu. Zgodnie z decyzją właściciela pominięto punkty 12 i 19. Numery rozdziałów [planu zCore](../plan.md) mają osobne znaczenie.

## 1. Cel

Udostępnić pluginom wspólne usługi techniczne. Przykładowo autor sklepu definiuje towary i ceny, a framework zapewnia obsługę przycisków, transakcji i zdarzeń. Drugi plugin może zareagować na zakup bez odwoływania się do prywatnych klas sklepu.

## 2. Punkt wyjścia

- [ ] Zachować istniejące projekty `Exiled.API`, `Exiled.Events`, `Exiled.Loader`, `Exiled.CustomItems`, `Exiled.CustomRoles`, `Exiled.Permissions`, instalator i przykłady.
- [ ] Odtworzyć kompilację oryginału przed zmianami. [EXILED.props](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/EXILED.props) wskazuje .NET Framework 4.8, C# 13 i Harmony 2.2.2.
- [ ] Spisać wersje gry, LabAPI i bibliotek referencyjnych dla każdej kompilacji. Uwzględnić zdarzenia przekazywane przez LabAPI, aby uniknąć podwójnej obsługi.

## 3. Struktura projektu

| Warstwa | Projekty i odpowiedzialność |
|---|---|
| EXILED | Oryginalne biblioteki, przestrzenie nazw i publiczne sygnatury potrzebne pluginom społeczności |
| Framework | `API`, `Runtime`, `Events`, `Patching`, `Networking`, `Storage`, `Configuration`, `Diagnostics`, `Localization` |
| Moduły | `UI`, `Audio`, `Entities`, `Items`, `Roles`, `Abilities`, `Interactions`, `Administration` |
| Integracje | Współpraca z LabAPI i opcjonalnym RueI |
| Narzędzia | Instalator, przykłady pluginów, testy i dokumentacja publicznych kontraktów |

- [ ] Rozdzielić interfejsy od implementacji. Zacząć od niewielkiej liczby bibliotek i jednego pakietu instalacyjnego.
- [ ] Uruchamiać jedną dystrybucję EXILED na serwerze. Testować pluginy skompilowane dla oryginalnego EXILED również bez rekompilacji.
- [ ] Zachować decyzję o jednym API zCore 2.0. Zgodność z pluginami EXILED jest osobnym zagadnieniem.

## 4. Podział odpowiedzialności z zCore

| Co wydzielić | Co pozostaje po stronie pluginów rozgrywki |
|---|---|
| Profile, kolejka zapisu, migracje, kopie, transakcje, potwierdzenia | Schemat danych kariery, reguły sezonu, progi i nagrody |
| Rejestry, zdarzenia, konfiguracja, walidacja, tłumaczenia | Definicje produktów, 25 specjalizacji, osiągnięcia, misje i kontrakty |
| Renderowanie HUD i tabletu, klawiatura, obsługa kliknięć, powiadomienia | Układ aplikacji zCore, treść sklepu, podsumowania rundy i rankingi |
| Audio, prywatne obiekty, interakcje, NPC i hologramy | Wybrane nagrania, dialogi, nagrody i zasady prezentowania najlepszych graczy |
| Mechanizmy walut, umiejętności, odnowienia i modyfikatorów | zCoiny, XP, ceny, balans, relikty, konkretne efekty i zasady gildii |
| Diagnostyka, statystyki techniczne i audyt | Raporty ekonomii i decyzje administracyjne |

- [ ] Przenosić usługi pojedynczo przez adaptery. Dla każdego salda i profilu wyznaczyć jednego właściciela zapisu. Porównywać odczyty przed przełączeniem.

## 5. Harmony i transpilery

- [ ] Najpierw sprawdzić dostępność właściwego zdarzenia LabAPI lub EXILED. Własne operacje pluginów publikują zdarzenia bezpośrednio w kodzie.
- [ ] Używać `Prefix` do warunków wstępnych, `Postfix` do odczytu wyniku, `Finalizer` do obsługi wyjątków i sprzątania. Samo wywołanie `Postfix` nie dowodzi sukcesu operacji.
- [ ] Użyć `Transpiler` tylko wtedy, gdy potrzebne miejsce znajduje się wewnątrz cudzej metody. Transpiler przekształca IL podczas tworzenia zmodyfikowanej metody. Wstawione wywołanie może następnie działać przy każdym jej wykonaniu.
- [ ] Rozważyć `Reverse Patch` przy konieczności uzyskania dostępu do konkretnej implementacji. Opisać zachowanie wobec innych patchy i wersji Harmony.
- [ ] Dla każdego transpilera określić sygnaturę celu i oczekiwaną liczbę dopasowań. Dopasowywać sekwencje po metodach, polach i typach za pomocą `CodeMatcher` lub odpowiednika dostępnego w używanej wersji.
- [ ] Zweryfikować bilans stosu IL na każdej ścieżce, etykiety, cele skoków i granice bloków wyjątków. W razie niejednoznaczności zachować wejściowe instrukcje i zgłosić niezgodność. Sprawdzić ponowne składanie patchy po zmianie listy właścicieli.

Źródła techniczne — [transpilery Harmony](https://harmony.pardeike.net/articles/patching-transpiler.html), [CodeInstruction](https://harmony.pardeike.net/articles/patching-transpiler-codes.html), [przykład w EXILED](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.Events/Patches/Events/Player/ChangingNickname.cs).

## 6. Patch Manager

W [Patcher.cs](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.Events/Features/Patcher.cs) metoda `Patch(IExiledEvent)` łapie wyjątek i zapisuje błąd. W [Event.cs](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.Events/Features/Event.cs) i [Event<T>](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.Events/Features/Event%7BT%7D.cs) po powrocie ustawiane jest `Patched = true`. W efekcie nieudana instalacja może zostać oznaczona jako zakończona.

- [ ] Dodać `PatchDescriptor`, `PatchRegistry`, `PatchValidator`, `PatchDependencies`, `PatchResult` i diagnostykę. Każdy wpis opisuje ID, autora, właściciela Harmony, moduł, wersje gry, metodę, typ, priorytet, zależności, czas instalacji i ostatni błąd.
- [ ] Obsłużyć stany `Pending`, `Validating`, `Applied`, `Disabled`, `Incompatible`, `Conflict`, `Failed`, `Removed`. Potwierdzić obecność wymaganych patchy właściwego właściciela oraz wynik walidacji każdego transpilera.
- [ ] Zachować dynamiczne ładowanie. Zależny event zgłasza gotowość po powodzeniu wszystkich wymaganych patchy. Awaria pojedynczej funkcji nie powinna wyłączać niezależnych modułów.
- [ ] Wykrywać duplikaty, kolejność `Before` i `After` oraz nakładające się modyfikacje. Wycofywać wyłącznie własne zmiany. Zachować patche współdzielone przez inne aktywne funkcje.
- [ ] Udostępnić panel i komendy `zf patches list`, `failed`, `conflicts`, `info <id>`, `owners <id>`, `validate`, `report`.
- [ ] Testować brak metody, zmienione przeciążenie, zero lub dwa dopasowania IL, wyjątek przy częściowej instalacji, drugi plugin modyfikujący tę samą metodę i ponowne włączenie modułu.

## 7. Własne eventy tworzone przez pluginy

**Każdy plugin może zdefiniować, zarejestrować i publikować własny typ zdarzenia.** Framework dostarcza rejestr i reguły wywołań. Zdarzenia sklepu należą do sklepu, a zdarzenia przepustki do modułu Battle Passa. Dodanie wydarzenia gildii lub minigry nie wymaga kolejnego wydania forka.

### 7.1. Kontrakt i cykl życia

- [ ] Udostępnić `Define<T>`, `Subscribe<T>` i publikowanie przez uchwyt właściciela. Identyfikator ma format `plugin.obszar.zdarzenie.v1`. Zgodność sprawdzać po ID, wersji i typie kontraktu. Konflikt zgłosić przy rejestracji.
- [ ] Dzielić publiczne typy argumentów między nadawcą i odbiorcą przez wspólny kontrakt załadowany raz. Nie wymagać referencji do implementacji pluginu. Opisać, które pola są opcjonalne i kiedy zwiększyć wersję kontraktu.
- [ ] Powiązać definicje i subskrypcje z właścicielem. Zwracać `IDisposable`, zwalniać zasoby przy wyłączeniu, odrzucać publikację starym uchwytem i blokować podwójną rejestrację. Obsłużyć brak opcjonalnego dostawcy.
- [ ] Zapewnić priorytety `Lowest → Low → Normal → High → Highest → Monitor` i stałą kolejność przy remisach. Monitor widzi wynik i nie może zmieniać decyzji. Dopuścić rejestrację atrybutem `[Subscribe]` oraz jawnie z kodu.
- [ ] Oddzielić zdarzenia anulowalne od powiadomień o wyniku. Pierwsze anulowanie jest ostateczne. Wejściowe kwoty oraz ID są tylko do odczytu. Zmianę ceny, jeżeli zostanie dopuszczona, trzeba ponownie potwierdzić przed zakupem.
- [ ] Decyzje przed transakcją wykonywać synchronicznie na wątku gry. Błąd obowiązkowego walidatora blokuje transakcję. Wyjątek obserwatora po sukcesie odnotować i kontynuować pozostałe subskrypcje.
- [ ] Wykrywać rekurencję, mierzyć czas handlerów, udostępnić filtry gracza i roli oraz ślad decyzji. Argumenty dla profili DNT nie mogą powodować trwałego zapisu danych identyfikujących.
- [ ] Rozróżnić `OperationId` operacji, `EventId` powiadomienia i `CorrelationId` łączący zdarzenia. Ponowienie tej samej operacji ma zwracać dotychczasowy wynik bez kolejnej wypłaty.

### 7.2. Przykłady użycia proponowanego API

Przykład autorskiego wydarzenia klubu. Obydwa pluginy korzystają z tej samej definicji `ClubJoined`. Kod ilustruje projekt publicznego API.

```csharp
// Kontrakt publiczny
public sealed class ClubJoined
{
    public ClubJoined(string playerId, string clubId)
    {
        PlayerId = playerId;
        ClubId = clubId;
    }

    public string PlayerId { get; }
    public string ClubId { get; }
}

// W pluginie klubu, podczas rejestracji
var joined = Events.Define<ClubJoined>("club.members.joined.v1");

// Po zatwierdzeniu członkostwa
joined.Publish(new ClubJoined(playerId, clubId), operationId);

// W osobnym pluginie z zadaniami
var subscription = Events.Subscribe<ClubJoined>(
    "club.members.joined.v1",
    e => Missions.Record(e.PlayerId, "join_club", e.ClubId));
```

Przykład walidatora zakupów i reakcji na odbiór nagrody. Identyfikator odbioru pozwala rozliczyć osiągnięcie tylko raz.

```csharp
var guard = Events.Subscribe<BuyingProduct>("shop.product.buying.v1", e =>
{
    if (e.ProductId == "club.badge" && e.Profile.Level < 2)
        e.Cancel("Wymagany jest poziom 2.");
});

var rewards = Events.Subscribe<BattlePassRewardReceived>(
    "pass.reward.received.v1",
    e => Achievements.RecordOnce(e.PlayerId, "pass_collector", e.ReceiptId));
```

### 7.3. Katalog startowy

| Przed operacją, z możliwością anulowania | Po sukcesie | Po niepowodzeniu |
|---|---|---|
| `BuyingProduct` | `ProductBought` | `ProductPurchaseFailed` |
| `ReceivingBattlePass` | `BattlePassReceived` | `BattlePassReceiveFailed` |
| `ReceivingBattlePassReward` | `BattlePassRewardReceived` | `BattlePassRewardFailed` |
| `GrantingXp` | `XpGranted` | `XpGrantFailed` |
| `JoiningGuild` | `GuildJoined` | `GuildJoinFailed` |
| `CompletingContract` | `ContractCompleted` | `ContractCompletionFailed` |
| `UnlockingAchievement` | `AchievementUnlocked` | `AchievementUnlockFailed` |
| `EquippingRelic` | `RelicEquipped` | `RelicEquipFailed` |
| `SelectingSubclass` | `SubclassSelected` | `SubclassSelectionFailed` |
| `OpeningTablet` | `TabletOpened` | `TabletOpenFailed` |

Odrzucenie operacji przez regułę biznesową otrzymuje powód `Cancelled`. Odbiorcy muszą móc odróżnić tę decyzję od braku środków, błędu zapisu, zmiany ceny i utraty połączenia.

### 7.4. Zakupy i Battle Pass w zCore

- [ ] Przenieść obecne zdarzenia z [API 2.0](API.md) do wspólnego mechanizmu. Jedna operacja ma jedno miejsce podejmowania decyzji, niezależnie od komendy, tabletu, koszyka i ustawień serwera.
- [ ] `BuyingProduct` przekazuje produkt, walutę, cenę końcową, źródło zakupu i migawkę profilu. Po walidacji ponownie sprawdzić cenę, dostępność i saldo. `ProductBought` potwierdza wydanie i rozliczenie. Każdy element koszyka ma własne ID operacji.
- [ ] `BattlePassReceived` oznacza aktywację przepustki dla konkretnego gracza, sezonu i ścieżki. Przekazać źródło aktywacji, np. zakup, prezent albo administrację. Ponowne logowanie gracza nie oznacza nowej aktywacji.
- [ ] `BattlePassRewardReceived` oznacza odbiór jednej nagrody. Przekazać sezon, próg, ścieżkę, ID nagrody, potwierdzenie, źródło odbioru i faktycznie wydane składniki. Nie zgłaszać anulowanych XP jako wypłaconych.
- [ ] `BattlePassRewardsClaimed` podsumowuje zbiorczy odbiór. Osobno zwraca elementy wydane, oczekujące, anulowane i nieudane. Bonusy naliczać na podstawie indywidualnych potwierdzeń. Uwzględnić odbiór ręczny i rozliczenie końca sezonu.
- [ ] Przed wdrożeniem zdarzeń sukcesu poprawić ścieżki w `Shop.TryBuy`, `BattlePass.TryBuyPremium`, `Claim` i `GiveLeftovers`. Obecne `ProfileStore.Save` ma wynik `void` i może pozostawić profil oczekujący na ponowny zapis. Sam powrót z tej metody nie potwierdza trwałego rozliczenia.
- [ ] Dla trwałych nagród powiązać potwierdzenie z zapisem operacji. Dla efektów w świecie gry opisać odrębną procedurę odzyskiwania po przerwaniu wydania. Transakcja bazy nie wycofuje automatycznie zmian w Unity.

### 7.5. Testy odbiorowe eventów

1. Plugin A rejestruje nowe zdarzenie, plugin B odbiera je bez zmian w kodzie frameworka. Po przeładowaniu B reakcja zachodzi raz.
2. Walidator blokuje zakup. Nie zmieniają się saldo, limity i stan produktu. Obserwator otrzymuje przyczynę.
3. W koszyku dwie pozycje przechodzą, trzecia zostaje odrzucona. Dokładnie dwa zdarzenia sukcesu mają różne ID operacji.
4. Gracz aktywuje premium i odbiera trzy nagrody, jedna oczekuje na miejsce w ekwipunku. Wynik obejmuje jedną aktywację, dwa odbiory i jedno podsumowanie.
5. Po restarcie ponowienie zgłoszenia z tym samym potwierdzeniem nie przyznaje drugiego bonusu. Brak miejsca na dysku nie generuje fałszywego sukcesu.
6. Wyjątek w obserwatorze po zakupie nie cofa poprawnego rozliczenia ani nie blokuje kolejnego obserwatora. Monitor nie może odwołać wcześniejszego weta.

## 8. Player API

- [ ] Udostępnić kontekst gracza z profilem, sesją, danymi, ustawieniami, uprawnieniami, statystykami i powiadomieniami. Moduły mogą dostarczać UI, HUD, audio, interakcje, ekwipunek, kosmetyki, umiejętności, efekty i odnowienia.
- [ ] Rozróżnić zakres danych `Life`, `Round`, `Session`, `Season` i `Persistent`. Czyścić stan po odpowiedniej zmianie roli, końcu rundy, rozłączeniu lub zmianie sezonu.
- [ ] Udostępniać bezpieczne migawki profilu, sprawdzać ważność sesji po powrocie z operacji asynchronicznej i udokumentować zachowanie dla NPC, hosta i DNT.

## 9. Interfejsy użytkownika

- [ ] Zbudować komponenty panelu, przycisku, etykiety, paska postępu, przełącznika, suwaka, listy wyboru, przewijania, pola tekstowego, siatki, zakładek, okna potwierdzenia, podpowiedzi i klawiatury.
- [ ] Uzupełnić zestaw o powiadomienia, ranking, slot ekwipunku, odliczanie, wskaźnik ładowania i obsługiwane przez klienta symbole graficzne.
- [ ] Obsłużyć HUD, tablet, terminale, panele w świecie gry, pływające napisy, dialogi, widoki administracji i interfejs lobby.
- [ ] Wydzielić z zCore układ elementów, tekst TextToy, obudowę z brył, obsługę wejścia, animacje, widoczność, odświeżanie zmienionej zawartości i usuwanie obiektów.
- [ ] Weryfikować zgodność ze standardowym klientem. Zachować obsługę klawiaturą i komendami, jeśli wskazywanie celownikiem jest niedostępne.

## 10. Networking API

- [ ] Udostępnić widoczność obiektu dla właściciela, drużyny, listy graczy, wszystkich lub wszystkich poza wskazanym graczem. Testować późne dołączenie i ponowne połączenie.
- [ ] Wykorzystać prywatne obiekty do hologramów, znaczników zadań, podpowiedzi i paneli. Osobno sprawdzać prawo do interakcji i zachowanie kolizji.
- [ ] Grupować zmiany, pomijać identyczne wartości, kontrolować częstotliwość odświeżania, odległość, priorytet i budżet komunikatów. Mierzyć liczbę i rozmiar komunikatów dla każdego modułu.

## 11. Audio API

- [ ] Oprzeć przesyłanie audio na [SpeakerToy i obsłudze odbiorców w EXILED](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.API/Features/Toys/Speaker.cs).
- [ ] Obsłużyć prywatne i przestrzenne źródła, muzykę, otoczenie, interfejs, narratora, ogłoszenia, efekty i tutorial. Zapewnić osobne poziomy głośności i wyciszenie.
- [ ] Dodać buforowanie nagrań, ich kolejność, pauzę, pętle, płynne przejścia i synchronizację napisów. Udokumentować kodowanie, czas transmisji i własność identyfikatorów kontrolerów.
- [ ] Testować odbiorców na dwóch klientach, przerwanie nagrania i zwolnienie głośnika. Dla prywatnego dźwięku pusta lista nie może skutkować wysyłką do wszystkich.

## 13. Encje, NPC i hologramy

- [ ] Wspólny uchwyt encji opisuje ID, właściciela, transformację, widoczność, komponenty, ważność i sprzątanie zasobów. Obsłużyć postacie, NPC, hologramy, bryły, tekst, głośniki, światła i terminale.
- [ ] Udostępnić hologram z rolą, nazwą, podpisem, animacją unoszenia i możliwością personalizacji przez uprawnionego gracza. Przykładem jest podium najlepszych graczy.
- [ ] Zweryfikować przezroczystość modeli na zwykłym kliencie. Przy ograniczeniach klienta zapewnić czytelny wariant z podpisem i obsługiwanym efektem wizualnym.

## 14. CustomItems

- [ ] Rozszerzyć [Exiled.CustomItems](https://github.com/ExMod-Team/EXILED/tree/v9.15.3/EXILED/Exiled.CustomItems) o komponenty, odrębne ID definicji i egzemplarza, właściciela, datę zdobycia, poziom, trwałość, metadane, historię zmian właściciela, wygląd i zdarzenia.
- [ ] Zachować tożsamość egzemplarza podczas zmian reprezentacji. Testować rozłączenie, ponowne wczytanie i usunięcie dodatku definiującego przedmiot.
- [ ] Udostępnić dziesięć poziomów rzadkości. Poniższa przykładowa pula należy do konfiguracji rozgrywki. Suma wynosi 100%.

| Rzadkość | Szansa |
|---|---:|
| Common | 45% |
| Uncommon | 25% |
| Rare | 15% |
| Epic | 8% |
| Legendary | 4% |
| Mythic | 2% |
| Exotic | 0,8% |
| Ancient | 0,17% |
| Divine | 0,029% |
| Singular | 0,001% |

## 15. CustomRoles, podklasy i modyfikatory

- [ ] Rozszerzyć [Exiled.CustomRoles](https://github.com/ExMod-Team/EXILED/tree/v9.15.3/EXILED/Exiled.CustomRoles). Rozdzielić rolę, podklasę, specjalizację, umiejętność, cechę, relikt, zestaw wyposażenia, frakcję, modyfikator i efekt.
- [ ] Dla każdej właściwości opisać wartość bazową, kolejność bonusów stałych i procentowych, limity, źródło, zasady łączenia, wygaśnięcie i usunięcie wpływu jednego pluginu.
- [ ] Testować kilka źródeł tego samego bonusu i wyłączenie jednego z nich w trakcie rundy.

## 16. Storage API

- [ ] Rejestrować typowane dane pluginu w odrębnej przestrzeni nazw, np. `ztutorial.progress`. Wersjonować schematy i testować migracje na kopii.
- [ ] Zapewnić YAML i opcjonalne SQLite, kolejkę zapisów, spójne transakcje, potwierdzenia, kopie, cache, import, eksport i odzyskiwanie po przerwaniu zapisu. W dalszym etapie ocenić MySQL lub PostgreSQL dla kilku serwerów.
- [ ] Uwzględnić DNT, jednoczesne logowanie, nieważne sesje i brak dostępu do bazy. Zmiany stanu Unity pozostają na wątku gry.

## 17. Ekonomia jako usługa

- [ ] Zdefiniować publiczne kontrakty rejestracji walut, portfeli graczy i gildii, przelewów, depozytów, rezerwacji, podatków, limitów i historii transakcji.
- [ ] Zapobiegać podwójnym wypłatom przez trwały klucz operacji. Powiązać zdarzenia końcowe z potwierdzeniem transakcji.
- [ ] Udostępnić dane o źródłach emisji i wycofaniu waluty. Ceny dynamiczne i reguły ekonomiczne ustala plugin serwera.

## 18. Usługi i wstrzykiwanie zależności

- [ ] Rejestrować interfejsy i implementacje, dostarczać zależności przez konstruktor, wykrywać cykle oraz rozróżniać wymagane i opcjonalne usługi.
- [ ] Wykryć brak zgodnej wersji przed uruchomieniem modułu. Podawać czytelny łańcuch zależności i wyłączać moduły w odwrotnej kolejności.
- [ ] Przypisać usłudze właściciela. Wyrejestrować jej zdarzenia i zasoby przy wyłączeniu pluginu.

## 20. Profiler

- [ ] Mierzyć czas handlerów, operacji zapisu, obsługi UI i logiki modułów. Zbierać P50, P95, P99, maksimum, liczbę błędów oraz długość kolejki zapisu.
- [ ] Rejestrować liczbę aktywnych encji i coroutine, ruch sieciowy oraz alokacje tam, gdzie środowisko udostępnia wiarygodne pomiary.
- [ ] Udostępnić lekki tryb stały i szczegółowe profilowanie na żądanie. Osobno zmierzyć narzut profilera i pokazać, których kosztów nie można przypisać do konkretnego pluginu.

## 21. Plugin Loader

- [ ] Rozwinąć [Exiled.Loader](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.Loader/Loader.cs) o zależności, kontrolę wersji, wykrywanie duplikatów, izolację błędów uruchamiania, raport czasu ładowania, sumy kontrolne i start minimalny.
- [ ] Dodać `zf plugins list`, `info`, `dependencies`, `enable`, `disable`, `reload`, `errors`. Ograniczyć komendy zmieniające stan do uprawnionych administratorów i rejestrować wynik.
- [ ] Rozróżnić odświeżanie konfiguracji, ponowną inicjalizację modułu i wymianę DLL. W środowisku .NET Framework wyłączenie pluginu nie gwarantuje zwolnienia zestawu z pamięci.

## 22. Docelowy podział zCore

| Obszar | Kandydaci na moduły |
|---|---|
| Koordynacja, administracja, statystyki | zCore, zAdministration, zStatistics |
| Progresja i kolekcja | zProgression, zSkills, zAchievements, zPass, zContracts, zCosmetics |
| Ekonomia i społeczność | zEconomy, zShop, zGuilds, zSocial |
| Doświadczenie gracza | zTablet, zLobby, zTutorial, zMinigames, zEvents |
| Zawartość | zRelics, zItems |

- [ ] Zacząć od kilku granic wewnątrz projektu. Wydzielać osobne pluginy wtedy, gdy zyskują niezależny cykl wydawniczy lub są używane na różnych serwerach. Zachować prostą instalację.

## 23. Ryzyka i aktualizacje

| Ryzyko | Plan ograniczenia |
|---|---|
| Zmiana gry, LabAPI lub IL | Przypięte wersje, analiza różnic, walidacja sygnatur, test uruchomienia |
| Konflikty Harmony | Raport właścicieli i kolejności, test ze współdzielonym celem |
| Niezgodność z pluginami społeczności | Zestaw testów binarnych i scenariusze z popularnymi pluginami |
| Wycieki pamięci lub spadek wydajności | Wielokrotne cykle włączania i wyłączania, profilowanie i pomiary na serwerze |
| Utrata danych | Kopie, próbna migracja, porównanie sald i przećwiczony powrót do poprzedniej wersji |
| Koszt utrzymania forka | Małe zmiany w oryginalnych projektach, własne moduły i dokumentowane różnice |

- [ ] Prowadzić aktualizacje przez `upstream-sync → compatibility-tests → development → stable`. Po aktualizacji gry sprawdzić referencje, kompilację, metody, IL, start serwera, zdarzenia, pluginy i rozgrywkę. Dopiero po tych testach opublikować wydanie.

## 24. Licencja

- [ ] Zachować [licencję EXILED v9.15.3](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/LICENSE) CC BY-SA 3.0, informacje o autorach, odnośnik do oryginału i opis zmian. Przed dystrybucją zweryfikować obowiązki ShareAlike dla adaptacji.
- [ ] Sprawdzić oddzielnie licencje zależności i zasady Northwood dla bibliotek gry. Własne pluginy utrzymywać w osobnych repozytoriach i ocenić warunki ich dystrybucji.

## 25. Kolejność wydań

| Wersja | Zakres | Kryterium przejścia |
|---|---|---|
| 0.1 | Fork, kompilacja, wersjonowanie, CI, rejestr usług | Serwer uruchamia dotychczasowe pluginy testowe |
| 0.2 | Patche, transpilery i własne eventy | Test dwóch niezależnych pluginów, zakupów i Battle Passa oraz błędu częściowego patchowania |
| 0.3 | Profile, migracja, konfiguracja, tłumaczenia | Odtworzenie kopii i odrzucenie błędnej konfiguracji bez częściowego zastosowania |
| 0.4 | HUD, tablet, wejście, widoczność i sieć | Test na dwóch klientach i pomiar ruchu przy kilku otwartych panelach |
| 0.5 | Audio, encje, hologramy, NPC, interakcje i dialogi | Prywatny odbiór audio i pełne sprzątanie po rundzie |
| 0.6 | Przedmioty, podklasy, relikty, umiejętności i modyfikatory | Test współpracy kilku dodatków i ponownego połączenia |
| 0.7 | Migracja modułów zCore | Zgodność sald, uprawnień, postępu i potwierdzeń |
| 1.0 | Stabilizacja, dokumentacja, instalator, aktualizacje | Test obciążeniowy, test aktualizacji i odtworzenia poprzedniego wydania |

## 26. Orientacyjna skala

Pierwotny raport szacował pełny wariant na 32–67,5 tys. nowych linii, bez kodu EXILED, testów i pluginów rozgrywki. Zakres od tego czasu się zmienił. Przeliczyć go po prototypach 0.1 i 0.2, uwzględniając kod ponownie użyty z zCore. Podstawą oceny postępu są kryteria z tabeli wydań.

## 27. Pierwsza demonstracja

Na osobnym serwerze testowym uruchomić wersję bazową EXILED oraz dwa małe pluginy. Pierwszy publikuje zdarzenie zakupu. Drugi blokuje zakup poniżej wymaganego poziomu i reaguje na odebranie nagrody Battle Passa. Pokazać w diagnostyce właściciela eventu, kolejność handlerów, przyczynę odmowy i numer potwierdzenia. Po wyłączeniu drugiego pluginu sprawdzić, że rejestr nie przechowuje jego procedur.

Po tej demonstracji porównać koszt utrzymania forka z kosztem oddzielnych modułów. Zostawić w samym forku wyłącznie zmiany, które wymagają dostępu do wnętrza EXILED.

## 35. Zaawansowany system uprawnień

- [ ] Rozszerzyć `Exiled.Permissions` o dziedziczenie grup, uprawnienia czasowe oraz warunki zależne od fazy rundy, poziomu, roli i reputacji. Wykrywać cykle dziedziczenia podczas walidacji.
- [ ] Udostępnić pluginom wspólną metodę sprawdzania uprawnień do komendy, przycisku, operacji API lub konkretnego zasobu. Wynik powinien zawierać decyzję, przyczynę oraz regułę, która przesądziła o wyniku.
- [ ] Ustalić jednoznaczną kolejność reguł. Jawna odmowa ma pierwszeństwo przed odziedziczoną zgodą. Brak danych wymaganych przez regułę blokuje chronioną operację. Ponowić sprawdzenie przy potwierdzeniu zakupu lub akcji administracyjnej.
- [ ] Dodać limity działań administracyjnych, historię zmian i komendę `zf permission explain <gracz> <uprawnienie>`. Szczegóły cudzych uprawnień udostępniać wyłącznie uprawnionym administratorom.
- [ ] Publikować `PermissionGranted`, `PermissionRevoked` i `PermissionExpired`. Usuwać nieaktualne decyzje z pamięci podręcznej po zmianie warunków.

Przykład reguły dla dostępu do oferty premium. Wszystkie trzy warunki muszą być spełnione.

```yaml
permissions:
  economy.premium_shop:
    minimum_level: 20
    required_group: vip
    minimum_reputation: 100
```

**Test odbiorowy** — gracz otwiera ofertę, a przed potwierdzeniem wygasa jego członkostwo VIP. Zakup zostaje odrzucony bez pobrania środków. Administrator może sprawdzić przyczynę odmowy.

## 37. Achievement Builder — kreator osiągnięć

- [ ] Udostępnić definicje osiągnięć z trwałym ID, wersją, tłumaczeniami, ikoną, opisem, progami i nagrodami. Generować widok postępu w tablecie na podstawie definicji.
- [ ] Obsłużyć osiągnięcia progresywne, sekretne, sezonowe i grupowe. Pozwolić łączyć warunki operacjami „wszystkie” i „dowolny” oraz liczyć unikalne wystąpienia.
- [ ] Pozwolić pluginom wskazywać własne zdarzenia z rozdziału 7. Postęp naliczać po potwierdzeniu operacji. Przykładowo `ProductBought` liczy zakup, a `BuyingProduct` pozwala go dopiero zatwierdzić.
- [ ] Rozdzielić postęp i odbiór nagrody. Nadawać nagrodę raz na właściciela, osiągnięcie, próg i ewentualny sezon. Uwzględnić ponowienia po restarcie oraz zdarzenia z innych serwerów.
- [ ] Publikować `AchievementProgressChanged`, `UnlockingAchievement`, `AchievementUnlocked` i `AchievementRewardClaimed`. Obliczać rzadkość jako udział uprawnionych profili posiadających osiągnięcie. Dla pustej grupy pokazać brak danych. Uwzględnić DNT i ukrycie sekretów.

Przykładowa definicja w proponowanym API liczy dziesięć różnych potwierdzeń odbioru nagrody Battle Passa w jednym sezonie.

```csharp
Achievements.Create("club.collector")
    .Name("Kolekcjoner sezonu")
    .Seasonal()
    .CountDistinct<BattlePassRewardReceived>(
        e => e.PlayerId, e => e.Season, e => e.ReceiptId)
    .Goal(10)
    .RewardTitle("kolekcjoner")
    .Register();
```

**Test odbiorowy** — po dziewięciu odbiorach ponowna dostawa tego samego eventu nie zmienia postępu. Dziesiąte unikalne potwierdzenie odblokowuje tytuł raz. Zbiorczy event odbioru nie zwiększa licznika ponownie.

## 40. Remote API — integracje zewnętrzne

- [ ] Dodać opcjonalny moduł HTTP, domyślnie wyłączony. Pierwszy zakres obejmuje odczyt danych dla strony serwera, Discorda, panelu gracza i administracji.
- [ ] Wersjonować kontrakty, określić format odpowiedzi i błędów, filtrowanie, paginację i limity żądań. Stosować uwierzytelnienie, zakresy dostępu, szyfrowanie połączeń zewnętrznych i audyt bez sekretów.
- [ ] Zwracać wyłącznie pola dopuszczone dla danego odbiorcy. Wykluczyć dane DNT i respektować prywatność profili. Statystyki publiczne oddzielić od danych administracyjnych.
- [ ] Odczytywać gotowe migawki danych z czasem ich utworzenia. Wątek HTTP nie może bezpośrednio operować na obiektach Unity. Ograniczyć czas oczekiwania na odpowiedź.

| Proponowany endpoint | Zawartość | Odbiorca |
|---|---|---|
| `GET /api/v1/server/status` | Dostępność, stan rundy, liczba graczy | Monitor serwera |
| `GET /api/v1/players` | Dozwolone pola widocznych profili | Uprawniony panel |
| `GET /api/v1/statistics` | Zbiorcze statystyki | Strona serwera |
| `GET /api/v1/economy` | Emisja, wycofane środki i agregaty | Panel ekonomii |
| `GET /api/v1/leaderboards` | Stronicowane rankingi | Strona i Discord |
| `GET /api/v1/plugins` | Wersje i status modułów | Administracja |

**Test odbiorowy** — wyłączony moduł nie otwiera portu. Integracja uprawniona tylko do rankingów nie odczyta listy pluginów. Niedostępność panelu zewnętrznego nie zatrzymuje rundy.

## 41. Multi-Server API — sieć serwerów

- [ ] Udostępnić wspólne profile, portfele, gildie, znajomych, pocztę, rankingi, wydarzenia, powiadomienia i osiągnięcia. Dla każdego typu danych określić zakres lokalny lub globalny.
- [ ] Użyć wspólnej bazy serwerowej z rozdziału 16 dla globalnych operacji. Ustalić właściciela zapisu, kontrolę wersji profilu i sposób rozstrzygania równoległych logowań. Lokalne SQLite pozostawić do obsługi pojedynczych instancji.
- [ ] Rozszerzyć rejestr eventów o jawnie udostępnione kontrakty sieciowe. Przesyłać dane, wersję, `ServerId`, `EventId`, `OperationId` i `CorrelationId`. Nie wysyłać referencji do obiektów gry.
- [ ] Zapisać zdarzenie wychodzące wraz z transakcją. Po odzyskaniu połączenia ponowić dostawę. Odbiorca rozpoznaje duplikaty i ignoruje przestarzałe wersje stanu. Wymagać uwierzytelnienia instancji i listy dozwolonych nadawców dla danego typu zdarzenia.
- [ ] Zdarzenia anulowalne obsługiwać u właściciela operacji, a między serwerami rozsyłać potwierdzony wynik. Przy utracie dostępu do wspólnego salda wstrzymać zależne zakupy. Zachować działanie niezależnych funkcji lokalnych.

Przykładowo `SeasonStarted` aktualizuje numer sezonu na wszystkich instancjach, a `BattlePassReceived` odświeża status premium gracza po zmianie serwera.

**Test odbiorowy** — gracz aktywuje premium na serwerze A i przechodzi na B. Po przerwie w łączności B otrzymuje dwie kopie tego samego zdarzenia. Gracz zachowuje jeden zakup, jeden dostęp i jedną nagrodę.

## 42. Feature Flags — kontrolowane udostępnianie funkcji

- [ ] Rejestrować flagi z unikalną nazwą, właścicielem, wartością domyślną, opisem i terminem przeglądu. Obsłużyć grupy, wskazane serwery oraz procent graczy.
- [ ] Przypisywać profil do grupy testowej stabilnie na podstawie identyfikatora flagi i profilu. Zwiększenie udziału z 20% do 40% zachowuje dotychczasowych testerów. Użytkownikom DNT udostępnić wariant domyślny bez trwałego przypisania.
- [ ] Oddzielić dostęp testowy od uprawnień z rozdziału 35. Flaga nie przyznaje uprawnień administracyjnych ani płatnych korzyści.
- [ ] Umożliwić wyłączenie funkcji bez wymiany DLL, rejestrować zmiany i publikować `FeatureFlagChanged`. Ustalić bezpieczny moment zmiany wariantu dla otwartych ekranów i trwających operacji.
- [ ] Porównywać liczbę błędów, czas obsługi i wykorzystanie funkcji między wariantami. Stosować zbiorcze pomiary z rozdziału 20.

```yaml
features:
  new_tablet:
    enabled: true
    rollout_percent: 20
  experimental_inventory:
    enabled: true
    groups: [tester, developer]
```

**Test odbiorowy** — po ponownym połączeniu gracz zachowuje wariant tabletu. Po wyłączeniu flagi następne otwarcie używa wersji domyślnej. Zmiana wariantu podczas potwierdzania zakupu nie może spowodować drugiego obciążenia.

## 46. Custom GameMode API — własne tryby gry

- [ ] Udostępnić klasę `GameMode`, rejestrację przez `[GameMode("id")]`, nazwę, minimalną liczbę graczy i wywołania `OnStarted` oraz `OnEnded`. Sprawdzić wymagania przed głosowaniem i ponownie przed startem.
- [ ] Obsłużyć wybór przez głosowanie, losowanie lub decyzję administratora. Przy remisie lub utracie wymaganej liczby graczy skorzystać z ustalonego wariantu rezerwowego.
- [ ] Pozwolić trybowi określić podział drużyn, zasady odradzania, dostępność przedmiotów, warunki zwycięstwa, HUD i statystyki. Po zakończeniu lub błędzie inicjalizacji zwolnić zasoby trybu i przywrócić poprzednie ustawienia.
- [ ] Publikować `GameModeSelecting`, `GameModeSelected`, `GameModeStarting`, `GameModeStarted`, `GameModeEnding` i `GameModeEnded`. Przekazywać ID trybu i rundy oraz powód zakończenia.

**Test odbiorowy** — wygrywa tryb wymagający ośmiu osób. Po wyjściu ósmej osoby przed startem serwer uruchamia tryb rezerwowy. Poprzedni HUD i reguły nie zostają w kolejnej rundzie.

## 48. Inventory Framework — wirtualne ekwipunki

- [ ] Obsłużyć plecak, magazyn osobisty i gildyjny, skrzynkę odbiorczą, depozyt oraz kolekcje sezonowe, kosmetyczne i reliktów. Określić właściciela, prawa dostępu, pojemność i zasady łączenia stosów.
- [ ] Renderować wirtualny ekwipunek w tablecie. Udostępnić sortowanie, dzielenie stosów i przenoszenie. Przy każdej operacji sprawdzać uprawnienia, wersję zawartości i dostępne miejsce na serwerze.
- [ ] Zachować ID egzemplarza z rozdziału 14 podczas zmiany właściciela lub reprezentacji. Zapisywać historię transferów. Zarezerwowany przedmiot wykluczyć z kolejnego transferu.
- [ ] Publikować `InventoryOpening`, `InventoryOpened`, `MovingItem`, `ItemMoved`, `InventoryFull` i `InventoryClosed`.

**Test odbiorowy** — dwie osoby próbują pobrać ten sam egzemplarz z magazynu gildii. Po odświeżeniu obu widoków i restarcie ma on dokładnie jednego właściciela.

## 49. Trading API — wymiana między graczami

- [ ] Pozwolić pluginom rejestrować wymienialne przedmioty, waluty i kosmetyki wraz z regułami sprawdzania własności, rezerwacji, rozliczania i zwalniania zasobów.
- [ ] Pokazać obu stronom oferty, podatki i wynik netto. Akceptacja dotyczy konkretnej wersji oferty. Każda zmiana zawartości lub opłat unieważnia obie zgody.
- [ ] Po obustronnej zgodzie ponownie sprawdzić zasoby i miejsce docelowe. Zatwierdzić obie strony wymiany w jednej transakcji. Przy przerwaniu przed zatwierdzeniem zwolnić rezerwacje, a po zatwierdzeniu odtworzyć wynik z potwierdzenia.
- [ ] Powiązać historię z `TradeId`. Publikować `TradeOffered`, `TradeChanged`, `TradeAccepted`, `CompletingTrade`, `TradeCompleted` i `TradeCancelled`.

**Test odbiorowy** — po pierwszej akceptacji druga osoba zmienia kwotę i traci połączenie. Żaden zasób nie zmienia właściciela i żadna blokada nie pozostaje aktywna.

## 50. Marketplace API — rynek graczy

- [ ] Udostępnić oferty sprzedaży, kupna, zakup natychmiastowy i aukcje. Każda oferta określa zasób, walutę, cenę, opłaty, termin wygaśnięcia i zasięg lokalny lub sieciowy.
- [ ] Zarezerwować wystawiony egzemplarz lub środki kupującego. Przy przebiciu oferty zwolnić poprzednią rezerwację. Obsłużyć wygaśnięcie, anulowanie i rozliczenie przy nieobecności jednej ze stron.
- [ ] Udostępnić obserwowanie ofert, powiadomienia, historię i średnią cenę zakończonych sprzedaży dla porównywalnych przedmiotów w tej samej walucie.
- [ ] Dla rynku sieciowego wykorzystać rozdział 41. Publikować `ListingCreated`, `BidPlaced`, `BidOutbid`, `ListingSold`, `ListingExpired` i `ListingCancelled` z ID oferty.

**Test odbiorowy** — dwaj gracze na różnych serwerach jednocześnie kupują ten sam przedmiot. Tylko jedna transakcja dochodzi do skutku, a środki drugiego gracza pozostają dostępne.

## 51. Mailbox API — poczta i załączniki

- [ ] Przygotować szablony wiadomości systemowych, prywatnych, gildyjnych i międzyserwerowych. Obsłużyć odbiorców offline, termin ważności i potwierdzenia odczytu.
- [ ] Udostępnić załączniki walutowe, przedmiotowe i kosmetyczne przez Reward API. Każdy załącznik ma własne potwierdzenie. Otwarcie wiadomości nie oznacza odebrania nagrody.
- [ ] Ustalić sposób zwrotu niewydanych zasobów po wygaśnięciu. Nie usuwać nierozliczonych załączników przy porządkowaniu skrzynki. Chronić treść prywatnych wiadomości w logach i uwzględniać DNT.
- [ ] Publikować `MailSending`, `MailReceived`, `MailOpened`, `AttachmentClaiming`, `AttachmentClaimed` i `MailExpired`.

**Test odbiorowy** — gracz offline otrzymuje wiadomość z dwiema nagrodami. Pierwszą odbiera przed rozłączeniem. Po powrocie może odebrać wyłącznie drugą.

## 52. Notification Center API — centrum powiadomień

- [ ] Zapewnić wspólny interfejs dla tytułu, treści, kategorii, priorytetu, czasu wyświetlania, dźwięku i odbiorców. Obsłużyć komunikaty informacyjne, ekonomiczne, społeczne, administracyjne, fabularne, krytyczne i dotyczące osiągnięć.
- [ ] Łączyć podobne komunikaty według odbiorcy, źródła, typu i krótkiego okna czasowego. Ograniczyć liczbę jednoczesnych wpisów. Respektować wyciszenie, ustawienia HUD i preferencje dostępności.
- [ ] Udostępnić historię w tablecie. Rozdzielić `NotificationQueued`, `NotificationMerged`, `NotificationShown` i `NotificationDismissed`. Łączenie komunikatów dotyczy wyłącznie prezentacji.

**Test odbiorowy** — pięć wypłat po 10 XP daje jeden komunikat o 50 XP i pięć potwierdzeń w historii operacji. Ważny komunikat administracyjny zachowuje odrębny wpis.

## 57. Custom Progression API — ścieżki rozwoju

- [ ] Udostępnić rejestr niezależnych ścieżek z ID, właścicielem, limitem poziomów, krzywą XP, progami, prestiżem, nagrodami i rankingiem. Obsłużyć konto, gildię, rolę, specjalizację, reputację, kolekcję, handel i sezon.
- [ ] Przypisać postęp do gracza lub grupy oraz określić zasady zmiany sezonu. Walidować dodatnie, rosnące progi i obsłużyć awans przez kilka poziomów jedną wypłatą.
- [ ] Używać `GrantingXp`, `XpGranted` i `XpGrantFailed` z rozdziału 7 z polem `TrackId`. Dodać `LevelChanging`, `LevelChanged`, `MaxLevelReached` i `PrestigeCompleted`. Wypłaty kolejnych progów przekazywać do Reward API.

**Test odbiorowy** — jedna operacja awansuje gracza o trzy poziomy mistrzostwa. Każdy przekroczony próg wydaje nagrodę raz, a poziom konta pozostaje bez zmian.

## 58. Reward API — wspólne wydawanie nagród

- [ ] Pozwolić pluginom rejestrować składniki nagród obejmujące waluty, XP, przedmioty, osiągnięcia, kosmetyki, odznaki, tytuły, dostępy, punkty rozwoju i przepustki.
- [ ] Przyjąć stabilny `OperationId` całego pakietu i osobne ID składników. Zwracać wynik każdego składnika oraz zbiorczy stan pakietu. Powtórzenie operacji z inną zawartością pod tym samym ID musi zgłosić konflikt.
- [ ] Potwierdzać trwałe wypłaty razem ze zmianą danych. Dla wydania w świecie gry zachować stan oczekujący do potwierdzenia. Przy braku miejsca przekazać uprawnienie do odbioru do poczty bez tworzenia drugiej nagrody.
- [ ] Publikować `GrantingReward`, `RewardComponentGranted`, `RewardPending`, `RewardGranted` i `RewardGrantFailed`. Zdarzenie pełnego sukcesu wymaga potwierdzenia wszystkich składników.

**Test odbiorowy** — pakiet zawiera 50 zCoin i przedmiot. Przy pełnym ekwipunku gracz otrzymuje środki oraz jeden załącznik. Ponowienie operacji po restarcie nie dodaje środków ani drugiej wiadomości.

## 59. Loot Table API — tabele losowania

- [ ] Rejestrować wersjonowane pule z wagami, dziesięcioma rzadkościami z rozdziału 14, warunkami, gwarancjami i ochroną przed duplikatami. Obsłużyć zagnieżdżone pule oraz licznik zwiększający szansę po serii nieudanych prób.
- [ ] Wykrywać cykle, ujemne i niepoprawne wagi oraz brak możliwego wyniku po filtracji. Pokazać efektywne prawdopodobieństwa po zastosowaniu warunków i gwarancji.
- [ ] Zapisać wynik losowania i zmianę licznika przed wydaniem nagrody przez Reward API. Przy ponowieniu użyć zapisanego wyniku. Publikować `LootRolling`, `LootRolled` i `LootRollFailed`.
- [ ] Dodać `zf loot simulate <id> <liczba>` z opcjonalnym ziarnem i raportem rozkładu. Symulacja miliona prób ma działać poza wątkiem gry na kopii definicji, bez wypłat i zmian rzeczywistych liczników.

**Test odbiorowy** — ta sama wersja puli, stan wejściowy i ziarno dają powtarzalną symulację. Przerwane wydanie nagrody po wznowieniu zachowuje wcześniej wylosowany egzemplarz.

## 60. Statistics API — statystyki pluginów

- [ ] Rejestrować typowane liczniki, sumy, wartości bieżące i rekordy osobiste. Każda definicja zawiera jednostkę, właściciela, zakres danych, widoczność i sposób agregacji.
- [ ] Obsłużyć okresy dzienne, tygodniowe, miesięczne, sezonowe i całkowite. Określić strefę czasową oraz zasady przypisywania spóźnionych zdarzeń. Rozpoznawać ponowienia po `EventId`.
- [ ] Udostępniać historię, porównania, dane dla rankingów i dozwolone agregaty w Remote API. Respektować prywatność i DNT. Publikować `StatisticChanged`, `PersonalBestReached` i `StatisticsPeriodClosed`.

**Test odbiorowy** — zdarzenie sprzed północy dociera dwa razy po zmianie dnia. Wlicza się raz do właściwego dnia i raz do wyniku całkowitego.

## 61. Custom Leaderboards API — własne rankingi

- [ ] Udostępnić rejestr rankingów graczy i grup. Definicja wskazuje źródło danych, kierunek sortowania, zasady remisów, limit miejsc, okres, zakres serwerów i prywatność.
- [ ] Korzystać ze wspólnej migawki wyników dla tabletu, HUD, hologramów, konsoli, Discorda, strony i administracji. Zachować indeks pozycji oraz historię liderów.
- [ ] Publikować `RankChanged`, `LeaderboardLeaderChanged` i `LeaderboardFinalized`. Przy zamknięciu okresu zapisać ostateczną klasyfikację przed przyznaniem nagród przez Reward API.

**Test odbiorowy** — przy remisie wszystkie widoki pokazują identyczną kolejność. Ponowne uruchomienie rozliczenia po awarii nie wypłaca drugi raz nagrody za to samo miejsce.

## 62. Custom Shop API — niezależne sklepy

- [ ] Udostępnić sklepy z własnym ID, walutą, kategoriami, motywem, ofertami sezonowymi i indywidualnymi. Obsłużyć pakiety, limity, historię, rotację, ceny dynamiczne, rabaty, kody, koszyk i zwroty.
- [ ] Powiązać wycenę z wersją oferty, ceną końcową, walutą, podatkiem, rabatem, graczem i terminem ważności. Zmiana warunków wymaga nowego potwierdzenia. Zapewnić spójne zasady dla komend, tabletu i menu serwera.
- [ ] Udostępnić `ShopOpening`, `ShopOpened`, `ProductViewing`, `ProductViewed`, `CalculatingPrice`, `PriceCalculated`, `ApplyingDiscount`, `DiscountApplied`, `AddingToCart`, `RemovingFromCart` i `ShopClosed`.
- [ ] Zachować jedną ścieżkę `BuyingProduct` → `ProductBought` albo `ProductPurchaseFailed` z rozdziału 7. Dodać `RefundingProduct` i `ProductRefunded` powiązane z pierwotnym potwierdzeniem. Ustalić możliwość zwrotu wykorzystanych składników pakietu.

**Test odbiorowy** — po otwarciu koszyka wygasa rabat. Gracz widzi nową cenę i musi ją ponownie zaakceptować. Jedna pozycja generuje jeden zakup, a dwukrotna prośba o jej pełny zwrot prowadzi do jednej wypłaty.

## 63. Battle Pass Framework — wiele przepustek

- [ ] Rejestrować przepustki sezonowe, wydarzeń, gildii, nowych graczy, specjalizacji i rocznicowe. Każda ma własne ID, okres aktywności, wymagania, ścieżki darmową i premium, poziomy, postęp i nagrody.
- [ ] Oprzeć postęp na rozdziale 57, a wypłaty na rozdziale 58. Klucz odbioru zawiera odbiorcę, ID przepustki, edycję, ścieżkę i ID nagrody. Obsłużyć dostęp wsteczny do osiągniętych progów po zakupie premium.
- [ ] Zachować `ReceivingBattlePass`, `BattlePassReceived` i `BattlePassReceiveFailed` dla aktywacji dostępu. Dodać `BattlePassXpGranting`, `BattlePassXpGranted` i `BattlePassTierReached` z ID przepustki. Każda zmiana XP ma jeden zapis i jedno ID operacji.
- [ ] Dla pojedynczej nagrody użyć `ReceivingBattlePassReward`, `BattlePassRewardReceived` i `BattlePassRewardFailed`. Odbiór zbiorczy kończyć przez `BattlePassRewardsClaimed`. Osiągnięcia z rozdziału 37 liczą tylko indywidualne potwierdzenia.
- [ ] Rozróżnić ukończenie, wygaśnięcie i reset przez `BattlePassCompleted`, `BattlePassExpired` i `BattlePassReset`. Zachować historię poprzedniej edycji i określić zasady obsługi nieodebranych nagród.

**Test odbiorowy** — gracz ma dwie aktywne przepustki z nagrodą o tym samym ID na poziomie 5. Może odebrać obie po jednej sztuce. Wygaśnięcie przepustki wydarzenia nie zeruje postępu sezonowego.

## 66. Party API — grupy graczy

- [ ] Udostępnić tworzenie grupy, zaproszenia z terminem ważności, limit miejsc, status gotowości, lidera i przekazanie przywództwa. Obsłużyć grupy publiczne, prywatne i dostępne dla znajomych.
- [ ] Zapewnić wspólne dołączanie do rozgrywki i przekazywanie składu do innych pluginów. Zmiana składu unieważnia potwierdzenia gotowości. Przy odejściu lidera wybrać następcę albo rozwiązać pustą grupę.
- [ ] Przez Multi-Server API utrzymywać jedno ID grupy i wersję składu. Dla wspólnych zadań i nagród zapisywać listę uprawnionych uczestników w chwili rozliczenia. Zapobiegać ponownej wypłacie po przejściu na inny serwer.
- [ ] Publikować `PartyCreating`, `PartyCreated`, `PartyInviting`, `PartyJoining`, `PartyJoined`, `PartyMemberLeft`, `PartyReadyChanged`, `PartyLeaderChanged` i `PartyDisbanded`.

**Test odbiorowy** — dwie osoby na różnych serwerach przyjmują zaproszenie na ostatnie miejsce. Dołącza jedna z nich. Po wyjściu lidera pozostaje jeden następca, a gracze ponownie potwierdzają gotowość.

## 67. Friends API — znajomi i prywatność

- [ ] Obsłużyć zaproszenia, akceptację, odrzucenie, wycofanie, usunięcie znajomego, prywatne ulubione i blokowanie użytkowników. Przyjąć jedną relację dla pary kont, niezależnie od kierunku zaproszenia.
- [ ] Udostępnić status obecności i zaproszenia do wspólnej gry. Wyświetlać aktualny serwer wyłącznie za zgodą gracza. Po zablokowaniu użytkownika natychmiast wstrzymać zaproszenia oraz ujawnianie mu obecności i lokalizacji.
- [ ] Rejestrować wspólne rundy, poziom znajomości, rocznice oraz osiągnięcia pary. Ustalić minimalny udział w rundzie i liczyć jej ID tylko raz. Respektować DNT oraz zasady przechowywania danych.
- [ ] Stosować identyczne reguły widoczności w tablecie, Remote API i sieci serwerów. Publikować `FriendRequestSent`, `FriendRequestAccepted`, `FriendRemoved`, `FriendBlocked` i `FriendshipLevelReached` tylko dla uprawnionych odbiorców.

**Test odbiorowy** — po wycofaniu zgody na pokazywanie serwera znajomy nie odczyta lokalizacji ani z tabletu, ani z API. Blokada unieważnia oczekujące zaproszenie również na drugiej instancji.

## 69. Ranked API — rozgrywki rankingowe

- [ ] Rejestrować osobne rankingi dla trybów gry z własnymi progami, algorytmem Elo, Glicko-2 lub implementacją pluginu, liczbą meczów kwalifikacyjnych i zasadami sezonu.
- [ ] Ustalić obsługę rozłączeń, powrotów, remisów i anulowanych meczów. Zapisać skład, wynik, wersję algorytmu i zmianę punktów każdego gracza pod wspólnym `MatchId`. Zatwierdzać wynik meczu raz dla całej sieci.
- [ ] Udostępnić historię, awanse, degradacje i klasyfikację końcową przez Statistics API oraz Custom Leaderboards API. Nagrody sezonowe rozliczać na zamkniętej klasyfikacji przez Reward API.
- [ ] Publikować `PlacementCompleted`, `RatingChanged`, `RankPromoted`, `RankDemoted` i `RankedSeasonClosed`. Oddzielić rangę gracza od miejsca w tabeli.

Przykładowa konfiguracja startowa przewiduje 1000 punktów i pięć meczów kwalifikacyjnych. Progi są konfigurowalne.

| Ranga | Punkty |
|---|---:|
| Iron | 0–499 |
| Bronze | 500–799 |
| Silver | 800–1099 |
| Gold | 1100–1399 |
| Platinum | 1400–1699 |
| Diamond | 1700–1999 |
| Master | 2000–2299 |
| Grandmaster | 2300–2599 |
| Elite | 2600–2999 |
| Ascendant | 3000+ |

**Test odbiorowy** — po rozłączeniu i powrocie gracza serwer dwukrotnie przesyła wynik piątego meczu. Kwalifikacja kończy się raz, a historia zawiera jedną zmianę punktów. Anulowany mecz nie zmienia rankingu.

## 70. Tournament API — turnieje

- [ ] Udostępnić turnieje automatyczne i prowadzone przez administratora. Obsłużyć pojedynczą i podwójną eliminację, system każdy z każdym, system szwajcarski oraz ligę punktową.
- [ ] Rejestrować uczestników indywidualnych i drużyny z Party API. Zapewnić potwierdzenie obecności, zamknięcie składów, rozstawienie, wolne losy, zasady walkowerów i rozstrzyganie remisów.
- [ ] Generować drabinkę lub pary, przydzielać dostępne instancje serwera i zatwierdzać wyniki pod unikalnym ID meczu. Po awarii odtworzyć ostatni zatwierdzony etap. Korekty administracyjne zapisywać w audycie.
- [ ] Udostępnić historię i widok wyników w tablecie, na stronie oraz w integracji z Discordem. Rozliczyć pulę nagród raz po zatwierdzeniu końcowej klasyfikacji.
- [ ] Publikować `TournamentRegistrationOpened`, `TeamCheckedIn`, `BracketGenerated`, `TournamentMatchAssigned`, `TournamentMatchCompleted`, `TeamAdvanced` i `TournamentCompleted`.

**Test odbiorowy** — w turnieju podwójnej eliminacji dla 16 drużyn po pięciu graczy pierwsza porażka przenosi drużynę do dolnej drabinki. Ponowne odebranie tego samego wyniku po restarcie nie powoduje drugiej porażki ani kolejnego awansu przeciwnika.

## 77. Voting API — głosowania

- [ ] Rejestrować pytanie, opcje, czas trwania, zakres, kryteria uczestnictwa, minimalną frekwencję i zasady remisów. Obsłużyć pojedynczy i wielokrotny wybór, tak lub nie, porządkowanie preferencji oraz głosowanie tajne.
- [ ] Obsłużyć głosowania lokalne, gildyjne i międzyserwerowe. Określić zbiór uprawnionych do obliczania frekwencji, limit wskazań, możliwość zmiany głosu i metodę zliczania preferencji.
- [ ] W głosowaniu tajnym oddzielić potwierdzenie udziału od treści karty. Nie publikować powiązania głosującego z wyborem w eventach, logach ani Remote API. Wyniki na żywo udostępniać zgodnie z regułami danej ankiety.
- [ ] Zachować historię wyników. Po osiągnięciu wymaganej frekwencji wywołać zarejestrowaną akcję zwycięskiej opcji raz, po ponownej walidacji jej dostępności. Obsłużyć brak kworum i anulowanie.
- [ ] Publikować `VoteStarting`, `VoteStarted`, `BallotAccepted`, `VoteEnded`, `VoteCancelled` i `VoteResultApplied`. Głosowanie nad trybem przekazuje wynik do Custom GameMode API.

**Test odbiorowy** — gracz oddaje głos na serwerze A i przechodzi na B. Ponowna próba nie zwiększa liczby kart. Po zamknięciu głosowania wynik jest stosowany raz. Wariant bez kworum pozostawia bieżące ustawienia.

## 86. ZFramework.NPC — towarzysze i wieloetapowe polecenia

**Decyzja projektowa** — rozwinąć obsługę encji z rozdziału 13 przez opcjonalny adapter publicznego API [Michaelihc/SCPSLBot](https://github.com/Michaelihc/SCPSLBot). Zacząć od pokojowego asystenta, który podąża za właścicielem, dostarcza przedmiot w konkretne miejsce i wraca. Zewnętrzne pluginy wydają polecenia przez zFramework. Na pierwszy prototyp nie planujemy forka SCPSLBot ani własnych patchy ruchu.

### 86.1. Granice integracji

| Warstwa | Zakres |
|---|---|
| SCPSLBot na LabAPI | Natywne dummy, nawigacja, ruch, drzwi i windy na dostępnej trasie, status polecenia |
| `INpcProvider` i `ScpSlBotProvider` | Tworzenie, identyfikacja, ruch do punktu lub pokoju, zatrzymanie, odczyt stanu i usuwanie NPC |
| EXILED | Dostęp do postaci przez `ReferenceHub`, sprawdzenie ekwipunku i upuszczenie konkretnego egzemplarza |
| `ZFramework.NPC` | Właściciel, zachowanie, kolejka zadań, weryfikacja celu, interakcje, zdarzenia, diagnostyka, komendy i tablet |
| Pluginy serwera | Definicje postaci, dialogi, cele, uprawnienia, ograniczenia i nagrody |

- [ ] Oprzeć adapter na `BotOrders.SpawnBot`, `MoveTo`, `MoveToRoom`, `Stop`, `TryGetStatus` i `DespawnBot`. Odróżniać NPC zarządzane przez SCPSLBot od innych dummy oraz od graczy. Kontrolować tylko instancje przypisane do danego modułu.
- [ ] Po udanym utworzeniu pokojowego NPC w tym samym cyklu gry wywołać `Stop` lub zlecić pierwszy ruch. Jeśli przejęcie sterowania zawiedzie, usunąć własnego NPC i zgłosić błąd inicjalizacji. Sprawdzić gotowość postaci i nawigacji przed rozpoczęciem zadania.
- [ ] Obsłużyć osobno przyjęcie polecenia, dotarcie i błąd. `MoveToRoom` przyjmuje typ pokoju i może zakończyć ruch po drugiej stronie niedostępnego przejścia względem celu dostawy. Dla konkretnej instancji pokoju wyznaczyć osiągalny punkt i po dotarciu zweryfikować instancję, piętro oraz odległość.
- [ ] Udostępnić listę możliwości dostawcy. Jeśli brakuje SCPSLBot lub danej akcji, pokazać przyczynę niedostępności i pozostawić niezależne usługi zFramework aktywne.

### 86.2. Podążanie i zachowania

- [ ] Przechowywać ID postaci, właściciela, bieżące polecenie, pozycję domową i poprzednie zachowanie. Rozróżnić `Idle`, `Following`, `Moving`, `Waiting`, `Interacting`, `Collecting`, `Delivering`, `Returning`, `Talking`, `Recovering` i `Disabled`.
- [ ] Wybierać osiągalny punkt lekko za graczem i z boku. Przy zakrętach korzystać z ostatnich dostępnych pozycji właściciela. Nie wyznaczać nowej trasy co klatkę. Każde nowe `MoveTo` zastępuje stan poprzedniego polecenia w SCPSLBot.
- [ ] Parametry startowe do testów to odstęp 2,5 m, wznowienie podążania od 3,5 m, kontrola co 0,25 s i zmiana celu o co najmniej 1,5 m. Rozłożyć sprawdzanie różnych NPC w czasie. Dystans mierzyć z uwzględnieniem piętra i przeszkód.
- [ ] Po 3 s bez postępu sprawdzić stan drzwi, windy i trasy. Wykonać najwyżej trzy próby odzyskania ruchu. Rozróżniać oczekiwanie na windę, `FailedOffMesh` i `FailedNoPath`. Po wyczerpaniu prób zatrzymać postać i powiadomić właściciela.
- [ ] Obsłużyć podążanie, oczekiwanie na gracza, powrót do właściciela lub pozycji domowej, prowadzenie do celu, odwiedzanie punktów, wskazywanie celu, komunikaty, dialogi oraz audio. Zweryfikować dostępność każdej akcji na standardowym kliencie.
- [ ] Przewidzieć zachowania dla asystenta, kuriera, przewodnika, instruktora, handlarza, kolekcjonera, magazyniera, recepcjonisty, naukowca, technika, listonosza, organizatora turnieju, bankiera, mistrza gildii i towarzysza kosmetycznego.

### 86.3. Task Builder i dostawa przedmiotu

Proponowany interfejs zFramework dla pluginu zlecającego dostawę. `itemId` wskazuje egzemplarz, a `roomInstance` konkretny pokój bieżącej rundy.

```csharp
npc.CreateTask("delivery")
    .MoveToRoom(roomInstance)
    .MoveTo(dropPoint)
    .DropItemAt(itemId, dropPoint)
    .Say("Przesyłka dostarczona.")
    .ReturnToOwner()
    .OnCompleted(OnReturned)
    .OnFailed(OnTaskFailed)
    .Start();
```

- [ ] Każde zadanie ma ID, priorytet, warunki rozpoczęcia i zakończenia, limit czasu, liczbę ponowień i obsługę przerwania. Statusy to `Pending`, `Running`, `Paused`, `Completed`, `Failed`, `Cancelled` i `TimedOut`. Tylko jeden krok steruje ruchem danego NPC w danej chwili.
- [ ] Sprawdzić właściciela, uprawnienia i dostępność egzemplarza. Zarezerwować go na czas dostawy. Podczas podróży monitorować `IsActive`, `CurrentOrder`, `HasPath`, `DistanceRemaining`, `SecondsSinceProgress`, `StallCount` oraz `FailureReason`.
- [ ] Przed wydaniem ponownie sprawdzić obecność właściwego przedmiotu przez `Player.TryGetItem`, dostępność punktu, podłoże, odległość i brak przeszkody między NPC a celem. Przedmiot pozostaje przy NPC, jeśli dotarcie lub walidacja miejsca się nie powiedzie.
- [ ] Użyć `Player.DropItem(Item)` i sprawdzić zwrócony `Pickup`. Ewentualną korektę pozycji ograniczyć do bezpośredniego otoczenia postaci. Zweryfikować pozycję po zadziałaniu fizyki. Przy niepewnym wyniku sprawdzić ekwipunek i istniejący obiekt przed ponowieniem.
- [ ] Oddzielić potwierdzenie dostawy od powrotu NPC. Błąd drogi powrotnej nie może wywołać ponownego wydania. Po anulowaniu rozliczyć rezerwację i wznowić dozwolone poprzednie zachowanie.
- [ ] Kolejne akcje do weryfikacji obejmują podnoszenie przedmiotów, przekazywanie graczowi, odkładanie do magazynu, obsługę terminali i przycisków. Stosować prawa dostępu i reguły interakcji serwera.

### 86.4. Sterowanie i wydarzenia

- [ ] Dodać aplikację „Towarzysze” z listą własnych NPC, stanem, odległością, zadaniami, ekwipunkiem, historią i ustawieniami. Udostępnić polecenia `.npc follow`, `.npc wait`, `.npc return`, `.npc goto <pokój>`, `.npc deliver <przedmiot> <pokój>`, `.npc inventory`, `.npc tasks` i `.npc cancel`.
- [ ] Przy kilku pasujących pokojach lub egzemplarzach pokazać wybór. Tablet i konsola przekazują zlecenia do tej samej usługi. Ponownie sprawdzać uprawnienia przy wykonaniu.
- [ ] Stosować kontrakty z rozdziału 7. W zdarzeniach przekazywać ID NPC, zadania, kroku i powód zakończenia. Zdarzenia przed operacją mogą ją anulować. Zdarzenia sukcesu wymagają potwierdzonego wyniku.

| Obszar | Proponowane zdarzenia |
|---|---|
| Cykl życia | `NpcSpawning`, `NpcSpawned`, `NpcDespawning`, `NpcDespawned`, `NpcOwnerChanged`, `NpcStateChanged` |
| Ruch | `NpcMovementStarting`, `NpcMovementStarted`, `NpcDestinationReached`, `NpcPathFailed`, `NpcStuck`, `NpcRecovered`, `NpcFollowingPlayer`, `NpcStoppedFollowing` |
| Zadania | `NpcTaskCreating`, `NpcTaskStarted`, `NpcTaskCompleted`, `NpcTaskFailed`, `NpcTaskCancelled`, `NpcTaskPaused`, `NpcTaskResumed`, `NpcTaskTimedOut` |
| Przedmioty i interakcje | `NpcPickingUpItem`, `NpcPickedUpItem`, `NpcDroppingItem`, `NpcDroppedItem`, `NpcDeliveringItem`, `NpcItemDelivered`, `NpcInteracting`, `NpcInteractionCompleted` |

### 86.5. Zgodność i wdrożenie

- [ ] Najpierw sprawdzić wspólny start LabAPI, EXILED i SCPSLBot. [EXILED 9.15.3](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/EXILED.props) deklaruje Harmony 2.2.2, a [sprawdzona wersja SCPSLBot](https://github.com/Michaelihc/SCPSLBot/blob/55ccc13956f109e38247d95300d5eca50cf817c8/SCPSLBot/SCPSLBot.csproj) deklaruje 2.3.6. Sprawdzić faktycznie załadowaną bibliotekę i status patchy obu projektów.
- [ ] Pierwszy test wykonać na wbudowanej nawigacji `Authored`. Porównać z `Runtime` na odrębnym serwerze testowym. Zgodnie z dokumentacją tryb `Runtime` wymaga przygotowania zasobów serwera po aktualizacji gry.
- [ ] Najpierw wykorzystać publiczne API. Jeżeli zabraknie konkretnej funkcji, opisać ograniczenie i rozważyć rozszerzenie u autora. Przed kopiowaniem lub dystrybucją zmodyfikowanego kodu wyjaśnić prawa do SCPSLBot i projektu bazowego. W sprawdzonych drzewach repozytoriów nie znaleziono licencji obejmującej całość kodu.
- [ ] Kolejność prototypu obejmuje zgodność, adapter, utworzenie pasywnej postaci, podążanie, ruch do pokoju, dostawę, kolejkę zadań, eventy oraz tablet. Po rozłączeniu właściciela, zmianie roli, zakończeniu rundy lub wyłączeniu modułu rozliczyć przedmioty i usunąć zasoby powiązane z sesją.

**Testy odbiorowe**

1. Asystent podąża za graczem przez zakręt, drzwi i windę. Po zatrzymaniu właściciela utrzymuje odstęp bez ciągłego ponawiania poleceń.
2. Kurier dostarcza wskazaną latarkę do jednej z dwóch podobnych sal. Na miejscu znajduje się jeden właściwy egzemplarz. Zdarzenie `NpcItemDelivered` występuje raz, nawet gdy powrót się nie powiedzie.
3. Przy niedostępnym pokoju lub celu poza siatką nawigacji NPC zgłasza konkretną przyczynę i zachowuje przedmiot. Anulowanie przez inny plugin zatrzymuje wydanie.
4. Obcy gracz nie może wydać polecenia ani odczytać prywatnego ekwipunku. Po rozłączeniu właściciela nie zostaje aktywne zadanie ani nierozliczona rezerwacja.
5. Zmierzyć czas obsługi, liczbę nowych tras, przypadki utknięcia, ruch sieciowy i stan po sprzątaniu dla 1, 5, 10 i 20 NPC w granicach limitu serwera. Zweryfikować widoczność dostawy z dwóch klientów.

**Źródła** — [API SCPSLBot](https://github.com/Michaelihc/SCPSLBot/blob/55ccc13956f109e38247d95300d5eca50cf817c8/docs/plugin-api.md), [BotOrders](https://github.com/Michaelihc/SCPSLBot/blob/55ccc13956f109e38247d95300d5eca50cf817c8/SCPSLBot/AI/BotOrders.cs), [BotManager](https://github.com/Michaelihc/SCPSLBot/blob/55ccc13956f109e38247d95300d5eca50cf817c8/SCPSLBot/AI/BotManager.cs), [nawigacja](https://github.com/Michaelihc/SCPSLBot/blob/55ccc13956f109e38247d95300d5eca50cf817c8/docs/navigation.md), [EXILED Player](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.API/Features/Player.cs), [EXILED Pickup](https://github.com/ExMod-Team/EXILED/blob/v9.15.3/EXILED/Exiled.API/Features/Pickups/Pickup.cs).

## 101. ZFramework.Replay — nagrywanie rund

- [ ] Rejestrować rundę od rozpoczęcia do zakończenia. W nagłówku zapisać ID serwera i rundy, wersje gry, frameworku i formatu, listę dostawców danych, seed, układ pomieszczeń i lokalne układy współrzędnych.
- [ ] Nadawać każdemu uczestnikowi osobny identyfikator w nagraniu. Zachować historię nicków, kolorów, ról, wejść i wyjść. Rejestrować pozycję, kierunek patrzenia, ruch, animacje dostępne na serwerze, zdrowie, staminę, efekty, ekwipunek oraz interakcje i umiejętności.
- [ ] Zapisywać stan drzwi, wind, przedmiotów, ciał, świateł, alarmów i zdarzeń rundy. Przewidzieć opcjonalny moduł do odczytu transformacji i zmian schematów ProjectMER. Interwencje administracji umieszczać w wydzielonym strumieniu z kontrolą dostępu.
- [ ] Oddzielić zdarzenia odtwarzania dźwięków od komunikacji głosowej. Rejestrację głosu domyślnie wyłączyć. Przed jej uruchomieniem ustalić podstawę przetwarzania, informowanie uczestników, uprawnienia i czas przechowywania. Uwzględnić DNT i minimalizację danych.

**Test odbiorowy** — po wyjściu gracza inna osoba zajmuje ten sam slot. Nagranie zachowuje dwie odrębne historie, w tym zmianę nicku pierwszej osoby. Przy ustawieniach domyślnych plik nie zawiera rozmów.

## 102. Odtwarzanie na osobnym serwerze

- [ ] Dodać polecenia konsoli z kontrolą uprawnień. Obsłużyć `.replay list`, `.replay load 18472`, `.replay play`, `.replay pause`, `.replay speed 0.5`, `.replay seek 08:32` i `.replay stop`.
- [ ] Zweryfikować zgodność mapy, wersji i zasobów. Odtworzyć stan świata i reprezentacje graczy z nickami, wyglądem, rolami i animacjami. Sterować nimi zegarem powtórki z interpolacją ruchu. Przy zmianie roli lub teleportacji przerwać interpolację.
- [ ] Udostępnić swobodną kamerę, śledzenie z trzeciej osoby, widok z góry, orbitę, ścieżki filmowe i automatyczny wybór ujęć. Dla widoku pierwszoosobowego sprawdzić ograniczenia klienta SCP:SL i oznaczyć elementy rekonstruowane. Udostępniać tylko tryby potwierdzone w testach klienta.
- [ ] Odizolować instancję od produkcyjnych baz profili, rankingów i integracji. Przy zatrzymaniu zwolnić zasoby, usunąć obiekty oraz wyczyścić stan odtwarzania.

**Test odbiorowy** — dwóch obserwatorów ogląda tę samą chwilę z różnych kamer. Po pauzie i wznowieniu obaj widzą zgodny stan świata. Wczytanie kolejnej rundy nie pozostawia obiektów poprzedniej.

## 103. Oś czasu i sterowanie

- [ ] Wyświetlić ID rundy, liczbę uczestników, wybraną osobę, jej rolę, zdrowie, pokój, czas, prędkość i tryb kamery. Obsłużyć przeskok o 10 sekund i przejście do sąsiedniego zdarzenia.
- [ ] Dodać prędkości 0,1×, 0,25×, 0,5×, 1×, 2×, 4×, 8× i 16×. Oddzielić zegar nagrania od liczby renderowanych klatek.
- [ ] Filtrować znaczniki śmierci, zmian ról, ucieczek, respawnów, dekontaminacji, głowicy i zdarzeń pluginów. Zgłoszenia i działania obsługi pokazywać wyłącznie uprawnionym osobom. Kontrolę czasu współdzielonej sesji przypisać prowadzącemu.

**Test odbiorowy** — przeskok do znacznika otwiera właściwy moment również po zmianie prędkości. Widz bez uprawnień nie otrzymuje danych o zgłoszeniach.

## 104. Pełne stany, zmiany i strumień zdarzeń

- [ ] Co 5 sekund zapisywać pełny stan graczy, przedmiotów, encji, drzwi i świata. Indeksować czas oraz położenie każdego pełnego zapisu w pliku.
- [ ] Pomiędzy zapisami stosować maskę zmienionych pól i stabilne ID obiektów. Uwzględnić powstanie i usunięcie obiektu, rozłączenie oraz przejście między pomieszczeniami. Zdarzeniom nadać monotoniczny czas i numer kolejny rozstrzygający kolejność w tym samym kroku.
- [ ] Pozyskiwać dane z eventów EXILED i cyklicznego odczytu ruchu. Przy brakujących danych najpierw sprawdzić Harmony Postfix. Każdy konieczny transpiler objąć kontrolą zgodności IL z rozdziałów 5–6. Brak źródła oznaczyć w metadanych nagrania.
- [ ] Przy przewijaniu odtworzyć najbliższy wcześniejszy pełny stan i zastosować zmiany do wskazanego czasu. Wyciszyć efekty jednorazowe podczas rekonstrukcji i unieważnić starsze zadania przewijania.

**Test odbiorowy** — porównać stan logiczny przy odtwarzaniu ciągłym oraz po przewijaniu w obu kierunkach do tych samych chwil, także dokładnie na granicy pełnego zapisu.

## 105. Format, wydajność i retencja

- [ ] Przygotować wersjonowany format binarny `.zreplay` z niezależnymi blokami i indeksem. Porównać Zstandard z LZ4. Pliki rund grupować według daty, metadane i powiązania klipów utrzymywać w odbudowywalnym `index.db`.
- [ ] Rozdzielić moduły nagrywania, odtwarzania, kamer, osi czasu, kompresji, serializacji, zapisu, rozszerzeń, uprawnień, zdarzeń, patchy, komend i konfiguracji. Na głównym wątku kopiować potrzebne wartości z gry. Kompresję i zapis obsłużyć w tle z ograniczoną kolejką.
- [ ] Zacząć od próbkowania ruchu 15 Hz, retencji 7 dni i limitu 20 GB. W razie przeciążenia ograniczyć częstotliwość próbek i oznaczać luki. Gdy brak miejsca na bezpieczny zapis, powiadomić obsługę. Uwzględnić ochronę nagrań spraw z punktu 115.
- [ ] Zmierzyć czas głównego wątku, TPS, pamięć, głębokość kolejki, liczbę pominiętych próbek, rozmiar i czas przewijania. Dla 40 osób przez 20 minut przy 15 Hz i 24 bajtach na próbkę sam ruch zajmuje około 17,3 MB przed kompresją. Osobno zmierzyć pozostałe strumienie.

**Test odbiorowy** — porównać tę samą sesję z wyłączonym nagrywaniem i z oboma kodekami. Zasymulować wolny dysk, brak miejsca i przerwany zapis. Zweryfikować odzyskanie pełnych bloków oraz widoczne ostrzeżenie o niekompletności.

## 106. Replay API dla pluginów

- [ ] Udostępnić `Replay.Current.AddMarker`, `Replay.Current.RecordEvent` i `IReplayProvider` z identyfikatorem, wersją schematu oraz metodami `Capture` i `Restore`. Obsłużyć odrębne uprawnienia do odczytu poszczególnych strumieni.
- [ ] Używać kontraktów z rozdziału 7. Rozdzielić zdarzenia nagrania od zdarzeń właściwej rozgrywki. Odtworzenie zakupu lub odebrania przepustki może zmienić prezentację w powtórce. Wykluczyć ponowne pobranie monet, dodanie XP, wydanie nagrody i wysłanie powiadomienia.
- [ ] Wprowadzić zdarzenia `ReplayRecordingStarted`, `ReplayRecordingStopped`, `ReplaySnapshotCaptured`, `ReplayMarkerAdded`, `ReplaySaved`, `ReplayLoading`, `ReplayLoaded`, `ReplayStarted`, `ReplayPaused`, `ReplayResumed`, `ReplaySeeking`, `ReplaySeeked`, `ReplaySpeedChanged`, `ReplayFinished` i `ReplayUnloaded`.
- [ ] Pominąć nieobsługiwany opcjonalny strumień z ostrzeżeniem. Nieznany format wymaganych danych powinien zatrzymać ładowanie z czytelnym komunikatem o wersji.

**Test odbiorowy** — plugin rejestruje zakup i znacznik. Po trzykrotnym przewinięciu przez zakup oryginalne saldo, XP, historia i liczba wysłanych wiadomości pozostają bez zmian.

## 107. Instant Replay — klipy z ostatnich sekund

- [ ] Utrzymywać w RAM bufor cykliczny na 30–120 sekund oraz pełny stan potrzebny do rozpoczęcia odtwarzania od początku wybranego fragmentu.
- [ ] Dodać `.replay saveclip 60` z kontrolą uprawnień, zakresem czasowym i identyfikatorem rundy. Przy krótszej historii wskazać faktycznie dostępny czas.
- [ ] Zapisywać klip w tle z zachowaniem spójnego zakresu i ograniczeniem pamięci. Współdzielić bloki pomiędzy nakładającymi się zleceniami.

**Test odbiorowy** — klip zaczynający się między pełnymi zapisami poprawnie pokazuje gracza w jadącej windzie i daje się otworzyć niezależnie od pliku rundy.

## 108. Nagrania powiązane ze zgłoszeniami

- [ ] Po przyjęciu zgłoszenia zabezpieczyć domyślnie 90 sekund historii i kolejne 30 sekund. Przy starcie sprawdzić zgodność bufora z konfiguracją. Jeśli historia jest krótsza, odnotować brakujący zakres.
- [ ] Przypisać klip do ID sprawy, czasu zgłoszenia, rundy, uczestników, powodu i powiązanych zdarzeń. Oddzielić dane osoby zgłaszającej od widoku dostępnego uczestnikom.
- [ ] Przy wielu zgłoszeniach współdzielić materiał i zachować osobne uprawnienia do każdej sprawy. Zakończenie rundy zamyka nagranie na ostatniej dostępnej klatce. Poinformować obsługę o wyniku zapisu.

**Test odbiorowy** — dwa zgłoszenia tuż przed końcem rundy otrzymują właściwe znaczniki i informację o skróconym materiale. Kolejna runda nie trafia do klipu.

## 109. Edytor powtórek

- [ ] Zapisywać wybór fragmentów, napisy, ścieżki kamery, tempo, ukrywanie HUD i anonimizację nicków w oddzielnym projekcie powiązanym z wersją źródła.
- [ ] Sprawdzić możliwość eksportu filmu przez dedykowanego klienta renderującego i FFmpeg. Osobno kontrolować dostęp do obrazu, dźwięku i danych uczestników przy eksporcie.
- [ ] Przygotować podgląd projektu oraz weryfikację dostępności materiałów przed renderowaniem. Wyłączać prywatne znaczniki z eksportu publicznego.

**Test odbiorowy** — po zapisaniu i ponownym otwarciu projektu wynik zachowuje cięcia, napisy i anonimowe nicki. Suma kontrolna nagrania źródłowego pozostaje identyczna.

## 110. Cinematic Director — automatyczne podsumowanie rundy

- [ ] Wybierać zdarzenia według wag, zachować kontekst przed i po każdym z nich oraz łączyć nakładające się fragmenty. Ograniczyć powtarzanie ujęć tej samej osoby.
- [ ] Generować projekt z punktu 109 o konfigurowalnej długości, domyślnie 30 sekund, z przejściami, podpisami, statystykami i opcjonalną muzyką z dopuszczonej biblioteki.
- [ ] Przy braku dogodnego ustawienia kamery wybrać bezpieczne ujęcie zastępcze. Stosować zasady prywatności właściwe dla odbiorcy podsumowania.

**Test odbiorowy** — zarówno krótka, jak i pełna runda tworzą projekt mieszczący się w dostępnej historii. W podsumowaniu dla graczy nie pojawiają się dane zgłoszeń.

## 111. Mapy aktywności

- [ ] Agregować czas przebywania w pomieszczeniach, trasy, zagęszczenie, interakcje z przedmiotami i miejsca potencjalnego utknięcia. Rozróżnić osoby grające, obserwatorów i przerwy w próbkowaniu.
- [ ] Grupować wyniki według wersji mapy, typu pomieszczenia i lokalnych współrzędnych. Pokazać wielkość próby. Oddzielać niezgodne warianty geometrii.
- [ ] Umożliwić filtrowanie po zakresie rund, trybie i czasie. Ograniczyć udostępnianie danych z małych grup i indywidualnych tras.

**Test odbiorowy** — odwiedzenie tego samego typu sali w dwóch różnych orientacjach na mapie daje zgodne położenie na zbiorczym rzucie pomieszczenia.

## 112. Web Replay Viewer — przeglądarka powtórek

- [ ] Wykorzystać Remote API z rozdziału 40. W pierwszej wersji wyświetlać rzut 2D, pomieszczenia, pozycje uczestników, ich role, kierunki patrzenia, wybraną osobę i oś czasu.
- [ ] Pobierać dane w blokach czasowych. Po stronie serwera ograniczać zakres dostępu do rund, danych osobowych, znaczników i strumieni. Ponownie sprawdzać uprawnienia przy kolejnych żądaniach.
- [ ] Po sprawdzeniu widoku 2D ocenić koszt wariantu 3D w Three.js z własnymi uproszczonymi modelami pomieszczeń.

**Test odbiorowy** — wskazana chwila w przeglądarce i na serwerze powtórek pokazuje zgodne pozycje. Osoba bez uprawnień nie otrzymuje prywatnych danych także w odpowiedzi API.

## 113. Porównywanie rund

- [ ] Zestawiać dwie rundy lub grupy rund według czasu od startu bądź wspólnego zdarzenia. Wyświetlać długości etapów, trasy, statystyki uczestników, specjalizacje, przedmioty, XP i walutę.
- [ ] Zachować identyfikatory wersji ustawień balansu, trybu, mapy i zCore. Porównywać wskaźniki na minutę aktywności i na uczestnika obok wartości całkowitych.
- [ ] Wskazywać różnice w liczbie graczy, długości obserwacji i kompletności danych. Oznaczać brak pomiaru oddzielnie od wartości zerowej.

**Test odbiorowy** — dwie rundy o różnej długości przy takim samym tempie zdobywania XP pokazują różne sumy oraz zgodne XP na minutę.

## 114. Biblioteka powtórek

- [ ] Udostępnić listę zakończonych rund przez konsolę i przeglądarkę z punktu 112. Filtrować po dacie, ID rundy, własnej roli i czasie trwania.
- [ ] Pozwolić graczowi otwierać dostępne rundy, zapisywać zakładki i udostępniać dozwolone fragmenty przez wygasające, odwoływalne odnośniki. Uprawnienia odbiorcy sprawdzać także przy otwarciu.
- [ ] Oddzielić bibliotekę gracza od materiałów administracyjnych. Zastosować opóźnienie publikacji i reguły anonimizacji. Po wygaśnięciu źródła oznaczyć niedostępne pozycje.

**Test odbiorowy** — uczestnik otwiera swoją zakończoną rundę. Odbiorca linku widzi wyłącznie udostępniony zakres, a po cofnięciu dostępu kolejne żądanie zostaje odrzucone.

## 115. Integralność i ochrona nagrań

- [ ] Obliczać sumy kontrolne bloków oraz podpisywać spis bloków, kolejność, metadane i identyfikator wersji klucza. Weryfikować podpis przy otwarciu i eksporcie. Oznaczać pliki odzyskane po awarii oraz zakres uszkodzeń.
- [ ] Rejestrować odczyty, eksporty, udostępnienia i zmiany ochrony z identyfikatorem osoby, czasem i powiązaną sprawą. Oddzielić uprawnienia do nicków, głosu, spraw i zarządzania retencją.
- [ ] Chronić materiały otwartych spraw przed automatycznym czyszczeniem. Zapisać powód i termin przeglądu ochrony. Przy kilku sprawach zwolnić ochronę po ustaniu ostatniego powiązania wymagającego zachowania materiału.
- [ ] Ustalić osobną retencję komunikacji głosowej i danych identyfikujących. Przygotować niezależne strumienie z własnymi podpisami, aby prawidłowe usunięcie jednego nie unieważniało pozostałych.

**Test odbiorowy** — zmiana lub zamiana kolejności bloków zostaje wykryta. Automatyczne czyszczenie pomija chroniony klip, a planowe wygaśnięcie strumienia głosu pozostawia weryfikowalny zapis świata.

**Kolejność wdrożenia powtórek** — zacząć od krótkiej rundy z dwiema osobami, drzwiami, windą i zmianą roli. Zweryfikować zgodność zapisu i odtwarzania na osobnej instancji, izolację danych oraz koszt nagrywania. Następnie wdrożyć przewijanie, API, kontrolę dostępu, ochronę plików i obsługę zgłoszeń. Po tych testach rozszerzyć narzędzia o bibliotekę, edycję, wizualizacje i analizy.
