using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Portfolio.UI.Security;
using Portfolio.UI.Services.Images;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.UI.Services;

namespace Portfolio.UI.Pages
{
    public partial class Item : ComponentBase, IDisposable
    {
        [Parameter]
        public int Id { get; set; }

        [Parameter]
        public int CollectibleType { get; set; }

        [Inject]
        public IPortfolioService PortfolioService { get; set; } = default!;

        [Inject]
        public IJSRuntime JSRuntime { get; set; } = default!;

        [Inject]
        public ICollectibleImageUploader ImageUploader { get; set; } = default!;

        [Inject]
        public IConfiguration Configuration { get; set; } = default!;

        [Inject]
        public ICollectibleDeleter Deleter { get; set; } = default!;

        [Inject]
        public NavigationManager Navigation { get; set; } = default!;

        [CascadingParameter]
        public Task<AuthenticationState>? AuthenticationState { get; set; }

        public CollectibleModel? Collectible { get; set; }
        public List<string> Images { get; private set; } = [];
        public string? SelectedImage { get; set; }

        private PhotoPicker? _photoPicker;
        private bool _uploading;
        private List<ImageUploadResult> _uploadFailures = [];
        private bool _confirmingDelete;
        private bool _deleting;
        private string? _deleteError;

        /// <summary>Only coins are stored in the database, so only a coin that was found can be deleted.</summary>
        public bool CanDelete => Collectible?.Id > 0 && CollectibleType == (int)global::Portfolio.Shared.Enums.CollectibleType.Coin;
        public MintModel? Mint { get; set; }
        public DenominationModel? Denomination { get; set; }
        public GradingCompanyModel? GradingCompany { get; set; }

        [Inject]
        public PersistentComponentState ApplicationState { get; set; } = default!;

        private PrerenderedData? _prerendered;

        /// <summary>The collectible the photo gallery was last set up for, so it's set up once per item.</summary>
        private int? _galleryFor;

        /// <summary>Everything the page loads, handed from the server render to the live one in one piece.</summary>
        public sealed record ItemData(
            CollectibleModel? Collectible,
            MintModel? Mint,
            DenominationModel? Denomination,
            GradingCompanyModel? GradingCompany,
            List<string> Images);

        protected override async Task OnInitializedAsync()
        {
            _prerendered = new PrerenderedData(ApplicationState);
            Apply(await _prerendered.LoadAsync($"collectible:{CollectibleType}:{Id}", LoadCollectibleAsync));
        }

        /// <summary>
        /// Sets up the theme's photo gallery once the item is on screen, and again after moving to another item.
        /// JavaScript can only run after rendering: the server's first render (for search engines) has no browser.
        /// </summary>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (Collectible == null || _galleryFor == Collectible.Id)
                return;

            _galleryFor = Collectible.Id;

