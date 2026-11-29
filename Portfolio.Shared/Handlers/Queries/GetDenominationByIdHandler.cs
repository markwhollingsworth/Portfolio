using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetDenominationByIdHandler : IRequestHandler<GetDenominationByIdQuery, DenominationModel?>
    {
        private readonly IDenominationDataAccess _data;

        public GetDenominationByIdHandler(IDenominationDataAccess data) => _data = data;

        public async Task<DenominationModel?> Handle(GetDenominationByIdQuery request, CancellationToken cancellationToken)
        {
            return await _data.GetDenominationByIdAsync(request.Id);
        }
    }
}
