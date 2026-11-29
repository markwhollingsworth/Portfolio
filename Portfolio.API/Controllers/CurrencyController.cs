using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Repository;

namespace Portfolio.API.Controllers
{
    /// <summary>
    /// Provides endpoints for interacting with currency.
    /// </summary>
    [ApiController,
     Route($"{Strings.V1Lowercase}/{Strings.CurrencyLowercase}"),
     RequiredScope(RequiredScopesConfigurationKey = Strings.AzureAdScopes)]
    public class CurrencyController : ControllerBase
    {
        /// <summary>
        /// Field for storing the injected mediator dependency.
        /// </summary>
        private readonly ICurrencyDataAccess _currencyDataAccess;

        /// <summary>
        /// Constructor used to inject our mediator dependency.
        /// </summary>
        /// <param name="currencyDataAccess">Data access provided by the Shared project.</param>
        public CurrencyController(ICurrencyDataAccess currencyDataAccess)
        {
            _currencyDataAccess = currencyDataAccess;
        }

        /// <summary>
        /// Gets all currency.
        /// </summary>
        /// <returns></returns>
        [HttpGet, Route(Strings.EmptyString)]
        public async Task<IActionResult> GetCurrencyAsync()
        {
            return Ok(await _currencyDataAccess.GetAllCurrencyAsync());
        }

        /// <summary>
        /// Gets currency by Id.
        /// </summary>
        /// <param name="id">The Id of the currency.</param>
        /// <returns>Returns the details about the currency.</returns>
        [HttpGet, Route(Strings.IdOfTypeLong)]
        public async Task<IActionResult> GetCurrencyByIdAsync(long id)
        {
            return Ok(await _currencyDataAccess.GetCurrencyByIdAsync(id));
        }

        /// <summary>
        /// Saves currency to the database.
        /// </summary>
        /// <param name="request">The request object containing details about the currency to edit.</param>
        /// <returns>Returns the number of rows affected.</returns>
        [HttpPost, Route(Strings.AddLowercase)]
        public IActionResult AddCurrencyAsync()
        {
            return StatusCode(StatusCodes.Status501NotImplemented, "Currency creation is not supported by the Shared data layer.");
        }

        /// <summary>
        /// Updates existing currency.
        /// </summary>
        /// <param name="request">The request containing details about the changes to the curency.</param>
        /// <returns>Returns the number of rows affected.</returns>
        [HttpPut, Route(Strings.UpdateLowercase)]
        public IActionResult UpdateCurrencyAsync()
        {
            return StatusCode(StatusCodes.Status501NotImplemented, "Currency updates are not supported by the Shared data layer.");
        }
    }
}