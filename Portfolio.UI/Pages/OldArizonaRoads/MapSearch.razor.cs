using Portfolio.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Portfolio.UI.Pages
{
    public partial class MapSearch : ComponentBase
    {
        private const int _pageSize = 8;

        [Inject]
        public IJSRuntime JSRuntime { get; set; } = default!;

        private bool _scrollToTop;

        private string? _searchInput;
        private string? _searchText { get; set; }
        private List<MapModel>? _filteredMaps;
        private int CurrentPage { get; set; } = 1;

        private List<MapModel>? _paginatedMaps
        {
            get
            {
                if (_filteredMaps == null || !_filteredMaps.Any())
                    return null;

                return _filteredMaps
                    .Skip((CurrentPage - 1) * _pageSize)
                    .Take(_pageSize)
                    .ToList();
            }
        }

        private int _totalResults => _filteredMaps?.Count ?? 0;
        private int _totalPages => _filteredMaps == null ? 0 : (int)Math.Ceiling(_filteredMaps.Count / (double)_pageSize);

        private List<int> PageNumbers
        {
            get
            {
                var pages = new List<int>();
                var start = GetStartPage();
                var end = GetEndPage();

                for (int i = start; i <= end; i++)
                {
                    pages.Add(i);
                }

                return pages;
            }
        }

        private async Task HandleSearchClick()
        {
            _searchText = _searchInput;
            CurrentPage = 1;
            await PerformSearch();
        }

        private async Task QuickSearch(string decade)
        {
            var searchValue = decade switch
            {
                "1930s" => "193",
                "1940s" => "194",
                "1950s" => "195",
                "1960s" => "196",
                "1970s" => "197",
                "1980s" => "198",
                "1990s" => "199",
                _ => decade
            };

            _searchInput = searchValue;
            _searchText = searchValue;
            CurrentPage = 1;
            await PerformSearch();
        }

        // Individual QuickSearch methods to avoid lambda expressions
        private Task QuickSearch1930s() => QuickSearch("1930s");
        private Task QuickSearch1940s() => QuickSearch("1940s");
        private Task QuickSearch1950s() => QuickSearch("1950s");
        private Task QuickSearch1960s() => QuickSearch("1960s");
        private Task QuickSearch1970s() => QuickSearch("1970s");
        private Task QuickSearch1980s() => QuickSearch("1980s");
        private Task QuickSearch1990s() => QuickSearch("1990s");

        private async Task PerformSearch()
        {
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                _filteredMaps = null;
                return;
            }

            // The database does the matching (dbo.SearchMaps). A failed call shows "No Results Found".
            _filteredMaps = (await PortfolioService.SearchMapsAsync(_searchText))?.ToList() ?? [];
        }

        private void ChangePage(int page)
        {
            if (page < 1 || page > _totalPages || page == CurrentPage)
                return;

            CurrentPage = page;
            _scrollToTop = true;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!_scrollToTop)
                return;

            _scrollToTop = false;
            await PageScroll.ToTopAsync(JSRuntime);
        }

        private void PreviousPage()
        {
            ChangePage(CurrentPage - 1);
        }

        private void NextPage()
        {
            ChangePage(CurrentPage + 1);
        }

        private int GetStartPage()
        {
            if (_totalPages <= 5)
                return 1;

            var start = CurrentPage - 2;
            return Math.Max(1, start);
        }

        private int GetEndPage()
        {
            if (_totalPages <= 5)
                return _totalPages;

            var end = CurrentPage + 2;
            return Math.Min(_totalPages, end);
        }
    }
}