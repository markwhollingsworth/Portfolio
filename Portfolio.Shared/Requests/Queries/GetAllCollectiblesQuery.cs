using MediatR;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Requests.Queries
{
    /// <summary>
    /// Query to get all collectibles without pagination
    /// </summary>
    public record GetAllCollectiblesQuery : IRequest<IEnumerable<CollectibleModel>>;
}