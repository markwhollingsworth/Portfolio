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

        private List<PhotoEdit>? _edits;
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
                _edits = (await Photos.GetAllAsync()).Select(PhotoEdit.From).ToList();
            }
            catch (Exception)
            {
                _loadError = "The photos couldn't be loaded. Refresh the page to try again.";
                _edits = [];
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
                        (_edits ??= []).Insert(0, PhotoEdit.From(result.Photo));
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

        private async Task SaveAsync(PhotoEdit edit)
        {
            if (edit.Published && string.IsNullOrWhiteSpace(edit.Title))
            {
                edit.Show("Add a title before publishing.", isError: true);
                return;
            }

            edit.Busy = true;
            try
            {
                var updated = await Photos.UpdateAsync(edit.Id, edit.ToDetails());
                if (updated == null)
                {
                    edit.Show("This photo no longer exists. Refresh the page.", isError: true);
                    return;
                }

                edit.Apply(updated);
                edit.Show(updated.Published ? "Saved. It's in the gallery." : "Saved as a draft.", isError: false);
            }
            catch (Exception)
            {
                edit.Show("The changes couldn't be saved. Try again.", isError: true);
            }
            finally
            {
                edit.Busy = false;
            }
        }

        private async Task DeleteAsync(PhotoEdit edit)
        {
            edit.Busy = true;
            try
            {
                await Photos.DeleteAsync(edit.Id);
                _edits?.Remove(edit);
            }
            catch (Exception)
            {
                edit.ConfirmingDelete = false;
                edit.Show("The photo couldn't be deleted. Try again.", isError: true);
            }
            finally
            {
                edit.Busy = false;
            }
        }

        /// <summary>A photo's details as the owner is editing them.</summary>
        internal sealed class PhotoEdit
        {
            public required string Id { get; init; }

            public required string ThumbnailUrl { get; init; }

            public string Title { get; set; } = string.Empty;

            public string? Location { get; set; }

            public DateOnly? DateTaken { get; set; }

            public string TagsText { get; set; } = string.Empty;

            public string? Description { get; set; }

            public bool Published { get; set; }

            /// <summary>Whether the saved photo is published, which the status badge shows until the next save.</summary>
            public bool SavedPublished { get; private set; }

            public bool Busy { get; set; }

            public bool ConfirmingDelete { get; set; }

            public string? Message { get; private set; }

            public bool IsError { get; private set; }

            public static PhotoEdit From(PhotoModel photo)
            {
                var edit = new PhotoEdit { Id = photo.Id, ThumbnailUrl = photo.ThumbnailUrl };
                edit.Apply(photo);
                return edit;
            }

            public void Apply(PhotoModel photo)
            {
                Title = photo.Title;
                Location = photo.Location;
                DateTaken = photo.DateTaken;
                TagsText = string.Join(", ", photo.Tags);
                Description = photo.Description;
                Published = photo.Published;
                SavedPublished = photo.Published;
            }

            public PhotoDetails ToDetails() => new(
                Title,
                Location,
                DateTaken,
                TagsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                Description,
                Published);

            public void Show(string message, bool isError)
            {
                Message = message;
                IsError = isError;
            }
        }
    }
}
