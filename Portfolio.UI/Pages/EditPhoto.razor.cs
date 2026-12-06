using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Portfolio.UI.Models;
using Portfolio.UI.Security;
using Portfolio.UI.Services.Photos;

namespace Portfolio.UI.Pages
{
    /// <summary>The owner's page for editing one photo, opened from its pencil icon in the gallery.</summary>
    [Authorize(Policy = CollectibleAdmin.PolicyName)]
    public partial class EditPhoto : ComponentBase
    {
        private static readonly IReadOnlyList<(string Text, string Href)> Breadcrumbs =
            [("Photography", "/photography"), ("Manage", "/photography/manage")];

        [Inject]
        public IPhotoAdminService Photos { get; set; } = default!;

        [Parameter]
        public string Id { get; set; } = string.Empty;

        private PhotoModel? _photo;
        private bool _loaded;
        private bool _deleted;
        private string? _loadError;

        /// <summary>The edit page's address for a photo.</summary>
        public static string LinkFor(string id) => $"/photography/edit/{Uri.EscapeDataString(id)}";

        protected override async Task OnParametersSetAsync()
        {
            _loaded = false;
            _deleted = false;
            _loadError = null;
            try
            {
                _photo = await Photos.GetAsync(Id);
            }
            catch (Exception)
            {
                _photo = null;
                _loadError = "The photo couldn't be loaded. Refresh the page to try again.";
            }

            _loaded = true;
        }

        private void Deleted(PhotoModel photo) => _deleted = true;
    }
}
