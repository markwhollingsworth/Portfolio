using Microsoft.AspNetCore.Components;
using Portfolio.Shared.Models;

namespace Portfolio.UI.Pages
{
    public partial class Map : ComponentBase
    {
        [Parameter]
        public int Id { get; set; }

        private MapModel? MapDetail { get; set; }

        /// <summary>False until the lookup finishes, so a map that doesn't exist isn't mistaken for one still loading.</summary>
        private bool _loaded;

        protected override async Task OnInitializedAsync()
        {
            MapDetail = await PortfolioService.GetMapByIdAsync(Id);
            _loaded = true;
        }
    }
}
