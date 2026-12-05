using MediatR;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetGradingCompaniesHandler : IRequestHandler<GetGradingCompaniesQuery, IEnumerable<GradingCompanyModel>?>
    {
        private readonly IGradingCompanyDataAccess _data;

        public GetGradingCompaniesHandler(IGradingCompanyDataAccess data) => _data = data;

        public async Task<IEnumerable<GradingCompanyModel>?> Handle(GetGradingCompaniesQuery request, CancellationToken cancellationToken)
        {
            return await _data.GetGradingCompaniesAsync();
        }
    }
}
