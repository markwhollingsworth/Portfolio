using Microsoft.AspNetCore.Components;
using Portfolio.UI.Models;
using Portfolio.UI.Services.Photos;

namespace Portfolio.UI.Pages
{
    /// <summary>
    /// The owner's form for one photo: its details, Published, Save and Delete (with a confirmation step).
    /// Give it a <c>@key</c> when listing several, so each keeps its own unsaved changes.
    /// </summary>
    public partial class PhotoEditor : ComponentBase
    {
        [Inject]
        public IPhotoAdminService Photos { get; set; } = default!;

        /// <summary>The photo as it was loaded. Later changes to this parameter are ignored, so typing isn't lost.</summary>
        [Parameter, EditorRequired]
        public PhotoModel Photo { get; set; } = default!;

        /// <summary>Raised with <see cref="Photo"/> after it has been deleted.</summary>
        [Parameter]
        public EventCallback<PhotoModel> OnDeleted { get; set; }

        private PhotoEdit _edit = default!;

        protected override void OnInitialized() => _edit = PhotoEdit.From(Photo);

        private async Task SaveAsync()
        {
            if (_edit.Published && string.IsNullOrWhiteSpace(_edit.Title))
            {
                _edit.Show("Add a title before publishing.", isError: true);
                return;
            }

            _edit.Busy = true;
            try
            {
                var updated = await Photos.UpdateAsync(_edit.Id, _edit.ToDetails());
                if (updated == null)
                {
                    _edit.Show("This photo no longer exists. Refresh the page.", isError: true);
                    return;
                }

                _edit.Apply(updated);
                _edit.Show(updated.Published ? "Saved. It's in the gallery." : "Saved as a draft.", isError: false);
            }
            catch (Exception)
            {
                _edit.Show("The changes couldn't be saved. Try again.", isError: true);
            }
            finally
            {
                _edit.Busy = false;
            }
        }

        private async Task DeleteAsync()
        {
            _edit.Busy = true;
            try
            {
                await Photos.DeleteAsync(_edit.Id);
            }
            catch (Exception)
            {
                _edit.ConfirmingDelete = false;
                _edit.Busy = false;
                _edit.Show("The photo couldn't be deleted. Try again.", isError: true);
                return;
            }

            _edit.Busy = false;
            await OnDeleted.InvokeAsync(Photo);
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
