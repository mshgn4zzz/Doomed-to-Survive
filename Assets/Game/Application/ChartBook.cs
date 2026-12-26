using System.Collections.Generic;

namespace Landing.Application
{
    public class ChartBook
    {
        private readonly SortedList<int, ChartPage> _pages = new SortedList<int, ChartPage>();

        public ChartPage Current { get; private set; }
        public int PageCount => _pages.Count;

        public ChartPage Visit(int level)
        {
            if (_pages.TryGetValue(level, out ChartPage page) == false)
            {
                page = new ChartPage(level);
                _pages.Add(level, page);
            }

            Current = page;
            return page;
        }

        public int GetNumber(ChartPage page)
        {
            return _pages.IndexOfValue(page) + 1;
        }

        public ChartPage FindNext(ChartPage page, int direction)
        {
            if (page == null || _pages.Count < 2)
            {
                return Current;
            }

            int index = _pages.IndexOfKey(page.Level) + direction;

            if (index < 0 || index >= _pages.Count)
            {
                return page;
            }

            return _pages.Values[index];
        }
    }
}
