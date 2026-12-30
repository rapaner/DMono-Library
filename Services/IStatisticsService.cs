using Library.Models;

namespace Library.Services
{
    public interface IStatisticsService
    {
        Task<StatisticsPageData> GetStatisticsPageDataAsync(DateTime? startDate = null, DateTime? endDate = null, string? searchText = null);
        Task<ReadingPeriodsInfo> GetReadingPeriodsInfoAsync();
        Task<OverviewKpiData> GetOverviewKpiAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<ActivityData> GetActivityDataAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<BooksTabData> GetBooksDataAsync(DateTime? startDate = null, DateTime? endDate = null, string? searchText = null);
        Task<AuthorsSeriesData> GetAuthorsAndSeriesDataAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<LibraryTabData> GetLibraryDataAsync();
        Task<List<DailyReadingData>> GetDailyReadingDataForBookAsync(int bookId, DateTime? startDate = null, DateTime? endDate = null, int? readingSessionId = null);
    }
}
