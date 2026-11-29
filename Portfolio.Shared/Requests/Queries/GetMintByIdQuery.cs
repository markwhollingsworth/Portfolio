using MediatR;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Requests.Queries
{
    public class GetMintByIdQuery : IRequest<MintModel>
    {
        public int Id { get; set; }

        public GetMintByIdQuery(int id) => Id = id;

        public record GetMintById(int Id) : IRequest<MintModel>;
    }
}
