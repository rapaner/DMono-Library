using Library.Models;
using Library.ViewModels;

namespace Library.Views;

public partial class StatisticsPage : BasePage
{
    private readonly StatisticsViewModel _viewModel;

    public StatisticsPage(StatisticsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    /// <summary>
    /// Принудительно перерисовывает графики: Drawable остаётся тем же объектом, поэтому привязка сама перерисовку не запускает
    /// </summary>
    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(StatisticsViewModel.ChartDrawable):
                ReadingChartView.Invalidate();
                break;
            case nameof(StatisticsViewModel.HeatmapDrawable):
                HeatmapView.Invalidate();
                break;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SafeExecute(async () => await _viewModel.LoadStatisticsCommand.ExecuteAsync(null));
    }

    private void OnDateFilterChanged(object? sender, EventArgs e)
    {
        SafeExecute(async () => await _viewModel.DateFilterChangedCommand.ExecuteAsync(null));
    }

    private void OnCustomDateChanged(object? sender, DateChangedEventArgs e)
    {
        SafeExecute(async () => await _viewModel.CustomDateChangedCommand.ExecuteAsync(null));
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        SafeExecute(async () => await _viewModel.SearchChangedCommand.ExecuteAsync(null));
    }

    private void OnHeatmapTapped(object? sender, TappedEventArgs e)
    {
        var position = e.GetPosition(HeatmapView);
        if (position is null)
            return;

        var date = _viewModel.HeatmapDrawable.GetDateAt((float)position.Value.X, (float)position.Value.Y);
        if (date is null)
            return;

        SafeExecute(async () => await _viewModel.ShowHeatmapDayCommand.ExecuteAsync(date.Value));
    }

    private void OnStatsItemTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: StatisticsItem item } || item.BookId == 0)
            return;

        SafeExecute(async () => await _viewModel.SelectBookItemCommand.ExecuteAsync(item));
    }

    private void OnBookRankingSelected(object? sender, SelectionChangedEventArgs e)
    {
        SafeExecute(async () =>
        {
            if (e.CurrentSelection.FirstOrDefault() is BookRanking selectedRanking)
            {
                await _viewModel.SelectBookRankingCommand.ExecuteAsync(selectedRanking);
            }

            if (sender is CollectionView collectionView)
            {
                collectionView.SelectedItem = null;
            }
        });
    }
}
