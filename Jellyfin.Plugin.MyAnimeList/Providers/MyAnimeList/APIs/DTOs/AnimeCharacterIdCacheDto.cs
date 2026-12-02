using JikanDotNet;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs
{
    public class AnimeCharacterIdCacheDto
    {
        public long CharacterId { get; set; }
        public string Role { get; set; }
        public List<VoiceActorEntryDto> VoiceActors { get; set; }

        public static AnimeCharacterIdCacheDto From(AnimeCharacter source)
        {
            if (source is null) return null;

            if (source?.Character is null || source.Character.MalId <= 0)
                return null;

            return new AnimeCharacterIdCacheDto
            {
                CharacterId = source.Character.MalId,
                Role = string.IsNullOrWhiteSpace(source.Role) ? null : source.Role,
                VoiceActors = source.VoiceActors?.Select(v => VoiceActorEntryDto.From(v)).ToList()
            };
        }

        public static AnimeCharacterIdCacheDto From(MangaCharacter source)
        {
            if (source is null) return null;

            if (source?.Character is null || source.Character.MalId <= 0)
                return null;

            return new AnimeCharacterIdCacheDto
            {
                CharacterId = source.Character.MalId,
                Role = string.IsNullOrWhiteSpace(source.Role) ? null : source.Role,
                VoiceActors = []
            };
        }
    }
}
