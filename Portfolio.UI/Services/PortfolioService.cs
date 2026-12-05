using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Components;
using OpenXmlPowerTools;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Handlers.Commands;
using Portfolio.Shared.Handlers.Queries;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Commands;
using Portfolio.Shared.Requests.Queries;
using System.Xml.Linq;

namespace Portfolio.UI.Services
{
    public class PortfolioService : IPortfolioService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ICollectibleDataAccess _collectibleDataAccess;
        private readonly IDenominationDataAccess _denominationDataAccess;
        private readonly IMapDataAccess _mapDataAccess;
        private readonly IMintDataAccess _mintDataAccess;
        private readonly IGradingCompanyDataAccess _gradingCompanyDataAccess;

        public PortfolioService(HttpClient httpClient, IConfiguration configuration, ICollectibleDataAccess collectibleDataAccess,
            IDenominationDataAccess denominationDataAccess, IMapDataAccess mapDataAccess, IMintDataAccess mintDataAccess, IGradingCompanyDataAccess gradingCompanyDataAccess)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _collectibleDataAccess = collectibleDataAccess;
            _denominationDataAccess = denominationDataAccess;
            _mapDataAccess = mapDataAccess;
            _mintDataAccess = mintDataAccess;
            _gradingCompanyDataAccess = gradingCompanyDataAccess;
        }

        public async Task<int> AddCollectibleAsync(AddCollectibleRequest request)
        {
            var handler = new AddCollectibleHandler(_collectibleDataAccess);
            var command = new AddCollectibleCommand(request);
            var rowsAffected = await handler.Handle(command, new CancellationToken());
            return rowsAffected;
        }

        public Task<bool> AddCollectibleImageAsync(int collectibleId, string url) =>
            new AddCollectibleImageHandler(_collectibleDataAccess).Handle(new AddCollectibleImageCommand(collectibleId, url), CancellationToken.None);

        public Task<IReadOnlyList<string>> GetCollectibleImagesAsync(int collectibleId) =>
            new GetCollectibleImagesHandler(_collectibleDataAccess).Handle(new GetCollectibleImagesQuery(collectibleId), CancellationToken.None);

        public Task<bool> DeleteCollectibleAsync(int collectibleId) =>
            new DeleteCollectibleHandler(_collectibleDataAccess).Handle(new DeleteCollectibleCommand(collectibleId), CancellationToken.None);

        public async Task<MarkupString> ConvertDocumentToHtmlAsync(string key)
        {
            XElement? html = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(key))
                {
                    byte[] fileContents;
                    var documentUrl = _configuration.GetValue<string>(key);
                    HttpRequestMessage request = new(HttpMethod.Get, documentUrl);
                    var response = await _httpClient.SendAsync(request);
                    fileContents = await response.Content.ReadAsByteArrayAsync();

                    using MemoryStream memoryStream = new();
                    await memoryStream.WriteAsync(fileContents, 0, fileContents.Length);
                    using var doc = WordprocessingDocument.Open(memoryStream, true);
                    HtmlConverterSettings settings = new();
                    html = HtmlConverter.ConvertToHtml(doc, settings);
                }
            }
            catch (Exception)
            {
            }

            return html != null ? (MarkupString)html.ToString() : (MarkupString)"Failed to load resume.  Please try again later.";
        }

        public async Task<IEnumerable<CollectibleModel>?> GetAllCollectiblesAsync()
        {
            var handler = new GetAllCollectiblesHandler(_collectibleDataAccess);
            var request = new GetAllCollectiblesQuery();
            var collectibles = await handler.Handle(request, new CancellationToken());
            return collectibles;
        }

        public async Task<CollectibleModel?> GetCollectibleByIdAsync(int id, CollectibleType collectibleType)
        {
            var handler = new GetCollectibleByIdHandler(_collectibleDataAccess);
            var request = new GetCollectibleByIdQuery(id, collectibleType);
            var collectible = await handler.Handle(request, new CancellationToken());
            return collectible;
        }

        public async Task<PaginatedResult<CollectibleModel>?> GetCollectiblesAsync(SearchCriteria searchCriteria)
        {
            var handler = new GetCollectibleHandler(_collectibleDataAccess);
            var request = new GetCollectibleQuery(searchCriteria);
            var collectibles = await handler.Handle(request, new CancellationToken());
            return collectibles;
        }

        public async Task<IEnumerable<CollectibleModel>?> GetCollectiblesAsync()
        {
            var handler = new GetAllCollectiblesHandler(_collectibleDataAccess);
            var request = new GetAllCollectiblesQuery();
            var collectibles = await handler.Handle(request, new CancellationToken());
            return collectibles;
        }

        public async Task<DenominationModel?> GetDenominationByIdAsync(int id)
        {
            var handler = new GetDenominationByIdHandler(_denominationDataAccess);
            var request = new GetDenominationByIdQuery(id);
            var denomination = await handler.Handle(request, new CancellationToken());
            return denomination;
        }

        public async Task<IEnumerable<DenominationModel>?> GetDenominationsAsync()
        {
            var handler = new GetDenominationsHandler(_denominationDataAccess);
            var request = new GetDenominationsQuery();
            var denominations = await handler.Handle(request, new CancellationToken());
            return denominations;
        }

        public async Task<IEnumerable<MapModel>?> SearchMapsAsync(string? searchText)
        {
            var handler = new SearchMapsHandler(_mapDataAccess);
            var maps = await handler.Handle(new SearchMapsQuery(searchText), new CancellationToken());
            return maps;
        }

        public async Task<GradingCompanyModel?> GetGradingCompanyByIdAsync(int id)
        {
            var handler = new GetGradingCompanyByIdHandler(_gradingCompanyDataAccess);
            var request = new GetGradingCompanyByIdQuery(id);
            var gradingCompany = await handler.Handle(request, new CancellationToken());
            return gradingCompany;
        }

        public async Task<IEnumerable<GradingCompanyModel>?> GetGradingCompaniesAsync()
        {
            var handler = new GetGradingCompaniesHandler(_gradingCompanyDataAccess);
            return await handler.Handle(new GetGradingCompaniesQuery(), new CancellationToken());
        }

        public async Task<MapModel?> GetMapByIdAsync(int id)
        {
            var handler = new GetMapByIdHandler(_mapDataAccess);
            var map = await handler.Handle(new GetMapByIdQuery(id), new CancellationToken());
            return map;
        }

        public async Task<IEnumerable<MapModel>?> GetMapsAsync()
        {
            var handler = new GetMapsHandler(_mapDataAccess);
            var maps = await handler.Handle(new GetMapsQuery(), new CancellationToken());
            return maps;
        }

        public async Task<MintModel?> GetMintByIdAsync(int id)
        {
            var handler = new GetMintByIdHandler(_mintDataAccess);
            var mint = await handler.Handle(new GetMintByIdQuery(id), new CancellationToken());
            return mint;
        }

        public async Task<IEnumerable<MintModel>?> GetMintsAsync()
        {
            var handler = new GetMintsHandler(_mintDataAccess);
            var mints = await handler.Handle(new GetMintsQuery(), new CancellationToken());
            return mints;
        }
    }
}
