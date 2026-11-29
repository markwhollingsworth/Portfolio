using MediatR;
using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.Requests.Queries
{
    public class GetGradingCompanyByIdQuery : IRequest<GradingCompanyModel?>
    {
        public int Id { get; set; }

        public GetGradingCompanyByIdQuery(int id) => Id = id;

        public record GetGradingCompanyById(int Id) : IRequest<GradingCompanyModel?>;
    }
}