            // The theme's scripts may still be loading, so wait a little and retry.
            await Task.Delay(100);
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    await JSRuntime.InvokeVoidAsync("initializeGallery");
                    break;
                }
                catch (JSException)
                {
                    if (i == 2) throw;
                    await Task.Delay(200);
                }
            }
        }

        /// <summary>What search engines show for the item: what it is, where it was minted, who graded it and its price.</summary>
        public string SeoDescription => DescribeForSearch(Collectible, Mint, Denomination, GradingCompany);

        public static string DescribeForSearch(CollectibleModel? collectible, MintModel? mint, DenominationModel? denomination, GradingCompanyModel? grader)
        {
            if (collectible == null)
                return string.Empty;

            var details = new List<string>();
            if (!string.IsNullOrWhiteSpace(denomination?.Description))
                details.Add($"a {denomination.Description.Trim().ToLowerInvariant()}");
            if (!string.IsNullOrWhiteSpace(mint?.Name))
                details.Add($"from the {mint.Name.Trim()} mint");
            if (!string.IsNullOrWhiteSpace(grader?.Description))
                details.Add($"certified by {grader.Description.Trim()}");

            var text = collectible.Description.Trim().TrimEnd('.');
            text += details.Count > 0 ? $": {string.Join(", ", details)}, in" : ", in";
            text += " Mark Hollingsworth's coin collection.";
            if (collectible.IsForSale && collectible.ListPrice > 0)
                text += $" For sale at {collectible.ListPrice.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"))}.";

            return text;
        }

        private void Apply(ItemData data)
        {
            Collectible = data.Collectible;
            Mint = data.Mint;
            Denomination = data.Denomination;
            GradingCompany = data.GradingCompany;
            Images = data.Images;
            SelectedImage = Images.FirstOrDefault();
            NotFound = data.Collectible == null;
        }

        public void Dispose() => _prerendered?.Dispose();

        /// <summary>True once the lookup found nothing for this address, so the page shows "not found" instead of empty details.</summary>
        public bool NotFound { get; private set; }

        /// <summary>
        /// Loads the collectible and its lookups. A failure is not caught here: it reaches the layout's error
        /// boundary, which shows the error message rather than an empty page that looks like a missing item.
        /// </summary>
        private async Task<ItemData> LoadCollectibleAsync()
        {
            var result = await PortfolioService.GetCollectibleByIdAsync(Id, (CollectibleType)CollectibleType);

            if (result == null)
                return new ItemData(null, null, null, null, []);

            var grader = result.GradingCompanyId.HasValue ? await PortfolioService.GetGradingCompanyByIdAsync(result.GradingCompanyId.Value) : null;
            var mint = result.MintId.HasValue ? await PortfolioService.GetMintByIdAsync(result.MintId.Value) : null;
            var denomination = result.DenominationId.HasValue ? await PortfolioService.GetDenominationByIdAsync(result.DenominationId.Value) : null;
            var images = (await PortfolioService.GetCollectibleImagesAsync(result.Id) ?? []).ToList();

            return new ItemData(result, mint, denomination, grader, images);
        }

        /// <summary>Uploads photos chosen by the signed-in owner and adds them to the gallery.</summary>
        public async Task UploadPhotosAsync(IReadOnlyList<IBrowserFile> files)
        {
            if (Collectible == null || Collectible.Id <= 0 || files.Count == 0 || _uploading)
                return;

            var user = AuthenticationState == null ? null : (await AuthenticationState).User;
            if (!CollectibleAdmin.IsAdmin(user, Configuration))
                return;

            _uploading = true;
            _uploadFailures = [];
            try
            {
                foreach (var file in files)
                {
                    var result = await ImageUploader.UploadAsync(Collectible.Id, file);
                    if (result.Succeeded)
                    {
                        Images.Add(result.Url!);
                        SelectedImage ??= result.Url;
                    }
                    else
                    {
                        _uploadFailures.Add(result);
                    }
                }
            }
            finally
            {
                _uploading = false;
                _photoPicker?.Clear();
            }
        }

        private void StartDelete()
        {
            _confirmingDelete = true;
            _deleteError = null;
        }

        private void CancelDelete() => _confirmingDelete = false;

        /// <summary>Deletes the collectible for the signed-in owner, then returns to the collectibles list.</summary>
        public async Task DeleteCollectibleAsync()
        {
            if (!CanDelete || _deleting)
                return;

            var user = AuthenticationState == null ? null : (await AuthenticationState).User;
            if (!CollectibleAdmin.IsAdmin(user, Configuration))
                return;

            _deleting = true;
            _deleteError = null;
            bool deleted;
            try
            {
                deleted = await Deleter.DeleteAsync(Collectible!.Id);
            }
            catch (Exception)
            {
                deleted = false;
            }
            finally
            {
                _deleting = false;
            }

            if (deleted)
                Navigation.NavigateTo("/collectibles");
            else
                _deleteError = "The collectible could not be deleted. Please try again.";
        }

        private string GetCollectibleType()
        {
            var result = "Other";

            switch (CollectibleType)
            {
                case 0:
                    result = "Other";
                    break;
                case 1:
                    result = "Coin";
                    break;
                case 2:
                    result = "Currency";
                    break;
                default:
                    result = "Other";
                    break;
            }

            return result;
        }
    }
}
