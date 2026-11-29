using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    /// <summary>
    /// Handler for retrieving all collectibles
    /// </summary>
    public class GetAllCollectiblesHandler : IRequestHandler<GetAllCollectiblesQuery, IEnumerable<CollectibleModel>>
    {
        private readonly ICollectibleDataAccess _collectibleDataAccess;

        public GetAllCollectiblesHandler(ICollectibleDataAccess collectibleDataAccess)
        {
            _collectibleDataAccess = collectibleDataAccess;
        }

        public async Task<IEnumerable<CollectibleModel>> Handle(GetAllCollectiblesQuery request, CancellationToken cancellationToken)
        {
            return await _collectibleDataAccess.GetAllCollectiblesAsync();
        }
    }
}