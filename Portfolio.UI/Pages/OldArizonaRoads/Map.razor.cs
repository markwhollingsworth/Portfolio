using Microsoft.AspNetCore.Components;
using Portfolio.Shared.Models;

namespace Portfolio.UI.Pages
{
    public partial class Map : ComponentBase, IDisposable
    {
        [Parameter]
        public int Id { get; set; }

        [Inject]
        public PersistentComponentState ApplicationState { get; set; } = default!;

        private MapModel? MapDetail { get; set; }

        /// <summary>False until the lookup finishes, so a map that doesn't exist isn't mistaken for one still loading.</summary>
        private bool _loaded;

        private PrerenderedData? _prerendered;

        protected override async Task OnInitializedAsync()
        {
            _prerendered = new PrerenderedData(ApplicationState);
            MapDetail = await _prerendered.LoadAsync($"map:{Id}", () => PortfolioService.GetMapByIdAsync(Id));
            _loaded = true;
        }

        /// <summary>What search engines show for a map: its title and source, then what this kind of map shows.</summary>
        public static string SeoDescription(MapModel map)
        {
            var source = string.IsNullOrWhiteSpace(map.Source) ? string.Empty : $" from {map.Source.Trim()}";
            return $"{MapModel.GetMapTitle(map)}, a historical {MapModel.GetStateName(map.State)} highway map{source}. {MapModel.GetMapDescription(map)}";
        }

        public void Dispose() => _prerendered?.Dispose();
    }
}
