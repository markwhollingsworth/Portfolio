using MediatR;

namespace Portfolio.Shared.Requests.Commands
{
    public record DeleteCollectibleCommand(int CollectibleId) : IRequest<bool>;
}
