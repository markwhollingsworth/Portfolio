using System.Text.RegularExpressions;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;

namespace Portfolio.Shared.Helpers
{
    /// <summary>
    /// One line of a pasted inventory list, read into the fields of a coin.
    /// Lookups that could not be matched are null, so the caller can show them as blank in a preview.
    /// </summary>
    public record ParsedInventoryLine(
        int LineNumber,
        string Text,
        int Quantity,
        string Description,
        string Year,
        int? MintId,
        int? DenominationId,
        int? GradingCompanyId,
        string? Grade,
        string? Error)
    {
        public bool IsValid => Error == null;
    }

    /// <summary>
    /// Reads lines like "2 - 2024-S Morgan Dollar w/packaging/coa" or "1 - 1922-P Peace Dollar NGC MS64":
    /// a quantity, a dash, then a description that usually starts with the year and mint.
    /// </summary>
    public static partial class InventoryLineParser
    {
        [GeneratedRegex(@"^\s*(?<qty>\d+)\s*-\s+(?<desc>.+?)\s*$")]
        private static partial Regex LinePattern();

        // A year or year range, then an optional mint mark: 2024-S, 2014(S), 1985Mo, 2010-P+D, 2022 P+D, 2004-2006.
        [GeneratedRegex(@"\b(?<year>1[6-9]\d{2}|20\d{2})(?:-(?<end>1[6-9]\d{2}|20\d{2}))?(?:(?:-|\(|\s)?(?<mint>P\+D|CC|Mo|[PDSWO])\)?(?![A-Za-z]))?")]
        private static partial Regex YearPattern();

        // A Sheldon grade with optional designations: MS64, MS 69, G04, PF70 DCAM, MS65 RD, MS66 5FS, PF69 Star, MS63PL.
        [GeneratedRegex(@"\b(?<grade>(?:MS|PF|PR|AU|XF|EF|VF|VG|AG|G|F)\s?\d{1,2}\+?(?:FBL|FB|PL|DMPL|DCAM|CAM|RD|RB|BN)?)(?:\s+(?<designation>RD|RB|BN|FBL|FB|5FS|6FS|FS|PL|DMPL|DCAM|CAM|Cameo|Star)(?![A-Za-z0-9]))?(?![A-Za-z0-9])")]
        private static partial Regex GradePattern();

        [GeneratedRegex(@"\bXF\b")]
        private static partial Regex BareXfPattern();

        [GeneratedRegex(@"[A-Za-z]+")]
        private static partial Regex WordPattern();

        /// <summary>Grading services listed before stickering services, so "NGC ... CAC" reads as NGC.</summary>
        private static readonly string[] StickerServices = ["CAC"];

        public static IReadOnlyList<ParsedInventoryLine> Parse(
            string? text,
            IEnumerable<MintModel>? mints,
            IEnumerable<DenominationModel>? denominations,
            IEnumerable<GradingCompanyModel>? gradingCompanies)
        {
            var mintIds = (mints ?? [])
                .Where(m => !string.IsNullOrWhiteSpace(m.Abbreviation))
                .GroupBy(m => m.Abbreviation!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            var denominationIds = (denominations ?? []).Select(d => d.Id).ToHashSet();
            var graders = (gradingCompanies ?? [])
                .Where(g => !string.IsNullOrWhiteSpace(g.Abbreviation))
                .ToList();

            var results = new List<ParsedInventoryLine>();
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                var match = LinePattern().Match(line);
                if (!match.Success)
                {
                    results.Add(new(i + 1, line, 0, line, string.Empty, null, null, null, null, "Expected \"quantity - description\", for example \"2 - 2024-S Morgan Dollar\"."));
                    continue;
                }

                if (!int.TryParse(match.Groups["qty"].Value, out var quantity))
                    quantity = 0;
                var description = match.Groups["desc"].Value;

                if (quantity < 1)
                {
                    results.Add(new(i + 1, line, quantity, description, string.Empty, null, null, null, null, "Quantity must be at least 1."));
                    continue;
                }

                if (description.Length > 1000)
                {
                    results.Add(new(i + 1, line, quantity, description, string.Empty, null, null, null, null, "Description is longer than 1000 characters."));
                    continue;
                }

                var (year, mint) = ReadYearAndMint(description);
                int? mintId = mint != null && mintIds.TryGetValue(mint, out var id) ? id : null;

                var denomination = ReadDenomination(description);
                int? denominationId = denomination != null && denominationIds.Contains((int)denomination) ? (int)denomination : null;

                results.Add(new(i + 1, line, quantity, description, year, mintId, denominationId,
                    ReadGradingCompany(description, graders), ReadGrade(description), null));
            }

            return results;
        }

