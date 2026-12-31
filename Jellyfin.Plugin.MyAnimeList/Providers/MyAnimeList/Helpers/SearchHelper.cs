using Jellyfin.Plugin.MyAnimeList.Configuration;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList
{
    public class SearchHelper
    {
        private readonly NameBuilder nameBuilder;
        private PluginConfiguration _config => _configOverride ?? Plugin.Instance?.Configuration ?? new PluginConfiguration();
        private readonly PluginConfiguration _configOverride;

        public SearchHelper(ILibraryManager libraryManager, PluginConfiguration config = null)
        {
            nameBuilder = new NameBuilder(libraryManager);

            _configOverride = config;
        }

        public async Task<AnimeFullCacheDto> GetAnimeAsync(ILogger _log, ItemLookupInfo info, CancellationToken cancellationToken, bool SearchResult)
        {

            bool debug = _config.EnableDebug;
            bool forceNew = _config.ForceNewMetadata;

            long? malId = MalIdResolver.TryGetDirectMalId(info);

            if (SearchResult && malId.HasValue)
            {
                if (debug) _log.LogInformation("Returned malID: {malID} for type {type}", malId, info.GetType().ToString());
                return await TenraiAPI.GetAnimeFullAsync(malId.Value, cancellationToken).ConfigureAwait(false);
            }

            long? seasonFolderMalId = MalIdResolver.TryGetSeasonFolderMalId(info);
            if (seasonFolderMalId.HasValue)
            {
                if (debug) _log.LogInformation("Found MAL ID {MalId} in season folder for {Path}", seasonFolderMalId.Value, info.Path);
                return await TenraiAPI.GetAnimeFullAsync(seasonFolderMalId.Value, cancellationToken).ConfigureAwait(false);
            }

            if (malId.HasValue && !forceNew)
            {
                if (debug) _log.LogInformation("Returned malID: {malID} for type {type}", malId, info.GetType().ToString());
                return (await TenraiAPI.GetAnimeFullAsync(malId.Value, cancellationToken).ConfigureAwait(false));
            }

            if (debug)
            {
                _log.LogInformation("Original path: {path}", info.Path);
                _log.LogInformation("Original name: {name}", info.Name);
            }

            (string searchTerm, bool specialEpisode) = nameBuilder.GetSearchName(info, _log, debug);

            int? confidence = null;

            if (!specialEpisode) malId ??= MalIdResolver.TryGetSeriesMalId(info, out confidence);

            if (!malId.HasValue && !string.IsNullOrWhiteSpace(searchTerm))
            {
                malId = MalIdResolver.ExtractMalIdFromSearchName(searchTerm);
                if (malId.HasValue)
                {
                    confidence = 100;
                    if (debug) _log.LogInformation("Extracted MAL ID {MalId} from name", malId);
                }
            }

            string searchName = (!string.IsNullOrWhiteSpace(info.Name) && !forceNew) ? info.Name : searchTerm;
            bool NSFW = false;

            if (!malId.HasValue && !string.IsNullOrWhiteSpace(searchName))
            {
                if (debug) _log.LogInformation("Search using name: {name}", searchName);
                (malId, int similarity, NSFW) = await SearchService.SearchForBestAnimeID(_log, searchName, info is MovieInfo, specialEpisode, _config, cancellationToken).ConfigureAwait(false);
                if (malId.HasValue)
                {
                    confidence = similarity;
                }
                else if (debug) _log.LogError("Could not find MalID using Name: {name}", searchName);
            }

            if (!malId.HasValue)
            {
                if (debug) _log.LogError("Failed to Find MAL ID");
                return null;
            }

            if (debug) _log.LogInformation("Found MalID: {MalId}", malId);

            if (!_config.EnableNSFW && NSFW)
            {
                if (debug) _log.LogWarning("Found NSFW anime for {Name}, NSFW is not enabled", searchName);
                return null;
            }

            int seasonNumber = info switch
            {
                EpisodeInfo e => e.ParentIndexNumber ?? 1,
                _ => info.IndexNumber ?? 1
            };

            if (info is MovieInfo)
            {
                return await TenraiAPI.GetAnimeFullAsync(malId.Value, cancellationToken).ConfigureAwait(false);
            }

            int conf = confidence ?? 0;

            return await RelationsResolver.GetCurrentAnimeSeasonAsync(malId.Value, conf, seasonNumber, cancellationToken).ConfigureAwait(false);
        }

        public async Task<MangaFullCacheDto> GetMangaAsync(ILogger _log, BookInfo info, CancellationToken cancellationToken, bool SearchResult)
        {
            bool debug = _config.EnableDebug;
            bool forceNew = _config.ForceNewMetadata;

            long? malId = MalIdResolver.TryGetDirectMalId(info);

            if (malId.HasValue && (!forceNew || SearchResult))
            {
                if (debug) _log.LogInformation("Returned MAL ID: {malID} for type {type}", malId, info.GetType().ToString());
                return await TenraiAPI.GetMangaFullAsync(malId.Value, cancellationToken).ConfigureAwait(false);
            }

            if (debug)
            {
                _log.LogInformation("Original path: {path}", info.Path);
                _log.LogInformation("Original name: {name}", info.Name);
                _log.LogInformation("Original series name: {seriesName}", info.SeriesName);
            }

            (string searchTerm, bool specialEpisode) = nameBuilder.GetSearchName(info, _log, debug);

            int? confidence = null;

            if (!specialEpisode) malId ??= MalIdResolver.TryGetSeriesMalId(info, out confidence);

            if (!malId.HasValue && !string.IsNullOrWhiteSpace(searchTerm))
            {
                malId = MalIdResolver.ExtractMalIdFromSearchName(searchTerm);
                if (malId.HasValue)
                {
                    confidence = 100;
                    if (debug) _log.LogInformation("Extracted MAL ID {MalId} from name", malId);
                }
            }

            string searchName = !string.IsNullOrWhiteSpace(info.SeriesName) && !forceNew
                ? info.SeriesName
                : (!string.IsNullOrWhiteSpace(info.Name) && !forceNew ? info.Name : searchTerm);

            bool NSFW = false;
            if (!malId.HasValue && !string.IsNullOrWhiteSpace(searchName))
            {
                if (debug) _log.LogInformation("Manga search using name: {name}", searchName);
                (malId, int similarity, NSFW) = await SearchService.SearchForBestMangaID(_log, searchName, specialEpisode, _config, cancellationToken).ConfigureAwait(false);
                if (malId.HasValue)
                {
                    confidence = similarity;
                }
                else if (debug) _log.LogError("Could not find MAL ID using Name: {name}", searchName);
            }

            if (!malId.HasValue)
            {
                if (debug) _log.LogError("Failed to find MAL ID for manga");
                return null;
            }

            if (!_config.EnableNSFW && NSFW)
            {
                if (debug) _log.LogWarning("Found NSFW manga for {Name}, NSFW is not enabled", searchName);
                return null;
            }

            if (debug) _log.LogInformation("Found MAL ID: {MalId}", malId);

            return await TenraiAPI.GetMangaFullAsync(malId.Value, cancellationToken).ConfigureAwait(false);
        }
    }
}
