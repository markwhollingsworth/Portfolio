using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Requests.Commands;

namespace Portfolio.Shared.Handlers.Commands
{
    public class UpdateCollectibleHandler : IRequestHandler<UpdateCollectibleCommand, bool>
    {
        private readonly ICollectibleDataAccess _data;

        public UpdateCollectibleHandler(ICollectibleDataAccess data) => _data = data;

        public Task<bool> Handle(UpdateCollectibleCommand request, CancellationToken cancellationToken) =>
            _data.UpdateCollectibleAsync(request.Request);
    }
}
