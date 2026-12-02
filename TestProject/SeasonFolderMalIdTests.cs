using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers;
using MediaBrowser.Controller.Providers;
using NUnit.Framework;
using EpisodeInfo = MediaBrowser.Controller.Providers.EpisodeInfo;
using SeriesInfo = MediaBrowser.Controller.Providers.SeriesInfo;

namespace TestProject
{
    public class SeasonFolderMalIdTests
    {
        [Test]
        public void TryGetSeasonFolderMalId_SeasonInfoWithTag_ReturnsMalId()
        {
            var info = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Season 02 [mal-33286]"),
                IndexNumber = 2
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.EqualTo(33286));
        }

        [Test]
        public void TryGetSeasonFolderMalId_SeasonInfoWithTrailingSeparator_ReturnsMalId()
        {
            var info = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Season 2 [mal-33286]") + Path.DirectorySeparatorChar,
                IndexNumber = 2
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.EqualTo(33286));
        }

        [Test]
        public void TryGetSeasonFolderMalId_ShortSeasonPrefixAndUppercaseTag_ReturnsMalId()
        {
            var info = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "S03 [MAL-37449]"),
                IndexNumber = 3
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.EqualTo(37449));
        }

        [Test]
        public void TryGetSeasonFolderMalId_EpisodeInfoInsideTaggedSeasonFolder_ReturnsMalId()
        {
            var info = new EpisodeInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Season 02 [mal-33286]", "Strike the Blood - S02E01.mkv"),
                ParentIndexNumber = 2,
                IndexNumber = 1
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.EqualTo(33286));
        }

        [Test]
        public void TryGetSeasonFolderMalId_SeasonInfoPointingAtFlatSeriesFolder_ReturnsNull()
        {
            var info = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Attack on Titan [mal-16498]"),
                IndexNumber = 2
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.Null);
        }

        [Test]
        public void TryGetSeasonFolderMalId_EpisodeInfoDirectlyInFlatSeriesFolder_ReturnsNull()
        {
            var info = new EpisodeInfo
            {
                Path = Path.Combine("Anime", "Attack on Titan [mal-16498]", "Attack on Titan - S02E01.mkv"),
                ParentIndexNumber = 2,
                IndexNumber = 1
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(info), Is.Null);
        }

        [Test]
        public void TryGetSeasonFolderMalId_Season00OrSpecials_ReturnsNull()
        {
            var season00 = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Season 00 [mal-33286]"),
                IndexNumber = 0
            };

            var specials = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Specials [mal-33286]"),
                IndexNumber = 0
            };

            var specialSubfolderEpisode = new EpisodeInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Specials", "Season 01 OVA [mal-33286]", "Strike the Blood - S00E01.mkv"),
                ParentIndexNumber = 0,
                IndexNumber = 1
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(season00), Is.Null);
            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(specials), Is.Null);
            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(specialSubfolderEpisode), Is.Null);
        }

        [Test]
        public void TryGetSeasonFolderMalId_SeriesInfoOrUntaggedSeason_ReturnsNull()
        {
            var seriesInfo = new SeriesInfo
            {
                Path = Path.Combine("Anime", "Season 02 [mal-33286]")
            };

            var untaggedSeason = new SeasonInfo
            {
                Path = Path.Combine("Anime", "Strike the Blood [mal-18277]", "Season 02"),
                IndexNumber = 2
            };

            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(seriesInfo), Is.Null);
            Assert.That(MalIdResolver.TryGetSeasonFolderMalId(untaggedSeason), Is.Null);
        }
    }
}
