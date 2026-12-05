using MediatR;

namespace Portfolio.Shared.Requests.Queries
{
    public record GetCollectibleImagesQuery(int CollectibleId) : IRequest<IReadOnlyList<string>>;
}
