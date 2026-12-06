using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Security;
using Portfolio.UI.Services;

namespace Portfolio.UI.Pages
{
    /// <summary>The owner's page for changing a coin's details, opened from the item page's Edit button.</summary>
    [Authorize(Policy = CollectibleAdmin.PolicyName)]
    public partial class EditCollectible : ComponentBase
    {
        private static readonly IReadOnlyList<(string Text, string Href)> Breadcrumbs = [("Collectibles", "/collectibles")];

        [Inject] public IPortfolioService PortfolioService { get; set; } = default!;
        [Inject] public IConfiguration Configuration { get; set; } = default!;
        [Inject] public NavigationManager Navigation { get; set; } = default!;

        [CascadingParameter] public Task<AuthenticationState>? AuthenticationState { get; set; }

        [Parameter]
        public int Id { get; set; }

        private bool _loading = true;
        private bool _saving;
        private string? _error;
        private UpdateCollectibleRequest? _request;
        private List<MintModel> _mints = [];
        private List<DenominationModel> _denominations = [];
        private List<GradingCompanyModel> _gradingCompanies = [];

        /// <summary>The edit page's address for a coin.</summary>
        public static string LinkFor(int id) => $"/collectible/edit/{id}";

        /// <summary>The coin's own page, where editing starts and ends.</summary>
        public static string ItemLinkFor(int id) => $"/collectible/{(int)CollectibleType.Coin}/{id}";

        private string ItemLink => ItemLinkFor(Id);

        protected override async Task OnParametersSetAsync()
        {
            _loading = true;
            _error = null;

            var request = PortfolioService.GetCollectibleForEditAsync(Id);
            var mints = PortfolioService.GetMintsAsync();
            var denominations = PortfolioService.GetDenominationsAsync();
            var gradingCompanies = PortfolioService.GetGradingCompaniesAsync();

            _request = await request;
            _mints = (await mints)?.OrderBy(m => m.Name).ToList() ?? [];
            _denominations = (await denominations)?.OrderBy(d => d.Id).ToList() ?? [];
            _gradingCompanies = (await gradingCompanies)?.OrderBy(g => g.Abbreviation).ToList() ?? [];
            _loading = false;
        }

        private async Task<bool> IsAdminAsync()
        {
            var user = AuthenticationState == null ? null : (await AuthenticationState).User;
            return CollectibleAdmin.IsAdmin(user, Configuration);
        }

        internal async Task SaveAsync()
        {
            if (_request == null || _saving)
                return;

            if (!await IsAdminAsync())
            {
                _error = "You need to be signed in as the site owner to edit collectibles.";
                return;
            }

            _saving = true;
            _error = null;
            try
            {
                _request.Id = Id;
                var purchase = _request.PurchaseDetail;
                purchase.Total = (purchase.Subtotal ?? 0M) + purchase.Shipping + purchase.Tax;
                if (!_request.IsForSale)
                    _request.ListPrice = 0M;

                if (await PortfolioService.UpdateCollectibleAsync(_request))
                {
                    Navigation.NavigateTo(ItemLink);
                    return;
                }

                _error = "The changes couldn't be saved. Please try again.";
            }
            finally
            {
                _saving = false;
            }
        }
    }
}
