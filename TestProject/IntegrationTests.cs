using Jellyfin.Plugin.MyAnimeList.Providers;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.JikanSystem;
using Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.Helpers;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using TestProject;
using EpisodeInfo = MediaBrowser.Controller.Providers.EpisodeInfo;
using SeriesInfo = MediaBrowser.Controller.Providers.SeriesInfo;

namespace UnitTestProject
{
    public class MyAnimeListTests
    {
        private readonly ILogger _log;
        private readonly Mock<ILibraryManager> _libraryManagerMock;
        private readonly SearchHelper _searchHelper;
        private readonly string libraryLocation = "D:\\Anime\\";

        public MyAnimeListTests()
        {
            _log = new NUnitLogger();

            _libraryManagerMock = new Mock<ILibraryManager>();

            var mockFolder = new VirtualFolderInfo
            {
                Name = "Anime",
                CollectionType = CollectionTypeOptions.tvshows,
                Locations = [libraryLocation]
            };

            _libraryManagerMock
                .Setup(m => m.GetVirtualFolders())
                .Returns(new List<VirtualFolderInfo> { mockFolder });

            JikanAPI.Initialize(new FakeApplicationPaths());

            var services = new ServiceCollection();

            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(LogLevel.Debug);
            });

            services.AddHttpClient(ProviderNames.MyAnimeList, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("UnitTest");
            });

            _searchHelper = new SearchHelper(_libraryManagerMock.Object);
        }

        [Test]
        [Order(1)]
        public async Task GetSeriesNigetsuri()
        {
            // Synonym name search
            SeriesInfo seriesInfo = new SeriesInfo
            {
                Path = Path.Combine(libraryLocation, "Nigetsuri"),
                IndexNumber = 1
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seriesInfo, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Nigashita Sakana wa Ookikatta ga Tsuriageta Sakana ga Ookisugita Ke
            Assert.That(anime.MalId, Is.EqualTo(62893));
        }

        [Test]
        [Order(2)]
        public async Task GetSeriesInitialD()
        {
            // Non standard name for MyAnimeList
            SeriesInfo seriesInfo2 = new SeriesInfo
            {
                Path = Path.Combine(libraryLocation, "Initial D"),
                IndexNumber = 1
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seriesInfo2, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Initial D First Stage
            Assert.That(anime.MalId, Is.EqualTo(185));
        }

        [Test]
        [Order(3)]
        public async Task GetSeasonInitialDMovie()
        {
            // Movie season
            SeasonInfo seasonInfo = new SeasonInfo
            {
                Path = Path.Combine(libraryLocation, "Initial D"),
                IndexNumber = 3
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seasonInfo, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Initial D Third Stage (Movie)
            Assert.That(anime.MalId, Is.EqualTo(187));

        }

        [Test]
        [Order(4)]
        public async Task GetSeasonInitialDFinal()
        {
            // Final season after movie
            SeasonInfo seasonInfo2 = new SeasonInfo
            {
                Path = Path.Combine(libraryLocation, "Initial D"),
                IndexNumber = 6
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seasonInfo2, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Initial D Final Stage
            Assert.That(anime.MalId, Is.EqualTo(22507));
        }

        [Test]
        [Order(5)]
        public async Task GetSeasonDanmachi()
        {
            // seasons with parts
            SeasonInfo seasonInfo3 = new SeasonInfo
            {
                Path = Path.Combine(libraryLocation, "Dungeon ni Deai wo Motomeru no wa Machigatteiru Darou ka"),
                IndexNumber = 6
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seasonInfo3, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Dungeon ni Deai wo Motomeru no wa Machigatteiru Darou ka 6th Season
            Assert.That(anime.MalId, Is.EqualTo(63442));
        }

        [Test]
        [Order(6)]
        public async Task GetSeasonKimetsu()
        {

            // seasons with movies and tv series intertwined
            SeasonInfo seasonInfo4 = new SeasonInfo
            {
                Path = Path.Combine(libraryLocation, "Kimetsu no Yaiba"),
                IndexNumber = 5
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, seasonInfo4, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Kimetsu no Yaiba: Hashira Geiko-hen
            Assert.That(anime.MalId, Is.EqualTo(55701));
        }

        [Test]
        [Order(7)]
        public async Task GetEpisodeDanmachi()
        {
            // season with parts
            EpisodeInfo episodeInfo = new EpisodeInfo
            {
                Name = "Dungeon ni Deai wo Motomeru no wa Machigatteiru Darou ka",
                ParentIndexNumber = 4,
                IndexNumber = 12
            };

            AnimeFullCacheDto anime = await _searchHelper.GetAnimeAsync(_log, episodeInfo, CancellationToken.None, false);
            Assert.That(anime, Is.Not.Null);
            Assert.That(anime.MalId, Is.Not.Null);
            TestContext.Out.WriteLine(anime.MalId.ToString());
            // Result: Dungeon ni Deai wo Motomeru no wa Machigatteiru Darou ka IV: Shin Shou - Meikyuu-hen
            Assert.That(anime.MalId, Is.EqualTo(47164));

            (int episodeNumber, AnimeFullCacheDto updatedAnime) = await RelationsResolver.GetSeasonEpisodeNumberAsync(
                    _log,
                    episodeInfo.IndexNumber.Value,
                    episodeInfo.ParentIndexNumber.Value,
                    anime,
                    CancellationToken.None
                );
            Assert.That(updatedAnime, Is.Not.Null);
            Assert.That(updatedAnime.MalId, Is.Not.Null);
            Assert.That(episodeNumber, Is.Not.EqualTo(0));
            // Result: Dungeon ni Deai wo Motomeru no wa Machigatteiru Darou ka IV: Shin Shou - Yakusai-hen
            Assert.That(updatedAnime.MalId, Is.EqualTo(53111));
            Assert.That(episodeNumber, Is.EqualTo(1));
        }

        [Test]
        [Order(8)]
        public async Task GetSeasonStrikeTheBloodFolderTag()
        {
            // Explicit [mal-<id>] tag on numbered season folder overrides OVA sequel skipping
            var seriesIds = new Dictionary<string, string>
            {
                [ProviderNames.MyAnimeList] = "18277"
            };

            SeasonInfo seasonInfo = new SeasonInfo
            {
                Path = Path.Combine(libraryLocation, "Strike the Blood [mal-18277]", "Season 02 [mal-33286]"),
                IndexNumber = 2,
                SeriesProviderIds = seriesIds
            };

            AnimeFullCacheDto seasonAnime = await _searchHelper.GetAnimeAsync(_log, seasonInfo, CancellationToken.None, false);
            Assert.That(seasonAnime, Is.Not.Null);
            Assert.That(seasonAnime.MalId, Is.EqualTo(33286));

            EpisodeInfo episodeInfo = new EpisodeInfo
            {
                Path = Path.Combine(libraryLocation, "Strike the Blood [mal-18277]", "Season 02 [mal-33286]", "Strike the Blood - S02E01.mkv"),
                ParentIndexNumber = 2,
                IndexNumber = 1,
                SeriesProviderIds = seriesIds
            };

            AnimeFullCacheDto episodeAnime = await _searchHelper.GetAnimeAsync(_log, episodeInfo, CancellationToken.None, false);
            Assert.That(episodeAnime, Is.Not.Null);
            Assert.That(episodeAnime.MalId, Is.EqualTo(33286));
        }

        [Test]
        [Order(9)]
        public async Task GetAnimeCharacters()
        {
            const long malId = 185; // Initial D

            var characters = await JikanAPI.GetAnimeCharactersAsync(
                malId,
                CancellationToken.None);

            Assert.That(characters, Is.Not.Null);
            Assert.That(characters, Is.Not.Empty);

            foreach (var entry in characters)
            {
                Assert.That(entry.Character, Is.Not.Null);
                Assert.That(entry.Character.MalId, Is.GreaterThan(0));
                Assert.That(entry.Role, Is.Not.Null.And.Not.Empty);
                Assert.That(entry.VoiceActors, Is.Not.Null);

                foreach (var voiceActor in entry.VoiceActors)
                {
                    Assert.That(voiceActor.Person, Is.Not.Null);
                    Assert.That(voiceActor.Person.MalId, Is.GreaterThan(0));
                }
            }

            // Initial D should have characters with voice actors.
            Assert.That(characters.Any(c => c.VoiceActors.Count > 0), Is.True);

            TestContext.Out.WriteLine($"Retrieved {characters.Count} anime characters.");
        }

        [Test]
        [Order(10)]
        public async Task GetMangaCharacters()
        {
            const long malId = 2; // Berserk

            var characters = await JikanAPI.GetMangaCharactersAsync(
                malId,
                CancellationToken.None);

            Assert.That(characters, Is.Not.Null);
            Assert.That(characters, Is.Not.Empty);

            foreach (var entry in characters)
            {
                Assert.That(entry.Character, Is.Not.Null);
                Assert.That(entry.Character.MalId, Is.GreaterThan(0));
                Assert.That(entry.Role, Is.Not.Null.And.Not.Empty);

                // Manga character entries should not contain voice actors.
                Assert.That(entry.VoiceActors, Is.Not.Null);
                Assert.That(entry.VoiceActors, Is.Empty);
            }

            TestContext.Out.WriteLine($"Retrieved {characters.Count} manga characters.");
        }

        [Test]
        [Order(11)]
        public async Task SaveCache()
        {
            await Task.Delay(TimeSpan.FromSeconds(15));
        }
    }
}
