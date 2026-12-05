using Microsoft.JSInterop;

namespace Portfolio.UI
{
    public static class PageScroll
    {
        /// <summary>
        /// Scrolls the window to the top, for paged lists that change page without navigating.
        /// A JS failure is swallowed: it must not end the Blazor circuit.
        /// </summary>
        public static async Task ToTopAsync(IJSRuntime js)
        {
            try
            {
                await js.InvokeVoidAsync("scrollTo", 0, 0);
            }
            catch (JSException)
            {
            }
        }
    }
}
