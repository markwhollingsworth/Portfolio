using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Extensions;
using Portfolio.Shared.Models;
using Portfolio.UI.Services;

namespace Portfolio.UI.Pages.Collectibles
{
    public partial class Collectibles : ComponentBase, IDisposable
    {
        [Inject]
        public IPortfolioService PortfolioService { get; set; } = default!;

        [Inject]
        public IConfiguration Configuration { get; set; } = default!;

        [Inject]
        public IJSRuntime JSRuntime { get; set; } = default!;

        private List<CollectibleModel>? _allCollectibles;
        private List<CollectibleModel>? _collectibles;
        private HashSet<int> _favoriteCollectibles = new();
        private string _searchTerm = string.Empty;

        // Pagination properties
        private int _currentPage = 1;
        private int _pageSize = 9;
        private int _totalPages = 1;
        private int _totalRecords = 0;
        private bool _scrollToTop;

        // Submenu state
        private bool _isCoinsExpanded = false;
        private bool _isUnitedStatesExpanded = false;
        private CoinDenomination _selectedDenomination = CoinDenomination.All;

        // Track if any filters are active
        private bool HasActiveFilters => _selectedDenomination != CoinDenomination.All || !string.IsNullOrWhiteSpace(_searchTerm);

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_collectibles?.Count > 0)
            {
                try
                {
                    await JSRuntime.InvokeVoidAsync("initializeAllPlugins");
                }
                catch (JSException)
                {
                    // A theme plugin failing must not end the circuit: that leaves the
                    // page inert, and its href="#" links then navigate to "/#".
                }
            }

            if (_scrollToTop)
            {
                _scrollToTop = false;
                await PageScroll.ToTopAsync(JSRuntime);
            }
        }

        [Inject]
        public PersistentComponentState ApplicationState { get; set; } = default!;

        private PrerenderedData? _prerendered;

        protected override async Task OnInitializedAsync()
        {
            // The first page is rendered on the server too; hand it to the live render instead of reading it twice.
            _prerendered = new PrerenderedData(ApplicationState);
            Apply(await _prerendered.LoadAsync("collectibles:first-page", () => FetchAsync(_currentPage, CoinDenomination.All)));
        }

        private async Task LoadInventoryAsync(int pageNumber, CoinDenomination selectedDenomination) =>
            Apply(await FetchAsync(pageNumber, selectedDenomination));

        /// <summary>One page of the inventory, or null if it couldn't be read (the page then says nothing matched).</summary>
        private async Task<PaginatedResult<CollectibleModel>?> FetchAsync(int pageNumber, CoinDenomination selectedDenomination)
        {
            try
            {
                return await PortfolioService.GetCollectiblesAsync(new SearchCriteria(pageNumber, _pageSize, selectedDenomination, _searchTerm));
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void Apply(PaginatedResult<CollectibleModel>? result)
        {
            if (result != null)
            {
                _allCollectibles = result.Data.ToList();
                _collectibles = result.Data.ToList(); // Set directly, no additional filtering needed
                _currentPage = result.PageNumber;
                _pageSize = result.PageSize;
                _totalRecords = result.TotalRecords;
                _totalPages = result.TotalPages;
            }
            else
            {
                _collectibles = new List<CollectibleModel>();
                _allCollectibles = new List<CollectibleModel>();
            }
        }

        public void Dispose() => _prerendered?.Dispose();

        private void ToggleCoinsSubmenu()
        {
            _isCoinsExpanded = !_isCoinsExpanded;

            if (!_isCoinsExpanded)
            {
                _isUnitedStatesExpanded = false;
                _selectedDenomination = CoinDenomination.All;
                FilterByDenomination(_selectedDenomination);
            }
        }

        private void ToggleUSCoinsSubmenu()
        {
            _isUnitedStatesExpanded = !_isUnitedStatesExpanded;

            if (!_isUnitedStatesExpanded)
            {
                _selectedDenomination = CoinDenomination.All;
                FilterByDenomination(_selectedDenomination);
            }
        }

        private async void FilterByDenomination(CoinDenomination denomination)
        {
            _selectedDenomination = denomination;
            _currentPage = 1; // Reset to first page when filtering
            await LoadInventoryAsync(_currentPage, _selectedDenomination);
            StateHasChanged();
        }

        private async Task ClearFilters()
        {
            _selectedDenomination = CoinDenomination.All;
            _searchTerm = string.Empty;
            _isCoinsExpanded = false;
            _isUnitedStatesExpanded = false;
            _currentPage = 1;

            await LoadInventoryAsync(_currentPage, _selectedDenomination);
            StateHasChanged();
        }

        private void ApplyFilters()
        {
            // ✅ FIXED: Just filter existing data, don't fetch new data
            if (_allCollectibles == null)
            {
                _collectibles = new List<CollectibleModel>();
                return;
            }

            var filtered = _allCollectibles.AsEnumerable();

            // Apply denomination filter
            if (_selectedDenomination != CoinDenomination.All)
            {
                filtered = filtered.Where(x => x.DenominationId == (int)_selectedDenomination);
            }

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(_searchTerm))
            {
                filtered = filtered.Where(x =>
                    x.Description != null &&
                    x.Description.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            _collectibles = filtered.ToList();
        }

        private async Task PerformSearch()
        {
            _currentPage = 1; // Reset to first page when searching
            await LoadInventoryAsync(_currentPage, _selectedDenomination);
            ApplyFilters();
        }

        private async Task GoToPage(int page)
        {
            if (page < 1 || page > _totalPages || page == _currentPage)
                return;

            await LoadInventoryAsync(page, _selectedDenomination);
            _scrollToTop = true;
            StateHasChanged();
        }

        private async Task PreviousPage()
        {
            if (_currentPage > 1)
            {
                await GoToPage(_currentPage - 1);
            }
        }

        private async Task NextPage()
        {
            if (_currentPage < _totalPages)
            {
                await GoToPage(_currentPage + 1);
            }
        }

        /// <summary>The item's first photo, or a neutral placeholder when it has none.</summary>
        private static string GetProductImage(CollectibleModel collectible) =>
            string.IsNullOrWhiteSpace(collectible.ImageUrl) ? "img/no-image.svg" : collectible.ImageUrl;

        private void AddToCart(int itemId)
        {
        }

        private void QuickView(int itemId)
        {
        }

        private void ToggleFavorite(int itemId)
        {
            _favoriteCollectibles.ToggleFavorite(itemId);
            StateHasChanged();
        }

        private IEnumerable<int> GetPageNumbers()
        {
            var pages = new List<int>();
            var startPage = Math.Max(1, _currentPage - 2);
            var endPage = Math.Min(_totalPages, _currentPage + 2);

            for (int i = startPage; i <= endPage; i++)
            {
                pages.Add(i);
            }

            return pages;
        }
    }
}
