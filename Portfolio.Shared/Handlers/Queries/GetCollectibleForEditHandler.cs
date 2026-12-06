using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetCollectibleForEditHandler : IRequestHandler<GetCollectibleForEditQuery, UpdateCollectibleRequest?>
    {
        private readonly ICollectibleDataAccess _data;

        public GetCollectibleForEditHandler(ICollectibleDataAccess data) => _data = data;

        public Task<UpdateCollectibleRequest?> Handle(GetCollectibleForEditQuery request, CancellationToken cancellationToken) =>
            _data.GetForEditAsync(request.CollectibleId);
    }
}
