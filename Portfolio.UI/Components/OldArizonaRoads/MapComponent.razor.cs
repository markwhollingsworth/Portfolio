using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Portfolio.Shared.Extensions;
using Portfolio.Shared.Models;

namespace Portfolio.UI.Components
{
    public partial class MapComponent
    {
        [Parameter]
        public MapModel? Map { get; set; }

        [Inject]
        public IJSRuntime JS { get; set; } = default!;

        [Inject]
        public ILogger<MapComponent> Logger { get; set; } = default!;

        private bool _isMapLoaded = false;

        /// <summary>The page heading, e.g. "1970 Arizona Casa Grande And Vicinity Map".</summary>
        private string GetFullDescription() =>
            string.Join(' ', new[] { Map?.Month, Map?.Year, MapModel.GetStateName(Map?.State), Map?.Description }
                .Select(part => part?.Trim())
                .Where(part => !string.IsNullOrEmpty(part)))
            .ToTitleWords();

        /// <summary>
        /// Splits the long description into paragraphs at blank lines, so each one renders as its own &lt;p&gt;.
        /// </summary>
        private IEnumerable<string> GetDescriptionParagraphs() =>
            BlankLine().Split(Map?.LongDescription ?? string.Empty)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0);

        [GeneratedRegex(@"\r?\n\s*\r?\n")]
        private static partial Regex BlankLine();

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && !_isMapLoaded && Map != null && !string.IsNullOrWhiteSpace(Map.Url))
            {
                await LoadMapWithRetry();
            }
        }

        private async Task LoadMapWithRetry()
        {
            const int maxAttempts = 3;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                try
                {
                    // Progressive delay: 100ms, 300ms, 600ms
                    await Task.Delay(100 + (attempt * 200));

                    // Try to load the map
                    await JS.InvokeVoidAsync("interop.loadZoomify", Map!.Url);
                    _isMapLoaded = true;
                    Logger.LogInformation("Zoomify map loaded successfully on attempt {Attempt}", attempt + 1);
                    break;
                }
                catch (JSException jsEx)
                {
                    Logger.LogWarning("Attempt {Attempt} failed: {Message}", attempt + 1, jsEx.Message);

                    if (attempt == maxAttempts - 1)
                    {
                        Logger.LogError("Failed to load Zoomify map after {MaxAttempts} attempts", maxAttempts);
                        // Optionally show an error message to the user
                        StateHasChanged();
                    }
                }
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            // Reload map if the Map parameter changes after initial load
            if (_isMapLoaded && Map != null && !string.IsNullOrWhiteSpace(Map.Url))
            {
                _isMapLoaded = false;
            }
        }
    }
}