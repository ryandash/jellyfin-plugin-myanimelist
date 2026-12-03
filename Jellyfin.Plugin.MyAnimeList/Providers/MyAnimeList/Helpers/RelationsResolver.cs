using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers
{
    public class RelationsResolver
    {
        private static int GetTypePriority(string type) => type?.ToUpperInvariant() switch
        {
            "TV" => 0,
            "ONA" => 1,
            "TV SPECIAL" => 2,
            "MOVIE" => 3,
            "OVA" => 4,
            "SPECIAL" => 5,
            _ => int.MaxValue
        };

        private static bool IsPartTwoOrLater(string title)
        {
            var idx = title.IndexOf("part ", StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return false;

            idx += 5;

            while (idx < title.Length && title[idx] == ' ')
                idx++;

            int start = idx;
            while (idx < title.Length && char.IsDigit(title[idx]))
                idx++;

            if (start == idx)
                return false;

            return int.TryParse(title[start..idx], out var part) && part > 1;
        }


        private static bool IsOva(AnimeFullCacheDto anime) => string.Equals(anime?.Type, "OVA", StringComparison.OrdinalIgnoreCase);

        private static bool IsSeasonType(string type) =>
            type?.ToUpperInvariant() switch
            {
                "TV" => true,
                "ONA" => true,
                "TV SPECIAL" => true,
                "MOVIE" => true,
                _ => false
            };

        private static bool IsSpecialTitle(string title) => title.Contains("Special", StringComparison.OrdinalIgnoreCase) && !title.Contains("TV Special", StringComparison.OrdinalIgnoreCase);

        private static bool IsSpecial(AnimeFullCacheDto anime)
        {
            if (string.Equals(anime?.Type, "Special", StringComparison.OrdinalIgnoreCase))
                return true;

            return (anime?.Titles ?? []).Any(t => t.Title is not null && IsSpecialTitle(t.Title));
        }

        private static bool IsPart(AnimeFullCacheDto anime) => (anime?.Titles ?? []).Any(t => t.Title is not null && IsPartTwoOrLater(t.Title));

        private static bool IsSkippableIntermediate(AnimeFullCacheDto anime)
        {
            if (anime is null)
                return true;

            if (IsPart(anime) || IsSpecial(anime))
                return true;

            if (!IsSeasonType(anime.Type))
                return true;

            return anime.Episodes.GetValueOrDefault() == 1 && !string.Equals(anime.Type, "MOVIE", StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<List<long>> GetRelatedAnimeIdsAsync(long id, string relationType, CancellationToken cancellationToken)
        {
            var animeWithRelations = await JikanAPI.GetAnimeFullAsync(id, cancellationToken, true).ConfigureAwait(false);

            var relations = animeWithRelations?.Relations;
            if (relations is null || relations.Count == 0)
                return new List<long>(0);

            var result = new List<long>();

            foreach (var r in relations)
            {
                if (r?.Relation is null || !r.Relation.Equals(relationType, StringComparison.OrdinalIgnoreCase))
                    continue;

                var entries = r.Entry;
                if (entries is null)
                    continue;

                foreach (var e in entries)
                {
                    if (e > 0)
                        result.Add(e);
                }
            }

            return result;
        }

        private static async Task<List<AnimeFullCacheDto>> FindNextSeasonPathAsync(AnimeFullCacheDto current, HashSet<long> visited, CancellationToken cancellationToken)
        {
            if (current?.MalId is null)
                return null;

            long currentId = current.MalId.Value;
            if (!visited.Add(currentId))
                return null;

            var sequelIds = await GetRelatedAnimeIdsAsync(currentId, "Sequel", cancellationToken).ConfigureAwait(false);
            if (sequelIds.Count == 0)
                return null;

            List<AnimeFullCacheDto> bestPath = null;
            List<AnimeFullCacheDto> firstOvaPath = null;
            int bestPriority = int.MaxValue;

            foreach (var sequelId in sequelIds.Distinct())
            {
                if (visited.Contains(sequelId))
                    continue;

                var sequel = await JikanAPI.GetAnimeFullAsync(sequelId, cancellationToken).ConfigureAwait(false);
                if (sequel?.MalId is null || sequel.Type is null)
                    continue;

                List<AnimeFullCacheDto> candidatePath;

                if (IsOva(sequel))
                {
                    var laterPath = await FindNextSeasonPathAsync(sequel, [.. visited], cancellationToken).ConfigureAwait(false);

                    if (laterPath is not null && laterPath.Count > 0 && !IsOva(laterPath[^1]))
                    {
                        candidatePath = [sequel, .. laterPath];
                    }
                    else
                    {
                        candidatePath = [sequel];
                    }
                }
                else if (IsSkippableIntermediate(sequel))
                {
                    var laterPath = await FindNextSeasonPathAsync(sequel, [.. visited], cancellationToken).ConfigureAwait(false);
                    if (laterPath is null || laterPath.Count == 0)
                        continue;

                    candidatePath = [sequel, .. laterPath];
                }
                else
                {
                    candidatePath = [sequel];
                }

                var candidate = candidatePath[^1];
                if (IsOva(candidate))
                {
                    firstOvaPath ??= candidatePath;
                    continue;
                }

                int priority = GetTypePriority(candidate.Type);
                if (priority < bestPriority)
                {
                    bestPath = candidatePath;
                    bestPriority = priority;

                    if (priority == 0)
                        break;
                }
            }

            return bestPath ?? firstOvaPath;
        }

        private static async Task<AnimeFullCacheDto> FindNextSeasonAsync(AnimeFullCacheDto current, HashSet<long> visited, CancellationToken cancellationToken)
        {
            var path = await FindNextSeasonPathAsync(current, visited, cancellationToken).ConfigureAwait(false);

            return path?.LastOrDefault();
        }

        public static async Task<AnimeFullCacheDto> GetCurrentAnimeSeasonAsync(ILogger _log, long malId, int similarityConfidence, int seasonNumber, CancellationToken cancellationToken)
        {
            if (similarityConfidence < 90)
            {
                var visited = new HashSet<long>();

                while (visited.Add(malId))
                {
                    var prequelIds = await GetRelatedAnimeIdsAsync(malId, "Prequel", cancellationToken).ConfigureAwait(false);
                    var prequelId = prequelIds.FirstOrDefault();

                    if (prequelId == default)
                        break;

                    malId = prequelId;
                }
            }

            var anime = await JikanAPI.GetAnimeFullAsync(malId, cancellationToken).ConfigureAwait(false);

            if (anime?.MalId is null)
                return null;

            if (anime.Episodes == 1)
            {
                var next = await FindNextSeasonAsync(anime, new HashSet<long>(), cancellationToken).ConfigureAwait(false);

                if (next is not null)
                    anime = next;
            }

            int currentSeason = 1;

            while (currentSeason < seasonNumber)
            {
                var next = await FindNextSeasonAsync(anime, new HashSet<long>(), cancellationToken).ConfigureAwait(false);

                if (next is null)
                    break;

                anime = next;
                currentSeason++;
            }

            return anime;
        }

        public static async Task<(int episodeNumber, AnimeFullCacheDto anime)> GetSeasonEpisodeNumberAsync(ILogger _log, int episodeNumber, int seasonNumber, AnimeFullCacheDto anime, CancellationToken cancellationToken)
        {
            if (anime?.MalId is null)
                return (episodeNumber, anime);

            var isSpecialType =
                string.Equals(anime.Type, "Special", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(anime.Type, "TV Special", StringComparison.OrdinalIgnoreCase) ||
                IsOva(anime);

            if ((seasonNumber == 0 && isSpecialType) || (!anime.Episodes.HasValue && seasonNumber != 0))
            {
                return (episodeNumber, anime);
            }

            var relations = anime.Relations ?? (await JikanAPI.GetAnimeFullAsync(anime.MalId.Value, cancellationToken, true).ConfigureAwait(false))?.Relations ?? new List<RelatedEntryDto>();

            async Task<AnimeFullCacheDto> GetRelatedAnimeAsync(string relationType)
            {
                var relation = relations.FirstOrDefault(r => string.Equals(r?.Relation, relationType, StringComparison.OrdinalIgnoreCase));
                var relatedId = relation?.Entry?.FirstOrDefault();

                return relatedId.HasValue ? await JikanAPI.GetAnimeFullAsync(relatedId.Value, cancellationToken, true).ConfigureAwait(false) : null;
            }

            var visited = new HashSet<long>();
            while (anime.Episodes.HasValue && anime.Episodes.Value > 0 && episodeNumber > anime.Episodes.Value)
            {
                if (anime.MalId.HasValue && !visited.Add(anime.MalId.Value))
                    break;

                episodeNumber -= anime.Episodes.Value;

                var sequelIds = await GetRelatedAnimeIdsAsync(anime.MalId.Value, "Sequel", cancellationToken).ConfigureAwait(false);

                AnimeFullCacheDto sequelAnime = null;

                foreach (var sequelId in sequelIds)
                {
                    if (visited.Contains(sequelId))
                        continue;

                    sequelAnime = await JikanAPI.GetAnimeFullAsync(sequelId, cancellationToken).ConfigureAwait(false);
                    if (sequelAnime?.MalId is not null)
                        break;

                    sequelAnime = null;
                }

                if (sequelAnime is null)
                    break;

                if (!sequelAnime.Episodes.HasValue || sequelAnime.Episodes.Value <= 0)
                {
                    anime = sequelAnime;
                    break;
                }

                anime = sequelAnime;

                relations = anime.Relations ?? (await JikanAPI.GetAnimeFullAsync(anime.MalId.Value, cancellationToken, true).ConfigureAwait(false))?.Relations ?? new List<RelatedEntryDto>();
            }

            if (episodeNumber == 0)
            {
                var prequelAnime = await GetRelatedAnimeAsync("Prequel").ConfigureAwait(false);

                if (prequelAnime is not null && (!prequelAnime.Episodes.HasValue || prequelAnime.Episodes.Value > 0))
                {
                    anime = prequelAnime;

                    if (prequelAnime.Episodes.HasValue)
                        episodeNumber += prequelAnime.Episodes.Value;
                }

                return (episodeNumber, anime);
            }

            if (seasonNumber == 0)
            {
                var sideStories = relations.FirstOrDefault(r => string.Equals(r?.Relation, "Side Story", StringComparison.OrdinalIgnoreCase))?.Entry;

                if (sideStories is not null && episodeNumber > 0)
                {
                    var tempEpisodeNumber = episodeNumber;
                    foreach (var sideStory in sideStories)
                    {
                        var sideStoryAnime = await JikanAPI.GetAnimeFullAsync(sideStory, cancellationToken).ConfigureAwait(false);

                        var numEpisodes = sideStoryAnime?.Episodes;
                        if (!numEpisodes.HasValue || numEpisodes.Value <= 0)
                            break;

                        if (tempEpisodeNumber > numEpisodes.Value)
                        {
                            tempEpisodeNumber -= numEpisodes.Value;
                        }
                        else
                        {
                            return (tempEpisodeNumber, sideStoryAnime);
                        }
                    }
                }

                return (0, null);
            }

            return (episodeNumber, anime);
        }
    }
}
