using MediatR;
using Portfolio.Shared.Requests.Collectibles;

namespace Portfolio.Shared.Requests.Commands
{
    public record UpdateCollectibleCommand(UpdateCollectibleRequest Request) : IRequest<bool>;
}
