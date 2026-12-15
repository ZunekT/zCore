# Lokalne API zCore 2.0

Od `2.1.0-preview.3` jedynym punktem wejścia jest `zCore.API.CoreApi.Current` z `Version == 2`. API znajduje się w `zCore.dll`. Serwer potrzebuje jednej kopii w katalogu pluginów EXILED. W projekcie własnego pluginu ustaw referencje do zCore i EXILED zgodne z wersjami na serwerze oraz `Copy Local = false` dla zCore.

## Migracja

Przekompiluj rozszerzenie dla zestawu 2.1.0.0, zmień warunek wersji na `api.Version == 2` i zastąp wywołania `api.Rewards.TryGrant(...)` metodą `api.TryGrantCoins(...)`. Zachowaj dotychczasowe klucze wypłat, aby nie przyznać ich ponownie. Usuń z katalogu pluginów poprzednią kopię biblioteki.

## Cykl życia

Po uruchomieniu zCore wywołaj `Connect()` ze swojego pluginu na wątku gry. Przy wyłączeniu wywołaj `Dispose()`, aby zwolnić rejestracje i odłączyć zdarzenia. Po przeładowaniu zCore poprzednie rejestry są zamknięte. Pobierz bieżące API ponownie, np. przy oczekiwaniu na graczy.

[StarClub.cs](examples/StarClub.cs) to kompletny przykład integracji do osadzenia w pluginie EXILED. Rejestruje walutę, jednorazowe powitanie, odznakę, jej symbol na HUD, osiągnięcie i nagrodę sezonową. Anuluje zakup odznaki poniżej poziomu 2. Poniżej prostszy przykład pojedynczego ekranu.

```csharp
using System;
using zCore.API;

public sealed class WelcomeScreen : IDisposable
{
    private IDisposable handle;

    public bool Connect()
    {
        Dispose();
        var api = CoreApi.Current;
        if (api == null || api.Version != 2) return false;

        handle = api.Tablet.Register(new TabletApp(
            "example.welcome", "Powitanie",
            player => $"Masz {api.Read(player)?.Coins} zC. Odbierz powitanie.",
            player => api.TryGrantCoins(player, 5, "example:welcome:v1")
                ? "Odebrano 5 zCoin" : "Nagroda niedostępna",
            player => api.Read(player) != null));
        return true;
    }

    public void Dispose()
    {
        handle?.Dispose();
        handle = null;
    }
}
```

## Dostępne operacje

| Element | Działanie |
|---|---|
| `api.Read(player)` | Zwraca niezależną migawkę `ProfileView`. Wynikiem jest `null` dla rozłączonego gracza, hosta, NPC, DNT lub profilu tymczasowego. |
| `ProfileView` | `Nickname`, `Level`, `Xp` bieżącego poziomu, `Coins`, `Prestige`, `Season`, `Specialization`, `MasteryPoints` obecnej specjalizacji, `ContractsCompleted`, `Guild` (tag) i `Reputation`. |
| `api.ProfileChanged += OnSaved` | Sygnatura `void OnSaved(Player player, ProfileView view)`. Zdarzenie po zapisie dla graczy online. Zmiany w jednym cyklu są łączone co około 2 s. Przy wyłączeniu użyj `-=`. |
| `api.TryGrantCoins(player, coins, operationId)` | Dodatnia kwota do `api_reward_cap` w `systems/api.yml`. Domyślnie 100 zCoin na operację, 0 wyłącza wypłaty. Wynik `true` oznacza zatwierdzony zapis. |
| `api.Tablet.Register(new TabletApp(id, name, read, activate, available))` | Wymagany opis `read(Player)`. Opcjonalne `activate(Player)` zwraca komunikat po potwierdzeniu, a `available(Player)` określa widoczność. |
| `api.Contracts.Register(new Contract(id, name, available, completed))` | Dwa predykaty przyjmujące `Player`. Spośród dostępnych zadań zewnętrznych plugin losuje jedno z szansą 1/3 przy przydziale. Za wykrycie ukończenia płaci zCore. |
| `api.Events.Register(new RoundEvent(id, name, start, stop, seconds))` | Dwie akcje bez parametrów. Domyślne 60 s, zakres 5–600 s. Zdarzenie bierze udział w losowaniu. Administrator może je uruchomić przez `zcore incydent [id]`. |

Każdy rejestr zwraca uchwyt `IDisposable` i udostępnia migawkę `Items`. Używaj unikalnych ID w obrębie rejestru, np. `example.daily`. Dozwolone są 2–64 znaki, małe litery ASCII, cyfry, kropka, podkreślenie i łącznik. Pierwszy znak musi być literą lub cyfrą. Wydarzenia rezerwują też nazwy wbudowanych incydentów i `stop`. Powtórzone lub błędne ID powodują `ArgumentException`.

Funkcje wyświetlające dane i sprawdzające warunki mogą być wywoływane wielokrotnie. Powinny być szybkie i bez skutków ubocznych. Po odłączeniu rozszerzenia zCore wraca do celu roli, a aktywne wydarzenie kończy przy kolejnym sprawdzeniu. Funkcja `stop` powinna bezpiecznie sprzątać także po częściowo wykonanym `start`.

## Rejestry rozszerzeń

Każdy wiersz opisuje wywołanie `api.NazwaRejestru.Register(new Typ(...))`. Zachowaj ten sam identyfikator przy kolejnych uruchomieniach. Zmiana ID produktu lub osiągnięcia tworzy nową pozycję.

