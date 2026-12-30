using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Library.Controls;
using Library.Extensions;
using Library.Helpers;
using Library.Models;
using Library.Services;
using Library.Views;
using System.Collections.ObjectModel;

namespace Library.ViewModels;

public partial class StatisticsViewModel : ObservableObject
{
    private const int OverviewTab = 0;
    private const int ActivityTab = 1;
    private const int BooksTab = 2;
    private const int AuthorsTab = 3;
    private const int LibraryTab = 4;

    private readonly IStatisticsService _statisticsService;
    private readonly IDateFilterService _dateFilterService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogService;

    private readonly HashSet<int> _loadedTabs = new();

    #region Вкладки

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverviewTab), nameof(IsActivityTab), nameof(IsBooksTab), nameof(IsAuthorsTab), nameof(IsLibraryTab), nameof(IsFilterVisible), nameof(IsSearchVisible))]
    private int _selectedTab;

    public bool IsOverviewTab => SelectedTab == OverviewTab;
    public bool IsActivityTab => SelectedTab == ActivityTab;
    public bool IsBooksTab => SelectedTab == BooksTab;
    public bool IsAuthorsTab => SelectedTab == AuthorsTab;
    public bool IsLibraryTab => SelectedTab == LibraryTab;

    /// <summary>
    /// Фильтр периода не нужен вкладке «Библиотека»
    /// </summary>
    public bool IsFilterVisible => SelectedTab != LibraryTab;

    /// <summary>
    /// Поиск доступен только на вкладке «Книги»
    /// </summary>
    public bool IsSearchVisible => SelectedTab == BooksTab;

    #endregion

    #region Фильтры

    [ObservableProperty]
    private int _selectedDateFilterIndex = 1;

    [ObservableProperty]
    private bool _isCustomDateRangeVisible;

    [ObservableProperty]
    private DateTime _startDate = DateTime.Now.AddDays(-30);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Now;

    [ObservableProperty]
    private string _searchText = string.Empty;

    #endregion

    #region Обзор

    [ObservableProperty]
    private string _totalBooks = "0";

    [ObservableProperty]
    private string _readBooks = "0";

    [ObservableProperty]
    private string _currentBooks = "0";

    [ObservableProperty]
    private string _plannedBooks = "0";

    [ObservableProperty]
    private string _wontReadBooks = "0";

    [ObservableProperty]
    private string _totalPagesRead = "0";

    [ObservableProperty]
    private string _totalReadings = "0";

    [ObservableProperty]
    private string _rereadBooks = "0";

    [ObservableProperty]
    private string _currentStreakText = "0";

    [ObservableProperty]
    private string _bestStreakText = "0";

    [ObservableProperty]
    private string _activeDaysText = "0";

    [ObservableProperty]
    private string _averagePerDayText = "0";

    [ObservableProperty]
    private string _overviewBestDayText = "нет данных";

    [ObservableProperty]
    private string _periodComparisonText = string.Empty;

    #endregion

    #region Активность

    [ObservableProperty]
    private string _chartDescription = "Страниц прочитано по дням";

    [ObservableProperty]
    private string _averageDailyText = "Среднее количество в день - 0.00";

    [ObservableProperty]
    private ReadingChartDrawable _chartDrawable;

    [ObservableProperty]
    private double _chartWidth = 400;

    [ObservableProperty]
    private HeatmapDrawable _heatmapDrawable = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _weekdays = new();

    [ObservableProperty]
    private string _bestDayText = "нет данных";

    [ObservableProperty]
    private string _bestWeekText = "нет данных";

    [ObservableProperty]
    private string _bestMonthText = "нет данных";

    #endregion

    #region Книги

    [ObservableProperty]
    private ObservableCollection<BookRanking> _bookRankings = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCurrentlyReading))]
    private ObservableCollection<StatisticsItem> _currentlyReading = new();

    /// <summary>
    /// Есть ли книги в процессе чтения
    /// </summary>
    public bool HasCurrentlyReading => CurrentlyReading.Count > 0;

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _fastestReadings = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _slowestReadings = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _thickestBooks = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _thinnestBooks = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _rereads = new();

    [ObservableProperty]
    private string _averageDaysText = string.Empty;

    [ObservableProperty]
    private string _averageSizeText = string.Empty;

    #endregion

    #region Авторы и серии

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _authorsByBooks = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _authorsByPages = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _series = new();

    #endregion

    #region Библиотека

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _statuses = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _shelves = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _addedByMonth = new();

    [ObservableProperty]
    private ObservableCollection<StatisticsItem> _yearlyStats = new();

    [ObservableProperty]
    private string _backlogText = string.Empty;

    [ObservableProperty]
    private string _addedVsFinishedText = string.Empty;

    #endregion

    private bool _isMonthlyMode = true;

    private List<Models.DailyReadingData> _dailyData = new();

    public StatisticsViewModel(IStatisticsService statisticsService, IDateFilterService dateFilterService, INavigationService navigation, IDialogService dialogService)
    {
        _statisticsService = statisticsService;
        _dateFilterService = dateFilterService;
        _navigation = navigation;
        _dialogService = dialogService;
        _chartDrawable = new ReadingChartDrawable();
    }

    /// <summary>
    /// Перезагружает данные текущей вкладки и сбрасывает кэш остальных
    /// </summary>
    [RelayCommand]
    private async Task LoadStatisticsAsync()
    {
        _loadedTabs.Clear();
        await LoadCurrentTabAsync();
    }

    [RelayCommand]
    private async Task SelectTabAsync(string? tab)
    {
        if (!int.TryParse(tab, out var index) || index == SelectedTab)
            return;

        SelectedTab = index;
        if (!_loadedTabs.Contains(index))
            await LoadCurrentTabAsync();
    }

    [RelayCommand]
    private async Task DateFilterChangedAsync()
    {
        if (SelectedDateFilterIndex == 6)
        {
            IsCustomDateRangeVisible = true;
            EndDate = DateTime.Now;
            StartDate = DateTime.Now.AddDays(-30);
        }
        else
        {
            IsCustomDateRangeVisible = false;
            await LoadStatisticsAsync();
        }
    }

    [RelayCommand]
    private async Task CustomDateChangedAsync()
    {
        await LoadStatisticsAsync();
    }

    [RelayCommand]
    private async Task SearchChangedAsync()
    {
        await LoadStatisticsAsync();
    }

    [RelayCommand]
    private void ToggleChartMode()
    {
        _isMonthlyMode = !_isMonthlyMode;
        UpdateChart();
    }

    [RelayCommand]
    private async Task SelectBookRankingAsync(BookRanking? ranking)
    {
        if (ranking == null) return;
        await _navigation.GoToAsync($"{nameof(BookDetailPage)}?bookId={ranking.BookId}");
    }

    /// <summary>
    /// Показывает дату и количество страниц, прочитанных в выбранный день календаря активности
    /// </summary>
    [RelayCommand]
    private async Task ShowHeatmapDayAsync(DateTime date)
    {
        HeatmapDrawable.Data.TryGetValue(date.Date, out var pages);
        var title = date.ToString("d MMMM yyyy, dddd", new System.Globalization.CultureInfo("ru-RU"));
        var message = pages > 0
            ? $"Прочитано страниц: {pages}"
            : "В этот день чтения не было";
        await _dialogService.ShowAlertAsync(title, message, "OK");
    }

    [RelayCommand]
    private async Task SelectBookItemAsync(StatisticsItem? item)
    {
        if (item == null || item.BookId == 0) return;
        await _navigation.GoToAsync($"{nameof(BookDetailPage)}?bookId={item.BookId}");
    }

    private async Task LoadCurrentTabAsync()
    {
        var tab = SelectedTab;
        var (startDate, endDate) = _dateFilterService.GetDateRange(SelectedDateFilterIndex, StartDate, EndDate);
        if (startDate == null && endDate == null && SelectedDateFilterIndex == 6)
            return;

        switch (tab)
        {
            case OverviewTab:
                await LoadOverviewAsync(startDate, endDate);
                break;
            case ActivityTab:
                await LoadActivityAsync(startDate, endDate);
                break;
            case BooksTab:
                await LoadBooksAsync(startDate, endDate);
                break;
            case AuthorsTab:
                await LoadAuthorsAsync(startDate, endDate);
                break;
            case LibraryTab:
                await LoadLibraryAsync();
                break;
        }

        _loadedTabs.Add(tab);
    }

    private async Task LoadOverviewAsync(DateTime? startDate, DateTime? endDate)
    {
        var pageData = await _statisticsService.GetStatisticsPageDataAsync(startDate, endDate, null);
        var kpi = await _statisticsService.GetOverviewKpiAsync(startDate, endDate);
        var statistics = pageData.Statistics;

        TotalBooks = statistics.TotalBooks.ToString();
        ReadBooks = statistics.ReadBooks.ToString();
        CurrentBooks = statistics.CurrentBooks.ToString();
        PlannedBooks = statistics.PlannedBooks.ToString();
        WontReadBooks = statistics.WontReadBooks.ToString();
        TotalPagesRead = statistics.TotalPagesRead.ToString();
        TotalReadings = statistics.TotalReadings.ToString();
        RereadBooks = statistics.RereadBooks.ToString();

        CurrentStreakText = $"{kpi.CurrentStreak} {RussianPluralization.Days(kpi.CurrentStreak)}";
        BestStreakText = $"{kpi.BestStreak} {RussianPluralization.Days(kpi.BestStreak)}";

        var activePercent = kpi.PeriodDays > 0 ? (double)kpi.ActiveDays / kpi.PeriodDays * 100 : 0;
        ActiveDaysText = $"{kpi.ActiveDays} из {kpi.PeriodDays} ({activePercent:F0}%)";

        var average = kpi.PeriodDays > 0 ? (double)kpi.PagesInPeriod / kpi.PeriodDays : 0;
        AveragePerDayText = $"{average:F1} стр.";

        OverviewBestDayText = kpi.BestDayDate.HasValue
            ? $"{kpi.BestDayPages} стр. ({kpi.BestDayDate:dd.MM.yyyy})"
            : "нет данных";

        if (!kpi.HasPreviousPeriod)
            PeriodComparisonText = "Сравнение доступно для выбранного периода (не «За все время»)";
        else if (kpi.PagesInPreviousPeriod == 0)
            PeriodComparisonText = $"Прошлый период: 0 стр., текущий: {kpi.PagesInPeriod} стр.";
        else
        {
            var change = ((double)kpi.PagesInPeriod - kpi.PagesInPreviousPeriod) / kpi.PagesInPreviousPeriod * 100;
            var sign = change > 0 ? "+" : string.Empty;
            PeriodComparisonText = $"{sign}{change:F0}% к прошлому периоду ({kpi.PagesInPreviousPeriod} стр. → {kpi.PagesInPeriod} стр.)";
        }
    }

    private async Task LoadActivityAsync(DateTime? startDate, DateTime? endDate)
    {
        var data = await _statisticsService.GetActivityDataAsync(startDate, endDate);

        _dailyData = data.DailyData;
        UpdateChart();

        Weekdays = new ObservableCollection<StatisticsItem>(data.Weekdays);
        BestDayText = data.BestDay;
        BestWeekText = data.BestWeek;
        BestMonthText = data.BestMonth;

        HeatmapDrawable.Data = data.Heatmap;
        HeatmapDrawable.IsDarkTheme = Application.Current?.RequestedTheme == AppTheme.Dark;
        HeatmapDrawable.PrimaryColor = Application.Current.GetThemeColor("PrimaryColor", Colors.Purple);
        HeatmapDrawable.TextColor = Application.Current.GetThemeColor("PrimaryTextColor", Colors.Black);
        HeatmapDrawable.EmptyColor = Application.Current.GetThemeColor("SecondaryTextColor", Colors.Gray);
        OnPropertyChanged(nameof(HeatmapDrawable));
    }

    private async Task LoadBooksAsync(DateTime? startDate, DateTime? endDate)
    {
        var searchText = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText;
        var data = await _statisticsService.GetBooksDataAsync(startDate, endDate, searchText);

        BookRankings = new ObservableCollection<BookRanking>(data.Rankings);
        CurrentlyReading = new ObservableCollection<StatisticsItem>(data.CurrentlyReading);
        FastestReadings = new ObservableCollection<StatisticsItem>(data.Fastest);
        SlowestReadings = new ObservableCollection<StatisticsItem>(data.Slowest);
        ThickestBooks = new ObservableCollection<StatisticsItem>(data.Thickest);
        ThinnestBooks = new ObservableCollection<StatisticsItem>(data.Thinnest);
        Rereads = new ObservableCollection<StatisticsItem>(data.Rereads);
        AverageDaysText = data.AverageDaysText;
        AverageSizeText = data.AverageSizeText;
    }

    private async Task LoadAuthorsAsync(DateTime? startDate, DateTime? endDate)
    {
        var data = await _statisticsService.GetAuthorsAndSeriesDataAsync(startDate, endDate);

        AuthorsByBooks = new ObservableCollection<StatisticsItem>(data.AuthorsByBooks);
        AuthorsByPages = new ObservableCollection<StatisticsItem>(data.AuthorsByPages);
        Series = new ObservableCollection<StatisticsItem>(data.Series);
    }

    private async Task LoadLibraryAsync()
    {
        var data = await _statisticsService.GetLibraryDataAsync();

        Statuses = new ObservableCollection<StatisticsItem>(data.Statuses);
        Shelves = new ObservableCollection<StatisticsItem>(data.Shelves);
        AddedByMonth = new ObservableCollection<StatisticsItem>(data.AddedByMonth);
        YearlyStats = new ObservableCollection<StatisticsItem>(data.YearlyStats);
        BacklogText = data.BacklogText;
        AddedVsFinishedText = data.AddedVsFinishedText;
    }

    private void UpdateChart()
    {
        var dailyData = _dailyData;

        List<Models.DailyReadingData> chartData = _isMonthlyMode
            ? dailyData
                .GroupBy(d => new { d.Date.Year, d.Date.Month })
                .Select(g => new Models.DailyReadingData
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                    PagesRead = g.Sum(d => d.PagesRead)
                })
                .OrderBy(d => d.Date)
                .ToList()
            : dailyData;

        ChartDrawable.IsMonthlyMode = _isMonthlyMode;
        ChartDrawable.Data = chartData.Select(d => new Library.Controls.DailyReadingData
        {
            Date = d.Date,
            PagesRead = d.PagesRead
        }).ToList();

        ChartDrawable.PrimaryColor = Application.Current.GetThemeColor("PrimaryColor", Colors.Purple);
        ChartDrawable.TextColor = Application.Current.GetThemeColor("PrimaryTextColor", Colors.Black);
        ChartDrawable.GridColor = Application.Current.GetThemeColor("SecondaryTextColor", Colors.Gray).WithAlpha(0.3f);

        int dataCount = chartData.Count;
        if (dataCount > 0)
        {
            int step = _isMonthlyMode ? 60 : 30;
            ChartWidth = Math.Max(dataCount * step, 400);
        }
        else
        {
            ChartWidth = 400;
        }

        if (dataCount > 0)
        {
            var totalPages = chartData.Sum(d => d.PagesRead);

            if (_isMonthlyMode)
                ChartDescription = $"Прочитано {totalPages} страниц за {dataCount} {RussianPluralization.Months(dataCount)}";
            else
                ChartDescription = $"Прочитано {totalPages} страниц за {dataCount} {RussianPluralization.Days(dataCount)}";

            if (dailyData.Count > 0)
            {
                var averagePages = (double)dailyData.Sum(d => d.PagesRead) / dailyData.Count;
                AverageDailyText = $"Среднее количество в день - {averagePages:F2}";
            }
            else
            {
                AverageDailyText = "Среднее количество в день - 0.00";
            }
        }
        else
        {
            ChartDescription = "Нет данных о чтении за выбранный период";
            AverageDailyText = "Среднее количество в день - 0.00";
        }

        OnPropertyChanged(nameof(ChartDrawable));
    }
}
