using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class SearchMapsHandler : IRequestHandler<SearchMapsQuery, IEnumerable<MapModel>?>
    {
        private readonly IMapDataAccess _data;

        public SearchMapsHandler(IMapDataAccess data) => _data = data;

        public async Task<IEnumerable<MapModel>?> Handle(SearchMapsQuery request, CancellationToken cancellationToken)
        {
            return await _data.SearchMapsAsync(request.SearchText);
        }
    }
}
