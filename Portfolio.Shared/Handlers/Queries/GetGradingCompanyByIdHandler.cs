using MediatR;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetGradingCompanyByIdHandler : IRequestHandler<GetGradingCompanyByIdQuery, GradingCompanyModel?>
    {
        private readonly IGradingCompanyDataAccess _data;

        public GetGradingCompanyByIdHandler(IGradingCompanyDataAccess data) => _data = data;

        public async Task<GradingCompanyModel?> Handle(GetGradingCompanyByIdQuery request, CancellationToken cancellationToken)
        {
            return await _data.GetGradingCompanyByIdAsync(request.Id);
        }
    }
}
