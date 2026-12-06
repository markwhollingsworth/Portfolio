using MediatR;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.Shared.Requests.Queries
{
    public record GetCollectibleForEditQuery(int CollectibleId) : IRequest<UpdateCollectibleRequest?>;
}
