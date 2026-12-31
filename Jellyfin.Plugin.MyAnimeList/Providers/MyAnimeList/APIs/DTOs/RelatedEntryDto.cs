using System;
using System.Collections.Generic;
using System.Linq;
using Tenrai;

namespace Jellyfin.Plugin.MyAnimeList.Providers.MyAnimeList.APIs.DTOs
{
    public class RelatedEntryDto
    {
        public string Relation { get; set; }
        public List<long> Entry { get; set; }
        public static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "Prequel",
            "Sequel",
            "Side Story"
        };
        private static readonly List<RelatedEntryDto> Empty = new();

        public static List<RelatedEntryDto> FilterRelations(ICollection<RelatedEntry> relations)
        {
            if (relations is null || relations.Count == 0)
                return Empty;

            return relations.Where(r => r is not null && AllowedTypes.Contains(r.Relation)).Select(From).Where(r => r is not null).ToList();
        }

        internal static RelatedEntryDto From(RelatedEntry entry)
        {
            if (entry is null) return null;

            return new RelatedEntryDto
            {
                Relation = entry.Relation,
                Entry = entry.Entry.Select(e => e.MalId).Where(id => id > 0).ToList()
            };
        }
    }
}
