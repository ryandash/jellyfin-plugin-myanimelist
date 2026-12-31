using System;
using System.Collections.Generic;
using System.Linq;
using Tenrai;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs
{
    public class MangaFullCacheDto
    {
        public long? MalId { get; set; }
        public ImagesSetDto Images { get; set; }
        public List<TitleEntryDto> Titles { get; set; }
        public int? Chapters { get; set; }
        public int? Volumes { get; set; }
        public TimePeriodDto Published { get; set; }
        public float? Score { get; set; }
        public string Synopsis { get; set; }
        public string[] Serializations { get; set; }
        public string[] Genres { get; set; }
        public string[] Tags { get; set; }
        public bool NSFW { get; set; }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static readonly HashSet<string> NSFWGenres = new(StringComparer.OrdinalIgnoreCase)
        {
            "Erotica",
            "Ecchi",
            "Hentai"
        };

        public static MangaFullCacheDto From(MangaFull source)
        {
            if (source is null || source.MalId <= 0)
                return null;

            return MapBase(
                source.MalId,
                source.Images,
                source.Titles,
                source.Chapters,
                source.Volumes,
                source.Published,
                source.Score,
                source.Synopsis,
                source.Serializations,
                source.Genres,
                source.Themes,
                source.Demographics,
                source.ExplicitGenres
            );
        }

        public static MangaFullCacheDto From(Manga source)
        {
            if (source is null || source.MalId <= 0)
                return null;

            return MapBase(
                source.MalId,
                source.Images,
                source.Titles,
                source.Chapters,
                source.Volumes,
                source.Published,
                source.Score,
                source.Synopsis,
                source.Serializations,
                source.Genres,
                source.Themes,
                source.Demographics,
                source.ExplicitGenres
            );
        }

        private static MangaFullCacheDto MapBase(
            long? malId,
            ImagesSet images,
            ICollection<TitleEntry> titles,
            int? chapters,
            int? volumes,
            TimePeriod published,
            decimal? score,
            string synopsis,
            ICollection<MalUrl> serializations,
            ICollection<MalUrl> genres,
            ICollection<MalUrl> themes,
            ICollection<MalUrl> demographics,
            ICollection<MalUrl> explicitGenres)
        {
            var genreNames = genres?
                .Select(g => Normalize(g?.Name))
                .Where(g => g != null)
                .ToArray() ?? Array.Empty<string>();

            return new MangaFullCacheDto
            {
                MalId = malId,
                Images = ImagesSetDto.From(images),
                Titles = titles?.Select(TitleEntryDto.From).ToList(),
                Chapters = chapters,
                Volumes = volumes,
                Published = TimePeriodDto.Convert(published),
                Score = (float?)score,
                Synopsis = Normalize(synopsis),
                Serializations = serializations?
                    .Select(s => Normalize(s?.Name))
                    .Where(s => s != null)
                    .ToArray() ?? Array.Empty<string>(),
                Genres = genreNames,
                Tags = (themes ?? Enumerable.Empty<MalUrl>())
                    .Concat(demographics ?? Enumerable.Empty<MalUrl>())
                    .Concat(explicitGenres ?? Enumerable.Empty<MalUrl>())
                    .Select(t => Normalize(t?.Name))
                    .Where(t => t != null)
                    .ToArray(),
                NSFW = genreNames.Any(n => NSFWGenres.Contains(n))
            };
        }
    }
}
