using System.ComponentModel.DataAnnotations;
using MediatR;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Requests.Queries
{
    /// <summary>
    /// Searches maps by year, month name or map type.
    /// </summary>
    public class SearchMapsQuery : IRequest<IEnumerable<MapModel>?>
    {
        [MaxLength(100)]
        public string SearchText { get; set; }

        public SearchMapsQuery(string? searchText) => SearchText = searchText ?? string.Empty;
    }
}
