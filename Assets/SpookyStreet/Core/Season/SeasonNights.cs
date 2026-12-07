using System;
using System.Collections.Generic;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Season
{
    /// <summary>
    /// The localization key names the season reads (docs/progression-plan.md P1: "keys referenced by name only, P2 adds
    /// them"). They are the names of P2's <c>LocalizationKeys.Season</c>; once both packages are on main these literals
    /// are replaced by those constants. Saves never store a key: they store spot, parcel, place and case IDs.
    /// </summary>
    public static class SeasonKeyNames
    {
        public const string BadgeStreetDetective = "ui.badge.street_detective";
        public const string BadgeLaneDetective = "ui.badge.lane_detective";
        public const string BadgeCandlebrookDetective = "ui.badge.candlebrook_detective";

        public const string VerbLookCloser = "ui.verb.look_closer";
        public const string LensFindPrefix = "lens.find.";

        public const string BeaShowMe = "room.line.bea.show_me";

        public const string C01AlbumTitle = "season.c01.album.title";
        public const string C01AlbumPorch = "season.c01.album.porch";
        public const string C01AlbumFriend = "season.c01.album.friend";
        public const string C01AlbumBadge = "season.c01.album.badge";
        public const string C01AlbumGift = "season.c01.album.gift";
        public const string C01AlbumPlace = "season.c01.album.place";

        public const string ParentTools = "ui.parent.tools";
        public const string ParentToolMagnifier = "ui.parent.tool_magnifier";
        public const string ParentLensFinds = "ui.parent.lens_finds";
        public const string ParentPlaceRoom = "ui.parent.place_room";
    }

    /// <summary>One small find a detective tool reveals (D41): a stable spot ID and Pip's perception line.</summary>
    public sealed class SeasonSpot
    {
        public SeasonSpot(string id, string perceptionKey)
        {
            Id = RequireId(id, nameof(id));
            PerceptionKey = perceptionKey ?? throw new ArgumentNullException(nameof(perceptionKey));
        }

        /// <summary>Stable ID saved in season.json (e.g. "ants"); never display text.</summary>
        public string Id { get; }

        /// <summary>Pip's line in the close shot ("Tiny ants! They're carrying a sweet.").</summary>
        public string PerceptionKey { get; }

        internal static string RequireId(string id, string name)
        {
            if (string.IsNullOrEmpty(id) || id.IndexOf(SeasonSaveData.FindSeparator) >= 0 ||
                id.IndexOf(SeasonSaveData.PageSeparator) >= 0)
            {
                throw new ArgumentException("A season ID is a non-empty stable ID without '@' or '|'.", name);
            }

            return id;
        }
    }

    /// <summary>
    /// A detective tool from the story (D41): held, never spent, never lost. The framework is tool → its spot list →
    /// its Use verb, so a later tool (the hand torch, case 03) is one more row of data.
    /// </summary>
    public sealed class SeasonTool
    {
        public SeasonTool(string id, string useVerbKey, string parentKey, IEnumerable<SeasonSpot> spots)
        {
            Id = SeasonSpot.RequireId(id, nameof(id));
            UseVerbKey = useVerbKey ?? throw new ArgumentNullException(nameof(useVerbKey));
            ParentKey = parentKey ?? throw new ArgumentNullException(nameof(parentKey));
            var list = new List<SeasonSpot>(spots ?? Array.Empty<SeasonSpot>());
            Spots = list.ToArray();
        }

        public string Id { get; }

        /// <summary>The Use disc's verb near one of its spots ("Look closer").</summary>
        public string UseVerbKey { get; }

        /// <summary>The tool's name on the grown-ups' page.</summary>
        public string ParentKey { get; }

        /// <summary>Where the tool finds something. World data for placing spots; never drawn as a list or a total.</summary>
        public IReadOnlyList<SeasonSpot> Spots { get; }

        public SeasonSpot Spot(string spotId)
        {
            foreach (var spot in Spots)
            {
                if (string.Equals(spot.Id, spotId, StringComparison.Ordinal))
                {
                    return spot;
                }
            }

            return null;
        }
    }

    /// <summary>A place that opens at a night's stamp and stays open (plan §3.6), announced once in play by a friend.</summary>
    public sealed class SeasonPlace
    {
        public SeasonPlace(string id, string announcedBy, string announceLineKey, string parentKey)
        {
            Id = SeasonSpot.RequireId(id, nameof(id));
            AnnouncedBy = announcedBy ?? throw new ArgumentNullException(nameof(announcedBy));
            AnnounceLineKey = announceLineKey ?? throw new ArgumentNullException(nameof(announceLineKey));
            ParentKey = parentKey ?? throw new ArgumentNullException(nameof(parentKey));
        }

        public string Id { get; }

        /// <summary>The friend who says the line at the threshold (a portrait/speaker id, e.g. "bea").</summary>
        public string AnnouncedBy { get; }

        public string AnnounceLineKey { get; }

        public string ParentKey { get; }
    }

    /// <summary>The captions of a night's album spread (plan §3.7). They describe the picture, never why.</summary>
    public sealed class SeasonAlbumKeys
    {
        public SeasonAlbumKeys(string title, string porch, string friend, string badge, string gift, string place)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Porch = porch ?? throw new ArgumentNullException(nameof(porch));
            Friend = friend ?? throw new ArgumentNullException(nameof(friend));
            Badge = badge ?? throw new ArgumentNullException(nameof(badge));
            Gift = gift;
            Place = place;
        }

        public string Title { get; }

        public string Porch { get; }

        public string Friend { get; }

        public string Badge { get; }

        /// <summary>Null when the night gives no gift.</summary>
        public string Gift { get; }

        /// <summary>Null when the night opens no place.</summary>
        public string Place { get; }
    }

    /// <summary>
    /// One night of the season (plan §3.1): the case, the friend, the badge piece, the title (or none), the string
    /// segment (one small lantern per question, extras included, plus the big one), the gift, the place that opens, the
    /// tool given and how it arrives. Its position in <see cref="SeasonTable"/> is the story order, which is never shown.
    /// </summary>
    public sealed class SeasonNight
    {
        public SeasonNight(string caseId, string friend, string badgePiece, BadgeStep? title, IEnumerable<string> questions,
            int spareLanterns, string gift, SeasonPlace place, SeasonTool tool, string toolParcel, SeasonAlbumKeys album)
        {
            CaseId = SeasonSpot.RequireId(caseId, nameof(caseId));
            Friend = friend ?? throw new ArgumentNullException(nameof(friend));
            BadgePiece = badgePiece ?? throw new ArgumentNullException(nameof(badgePiece));
            if (title == BadgeStep.NewKid)
            {
                throw new ArgumentException("New Kid is where Pip starts, not a night's title.", nameof(title));
            }

            Title = title;
            Questions = new List<string>(questions ?? Array.Empty<string>()).ToArray();
            if (spareLanterns < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spareLanterns));
            }

            SpareLanterns = spareLanterns;
            Gift = gift;
            Place = place;
            Tool = tool;
            if (toolParcel != null && tool == null)
            {
                throw new ArgumentException("A parcel carries a tool.", nameof(toolParcel));
            }

            ToolParcel = toolParcel == null ? null : SeasonSpot.RequireId(toolParcel, nameof(toolParcel));
            Album = album ?? throw new ArgumentNullException(nameof(album));
            if ((gift == null) != (album.Gift == null) || (place == null) != (album.Place == null))
            {
                throw new ArgumentException("The album captions follow the night's gift and place.", nameof(album));
            }
        }

        public string CaseId { get; }

        /// <summary>The night's friend (their portrait in the album; they hang the segment).</summary>
        public string Friend { get; }

        /// <summary>The badge part pinned at this night's stamp (a node of the DetectiveBadge model).</summary>
        public string BadgePiece { get; }

        /// <summary>The title the badge gains at this night (D44 milestones), or null for a piece only.</summary>
        public BadgeStep? Title { get; }

        /// <summary>The night's question IDs, in notebook order: one small lantern each on its segment.</summary>
        public IReadOnlyList<string> Questions { get; }

        /// <summary>Lanterns of the segment that no question owns; they light with the big one at the stamp.</summary>
        public int SpareLanterns { get; }

        /// <summary>The friend's gift for the shelf in Pip's room, or null.</summary>
        public string Gift { get; }

        public SeasonPlace Place { get; }

        public SeasonTool Tool { get; }

        /// <summary>When set, the tool waits in this parcel from the stamp on and is owned once the child opens it.</summary>
        public string ToolParcel { get; }

        public SeasonAlbumKeys Album { get; }
    }

    /// <summary>The nights in story order. Later cases add a row each (plan §5); tests build fixture tables.</summary>
    public sealed class SeasonTable
    {
        private readonly SeasonNight[] _nights;

        public SeasonTable(IEnumerable<SeasonNight> nights)
        {
            var list = new List<SeasonNight>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var night in nights ?? Array.Empty<SeasonNight>())
            {
                if (night == null)
                {
                    throw new ArgumentException("A season has no empty nights.", nameof(nights));
                }

                Unique(ids, night.CaseId, "case");
                if (night.Place != null)
                {
                    Unique(ids, night.Place.Id, "place");
                }

                if (night.Tool != null)
                {
                    Unique(ids, night.Tool.Id, "tool");
                    foreach (var spot in night.Tool.Spots)
                    {
                        Unique(ids, "spot:" + spot.Id, "spot");
                    }
                }

                if (night.ToolParcel != null)
                {
                    Unique(ids, night.ToolParcel, "parcel");
                }

                list.Add(night);
            }

            _nights = list.ToArray();
        }

        public IReadOnlyList<SeasonNight> Nights => _nights;

        public SeasonNight Night(string caseId)
        {
            foreach (var night in _nights)
            {
                if (string.Equals(night.CaseId, caseId, StringComparison.Ordinal))
                {
                    return night;
                }
            }

            return null;
        }

        /// <summary>The first night in story order the child has not solved (the case to start next), or null.</summary>
        public SeasonNight NextNight(IEnumerable<string> solvedCases)
        {
            var solved = new HashSet<string>(solvedCases ?? Array.Empty<string>(), StringComparer.Ordinal);
            foreach (var night in _nights)
            {
                if (!solved.Contains(night.CaseId))
                {
                    return night;
                }
            }

            return null;
        }

        /// <summary>The tool whose spot list holds <paramref name="spotId"/>, or null.</summary>
        public SeasonTool ToolOfSpot(string spotId)
        {
            foreach (var night in _nights)
            {
                if (night.Tool != null && night.Tool.Spot(spotId) != null)
                {
                    return night.Tool;
                }
            }

            return null;
        }

        private static void Unique(HashSet<string> ids, string id, string what)
        {
            if (!ids.Add(id))
            {
                throw new ArgumentException("Duplicate " + what + " ID in the season: " + id);
            }
        }
    }

    /// <summary>The season's content (plan §3.1). Only case 01's row is content now; later rows come with each case.</summary>
    public static class SeasonNights
    {
        public const string Magnifier = "tool.magnifier";
        public const string JuneParcel = "parcel.june_magnifier";
        public const string PipRoom = "place.pip_room";
        public const string JuneStarDrawing = "gift.june_star_drawing";
        public const string June = "june";
        public const string Bea = "bea";

        /// <summary>The magnifier's finds in Lantern Lane, as settled in docs/progression-finds.md (P2).</summary>
        public static readonly IReadOnlyList<string> LensSpotIds = new[]
        {
            "ants", "snail", "leaf_cup", "owl_crest", "ladybird", "bee", "mushrooms", "frog",
        };

        /// <summary>The magnifier (D41, D44.2): June's thank-you, waiting in her parcel on Pip's doormat after the stamp.</summary>
        public static readonly SeasonTool MagnifierTool = new SeasonTool(Magnifier, SeasonKeyNames.VerbLookCloser,
            SeasonKeyNames.ParentToolMagnifier, Spots(LensSpotIds));

        /// <summary>Pip's own door and room (D44.3), announced by Bea from her bike corner.</summary>
        public static readonly SeasonPlace PipRoomPlace =
            new SeasonPlace(PipRoom, Bea, SeasonKeyNames.BeaShowMe, SeasonKeyNames.ParentPlaceRoom);

        /// <summary>Night 1: the lantern case. June is the friend; the badge gains its first star and "Junior Detective".</summary>
        public static readonly SeasonNight Case01 = new SeasonNight(
            LanternCase.CaseId,
            June,
            Case01Art.BadgeSteps[0],
            BadgeStep.JuniorDetective,
            new[] { LanternNotebook.QuestionWho, LanternNotebook.QuestionWay, LanternNotebook.QuestionWhy },
            Case01Art.StringLanternCount - 1 - LanternString.SmallSlots,
            JuneStarDrawing,
            PipRoomPlace,
            MagnifierTool,
            JuneParcel,
            new SeasonAlbumKeys(SeasonKeyNames.C01AlbumTitle, SeasonKeyNames.C01AlbumPorch, SeasonKeyNames.C01AlbumFriend,
                SeasonKeyNames.C01AlbumBadge, SeasonKeyNames.C01AlbumGift, SeasonKeyNames.C01AlbumPlace));

        /// <summary>The season as shipped: case 01's row only, until case 02 is designed.</summary>
        public static readonly SeasonTable Season = new SeasonTable(new[] { Case01 });

        private static IEnumerable<SeasonSpot> Spots(IEnumerable<string> ids)
        {
            foreach (string id in ids)
            {
                yield return new SeasonSpot(id, SeasonKeyNames.LensFindPrefix + id);
            }
        }
    }
}
