using Library.Core.Models;
using Library.Helpers;
using Library.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Services
{
    /// <summary>
    /// Расчёт данных для вкладок страницы статистики
    /// </summary>
    public partial class StatisticsService
    {
        private static readonly string[] WeekdayNames = { "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота", "Воскресенье" };
        private static readonly string[] MonthNames = { "янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };

        /// <inheritdoc />
        public async Task<OverviewKpiData> GetOverviewKpiAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var books = await LoadBooksWithReadingDataAsync(null);
            var allPages = books.SelectMany(b => b.ReadingSessions).SelectMany(s => s.PagesReadHistory).ToList();
            var periodPages = GetReadingHistoryForStatistics(books, startDate, endDate).ToList();

            var allDates = allPages.Select(p => p.Date.Date).ToHashSet();
            var (currentStreak, bestStreak) = CalculateStreaks(allDates);

            var daily = periodPages
                .GroupBy(p => p.Date.Date)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.PagesRead));

            var (first, last) = GetPeriodBounds(startDate, endDate, allDates);
            var periodDays = Math.Max(1, (last - first).Days + 1);

            var best = daily.Count > 0 ? daily.OrderByDescending(d => d.Value).First() : default;
            var pagesInPeriod = daily.Values.Sum();

            var previousPages = 0;
            var previousLabel = "прошлому периоду";
            if (startDate.HasValue)
            {
                var s = startDate.Value.Date;
                var isCalendarYear = endDate.HasValue
                    && s == new DateTime(s.Year, 1, 1)
                    && endDate.Value.Date == new DateTime(s.Year, 12, 31);

                DateTime prevStart, prevEnd;
                if (isCalendarYear)
                {
                    prevStart = new DateTime(s.Year - 1, 1, 1);
                    prevEnd = new DateTime(s.Year - 1, 12, 31);
                    previousLabel = "предыдущему году";
                }
                else
                {
                    prevEnd = first.AddDays(-1);
                    prevStart = first.AddDays(-periodDays);
                }

                previousPages = allPages
                    .Where(p => p.Date.Date >= prevStart && p.Date.Date <= prevEnd)
                    .Sum(p => p.PagesRead);
            }

            // Прошлого периода нет, если в нём не было чтения
            var hasPrevious = previousPages > 0;

            return new OverviewKpiData(
                currentStreak,
                bestStreak,
                daily.Count,
                periodDays,
                daily.Count > 0 ? best.Value : 0,
                daily.Count > 0 ? best.Key : null,
                pagesInPeriod,
                previousPages,
                hasPrevious,
                previousLabel);
        }

        /// <inheritdoc />
        public async Task<ReadingPeriodsInfo> GetReadingPeriodsInfoAsync()
        {
            var years = await _context.PagesReadHistory
                .Select(p => p.Date.Year)
                .Distinct()
                .ToListAsync();
            var first = await _context.PagesReadHistory.MinAsync(p => (DateTime?)p.Date);
            return new ReadingPeriodsInfo(years.OrderByDescending(y => y).ToList(), first);
        }

        /// <inheritdoc />
        public async Task<ActivityData> GetActivityDataAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var books = await LoadBooksWithReadingDataAsync(null);
            var allPages = books.SelectMany(b => b.ReadingSessions).SelectMany(s => s.PagesReadHistory).ToList();
            var periodPages = GetReadingHistoryForStatistics(books, startDate, endDate).ToList();

            var dailyData = BuildDailyReadingData(books, startDate, endDate);

            var heatStart = DateTime.Today.AddDays(-364);
            var heatmap = allPages
                .Where(p => p.Date.Date >= heatStart)
                .GroupBy(p => p.Date.Date)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.PagesRead));

            var daily = periodPages
                .GroupBy(p => p.Date.Date)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.PagesRead));

            var allDates = allPages.Select(p => p.Date.Date).ToHashSet();
            var (first, last) = GetPeriodBounds(startDate, endDate, allDates);

            var weekdays = BuildWeekdayItems(daily, first, last);

            var bestDay = daily.Count > 0 ? daily.OrderByDescending(d => d.Value).First() : default;
            var bestWeek = daily
                .GroupBy(d => d.Key.AddDays(-(((int)d.Key.DayOfWeek + 6) % 7)))
                .Select(g => new { Start = g.Key, Pages = g.Sum(d => d.Value) })
                .OrderByDescending(w => w.Pages)
                .FirstOrDefault();
            var bestMonth = daily
                .GroupBy(d => new { d.Key.Year, d.Key.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Pages = g.Sum(d => d.Value) })
                .OrderByDescending(m => m.Pages)
                .FirstOrDefault();

            return new ActivityData(
                dailyData,
                heatmap,
                weekdays,
                daily.Count > 0 ? $"{bestDay.Value} стр. ({bestDay.Key:dd.MM.yyyy})" : "нет данных",
                bestWeek != null ? $"{bestWeek.Pages} стр. (с {bestWeek.Start:dd.MM.yyyy})" : "нет данных",
                bestMonth != null ? $"{bestMonth.Pages} стр. ({MonthNames[bestMonth.Month - 1]} {bestMonth.Year})" : "нет данных");
        }

        /// <inheritdoc />
        public async Task<BooksTabData> GetBooksDataAsync(DateTime? startDate = null, DateTime? endDate = null, string? searchText = null)
        {
            var books = await LoadBooksWithReadingDataAsync(searchText);
            var rankings = BuildBookRankings(books, startDate, endDate);

            var hasPeriod = startDate.HasValue || endDate.HasValue;
            var completed = new List<(Book Book, ReadingSession Session, int Days)>();
            foreach (var book in books)
            {
                foreach (var session in book.ReadingSessions.Where(s => s.FinishDate != null))
                {
                    var finish = session.FinishDate!.Value.Date;
                    if (hasPeriod &&
                        ((startDate.HasValue && finish < startDate.Value.Date) ||
                         (endDate.HasValue && finish > endDate.Value.Date)))
                        continue;

                    var days = Math.Max(1, (finish - session.StartDate.Date).Days + 1);
                    completed.Add((book, session, days));
                }
            }

            StatisticsItem ToDurationItem((Book Book, ReadingSession Session, int Days) c) => new()
            {
                BookId = c.Book.Id,
                Title = c.Session.Number > 1 ? $"{c.Book.Title} ×{c.Session.Number}" : c.Book.Title,
                Subtitle = c.Book.AuthorsText,
                Value = $"{c.Days} {RussianPluralization.Days(c.Days)}",
                Note = $"{c.Book.TotalPages} стр."
            };

            var fastest = completed.OrderBy(c => c.Days).ThenByDescending(c => c.Book.TotalPages).Take(5).Select(ToDurationItem).ToList();
            var slowest = completed.OrderByDescending(c => c.Days).Take(5).Select(ToDurationItem).ToList();

            var distinctBooks = completed.Select(c => c.Book).DistinctBy(b => b.Id).ToList();
            StatisticsItem ToSizeItem(Book b) => new()
            {
                BookId = b.Id,
                Title = b.Title,
                Subtitle = b.AuthorsText,
                Value = $"{b.TotalPages} стр."
            };
            var thickest = distinctBooks.OrderByDescending(b => b.TotalPages).Take(5).Select(ToSizeItem).ToList();
            var thinnest = distinctBooks.OrderBy(b => b.TotalPages).Take(5).Select(ToSizeItem).ToList();

            var avgDaysText = completed.Count > 0
                ? $"Среднее время на книгу: {completed.Average(c => c.Days):F1} дн."
                : "Среднее время на книгу: нет данных";
            var avgSizeText = distinctBooks.Count > 0
                ? $"Средний размер книги: {distinctBooks.Average(b => b.TotalPages):F0} стр."
                : "Средний размер книги: нет данных";

            var rereads = books
                .Where(b => b.ReadCount >= 2)
                .OrderByDescending(b => b.ReadCount)
                .ThenBy(b => b.Title)
                .Take(5)
                .Select(b => new StatisticsItem
                {
                    BookId = b.Id,
                    Title = b.Title,
                    Subtitle = b.AuthorsText,
                    Value = $"{b.ReadCount} {RussianPluralization.Pluralize(b.ReadCount, "раз", "раза", "раз")}"
                })
                .ToList();

            var current = books
                .Where(b => b.Status == BookStatus.Reading)
                .OrderBy(b => b.Title)
                .Select(BuildCurrentReadingItem)
                .ToList();

            return new BooksTabData(rankings, fastest, slowest, thickest, thinnest, rereads, current, avgDaysText, avgSizeText);
        }

        /// <inheritdoc />
        public async Task<AuthorsSeriesData> GetAuthorsAndSeriesDataAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var books = await LoadBooksWithReadingDataAsync(null);

            var hasPeriod = startDate.HasValue || endDate.HasValue;
            var scopeBooks = hasPeriod
                ? SelectSessionsInPeriod(books, startDate, endDate)
                    .Select(s => s.BookId)
                    .Distinct()
                    .Join(books, id => id, b => b.Id, (_, b) => b)
                    .ToList()
                : books.Where(b => b.ReadingSessions.Any()).ToList();

            var pagesByBook = GetReadingHistoryForStatistics(books, startDate, endDate)
                .GroupBy(p => p.BookId)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.PagesRead));

            var byBooks = scopeBooks
                .SelectMany(b => b.Authors)
                .GroupBy(a => a.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(a => a.Count)
                .ThenBy(a => a.Name)
                .Take(10)
                .ToList();
            var maxBooks = byBooks.Count > 0 ? byBooks.Max(a => a.Count) : 1;

            var byPages = scopeBooks
                .SelectMany(b => b.Authors.Select(a => new { a.Name, Pages = pagesByBook.GetValueOrDefault(b.Id) }))
                .GroupBy(x => x.Name)
                .Select(g => new { Name = g.Key, Pages = g.Sum(x => x.Pages) })
                .Where(a => a.Pages > 0)
                .OrderByDescending(a => a.Pages)
                .ThenBy(a => a.Name)
                .Take(10)
                .ToList();
            var maxPages = byPages.Count > 0 ? byPages.Max(a => a.Pages) : 1;

            var series = books
                .Where(b => !string.IsNullOrWhiteSpace(b.SeriesTitle) && b.Status != BookStatus.WontRead)
                .GroupBy(b => b.SeriesTitle!.Trim())
                .Select(g =>
                {
                    var total = g.Count();
                    var readBooks = g.Count(b => b.Status == BookStatus.Finished || b.Status == BookStatus.FinishedLongAgo);
                    var rest = g
                        .Where(b => b.Status != BookStatus.Finished && b.Status != BookStatus.FinishedLongAgo)
                        .OrderBy(b => b.SeriesNumber ?? int.MaxValue)
                        .Select(b => b.SeriesNumber.HasValue ? $"{b.SeriesNumber}. {b.Title}" : b.Title)
                        .ToList();
                    return new
                    {
                        Done = readBooks >= total,
                        Item = new StatisticsItem
                        {
                            Title = g.Key,
                            Value = $"{readBooks} из {total}",
                            Fraction = (double)readBooks / total,
                            Note = rest.Count > 0 ? "Осталось: " + string.Join("; ", rest) : string.Empty
                        }
                    };
                })
                .OrderBy(s => s.Done)
                .ThenBy(s => s.Item.Title)
                .Select(s => s.Item)
                .ToList();

            return new AuthorsSeriesData(
                byBooks.Select(a => new StatisticsItem
                {
                    Title = a.Name,
                    Value = $"{a.Count} кн.",
                    Fraction = (double)a.Count / maxBooks
                }).ToList(),
                byPages.Select(a => new StatisticsItem
                {
                    Title = a.Name,
                    Value = $"{a.Pages} стр.",
                    Fraction = (double)a.Pages / maxPages
                }).ToList(),
                series);
        }

        /// <inheritdoc />
        public async Task<LibraryTabData> GetLibraryDataAsync()
        {
            var books = await _context.Books
                .Include(b => b.Shelf)
                .Include(b => b.ReadingSessions)
                .AsNoTracking()
                .ToListAsync();

            var total = books.Count;
            var statusCounts = new (string Name, int Count)[]
            {
                ("Прочитано", books.Count(b => b.Status == BookStatus.Finished || b.Status == BookStatus.FinishedLongAgo)),
                ("Читаю сейчас", books.Count(b => b.Status == BookStatus.Reading)),
                ("В планах", books.Count(b => b.Status == BookStatus.Planned)),
                ("Не буду читать", books.Count(b => b.Status == BookStatus.WontRead))
            };
            var statuses = statusCounts.Select(s => new StatisticsItem
            {
                Title = s.Name,
                Value = s.Count.ToString(),
                Subtitle = total > 0 ? $"{(double)s.Count / total * 100:F0}%" : string.Empty,
                Fraction = total > 0 ? (double)s.Count / total : 0
            }).ToList();

            var shelfGroups = books
                .GroupBy(b => b.Shelf?.Name ?? "Без полки")
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(s => s.Count)
                .ThenBy(s => s.Name)
                .ToList();
            var maxShelf = shelfGroups.Count > 0 ? shelfGroups.Max(s => s.Count) : 1;
            var shelves = shelfGroups.Select(s => new StatisticsItem
            {
                Title = s.Name,
                Value = s.Count.ToString(),
                Fraction = (double)s.Count / maxShelf
            }).ToList();

            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var months = Enumerable.Range(0, 12).Select(i => currentMonth.AddMonths(-11 + i)).ToList();
            var addedCounts = months
                .Select(m => books.Count(b => b.DateAdded.Year == m.Year && b.DateAdded.Month == m.Month))
                .ToList();
            var maxAdded = Math.Max(1, addedCounts.Max());
            var addedByMonth = months.Select((m, i) => new StatisticsItem
            {
                Title = $"{MonthNames[m.Month - 1]} {m.Year}",
                Value = addedCounts[i].ToString(),
                Fraction = (double)addedCounts[i] / maxAdded
            }).ToList();

            var planned = books.Where(b => b.Status == BookStatus.Planned).ToList();
            var plannedPages = planned.Sum(b => b.TotalPages);
            var since90 = DateTime.Today.AddDays(-89);
            var pages90 = await _context.PagesReadHistory
                .Where(p => p.Date >= since90)
                .SumAsync(p => (int?)p.PagesRead) ?? 0;
            var pace = pages90 / 90.0;

            var backlog = $"В планах: {planned.Count} {RussianPluralization.Pluralize(planned.Count, "книга", "книги", "книг")}, {plannedPages} стр.";
            if (plannedPages > 0 && pace > 0)
            {
                var days = (int)Math.Ceiling(plannedPages / pace);
                var period = days >= 60
                    ? $"{days / 30} {RussianPluralization.Months(days / 30)}"
                    : $"{days} {RussianPluralization.Days(days)}";
                backlog += $"\nПри темпе {pace:F1} стр/день (последние 90 дней) на это уйдёт примерно {period}.";
            }
            else if (plannedPages > 0)
            {
                backlog += "\nЗа последние 90 дней чтения не было, прогноз невозможен.";
            }

            var since12 = DateTime.Today.AddMonths(-12);
            var added12 = books.Count(b => b.DateAdded.Date >= since12);
            var finished12 = books.SelectMany(b => b.ReadingSessions)
                .Count(s => s.FinishDate.HasValue && s.FinishDate.Value.Date >= since12);
            var addedVsFinished = $"За последние 12 месяцев: добавлено {added12}, прочитано {finished12}.";

            var pagesByYear = (await _context.PagesReadHistory
                    .GroupBy(p => p.Date.Year)
                    .Select(g => new { Year = g.Key, Pages = g.Sum(p => p.PagesRead) })
                    .ToListAsync())
                .ToDictionary(x => x.Year, x => x.Pages);
            var booksByYear = books
                .SelectMany(b => b.ReadingSessions)
                .Where(s => s.FinishDate.HasValue)
                .GroupBy(s => s.FinishDate!.Value.Year)
                .ToDictionary(g => g.Key, g => g.Count());

            var maxYearPages = pagesByYear.Count > 0 ? pagesByYear.Values.Max() : 0;
            var yearly = pagesByYear.Keys.Union(booksByYear.Keys)
                .OrderByDescending(y => y)
                .Select(y =>
                {
                    var count = booksByYear.GetValueOrDefault(y);
                    var pages = pagesByYear.GetValueOrDefault(y);
                    return new StatisticsItem
                    {
                        Title = y.ToString(),
                        Value = $"{count} кн.",
                        Subtitle = $"{pages} стр.",
                        Fraction = maxYearPages > 0 ? (double)pages / maxYearPages : 0
                    };
                })
                .ToList();

            return new LibraryTabData(statuses, shelves, addedByMonth, yearly, backlog, addedVsFinished);
        }

        private static (DateTime First, DateTime Last) GetPeriodBounds(DateTime? startDate, DateTime? endDate, HashSet<DateTime> allDates)
        {
            var last = (endDate ?? DateTime.Today).Date;
            if (last > DateTime.Today)
                last = DateTime.Today;
            var first = startDate?.Date ?? (allDates.Count > 0 ? allDates.Min() : last);
            if (first > last)
                first = last;
            return (first, last);
        }

        private static (int Current, int Best) CalculateStreaks(HashSet<DateTime> dates)
        {
            if (dates.Count == 0)
                return (0, 0);

            var best = 0;
            var run = 0;
            DateTime? prev = null;
            foreach (var d in dates.OrderBy(d => d))
            {
                run = prev.HasValue && (d - prev.Value).Days == 1 ? run + 1 : 1;
                best = Math.Max(best, run);
                prev = d;
            }

            var day = DateTime.Today;
            if (!dates.Contains(day))
                day = day.AddDays(-1);

            var current = 0;
            while (dates.Contains(day))
            {
                current++;
                day = day.AddDays(-1);
            }

            return (current, best);
        }

        private static List<StatisticsItem> BuildWeekdayItems(Dictionary<DateTime, int> daily, DateTime first, DateTime last)
        {
            var occurrences = new int[7];
            var pages = new int[7];
            for (var d = first; d <= last; d = d.AddDays(1))
                occurrences[((int)d.DayOfWeek + 6) % 7]++;
            foreach (var kv in daily)
                pages[((int)kv.Key.DayOfWeek + 6) % 7] += kv.Value;

            var averages = Enumerable.Range(0, 7)
                .Select(i => occurrences[i] > 0 ? (double)pages[i] / occurrences[i] : 0)
                .ToArray();
            var max = averages.Max();

            return Enumerable.Range(0, 7).Select(i => new StatisticsItem
            {
                Title = WeekdayNames[i],
                Value = $"{averages[i]:F1} стр.",
                Fraction = max > 0 ? averages[i] / max : 0
            }).ToList();
        }

        private static StatisticsItem BuildCurrentReadingItem(Book book)
        {
            var today = DateTime.Today;
            var start = (book.StartDateFromHistory ?? today).Date;
            var elapsed = Math.Max(1, (today - start).Days + 1);
            var pace = (double)book.CurrentPage / elapsed;
            var remaining = Math.Max(0, book.TotalPages - book.CurrentPage);

            var item = new StatisticsItem
            {
                BookId = book.Id,
                Title = book.Title,
                Subtitle = $"{book.CurrentPage} / {book.TotalPages} стр. ({book.ProgressPercentage:F0}%)",
                Fraction = Math.Clamp(book.ProgressPercentage / 100, 0, 1),
                Value = "—"
            };

            if (pace <= 0)
            {
                item.Note = "Прогноз недоступен: нет прочитанных страниц";
                return item;
            }

            var forecast = today.AddDays((int)Math.Ceiling(remaining / pace));
            item.Value = $"до {forecast:dd.MM.yyyy}";
            item.Note = $"Темп {pace:F1} стр/день";

            if (book.ReadingSchedule != null)
            {
                var diff = (forecast - book.ReadingSchedule.TargetFinishDate.Date).Days;
                item.Note += diff <= 0
                    ? $". Опережение графика на {-diff} {RussianPluralization.Days(-diff)}"
                    : $". Отставание от графика на {diff} {RussianPluralization.Days(diff)}";
            }

            return item;
        }
    }
}
