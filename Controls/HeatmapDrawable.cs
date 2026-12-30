namespace Library.Controls
{
    /// <summary>
    /// Тепловая карта чтения по дням за последние 12 месяцев (недели по столбцам, дни недели по строкам)
    /// </summary>
    public class HeatmapDrawable : IDrawable
    {
        private const float CellSize = 14f;
        private const float CellGap = 3f;
        private const float LeftMargin = 28f;
        private const float TopMargin = 18f;
        private const int Weeks = 53;

        private static readonly string[] MonthNames = { "Янв", "Фев", "Мар", "Апр", "Май", "Июн", "Июл", "Авг", "Сен", "Окт", "Ноя", "Дек" };

        /// <summary>
        /// Ширина полотна, необходимая для отрисовки всех недель
        /// </summary>
        public static float RequiredWidth => LeftMargin + Weeks * (CellSize + CellGap) + 8;

        /// <summary>
        /// Высота полотна
        /// </summary>
        public static float RequiredHeight => TopMargin + 7 * (CellSize + CellGap) + 4;

        /// <summary>
        /// Количество страниц по датам
        /// </summary>
        public Dictionary<DateTime, int> Data { get; set; } = new();

        /// <summary>
        /// Основной цвет ячеек
        /// </summary>
        public Color PrimaryColor { get; set; } = Colors.Purple;

        /// <summary>
        /// Цвет текста
        /// </summary>
        public Color TextColor { get; set; } = Colors.Black;

        /// <summary>
        /// Цвет пустых ячеек
        /// </summary>
        public Color EmptyColor { get; set; } = Colors.LightGray;

        /// <summary>
        /// Тёмная ли тема: в тёмной теме чем светлее ячейка, тем больше прочитано, в светлой - чем темнее
        /// </summary>
        public bool IsDarkTheme { get; set; }

        /// <summary>
        /// Возвращает дату ячейки по координатам касания или null, если касание вне ячеек
        /// </summary>
        public DateTime? GetDateAt(float x, float y)
        {
            var step = CellSize + CellGap;
            var column = (int)Math.Floor((x - LeftMargin) / step);
            var row = (int)Math.Floor((y - TopMargin) / step);
            if (x < LeftMargin || y < TopMargin || column < 0 || column >= Weeks || row < 0 || row > 6)
                return null;

            var date = GetFirstWeekStart().AddDays(column * 7 + row);
            return date > DateTime.Today ? null : date;
        }

        private static DateTime GetFirstWeekStart()
        {
            var today = DateTime.Today;
            var lastWeekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            return lastWeekStart.AddDays(-7 * (Weeks - 1));
        }

        /// <inheritdoc />
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var today = DateTime.Today;
            var firstWeekStart = GetFirstWeekStart();
            var max = Data.Count > 0 ? Data.Values.Max() : 0;

            canvas.FontColor = TextColor;
            canvas.FontSize = 9;
            string[] dayLabels = { "Пн", "", "Ср", "", "Пт", "", "" };
            for (var row = 0; row < 7; row++)
            {
                if (dayLabels[row].Length == 0) continue;
                var y = TopMargin + row * (CellSize + CellGap) + CellSize / 2;
                canvas.DrawString(dayLabels[row], 0, y - 6, LeftMargin - 4, 12, HorizontalAlignment.Left, VerticalAlignment.Center);
            }

            var lastMonth = -1;
            for (var week = 0; week < Weeks; week++)
            {
                var weekStart = firstWeekStart.AddDays(week * 7);
                var x = LeftMargin + week * (CellSize + CellGap);

                if (weekStart.Month != lastMonth && weekStart.Day <= 7)
                {
                    canvas.FontColor = TextColor;
                    canvas.FontSize = 9;
                    canvas.DrawString(MonthNames[weekStart.Month - 1], x, 0, 30, 14, HorizontalAlignment.Left, VerticalAlignment.Center);
                    lastMonth = weekStart.Month;
                }

                for (var row = 0; row < 7; row++)
                {
                    var date = weekStart.AddDays(row);
                    if (date > today) break;

                    var y = TopMargin + row * (CellSize + CellGap);
                    Data.TryGetValue(date, out var pages);

                    if (pages > 0 && max > 0)
                    {
                        // Светлая тема: больше страниц - темнее. Тёмная тема: больше страниц - светлее.
                        var level = (float)pages / max;
                        var luminosity = IsDarkTheme ? 0.25f + 0.55f * level : 0.85f - 0.55f * level;
                        canvas.FillColor = PrimaryColor.WithLuminosity(luminosity);
                    }
                    else
                    {
                        canvas.FillColor = EmptyColor.WithAlpha(0.25f);
                    }
                    canvas.FillRoundedRectangle(x, y, CellSize, CellSize, 3);
                }
            }
        }
    }
}
