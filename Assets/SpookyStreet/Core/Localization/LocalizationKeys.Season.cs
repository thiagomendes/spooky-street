namespace SpookyStreet.Core.Localization
{
    public static partial class LocalizationKeys
    {
        /// <summary>
        /// Progression systems (docs/progression-plan.md P2, owner's choices D44): the later badge titles, the magnifier's
        /// finds and its Use verb, June's parcel, Pip's room, the Lantern Week album and the parent page's tools and
        /// places lines. The finds list and why each spot is clear is in docs/progression-finds.md. Saves never store
        /// these keys: they store spot, night and case IDs.
        /// </summary>
        public static class Season
        {
            // §3.2 badge titles after Junior Detective (Lantern.BadgeNewKid and Lantern.BadgeJuniorDetective stay case 01's).
            public const string BadgeStreetDetective = "ui.badge.street_detective";
            public const string BadgeLaneDetective = "ui.badge.lane_detective";
            public const string BadgeCandlebrookDetective = "ui.badge.candlebrook_detective";

            // §3.4 the magnifier: Pip's perception line per find. The key's last part is the spot ID ("lens.find." + id).
            private const string LensFindPrefix = "lens.find.";
            public const string LensAnts = "lens.find.ants";
            public const string LensSnail = "lens.find.snail";
            public const string LensLeafCup = "lens.find.leaf_cup";
            public const string LensOwlCrest = "lens.find.owl_crest";
            public const string LensLadybird = "lens.find.ladybird";
            public const string LensBee = "lens.find.bee";
            public const string LensMushrooms = "lens.find.mushrooms";
            public const string LensFrog = "lens.find.frog";

            /// <summary>The Use disc's verb near a spot while Pip holds the magnifier.</summary>
            public const string VerbLookCloser = "ui.verb.look_closer";

            // §3.4 June's parcel on Pip's doormat.
            public const string ParcelExamine = "season.parcel.examine";
            public const string ParcelOpen = "season.parcel.open";
            public const string ParcelJuneWave = "season.parcel.june_wave";

            // §3.5 Pip's room: Bea's call the first time Pip comes near her open door, and the room's examine lines.
            public const string BeaShowMe = "room.line.bea.show_me";
            public const string RoomBed = "room.examine.bed";
            public const string RoomWindow = "room.examine.window";
            public const string RoomBoxes = "room.examine.boxes";
            public const string RoomShelf = "room.examine.shelf";
            public const string RoomJuneDrawing = "room.examine.june_drawing";

            // §3.7 the Lantern Week album: the shared labels, then night 1's (case 01's) spread.
            public const string AlbumTab = "ui.album.tab";
            public const string AlbumTitle = "ui.album.title";
            public const string AlbumFinds = "ui.album.finds";
            public const string AlbumNotebook = "ui.album.notebook";
            public const string AlbumWatch = "ui.album.watch";
            public const string C01AlbumTitle = "season.c01.album.title";
            public const string C01AlbumPorch = "season.c01.album.porch";
            public const string C01AlbumFriend = "season.c01.album.friend";
            public const string C01AlbumBadge = "season.c01.album.badge";
            public const string C01AlbumGift = "season.c01.album.gift";
            public const string C01AlbumPlace = "season.c01.album.place";

            // Parent page (grown-ups only, behind the gate; counts are allowed there).
            public const string ParentTools = "ui.parent.tools";
            public const string ParentToolMagnifier = "ui.parent.tool_magnifier";
            public const string ParentLensFinds = "ui.parent.lens_finds";
            public const string ParentPlaceRoom = "ui.parent.place_room";

            public static readonly string[] BadgeTitles = { BadgeStreetDetective, BadgeLaneDetective, BadgeCandlebrookDetective };

            /// <summary>One line per magnifier find, in the order of docs/progression-finds.md.</summary>
            public static readonly string[] LensFinds =
            {
                LensAnts, LensSnail, LensLeafCup, LensOwlCrest, LensLadybird, LensBee, LensMushrooms, LensFrog,
            };

            /// <summary>Pip's perceptions and captions: they describe what is seen, never why.</summary>
            public static readonly string[] Perception = Concat(
                LensFinds,
                new[]
                {
                    ParcelExamine, ParcelOpen, ParcelJuneWave,
                    RoomBed, RoomWindow, RoomBoxes, RoomShelf, RoomJuneDrawing,
                    C01AlbumTitle, C01AlbumPorch, C01AlbumFriend, C01AlbumBadge, C01AlbumGift, C01AlbumPlace,
                });

            /// <summary>Every key the child can see (all but the parent page).</summary>
            public static readonly string[] ChildFacing = Concat(
                BadgeTitles,
                Perception,
                new[] { VerbLookCloser, BeaShowMe, AlbumTab, AlbumTitle, AlbumFinds, AlbumNotebook, AlbumWatch });

            public static readonly string[] ParentPage = { ParentTools, ParentToolMagnifier, ParentLensFinds, ParentPlaceRoom };

            public static readonly string[] All = Concat(ChildFacing, ParentPage);

            /// <summary>The perception line of a magnifier spot, by its spot ID (e.g. "ants").</summary>
            public static string LensFind(string spotId) => LensFindPrefix + spotId;
        }
    }
}
