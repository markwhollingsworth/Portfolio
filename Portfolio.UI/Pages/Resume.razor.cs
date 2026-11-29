using Microsoft.AspNetCore.Components;

namespace Portfolio.UI.Pages
{
    public partial class Resume
    {
        public MarkupString ResumeHtml { get; set; }
        private bool IsLoading { get; set; } = true; // start as loading

        protected override void OnInitialized()
        {
            // Just set initial state - don't do async work here
            IsLoading = true;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                try
                {
                    ResumeHtml = await PortfolioService.ConvertDocumentToHtmlAsync("ResumeUrl");
                }
                catch (Exception ex)
                {
                    //Console.WriteLine($"Error loading resume: {ex.Message}");
                    ResumeHtml = new MarkupString("<p class='alert alert-danger'>Failed to load resume. Please try again later.</p>");
                }
                finally
                {
                    IsLoading = false;
                    StateHasChanged(); // Important: Tell Blazor to re-render
                }
            }
        }
    }
}
