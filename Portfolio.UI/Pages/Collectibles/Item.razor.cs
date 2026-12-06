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
    public partial class Item : ComponentBase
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

        protected override async Task OnInitializedAsync()
        {
            await LoadCollectibleAsync();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && Collectible != null)
            {
                // Add delay to ensure libraries are loaded
                await Task.Delay(100);

                // Retry logic in case libraries aren't ready
                for (int i = 0; i < 3; i++)
                {
                    try
                    {
                        await JSRuntime.InvokeVoidAsync("initializeGallery");
                        break; // Success, exit retry loop
                    }
                    catch (JSException)
                    {
                        if (i == 2) throw; // Rethrow on final attempt
                        await Task.Delay(200); // Wait before retry
                    }
                }
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            // Reinitialize when parameters change (navigating between items)
            if (Collectible != null)
            {
                await Task.Delay(100);
                try
                {
                    await JSRuntime.InvokeVoidAsync("initializeGallery");
                }
                catch (JSException)
                {
                    // Library not ready, ignore
                }
            }
        }

        /// <summary>True once the lookup found nothing for this address, so the page shows "not found" instead of empty details.</summary>
        public bool NotFound { get; private set; }

        /// <summary>
        /// Loads the collectible and its lookups. A failure is not caught here: it reaches the layout's error
        /// boundary, which shows the error message rather than an empty page that looks like a missing item.
        /// </summary>
        private async Task LoadCollectibleAsync()
        {
            var result = await PortfolioService.GetCollectibleByIdAsync(Id, (CollectibleType)CollectibleType);

            if (result == null)
            {
                NotFound = true;
                return;
            }

            GradingCompany = result.GradingCompanyId.HasValue ? await PortfolioService.GetGradingCompanyByIdAsync(result.GradingCompanyId.Value) : null;
            Mint = result.MintId.HasValue ? await PortfolioService.GetMintByIdAsync(result.MintId.Value) : null;
            Denomination = result.DenominationId.HasValue ? await PortfolioService.GetDenominationByIdAsync(result.DenominationId.Value) : null;
            Images = (await PortfolioService.GetCollectibleImagesAsync(result.Id) ?? []).ToList();
            SelectedImage = Images.FirstOrDefault();

            Collectible = result;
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
