using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using Portfolio.Shared.Repository;
using Portfolio.Shared.Requests.Queries;
using System.ComponentModel.DataAnnotations;

namespace Portfolio.API.Controllers
{
    /// <summary>
    /// The Map controller provides endpoints for interacting with maps.
    /// </summary>
    [ApiController, 
     Route($"{Strings.V1Lowercase}/{Strings.MapsLowercase}"), 
     RequiredScope(RequiredScopesConfigurationKey = Strings.AzureAdScopes)]
    public class MapController : ControllerBase
    {
        /// <summary>
        /// Field for storing the injected mediator dependency.
        /// </summary>
        private readonly ISender _mediator;

        /// <summary>
        /// Constructor used to inject our mediator dependency.
        /// </summary>
        /// <param name="mediator">The required mediator dependency used for the mediator behavioral design pattern.</param>
        public MapController(ISender mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Gets all maps.
        /// </summary>
        /// <returns>Returns a collection of maps.</returns>
        [HttpGet, Route(Strings.AllLowercase)]
        public async Task<IActionResult> GetMapsAsync()
        {
            return Ok(await _mediator.Send(new GetMapsQuery()));
        }

        /// <summary>
        /// Gets a map by id.
        /// </summary>
        /// <param name="id">The id of the map.</param>
        /// <returns>If a map is found for the corresponding Id, returns a map; else, returns null.</returns>
        [HttpGet, Route(Strings.IdOfTypeLong)]
        public async Task<IActionResult> GetMapByIdAsync([Range(1, int.MaxValue)] int id)
        {
            return Ok(await _mediator.Send(new GetMapByIdQuery(id)));
        }

        /// <summary>
        /// Searches maps by year, month name or map type, case-insensitively.
        /// For example, "195" returns every 1950s map and "interstate" returns the interstate system maps.
        /// </summary>
        /// <param name="text">The text to search for.</param>
        /// <returns>Returns the matching maps, oldest first.</returns>
        [HttpGet, Route(Strings.SearchLowercase)]
        public async Task<IActionResult> SearchMapsAsync([FromQuery, Required, MaxLength(100)] string text)
        {
            return Ok(await _mediator.Send(new SearchMapsQuery(text)));
        }
    }
}