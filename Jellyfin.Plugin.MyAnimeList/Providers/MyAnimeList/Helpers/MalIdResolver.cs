using MediaBrowser.Controller.Providers;
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers
{
    public class MalIdResolver
    {
        public static long? TryGetDirectMalId(ItemLookupInfo info)
        {
            if (info is EpisodeInfo e && e.IndexNumber == 0)
                return null;

            string id = info switch
            {
                EpisodeInfo ep => ep.SeasonProviderIds.GetOrDefault(ProviderNames.MyAnimeList),
                _ => info.ProviderIds.GetOrDefault(ProviderNames.MyAnimeList)
            };

            return long.TryParse(id, out var value) ? value : null;
        }

        public static long? TryGetSeriesMalId(ItemLookupInfo info, out int? confidence)
        {
            confidence = null;

            if (info is SeasonInfo season &&
                long.TryParse(season.SeriesProviderIds.GetOrDefault(ProviderNames.MyAnimeList), out var seasonId))
            {
                confidence = 100;
                return seasonId;
            }

            if (info is EpisodeInfo episode &&
                long.TryParse(episode.SeriesProviderIds.GetOrDefault(ProviderNames.MyAnimeList), out var epId))
            {
                confidence = 100;
                return epId;
            }

            return null;
        }

        // Gets a MAL ID from a folder's name directly inside a "Specials" (or Season 00) folder.
        public static long? TryGetSpecialFolderMalId(ItemLookupInfo info)
        {
            if (info is not EpisodeInfo episode || episode.IndexNumber is null || episode.ParentIndexNumber != 0)
                return null;

            if (string.IsNullOrWhiteSpace(info.Path))
                return null;

            var specialFolder = Path.GetDirectoryName(info.Path);
            if (string.IsNullOrWhiteSpace(specialFolder))
                return null;

            var specialFolderName = Path.GetFileName(specialFolder);
            if (string.IsNullOrWhiteSpace(specialFolderName))
                return null;

            var containerFolder = Path.GetDirectoryName(specialFolder);
            if (string.IsNullOrWhiteSpace(containerFolder))
                return null;

            var containerName = Path.GetFileName(containerFolder);
            if (!string.Equals(containerName, "Specials", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(containerName, "Season 00", StringComparison.OrdinalIgnoreCase))
                return null;

            return ExtractMalIdFromSearchName(specialFolderName);
        }

        private static readonly Regex SeasonFolderRegex = new Regex(
            @"^(?:season\s*0*[1-9]\d*|s0*[1-9]\d*)(?:\b|[\s._\-\[\(])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Gets a MAL ID from a numbered season folder name (e.g. "Season 02 [mal-33286]").
        public static long? TryGetSeasonFolderMalId(ItemLookupInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.Path))
                return null;

            string seasonFolder;

            switch (info)
            {
                case SeasonInfo season:
                    if (season.IndexNumber == 0)
                        return null;

                    seasonFolder = info.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    break;

                case EpisodeInfo episode:
                    if (episode.ParentIndexNumber == 0)
                        return null;

                    seasonFolder = Path.GetDirectoryName(info.Path);
                    break;

                default:
                    return null;
            }

            if (string.IsNullOrWhiteSpace(seasonFolder))
                return null;

            var seasonFolderName = Path.GetFileName(seasonFolder);
            if (string.IsNullOrWhiteSpace(seasonFolderName) || !SeasonFolderRegex.IsMatch(seasonFolderName))
                return null;

            return ExtractMalIdFromSearchName(seasonFolderName);
        }

        private static readonly Regex MalIdRegex = new Regex(@"\[mal-(\d+)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public static long? ExtractMalIdFromSearchName(string searchName)
        {
            var match = MalIdRegex.Match(searchName);
            if (!match.Success)
                return null;

            if (long.TryParse(match.Groups[1].Value, out var malId))
                return malId;

            return null;
        }
    }
}
