using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using NUnit.Framework;

namespace TestProject
{
    public class TenraiHttpMetadataStoreTests
    {
        [Test]
        public void TryGetExpiry_RelativeUrlMatchesStoredAbsoluteUrl()
        {
            var baseAddress = new Uri("https://api.tenrai.org/v1/");
            var relativeUrl = "anime/123/full";
            var absoluteUrl = new Uri(baseAddress, relativeUrl).AbsoluteUri;

            var expectedExpiry = DateTime.UtcNow.AddHours(2);

            TenraiHttpMetadataStore.SetExpiry(absoluteUrl, expectedExpiry);

            var found = TenraiHttpMetadataStore.TryGetExpiry(relativeUrl, baseAddress, out var actualExpiry);

            Assert.That(found, Is.True);
            Assert.That(actualExpiry, Is.EqualTo(expectedExpiry));
        }

        [Test]
        public void TryGetExpiry_AbsoluteUrlMatchesStoredAbsoluteUrl()
        {
            var baseAddress = new Uri("https://api.tenrai.org/v1/");
            var absoluteUrl = "https://api.tenrai.org/v1/anime/456/full";
            var expectedExpiry = DateTime.UtcNow.AddHours(2);

            TenraiHttpMetadataStore.SetExpiry(absoluteUrl, expectedExpiry);

            var found = TenraiHttpMetadataStore.TryGetExpiry(
                absoluteUrl,
                baseAddress,
                out var actualExpiry);

            Assert.That(found, Is.True);
            Assert.That(actualExpiry, Is.EqualTo(expectedExpiry));
        }
    }
}
