using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Portfolio.UI.Models;
using Portfolio.UI.Services;

namespace Portfolio.UI.Pages
{
    public partial class Photography : ComponentBase
    {
        /// <summary>Photos rendered at first, and added by each "Show more".</summary>
        public const int PageSize = 24;

        /// <summary>The first row loads straight away; the rest load as they scroll into view.</summary>
        public const int EagerImageCount = 4;

        [Inject]
        public IPhotoService PhotoService { get; set; } = default!;

        [Inject]
        public NavigationManager Navigation { get; set; } = default!;

        /// <summary>The selected tags, from ?tag=a&amp;tag=b, so a filtered view can be bookmarked or shared.</summary>
        [SupplyParameterFromQuery(Name = "tag")]
        public string[]? Tags { get; set; }

        private PhotoGallery? _gallery;
        private PhotoFilterResult _result = PhotoFilterResult.Empty;
        private string _searchTerm = string.Empty;
        private int _visibleCount = PageSize;
        private int? _lightboxIndex;
        private ElementReference _lightbox;
        private bool _focusLightbox;

        private int VisibleCount => Math.Min(_visibleCount, _result.Photos.Count);

        private bool HasActiveFilters => Tags?.Any(t => !string.IsNullOrWhiteSpace(t)) == true || !string.IsNullOrWhiteSpace(_searchTerm);

        private string ResultSummary =>
            _result.Photos.Count == 1 ? "1 photograph" : $"{_result.Photos.Count} photographs";

        private PhotoModel? CurrentPhoto =>
            _lightboxIndex is int i && i >= 0 && i < _result.Photos.Count ? _result.Photos[i] : null;

        private IEnumerable<PhotoModel> Neighbours
        {
            get
            {
                if (_lightboxIndex is not int i || _result.Photos.Count < 2)
                {
                    yield break;
                }

                var count = _result.Photos.Count;
                yield return _result.Photos[(i + 1) % count];
                if (count > 2)
                {
                    yield return _result.Photos[(i - 1 + count) % count];
                }
            }
        }

        protected override async Task OnInitializedAsync()
        {
            _gallery = await PhotoService.GetGalleryAsync();
        }

        protected override void OnParametersSet()
        {
            // Runs on first load and whenever the ?tag= query changes.
            ApplyFilters();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_focusLightbox && CurrentPhoto != null)
            {
                _focusLightbox = false;
                try
                {
                    // Focus the dialog so the arrow keys and Escape work at once.
                    await _lightbox.FocusAsync();
                }
                catch (JSException)
                {
                }
            }
        }

        private void ApplyFilters()
        {
            _result = _gallery?.Filter(Tags, _searchTerm) ?? PhotoFilterResult.Empty;
            _visibleCount = PageSize;
            _lightboxIndex = null;
        }

        private void ToggleTag(string tag)
        {
            var selected = _result.Tags.Where(t => t.Selected).Select(t => t.Name).ToList();
            if (selected.RemoveAll(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)) == 0)
            {
                selected.Add(tag);
            }

            NavigateToTags(selected);
        }

        private void ShowOnlyTag(string tag) => NavigateToTags([tag]);

        private void ClearFilters()
        {
            _searchTerm = string.Empty;

            if (Tags is { Length: > 0 })
            {
                NavigateToTags([]);
            }
            else
            {
                ApplyFilters();
            }
        }

        private void NavigateToTags(IReadOnlyCollection<string> tags)
        {
            var uri = Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
            {
                ["tag"] = tags.Count == 0 ? null : tags.ToArray(),
            });

            Navigation.NavigateTo(uri);
        }

        private void ShowMore() => _visibleCount += PageSize;

        private void OpenLightbox(int index)
        {
            _lightboxIndex = index;
            _focusLightbox = true;
        }

        private void CloseLightbox() => _lightboxIndex = null;

        private void NextPhoto() => Step(1);

        private void PreviousPhoto() => Step(-1);

        private void Step(int delta)
        {
            if (_lightboxIndex is int i && _result.Photos.Count > 0)
            {
                var count = _result.Photos.Count;
                _lightboxIndex = ((i + delta) % count + count) % count;
            }
        }

        private void OnLightboxKeyDown(KeyboardEventArgs e)
        {
            switch (e.Key)
            {
                case "Escape":
                    CloseLightbox();
                    break;
                case "ArrowRight":
                    NextPhoto();
                    break;
                case "ArrowLeft":
                    PreviousPhoto();
                    break;
            }
        }

        private static string MetaLine(PhotoModel photo)
        {
            var parts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(photo.Location))
            {
                parts.Add(photo.Location);
            }

            if (photo.DateTaken is DateOnly date)
            {
                parts.Add(date.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
            }

            return string.Join(" · ", parts);
        }
    }
}
