using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Portfolio.Shared.Helpers;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Security;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Pages
{
    [Authorize(Policy = CollectibleAdmin.PolicyName)]
    public partial class AddCollectible : ComponentBase
    {
        [Inject] public IPortfolioService PortfolioService { get; set; } = default!;
        [Inject] public ICollectibleImageUploader ImageUploader { get; set; } = default!;
        [Inject] public IConfiguration Configuration { get; set; } = default!;
        [Inject] public NavigationManager Navigation { get; set; } = default!;

        [CascadingParameter] public Task<AuthenticationState>? AuthenticationState { get; set; }

        internal enum Tab { Single, Bulk }

        internal Tab ActiveTab { get; private set; } = Tab.Single;

        private bool _loading = true;
        private List<MintModel> _mints = [];
        private List<DenominationModel> _denominations = [];
        private List<GradingCompanyModel> _gradingCompanies = [];

        // Single item
        private AddCollectibleRequest _request = NewRequest();
        private IReadOnlyList<IBrowserFile> _photos = [];
        private PhotoPicker? _photoPicker;
        private bool _saving;
        private SaveOutcome? _outcome;

        // Bulk import
        private string _bulkText = string.Empty;
        private bool _bulkForSale;
        private List<BulkRow>? _preview;
        private bool _bulkSaving;
        private int _bulkSaved;
        private int _bulkProcessed;
        private int _bulkTotal;
        private List<string> _bulkFailures = [];
        private bool _bulkDone;

        internal record SaveOutcome(bool Succeeded, string Message, int? CollectibleId, IReadOnlyList<ImageUploadResult> Photos);

        internal class BulkRow
        {
            public required ParsedInventoryLine Line { get; init; }
            public bool Include { get; set; }
            public bool AlreadyInInventory { get; init; }
        }

        protected override async Task OnInitializedAsync()
        {
            var mints = PortfolioService.GetMintsAsync();
            var denominations = PortfolioService.GetDenominationsAsync();
            var gradingCompanies = PortfolioService.GetGradingCompaniesAsync();

            _mints = (await mints)?.OrderBy(m => m.Name).ToList() ?? [];
            _denominations = (await denominations)?.OrderBy(d => d.Id).ToList() ?? [];
            _gradingCompanies = (await gradingCompanies)?.OrderBy(g => g.Abbreviation).ToList() ?? [];
            _loading = false;
        }

        internal void SelectTab(Tab tab) => ActiveTab = tab;

        private static AddCollectibleRequest NewRequest()
        {
            var request = new AddCollectibleRequest();
            request.PurchaseDetail.Date = DateTime.Today.ToString("yyyy-MM-dd");
            return request;
        }

        private void PhotosChosen(IReadOnlyList<IBrowserFile> files) => _photos = files;

        private async Task<bool> IsAdminAsync()
        {
            var user = AuthenticationState == null ? null : (await AuthenticationState).User;
            return CollectibleAdmin.IsAdmin(user, Configuration);
        }

        internal async Task SaveSingleAsync()
        {
            if (_saving)
                return;

            if (!await IsAdminAsync())
            {
                _outcome = new(false, "You need to be signed in as the site owner to add collectibles.", null, []);
                return;
            }

            _saving = true;
            _outcome = null;
            try
            {
                var purchase = _request.PurchaseDetail;
                purchase.Total = (purchase.Subtotal ?? 0M) + purchase.Shipping + purchase.Tax;
                if (!_request.IsForSale)
                    _request.ListPrice = 0M;

                var id = await PortfolioService.AddCollectibleAsync(_request);
                if (id <= 0)
                {
                    _outcome = new(false, "The collectible could not be saved. Please try again.", null, []);
                    return;
                }

                var photoResults = new List<ImageUploadResult>();
                foreach (var photo in _photos)
                    photoResults.Add(await ImageUploader.UploadAsync(id, photo));

                var failedPhotos = photoResults.Count(p => !p.Succeeded);
                var message = failedPhotos == 0
                    ? $"Added \"{_request.Description}\"{PhotoCountText(photoResults.Count)}."
                    : $"Added \"{_request.Description}\", but {failedPhotos} of {photoResults.Count} photos could not be uploaded. You can add them from the item's page.";

                _outcome = new(true, message, id, photoResults);
                _request = NewRequest();
                _photos = [];
                _photoPicker?.Clear();
            }
            finally
            {
                _saving = false;
            }
        }

        private static string PhotoCountText(int count) => count switch
        {
            0 => string.Empty,
            1 => " with 1 photo",
            _ => $" with {count} photos",
        };

        internal async Task PreviewBulkAsync()
        {
            _bulkDone = false;
            _bulkFailures = [];

            var lines = InventoryLineParser.Parse(_bulkText, _mints, _denominations, _gradingCompanies);
            var existing = ((await PortfolioService.GetAllCollectiblesAsync()) ?? [])
                .Select(c => c.Description.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            _preview = lines.Select(line =>
            {
                var duplicate = line.IsValid && existing.Contains(line.Description.Trim());
                return new BulkRow { Line = line, AlreadyInInventory = duplicate, Include = line.IsValid && !duplicate };
            }).ToList();
        }

        internal async Task SaveBulkAsync()
        {
            if (_preview == null || _bulkSaving)
                return;

            if (!await IsAdminAsync())
            {
                _bulkFailures = ["You need to be signed in as the site owner to add collectibles."];
                _bulkDone = true;
                return;
            }

            var rows = _preview.Where(r => r.Include && r.Line.IsValid).ToList();
            _bulkSaving = true;
            _bulkTotal = rows.Count;
            _bulkSaved = 0;
            _bulkProcessed = 0;
            _bulkFailures = [];
            var saved = new HashSet<BulkRow>();

            try
            {
                foreach (var row in rows)
                {
                    var id = await PortfolioService.AddCollectibleAsync(ToRequest(row.Line, _bulkForSale));
                    _bulkProcessed++;
                    if (id > 0)
                    {
                        _bulkSaved++;
                        saved.Add(row);
                    }
                    else
                    {
                        _bulkFailures.Add($"Line {row.Line.LineNumber}: {row.Line.Description}");
                    }

                    StateHasChanged();
                }
            }
            finally
            {
                _bulkSaving = false;
                _bulkDone = true;
            }

            // Saved rows leave the preview, so saving again retries only the ones that failed.
            _preview.RemoveAll(saved.Contains);
        }

        public static AddCollectibleRequest ToRequest(ParsedInventoryLine line, bool isForSale)
        {
            var request = new AddCollectibleRequest
            {
                Description = line.Description,
                Year = line.Year,
                MintId = line.MintId,
                DenominationId = line.DenominationId,
                GradingCompanyId = line.GradingCompanyId,
                Grade = line.Grade,
                IsForSale = isForSale,
                ListPrice = 0M,
            };

            request.PurchaseDetail.Quantity = line.Quantity;
            request.PurchaseDetail.Subtotal = 0M;
            request.PurchaseDetail.Date = string.Empty; // Unknown for imported items.
            return request;
        }

        private int IncludedCount => _preview?.Count(r => r.Include && r.Line.IsValid) ?? 0;

        private string MintName(int? id) => id == null ? "—" : _mints.FirstOrDefault(m => m.Id == id)?.Abbreviation ?? "—";
        private string DenominationName(int? id) => id == null ? "—" : _denominations.FirstOrDefault(d => d.Id == id)?.Description ?? "—";
        private string GraderName(int? id) => id == null ? "—" : _gradingCompanies.FirstOrDefault(g => g.Id == id)?.Abbreviation ?? "—";
    }
}
