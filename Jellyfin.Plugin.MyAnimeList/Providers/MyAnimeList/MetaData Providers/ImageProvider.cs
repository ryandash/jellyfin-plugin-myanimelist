using Jellyfin.Plugin.MyAnimeList.Configuration;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Providers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.MetaData
{
    public class ImageProvider : IRemoteImageProvider
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public static PluginConfiguration _config => Plugin.Instance?.Configuration ?? new PluginConfiguration();

        public string Name => ProviderNames.MyAnimeList;

        public bool Supports(BaseItem item) => item is Series || item is Season || item is Movie || item is Person || item is Book;

        public ImageProvider(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public IEnumerable<ImageType> GetSupportedImages(BaseItem item)
        {
            return [ImageType.Primary];
        }

        public async Task<IEnumerable<RemoteImageInfo>> GetImages(BaseItem item, CancellationToken cancellationToken)
        {
            var malId = item.GetProviderId(ProviderNames.MyAnimeList);

            if (string.IsNullOrEmpty(malId))
                return Array.Empty<RemoteImageInfo>();

            string mainImageUrl;

            if (item is Person)
            {
                if (!ExternalIds.ExternalUrlProvider.TryExtractPersonId(malId, out var aid, out var personType))
                {
                    return Array.Empty<RemoteImageInfo>();
                }

                if (personType == PersonCreditType.Characters)
                {
                    var character = await TenraiAPI.GetCharacterAsync(aid, cancellationToken).ConfigureAwait(false);

                    mainImageUrl = character?.Images?.Image;
                }
                else
                {
                    var person = await TenraiAPI.GetPersonAsync(aid, cancellationToken).ConfigureAwait(false);

                    mainImageUrl = person?.Images?.Image;
                }
            }
            else if (item is Book)
            {
                if (!long.TryParse(malId, out var aid))
                {
                    return Array.Empty<RemoteImageInfo>();
                }

                var manga = await TenraiAPI.GetMangaFullAsync(aid, cancellationToken).ConfigureAwait(false);
                mainImageUrl = manga?.Images?.Image;
            }
            else
            {
                if (!long.TryParse(malId, out var aid))
                    return Array.Empty<RemoteImageInfo>();

                var anime = await TenraiAPI.GetAnimeFullAsync(aid, cancellationToken).ConfigureAwait(false);

                mainImageUrl = anime?.Images?.Image;
            }

            if (string.IsNullOrEmpty(mainImageUrl))
                return Array.Empty<RemoteImageInfo>();

            return
            [
                new RemoteImageInfo
                {
                    ProviderName = Name,
                    Type = ImageType.Primary,
                    Url = mainImageUrl
                }
            ];
        }

        public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ProviderNames.MyAnimeList);
            return client.GetAsync(url, cancellationToken);
        }
    }
}
