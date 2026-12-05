using MediatR;
using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.Requests.Queries
{
    public class GetGradingCompaniesQuery : IRequest<IEnumerable<GradingCompanyModel>?>
    {
    }
}
