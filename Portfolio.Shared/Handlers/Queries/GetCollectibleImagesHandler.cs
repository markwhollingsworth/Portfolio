using MediatR;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Handlers.Queries
{
    public class GetCollectibleImagesHandler : IRequestHandler<GetCollectibleImagesQuery, IReadOnlyList<string>>
    {
        private readonly ICollectibleDataAccess _data;

        public GetCollectibleImagesHandler(ICollectibleDataAccess data) => _data = data;

        public Task<IReadOnlyList<string>> Handle(GetCollectibleImagesQuery request, CancellationToken cancellationToken) =>
            _data.GetImagesAsync(request.CollectibleId);
    }
}
