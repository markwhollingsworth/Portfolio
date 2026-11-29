using MediatR;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Requests.Queries
{
    public class GetMapByIdQuery : IRequest<MapModel>
    {
        public int Id { get; set; }

        public GetMapByIdQuery(int id) => Id = id;

        public record GetMapById(int Id) : IRequest<MapModel>;
    }
}
