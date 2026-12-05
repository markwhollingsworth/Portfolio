using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Requests.Commands;

namespace Portfolio.Shared.Handlers.Commands
{
    public class DeleteCollectibleHandler : IRequestHandler<DeleteCollectibleCommand, bool>
    {
        private readonly ICollectibleDataAccess _data;

        public DeleteCollectibleHandler(ICollectibleDataAccess data) => _data = data;

        public Task<bool> Handle(DeleteCollectibleCommand request, CancellationToken cancellationToken) =>
            _data.DeleteAsync(request.CollectibleId);
    }
}
