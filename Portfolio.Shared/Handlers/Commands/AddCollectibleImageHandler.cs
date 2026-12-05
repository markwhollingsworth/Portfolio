using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Requests.Commands;

namespace Portfolio.Shared.Handlers.Commands
{
    public class AddCollectibleImageHandler : IRequestHandler<AddCollectibleImageCommand, bool>
    {
        private readonly ICollectibleDataAccess _data;

        public AddCollectibleImageHandler(ICollectibleDataAccess data) => _data = data;

        public Task<bool> Handle(AddCollectibleImageCommand request, CancellationToken cancellationToken) =>
            _data.AddImageAsync(request.CollectibleId, request.Url);
    }
}
