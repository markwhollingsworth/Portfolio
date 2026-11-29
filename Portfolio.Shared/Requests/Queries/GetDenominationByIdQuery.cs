using MediatR;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Requests.Queries
{
    public class GetDenominationByIdQuery : IRequest<DenominationModel?>
    {
        public int Id { get; set; }

        public GetDenominationByIdQuery(int id) => Id = id;

        public record GetDenominationById(int Id) : IRequest<DenominationModel?>;
    }
}