| Rejestr | Konstruktor | Obsługa |
|---|---|---|
| `Items` | `CustomItem(id, name, available, give)` | Aplikacje → Przedmioty |
| `Subclasses` | `Subclass(id, name, available, select)` | Aplikacje → Podklasy |
| `Relics` | `Relic(id, name, available, equip)` | Aplikacje → Relikty |
| `Minigames` | `Minigame(id, name, available, start)` | Aplikacje → Minigry |
| `Currencies` | `Currency(id, name)` | Saldo w Sklepie → Dodatki. ID `zcoin` jest zarezerwowane. |
| `Products` | `StoreProduct(id, name, price, currencyId)` | Stałe odblokowanie w Sklepie → Dodatki. Cena dodatnia, domyślna waluta to zCoin. |
| `PassPrizes` | `PassPrize(id, name, tier, coins, premium)` | Nagroda w zCoinach raz na sezon na istniejącym poziomie Battle Passa. Domyślnie darmowa ścieżka. Odbiór przez tablet, `.pass odbierz` lub przy zmianie sezonu. |
| `Achievements` | `ExtensionAchievement(id, name, completed, coins)` | Sprawdzane wraz z osiągnięciami zCore. Po spełnieniu `completed(Player)` wypłata raz na profil. |
| `Hud` | `HudElement(id, name, render)` | Rozszerzony HUD wyświetla do trzech niepustych wyników `render(Player)`, każdy do 32 jednostek UTF-16. Zwróć `null`, aby ukryć element. |
| `AdminTabs` | `AdminTab(id, name, read, activate)` | Zakładka dla `zcore.admin`. Odczyt zwraca tekst. Opcjonalna akcja wymaga potwierdzenia, ponownego sprawdzenia uprawnienia i trafia do audytu. |

Dla czterech grup w Aplikacjach `available(Player)` zwraca `bool`. zCore ponawia sprawdzenie przy potwierdzaniu. Ostatni argument jest funkcją przyjmującą `Player` i zwracającą komunikat dla gracza. Rozszerzenie odpowiada za mechanikę, ograniczenia użycia, obsługę zmian roli i sprzątanie stanu po rozłączeniu. Wyrejestrowanie usuwa pozycję z interfejsu. Rozszerzenia korzystające z danych gracza wymagają trwałego profilu. Zakładki administracyjne sprawdzają uprawnienie niezależnie od DNT.

## Waluty i sklep

- `api.TryCredit(player, currency, amount, operationId)` księguje własną walutę. `api.Balance(player, currency)` zwraca saldo lub `null` dla niedostępnego profilu albo wyrejestrowanej waluty. Każda waluta ma osobną przestrzeń kluczy.
- `api.TryPurchase(player, product)` kupuje produkt rozszerzenia. Potwierdzenie w tablecie używa tej samej operacji. Poza tabletem rozszerzenie odpowiada za uzyskanie zgody gracza. Zapis salda i odblokowania następuje w jednej transakcji. Powtórny zakup zwraca `false`.
- `api.Owns(player, product)` sprawdza prawo do użycia produktu. Przekazuj obiekt zarejestrowany w bieżącym API. Rozszerzenie samo włącza efekt produktu, np. sprawdzając własność w `available` lub `render`.
- Limit `api_reward_cap` dotyczy jednej wypłaty zCoinów lub waluty rozszerzenia. Nagrody osiągnięć i Battle Passa muszą mieścić się w tym limicie. Wartość 0 wyłącza wypłaty.

## Anulowanie operacji

Zdarzenia wykonują się synchronicznie na wątku gry przed zmianą stanu. Każdy argument zawiera `UserId`, migawkę `Profile`, właściwość `Cancelled` i metodę `Cancel()`. Pierwsze anulowanie lub wyjątek zatrzymuje wywoływanie kolejnych procedur i blokuje operację. Powtórne wejście w to samo zdarzenie dla tego samego gracza jest blokowane. Zdarzenia pomijają profile tymczasowe i DNT. Procedury powinny wyłącznie sprawdzać warunki. zCore nie cofa skutków ubocznych kodu rozszerzenia.

| Zdarzenie | Typ i pola | Moment wywołania |
|---|---|---|
| `BuyingProduct` | `PurchaseEvent` z `ProductId`, `Price`, `CurrencyId`, `IsExtension` | Dla produktu sklepu po sprawdzeniu salda i przed wydaniem. Każda pozycja koszyka osobno. |
| `GrantingXp` | `XpEventArgs` z `BaseAmount`, `Reason` | Dodatnie XP przed mnożnikami, zużyciem bonusu powrotnego i naliczeniem postępu sezonu. Anulowanie samego XP pozostawia inne składniki nagrody. |
| `JoiningGuild` | `GuildJoinEvent` z `Tag` | Przyjęcie prawidłowego zaproszenia. Po anulowaniu zaproszenie pozostaje aktywne do upływu terminu. |
| `CompletingContract` | `ContractEvent` z `Name`, `Tier`, `ExtensionId` | Przed oznaczeniem kontraktu jako ukończonego, postępem gildii i nagrodami. Dla celu wbudowanego `ExtensionId` jest puste. Kolejne sprawdzenie może ponowić próbę. |

## Zapis nagród

Klucz operacji ma 3–96 znaków ASCII z zestawu liter, cyfr i `._:-`. Wybierz stabilny identyfikator nagrody i używaj go również przy ponowieniu. Ten sam klucz zadziała osobno dla każdego gracza. Saldo i identyfikator są zatwierdzane razem. Od 2.1.0-preview.1 klucze są przechowywane oddzielnie w `receipts/`. Przywrócenie samego profilu z kopii zachowuje późniejsze potwierdzenia. Porównaj saldo z historią transakcji, zanim ręcznie wyrównasz różnicę. Przy przenoszeniu serwera kopiuj cały katalog danych. Używaj jednego klucza na zdarzenie, także po restarcie.

API działa wewnątrz procesu serwera. Limit dotyczy jednej operacji. Zainstalowane pluginy muszą pochodzić z zaufanego źródła.
