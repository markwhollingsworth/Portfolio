using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetMintByIdHandler : IRequestHandler<GetMintByIdQuery, MintModel?>
    {
        private readonly IMintDataAccess _data;

        public GetMintByIdHandler(IMintDataAccess data) => _data = data;

        public async Task<MintModel?> Handle(GetMintByIdQuery request, CancellationToken cancellationToken)
        {
            return await _data.GetMintByIdAsync(request.Id);
        }
    }
}
