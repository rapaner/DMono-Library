namespace Library.Models
{
    /// <summary>
    /// Универсальная строка списка статистики (заголовок, подпись, значение и доля для полосы)
    /// </summary>
    public class StatisticsItem
    {
        /// <summary>
        /// Основной текст строки
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Дополнительный текст под заголовком
        /// </summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>
        /// Значение, показываемое справа
        /// </summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// Примечание внизу строки
        /// </summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>
        /// Доля от 0 до 1 для индикатора
        /// </summary>
        public double Fraction { get; set; }

        /// <summary>
        /// Идентификатор книги (0, если строка не связана с книгой)
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Нужно ли показывать индикатор доли
        /// </summary>
        public bool HasFraction => Fraction > 0;

        /// <summary>
        /// Есть ли подпись
        /// </summary>
        public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);

        /// <summary>
        /// Есть ли примечание
        /// </summary>
        public bool HasNote => !string.IsNullOrEmpty(Note);
    }

    /// <summary>
    /// Дополнительные показатели вкладки «Обзор»
    /// </summary>
    public record OverviewKpiData(
        int CurrentStreak,
        int BestStreak,
        int ActiveDays,
        int PeriodDays,
        int BestDayPages,
        DateTime? BestDayDate,
        int PagesInPeriod,
        int PagesInPreviousPeriod,
        bool HasPreviousPeriod,
        string PreviousPeriodLabel);

    /// <summary>
    /// Сведения для выбора периодов: годы, в которые было чтение, и дата первого чтения
    /// </summary>
    public record ReadingPeriodsInfo(List<int> Years, DateTime? FirstReadingDate);

    /// <summary>
    /// Данные вкладки «Активность»
    /// </summary>
    public record ActivityData(
        List<DailyReadingData> DailyData,
        Dictionary<DateTime, int> Heatmap,
        List<StatisticsItem> Weekdays,
        string BestDay,
        string BestWeek,
        string BestMonth);

    /// <summary>
    /// Данные вкладки «Книги»
    /// </summary>
    public record BooksTabData(
        List<BookRanking> Rankings,
        List<StatisticsItem> Fastest,
        List<StatisticsItem> Slowest,
        List<StatisticsItem> Thickest,
        List<StatisticsItem> Thinnest,
        List<StatisticsItem> Rereads,
        List<StatisticsItem> CurrentlyReading,
        string AverageDaysText,
        string AverageSizeText);

    /// <summary>
    /// Данные вкладки «Авторы и серии»
    /// </summary>
    public record AuthorsSeriesData(
        List<StatisticsItem> AuthorsByBooks,
        List<StatisticsItem> AuthorsByPages,
        List<StatisticsItem> Series);

    /// <summary>
    /// Данные вкладки «Библиотека»
    /// </summary>
    public record LibraryTabData(
        List<StatisticsItem> Statuses,
        List<StatisticsItem> Shelves,
        List<StatisticsItem> AddedByMonth,
        List<StatisticsItem> YearlyStats,
        string BacklogText,
        string AddedVsFinishedText);
}