        private static (string Year, string? Mint) ReadYearAndMint(string description)
        {
            var match = YearPattern().Match(description);
            if (!match.Success)
                return (string.Empty, null);

            var year = match.Groups["end"].Success
                ? $"{match.Groups["year"].Value}-{match.Groups["end"].Value}"
                : match.Groups["year"].Value;

            var mint = match.Groups["mint"].Success ? match.Groups["mint"].Value : null;

            // "P+D" names two mints, so the coin has no single mint.
            return (year, mint == "P+D" ? null : mint);
        }

        /// <summary>
        /// Picks a denomination from words in the description. Sets, gold and platinum coins,
        /// medals and bullion are left blank: their face value isn't one of the standard denominations.
        /// </summary>
        public static CoinDenomination? ReadDenomination(string description)
        {
            var d = description.ToLowerInvariant();

            if (Has(d, "set") || Has(d, "medallion") || Has(d, "medal") || Has(d, "bar") || Has(d, "bucks") || Has(d, "onza") || Has(d, "trade unit"))
                return null;
            if (Has(d, "3 cent") || Has(d, "three cent"))
                return CoinDenomination.ThreeCent;
            if (Has(d, "2 cent") || Has(d, "two cent"))
                return CoinDenomination.TwoCent;
            if (Has(d, "20 cent") || Has(d, "twenty cent"))
                return CoinDenomination.TwentyCent;
            if (Has(d, "half dollar") || Has(d, "kennedy"))
                return CoinDenomination.HalfDollar;
            if (Has(d, "quarter") || Has(d, "atb"))
                return CoinDenomination.Quarter;
            if (Has(d, "dime"))
                return CoinDenomination.Dime;
            if (Has(d, "penny") || Has(d, "cent") || Has(d, "copper nickel"))
                return CoinDenomination.Cent;
            if (Has(d, "nickel"))
                return CoinDenomination.Nickel;
            if (Has(d, "gold") || Has(d, "platinum") || d.Contains('$'))
                return null;
            if (Has(d, "dollar") || Has(d, "dollars") || Has(d, "morgan") || Has(d, "peace") || Has(d, "ike") || Has(d, "sba") || Has(d, "sacagawea") || d.Contains("eagle") || d.Contains("eage"))
                return CoinDenomination.Dollar;

            return null;
        }

        private static bool Has(string text, string phrase) =>
            Regex.IsMatch(text, $@"\b{Regex.Escape(phrase)}\b");

        private static int? ReadGradingCompany(string description, List<GradingCompanyModel> graders)
        {
            var words = WordPattern().Matches(description).Select(m => m.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var found = graders.Where(g => words.Contains(g.Abbreviation.Trim())).ToList();

            var grader = found.FirstOrDefault(g => !StickerServices.Contains(g.Abbreviation.Trim(), StringComparer.OrdinalIgnoreCase))
                ?? found.FirstOrDefault();

            return grader?.Id;
        }

        private static string? ReadGrade(string description)
        {
            var match = GradePattern().Match(description);
            if (match.Success)
            {
                var grade = match.Groups["grade"].Value.Replace(" ", string.Empty);
                return match.Groups["designation"].Success ? $"{grade} {match.Groups["designation"].Value}" : grade;
            }

            return BareXfPattern().IsMatch(description) ? "XF" : null;
        }
    }
}
