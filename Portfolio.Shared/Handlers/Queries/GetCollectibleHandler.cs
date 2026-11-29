using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetCollectibleHandler : IRequestHandler<GetCollectibleQuery, PaginatedResult<CollectibleModel>>
    {
        private readonly ICollectibleDataAccess _data;

        public GetCollectibleHandler(ICollectibleDataAccess data) => _data = data;

        public async Task<PaginatedResult<CollectibleModel>> Handle(GetCollectibleQuery request, CancellationToken cancellationToken)
        {
            return await _data.GetCollectiblesAsync(request);
        }
    }
}
