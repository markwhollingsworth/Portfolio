using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Portfolio.UI.Pages
{
    public partial class About : ComponentBase
    {
        [Inject]
        public IJSRuntime JSRuntime { get; set; } = default!;

        private bool _pluginsInitialized = false;
        private string? _resumeUrl;
        private bool _isDownloading = false;

        protected override void OnInitialized()
        {
            _resumeUrl = Configuration.GetValue<string>("ResumeUrl");
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && !_pluginsInitialized)
            {
                try
                {
                    await Task.Delay(150);
                    await JSRuntime.InvokeVoidAsync("interop.initializeAboutPagePlugins");
                    _pluginsInitialized = true;
                }
                catch (Exception ex)
                {
                    //Console.WriteLine($"Error initializing About page plugins: {ex.Message}");
                }
            }
        }

        private async Task DownloadResume()
        {
            if (string.IsNullOrEmpty(_resumeUrl)) return;

            try
            {
                _isDownloading = true;
                StateHasChanged();

                await JSRuntime.InvokeVoidAsync("downloadFile", _resumeUrl, "Mark_Hollingsworth_Resume.pdf");
            }
            catch (Exception ex)
            {
                //Console.WriteLine($"Error downloading resume: {ex.Message}");
            }
            finally
            {
                _isDownloading = false;
                StateHasChanged();
            }
        }

        private string CalculateDuration(DateTime startDate, DateTime? endDate = null)
        {
            var end = endDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var start = startDate;

            if (end < start)
            {
                return "(0 months)";
            }

            int years = end.Year - start.Year;
            int months = end.Month - start.Month;

            // Adjust if months is negative
            if (months < 0)
            {
                years--;
                months += 12;
            }

            if (years == 0 && months == 0)
            {
                return "(Less than 1 month)";
            }
            else if (years == 0)
            {
                return $"({months} {(months == 1 ? "month" : "months")})";
            }
            else if (months == 0)
            {
                return $"({years} {(years == 1 ? "Year" : "Years")})";
            }
            else
            {
                return $"({years} {(years == 1 ? "Year" : "Years")} {months} {(months == 1 ? "month" : "months")})";
            }
        }
    }
}