using System;
using System.Collections.Generic;

public enum CurugScreenId
{
    Home,
    WaterfallDetail,
    ARCamera,
    ScaleMicroclimate,
    NightSimulation,
    ARScanning,
    SatelliteSync,
    OfflineCache
}

public enum HomeTabId
{
    Beranda,
    KameraAR,
    Atmosfer,
    Skala
}

public enum ARSheetMode
{
    WeatherControl,
    TimeControl,
    MarkerDetected,
    MarkerInfo
}

/// <summary>
/// Pure state & navigation model untuk seluruh aplikasi Curug Cipendok AR.
/// Tidak bergantung pada MonoBehaviour sehingga 100% dapat diuji oleh EditMode Unit Tests.
/// </summary>
public sealed class CurugAppState
{
    private readonly Stack<CurugScreenId> history = new Stack<CurugScreenId>();

    public CurugScreenId CurrentScreen { get; private set; } = CurugScreenId.Home;
    public HomeTabId ActiveHomeTab { get; private set; } = HomeTabId.Beranda;
    public ARSheetMode ActiveARSheetMode { get; private set; } = ARSheetMode.WeatherControl;
    public bool WeatherCardExpanded { get; private set; }
    public bool ForestCardExpanded { get; private set; }
    public bool Orbit360HighlightActive { get; private set; }

    public int HistoryDepth => history.Count;

    public event Action<CurugScreenId, CurugScreenId> OnScreenChanged;
    public event Action<HomeTabId> OnHomeTabChanged;
    public event Action<ARSheetMode> OnARSheetModeChanged;
    public event Action OnHomeCardsToggled;
    public event Action<bool> OnOrbitHighlightChanged;

    public void NavigateTo(CurugScreenId target, bool pushHistory = true)
    {
        if (target == CurrentScreen) return;

        CurugScreenId previous = CurrentScreen;
        if (pushHistory)
        {
            history.Push(previous);
        }
        CurrentScreen = target;
        OnScreenChanged?.Invoke(previous, target);
    }

    public bool GoBack()
    {
        if (CurrentScreen == CurugScreenId.Home)
        {
            if (WeatherCardExpanded || ForestCardExpanded)
            {
                CollapseHomeCards();
                return true;
            }
            if (ActiveHomeTab != HomeTabId.Beranda)
            {
                SetHomeTab(HomeTabId.Beranda);
                return true;
            }
            return false;
        }

        if (CurrentScreen == CurugScreenId.ARCamera && ActiveARSheetMode != ARSheetMode.WeatherControl)
        {
            SetARSheetMode(ARSheetMode.WeatherControl);
            return true;
        }

        CurugScreenId prev = CurrentScreen;
        CurugScreenId target = history.Count > 0 ? history.Pop() : CurugScreenId.Home;
        CurrentScreen = target;
        OnScreenChanged?.Invoke(prev, target);
        return true;
    }

    public void ReturnHome()
    {
        history.Clear();
        ActiveHomeTab = HomeTabId.Beranda;
        WeatherCardExpanded = false;
        ForestCardExpanded = false;

        if (CurrentScreen != CurugScreenId.Home)
        {
            CurugScreenId prev = CurrentScreen;
            CurrentScreen = CurugScreenId.Home;
            OnScreenChanged?.Invoke(prev, CurugScreenId.Home);
        }
        else
        {
            OnHomeTabChanged?.Invoke(ActiveHomeTab);
            OnHomeCardsToggled?.Invoke();
        }
    }

    public void SetHomeTab(HomeTabId tab)
    {
        if (ActiveHomeTab == tab && CurrentScreen == CurugScreenId.Home) return;
        ActiveHomeTab = tab;
        if (tab != HomeTabId.Beranda)
        {
            WeatherCardExpanded = false;
            ForestCardExpanded = false;
        }
        if (CurrentScreen != CurugScreenId.Home)
        {
            NavigateTo(CurugScreenId.Home, pushHistory: false);
        }
        OnHomeTabChanged?.Invoke(ActiveHomeTab);
    }

    public void ToggleWeatherCard()
    {
        WeatherCardExpanded = !WeatherCardExpanded;
        if (WeatherCardExpanded) ForestCardExpanded = false;
        OnHomeCardsToggled?.Invoke();
    }

    public void ToggleForestCard()
    {
        ForestCardExpanded = !ForestCardExpanded;
        if (ForestCardExpanded) WeatherCardExpanded = false;
        OnHomeCardsToggled?.Invoke();
    }

    public void CollapseHomeCards()
    {
        if (!WeatherCardExpanded && !ForestCardExpanded) return;
        WeatherCardExpanded = false;
        ForestCardExpanded = false;
        OnHomeCardsToggled?.Invoke();
    }

    public void SetARSheetMode(ARSheetMode mode)
    {
        if (ActiveARSheetMode == mode) return;
        ActiveARSheetMode = mode;
        OnARSheetModeChanged?.Invoke(mode);
    }

    public void SetOrbitHighlight(bool active)
    {
        if (Orbit360HighlightActive == active) return;
        Orbit360HighlightActive = active;
        OnOrbitHighlightChanged?.Invoke(active);
    }
}
