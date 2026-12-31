using Jellyfin.Plugin.MyAnimeList.Configuration;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers
{
    internal class SearchService
    {
        private static readonly Regex NormalizeRegex = new Regex("[:.!]", RegexOptions.Compiled);

        public static async Task<(long?, int, bool)> SearchForBestAnimeID(ILogger _log, string searchTerm, bool isMovie, bool specialEpisode, PluginConfiguration config, CancellationToken cancellationToken)
        {
            bool enableDebug = config.EnableDebug;

            NameBuilder.ExtractTitleAndYear(searchTerm, out string searchTitle, out string year, specialEpisode);

            string Normalize(string input)
            {
                if (string.IsNullOrWhiteSpace(input))
                    return string.Empty;

                return NormalizeRegex.Replace(input, string.Empty).Trim().ToLowerInvariant();
            }

            string normalizedSearch = Normalize(searchTitle);

            if (enableDebug) _log.LogInformation("Normalized Search using name: {Name}", normalizedSearch);

            int.TryParse(year, out int parsedYear);

            var searchResults = await TenraiAPI.SearchAnimeAsync(searchTitle, isMovie, parsedYear, cancellationToken).ConfigureAwait(false);

            if (enableDebug) _log.LogInformation("Found {Count} search results", searchResults.Count);

            long? bestMalId = null;
            int bestSimilarity = -1;
            bool isNSFW = false;

            foreach (var anime in searchResults.OrderBy(m => m.MalId))
            {
                foreach (var titleObj in anime.Titles)
                {
                    string rawTitle = titleObj.Title;

                    if (string.IsNullOrWhiteSpace(rawTitle))
                        continue;

                    string cleanTitle = rawTitle;

                    if (rawTitle.Contains('('))
                    {
                        NameBuilder.ExtractTitleAndYear(rawTitle, out cleanTitle, out _);

                        if (string.IsNullOrWhiteSpace(cleanTitle))
                            continue;
                    }

                    int similarity = FuzzierSharp.Fuzz.Ratio(Normalize(cleanTitle), normalizedSearch);

                    if (enableDebug && similarity > 50) _log.LogInformation("{Title} has similarity {Similarity}", cleanTitle, similarity);

                    if (similarity == 100)
                        return (anime.MalId, similarity, anime.NSFW);

                    if (similarity >= 88 && similarity > bestSimilarity)
                    {
                        bestSimilarity = similarity;
                        bestMalId = anime.MalId;
                        isNSFW = anime.NSFW;
                    }
                }
            }

            if (bestMalId.HasValue)
                return (bestMalId, bestSimilarity, isNSFW);

            if (!config.EnableBestAttempt)
                return (null, 0, false);

            if (!isMovie)
            {
                var firstFallback = searchResults.OrderBy(m => m.MalId).FirstOrDefault(a => a.Titles.Any(t => t.Title.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase)));

                if (firstFallback != null)
                    return (firstFallback.MalId, 50, firstFallback.NSFW);
            }

            return searchResults.Count > 0 ? (searchResults[0].MalId, 50, searchResults[0].NSFW) : (null, 0, false);
        }

        public static async Task<(long?, int, bool)> SearchForBestMangaID(ILogger _log, string searchTerm, bool specialEpisode, PluginConfiguration config, CancellationToken cancellationToken)
        {
            bool enableDebug = config.EnableDebug;

            NameBuilder.ExtractTitleAndYear(searchTerm, out string searchTitle, out string year, specialEpisode);

            string Normalize(string input)
            {
                if (input == null)
                {
                    _log.LogWarning(
                        "MyAnimeList: Cannot normalize null input. " +
                        "SearchTerm='{SearchTerm}', SearchTitle='{SearchTitle}', " +
                        "SpecialEpisode={SpecialEpisode}",
                        searchTerm,
                        searchTitle,
                        specialEpisode);

                    return string.Empty;
                }

                return NormalizeRegex.Replace(input, string.Empty).Trim().ToLowerInvariant();
            }

            string normalizedSearch = Normalize(searchTitle);

            if (enableDebug) _log.LogInformation("Normalized manga search using name: {name}", normalizedSearch);

            bool hasParsedYear = int.TryParse(year, out int parsedYear);
            var searchResults = (await TenraiAPI.SearchMangaAsync(searchTitle, cancellationToken).ConfigureAwait(false)).ToList();

            if (enableDebug) _log.LogInformation($"Found {searchResults.Count} manga search results");

            long? bestMalId = null;
            int bestSimilarity = -1;
            bool isNSFW = false;

            var orderedSearchResults = searchResults.OrderBy(m => m.MalId).ToList();

            foreach (var manga in orderedSearchResults)
            {
                int? mangaYear = manga.Published?.From?.Year;

                if (hasParsedYear && mangaYear.HasValue && Math.Abs(mangaYear.Value - parsedYear) > 1)
                    continue;

                var malId = manga.MalId;

                foreach (var titleObj in manga.Titles)
                {
                    var rawTitle = titleObj.Title;
                    if (string.IsNullOrWhiteSpace(rawTitle))
                        continue;

                    string cleanTitle;
                    if (rawTitle.Contains('('))
                    {
                        NameBuilder.ExtractTitleAndYear(rawTitle, out cleanTitle, out _);

                        if (string.IsNullOrWhiteSpace(cleanTitle)) continue;
                    }
                    else
                    {
                        cleanTitle = rawTitle;
                    }

                    int similarity = FuzzierSharp.Fuzz.Ratio(Normalize(cleanTitle), normalizedSearch);

                    if (enableDebug && similarity > 50) _log.LogInformation($"{cleanTitle} has similarity {similarity}");

                    if (similarity == 100)
                        return (malId, similarity, manga.NSFW);

                    if (similarity >= 90 && similarity > bestSimilarity)
                    {
                        bestSimilarity = similarity;
                        bestMalId = malId;
                        isNSFW = manga.NSFW;
                    }
                }
            }

            if (bestMalId.HasValue)
                return (bestMalId, bestSimilarity, isNSFW);

            if (!config.EnableBestAttempt) return (null, 0, false);

            var firstFallback = orderedSearchResults.FirstOrDefault(m => m.Titles.Any(t => t.Title.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase)));

            if (firstFallback != null) return (firstFallback.MalId, 50, firstFallback.NSFW);

            return searchResults.Count > 0 ? (searchResults[0].MalId, 50, searchResults[0].NSFW) : (null, 0, false);
        }
    }
}
