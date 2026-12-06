using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Portfolio.UI.Models;
using Portfolio.UI.Security;
using Portfolio.UI.Services.Images;
using Portfolio.UI.Services.Photos;

namespace Portfolio.UI.Pages
{
    /// <summary>The owner's page for uploading photographs and editing or removing them.</summary>
    [Authorize(Policy = CollectibleAdmin.PolicyName)]
    public partial class ManagePhotos : ComponentBase
    {
        [Inject]
        public IPhotoAdminService Photos { get; set; } = default!;

        private List<PhotoModel>? _photos;
        private string? _loadError;
        private PhotoPicker? _picker;
        private IReadOnlyList<IBrowserFile> _chosen = [];
        private bool _uploading;
        private int _uploadDone;
        private int _uploadTotal;
        private List<PhotoUploadResult> _uploadErrors = [];

        protected override async Task OnInitializedAsync()
        {
            try
            {
                _photos = (await Photos.GetAllAsync()).ToList();
            }
            catch (Exception)
            {
                _loadError = "The photos couldn't be loaded. Refresh the page to try again.";
                _photos = [];
            }
        }

        private void FilesChosen(IReadOnlyList<IBrowserFile> files) => _chosen = files;

        private async Task UploadAsync()
        {
            var files = _chosen;
            _uploading = true;
            _uploadErrors = [];
            _uploadDone = 0;
            _uploadTotal = files.Count;

            try
            {
                foreach (var file in files)
                {
                    PhotoUploadResult result;
                    try
                    {
                        await using var stream = file.OpenReadStream(CollectibleImageRules.MaxBytes);
                        result = await Photos.AddAsync(file.Name, file.ContentType, file.Size, stream);
                    }
                    catch (Exception)
                    {
                        result = new PhotoUploadResult(file.Name, null, "The photo could not be uploaded.");
                    }

                    if (result.Photo != null)
                        (_photos ??= []).Insert(0, result.Photo);
                    else
                        _uploadErrors.Add(result);

                    _uploadDone++;
                    StateHasChanged();
                }
            }
            finally
            {
                _uploading = false;
                _chosen = [];
                _picker?.Clear();
            }
        }

        private void Removed(PhotoModel photo) => _photos?.Remove(photo);
    }
}
