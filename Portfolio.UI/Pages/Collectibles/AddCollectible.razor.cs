using Microsoft.JSInterop;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.UI.Pages
{
    public partial class AddCollectible
    {
        private AddCollectibleRequest AddCollectibleRequest { get; set; } = new();
        private bool IsLoadingComplete { get; set; } = false;
        private bool IsAddCollectibleSuccessful { get; set; } = false;
        private string AddCollectibleMessage { get; set; } = "Success!  Collectible was added to inventory.";

        private async Task<int> SaveCollectible()
        {
            return await PortfolioService.AddCollectibleAsync(AddCollectibleRequest);
        }

        protected override async Task OnInitializedAsync()
        {
            IsLoadingComplete = true;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var format = "mm-dd-yyyy";
                var minimumDate = DateTime.Today.AddYears(-100).ToShortDateString();
                var maximumDate = DateTime.Today.ToShortDateString();
                await JS.InvokeVoidAsync("interop.initDatepicker", new object[] { format, minimumDate, maximumDate });
            }
        }
    }
}
