using System;
using System.Collections.Concurrent;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem
{
    public static class TenraiHttpMetadataStore
    {
        private static readonly ConcurrentDictionary<string, DateTime> _expiry = new();

        public static void SetExpiry(string url, DateTime value) => _expiry[url] = value;

        public static bool TryGetExpiry(string url, Uri baseAddress, out DateTime value)
        {
            return _expiry.TryGetValue(new Uri(baseAddress, url).AbsoluteUri, out value);
        }
    }
}
