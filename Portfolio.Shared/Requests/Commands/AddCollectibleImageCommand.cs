using MediatR;

namespace Portfolio.Shared.Requests.Commands
{
    public record AddCollectibleImageCommand(int CollectibleId, string Url) : IRequest<bool>;
}
