using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Repository;
using Portfolio.Shared.Requests.Queries;
using System.ComponentModel.DataAnnotations;

namespace Portfolio.API.Controllers
{
    /// <summary>
    /// Provides endpoints for interacting with coins.
    /// </summary>
    [ApiController,
     Route($"{Strings.V1Lowercase}/{Strings.CoinLowercase}"),
     RequiredScope(RequiredScopesConfigurationKey = Strings.AzureAdScopes)]
    public class CoinController : ControllerBase
    {
        /// <summary>
        /// Field for storing the injected mediator dependency.
        /// </summary>
        private readonly ISender _mediator;

        /// <summary>
        /// Constructor used to inject our mediator dependency.
        /// </summary>
        /// <param name="mediator">The required mediator dependency used for the mediator behavioral design pattern.</param>
        public CoinController(ISender mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Gets a specific coin based off an id.
        /// </summary>
        /// <param name="id">The id of the coin.</param>
        /// <returns>Returns the details of a coin, if found.</returns>
        [HttpGet, Route(Strings.IdOfTypeLong)]
        public async Task<IActionResult> GetByIdAsync([Range(1, int.MaxValue)] int id)
        {
            return Ok(await _mediator.Send(new GetCollectibleByIdQuery(id, CollectibleType.Coin)));
        }

        /// <summary>
        /// Adds a new coin.
        /// </summary>
        /// <param name="request">The request containing details about the new coin.</param>
        /// <returns>Returns an integer value indicating the number of rows affected."/></returns>
        [HttpPost, Route(Strings.AddLowercase)]
        public IActionResult AddCoinAsync()
        {
            return StatusCode(StatusCodes.Status501NotImplemented, "Coin creation is not supported by the Shared data layer.");
        }

        /// <summary>
        /// Updates an existing coin.
        /// </summary>
        /// <param name="request">The request containing details about the coin to update.</param>
        /// <returns>Returns an integer value indicating the number of rows affected.</returns>
        [HttpPut, Route(Strings.UpdateLowercase)]
        public IActionResult UpdateCoin()
        {
            return StatusCode(StatusCodes.Status501NotImplemented, "Coin updates are not supported by the Shared data layer.");
        }
    }
}