# Lokalne API zCore • wersja 1

Publiczny interfejs znajduje się w przestrzeni `zCore.API` w pliku `zCore.dll` od wersji 2.0.0. Projekt rozszerzenia wymaga referencji do zCore i EXILED ze zgodnej wersji serwera. Ustaw `Copy Local = false` dla zCore. Na serwerze wystarczy jedna kopia zCore w katalogu pluginów EXILED. Rozszerzenie jest osobnym pluginem, jeśli je tworzysz.

## Cykl życia

Wywołuj API z wątku gry. Po uruchomieniu zCore pobierz `CoreApi.Current` i sprawdź `Version`. Przy wyłączeniu własnego pluginu zwolnij uchwyty i odłącz zdarzenia. Po przeładowaniu zCore poprzednie rejestry są zamknięte. Wywołaj `Connect()` ponownie, np. przy oczekiwaniu na graczy. Przykład rejestruje ekran tabletu z przyciskiem, który przyznaje jednorazową nagrodę.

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
        if (api == null || api.Version != 1) return false;

        handle = api.Tablet.Register(new TabletApp(
            "example.welcome", "Powitanie",
            player => $"Masz {api.Read(player)?.Coins} zC. Odbierz powitanie.",
            player => api.Rewards.TryGrant(player, 5, "example:welcome:v1")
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
| `api.Rewards.TryGrant(player, coins, operationId)` | Dodatnia kwota do `api_reward_cap` w `systems/api.yml`. Domyślnie 100 zCoin na operację, 0 wyłącza wypłaty. Wynik `true` oznacza zatwierdzony zapis. |
| `api.Tablet.Register(new TabletApp(id, name, read, activate, available))` | Wymagany opis `read(Player)`. Opcjonalne `activate(Player)` zwraca komunikat po potwierdzeniu, a `available(Player)` określa widoczność. |
| `api.Contracts.Register(new Contract(id, name, available, completed))` | Dwa predykaty przyjmujące `Player`. Spośród dostępnych zadań zewnętrznych plugin losuje jedno z szansą 1/3 przy przydziale. Za wykrycie ukończenia płaci zCore. |
| `api.Events.Register(new RoundEvent(id, name, start, stop, seconds))` | Dwie akcje bez parametrów. Domyślne 60 s, zakres 5–600 s. Zdarzenie bierze udział w losowaniu. Administrator może je uruchomić przez `zcore incydent [id]`. |

Każdy rejestr zwraca uchwyt `IDisposable` i udostępnia migawkę `Items`. Używaj unikalnych ID w obrębie rejestru, np. `example.daily`. Dozwolone są 2–64 znaki, małe litery ASCII, cyfry, kropka, podkreślenie i łącznik. Pierwszy znak musi być literą lub cyfrą. Wydarzenia rezerwują też nazwy wbudowanych incydentów i `stop`. Powtórzone lub błędne ID powodują `ArgumentException`.

Funkcje wyświetlające dane i sprawdzające warunki mogą być wywoływane wielokrotnie. Powinny być szybkie i bez skutków ubocznych. Po odłączeniu rozszerzenia zCore wraca do celu roli, a aktywne wydarzenie kończy przy kolejnym sprawdzeniu. Funkcja `stop` powinna bezpiecznie sprzątać także po częściowo wykonanym `start`.

## Zapis nagród

Klucz operacji ma 3–96 znaków ASCII z zestawu liter, cyfr i `._:-`. Wybierz stabilny identyfikator nagrody i używaj go również przy ponowieniu. Ten sam klucz zadziała osobno dla każdego gracza. Saldo i identyfikator są zatwierdzane razem. Od 2.1.0-preview.1 klucze są przechowywane oddzielnie w `receipts/`. Przywrócenie samego profilu z kopii zachowuje późniejsze potwierdzenia. Porównaj saldo z historią transakcji, zanim ręcznie wyrównasz różnicę. Przy przenoszeniu serwera kopiuj cały katalog danych. Używaj jednego klucza na zdarzenie, także po restarcie.

API działa wewnątrz procesu serwera. Limit dotyczy jednej operacji. Zainstalowane pluginy muszą pochodzić z zaufanego źródła.
