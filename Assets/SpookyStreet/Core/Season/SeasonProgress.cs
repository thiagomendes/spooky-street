using System;
using System.Collections.Generic;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Street;

namespace SpookyStreet.Core.Season
{
    /// <summary>
    /// What one night's own case save says, in season terms: stamped or not, the questions solved and the child's comics.
    /// Built from each case's save (case 01: <see cref="FromLantern"/>).
    /// </summary>
    public sealed class SeasonPlay
    {
        public SeasonPlay(string caseId, bool stamped, IEnumerable<string> solvedQuestions, IEnumerable<SeasonComic> comics)
        {
            CaseId = SeasonSpot.RequireId(caseId, nameof(caseId));
            Stamped = stamped;
            var solved = new List<string>();
            foreach (string id in solvedQuestions ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(id) && !solved.Contains(id))
                {
                    solved.Add(id);
                }
            }

            SolvedQuestions = solved.ToArray();
            var list = new List<SeasonComic>();
            foreach (var comic in comics ?? Array.Empty<SeasonComic>())
            {
                if (comic != null && solved.Contains(comic.QuestionId))
                {
                    list.Add(comic);
                }
            }

            Comics = list.ToArray();
        }

        public string CaseId { get; }

        public bool Stamped { get; }

        public IReadOnlyList<string> SolvedQuestions { get; }

        /// <summary>The child's comics, only for solved questions.</summary>
        public IReadOnlyList<SeasonComic> Comics { get; }

        public bool HasSolved(string questionId)
        {
            foreach (string id in SolvedQuestions)
            {
                if (string.Equals(id, questionId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A night that has not begun: nothing solved, no stamp.</summary>
        public static SeasonPlay Fresh(string caseId) => new SeasonPlay(caseId, false, null, null);

        /// <summary>The lantern case's save in season terms (its facts and the child's placed answers).</summary>
        public static SeasonPlay FromLantern(LanternState state, LanternAnswers answers = null)
        {
            state = state ?? LanternState.Empty;
            var solved = new List<string>();
            var comics = new List<SeasonComic>();
            foreach (var question in LanternNotebook.Questions)
            {
                if (!question.IsSolved(state))
                {
                    continue;
                }

                solved.Add(question.Id);
                var set = answers?.Get(question.Id);
                if (set != null)
                {
                    comics.Add(new SeasonComic(question.Id, set));
                }
            }

            return new SeasonPlay(LanternCase.CaseId, state.Stamped, solved, comics);
        }
    }

    /// <summary>
    /// Everything the season is derived from (plan §3.1): the cases the street remembers as solved, the case saves on the
    /// device, the case being played now (a first play or a replay) and the season file. Nothing here is a counter.
    /// </summary>
    public sealed class SeasonInputs
    {
        private readonly Dictionary<string, SeasonPlay> _saves;
        private readonly HashSet<string> _streetSolved;

        public SeasonInputs(IEnumerable<string> streetSolved, IEnumerable<SeasonPlay> saves, string currentCaseId,
            SeasonSaveData season)
        {
            _streetSolved = new HashSet<string>(streetSolved ?? Array.Empty<string>(), StringComparer.Ordinal);
            _saves = new Dictionary<string, SeasonPlay>(StringComparer.Ordinal);
            foreach (var play in saves ?? Array.Empty<SeasonPlay>())
            {
                if (play != null)
                {
                    _saves[play.CaseId] = play;
                }
            }

            CurrentCaseId = currentCaseId;
            Season = season ?? SeasonSaveData.Empty;
        }

        /// <summary>The case loaded now, or null (between nights).</summary>
        public string CurrentCaseId { get; }

        public SeasonSaveData Season { get; }

        public bool StreetSolved(string caseId) => caseId != null && _streetSolved.Contains(caseId);

        /// <summary>The night's own save, or null when there is none on the device.</summary>
        public SeasonPlay Save(string caseId) => caseId != null && _saves.TryGetValue(caseId, out var play) ? play : null;

        /// <summary>The shipped game today: the street file, the lantern case's save (the current case) and season.json.</summary>
        public static SeasonInputs ForLantern(StreetState street, LanternState current, LanternAnswers answers,
            SeasonSaveData season) =>
            new SeasonInputs((street ?? StreetState.Empty).SolvedCases, new[] { SeasonPlay.FromLantern(current, answers) },
                LanternCase.CaseId, season);
    }

    public enum SegmentLanternKind
    {
        /// <summary>One per question (extras included): glows once the child solves it.</summary>
        Small,

        /// <summary>A lantern no question owns: glows with the big one at the stamp.</summary>
        Spare,

        /// <summary>The night's big lantern: its stamp.</summary>
        Big,
    }

    /// <summary>One paper lantern on a segment. Wordless: the world draws it lit or plain, never a count.</summary>
    public sealed class SegmentLantern
    {
        internal SegmentLantern(SegmentLanternKind kind, string questionId, bool lit)
        {
            Kind = kind;
            QuestionId = questionId;
            Lit = lit;
        }

        public SegmentLanternKind Kind { get; }

        /// <summary>The question a small lantern belongs to; null for the big and spare lanterns.</summary>
        public string QuestionId { get; }

        public bool Lit { get; }
    }

    /// <summary>A night's piece of the lantern string (D44.1), hung by that night's friend.</summary>
    public sealed class StringSegment
    {
        internal StringSegment(string caseId, bool open, IReadOnlyList<SegmentLantern> lanterns)
        {
            CaseId = caseId;
            Open = open;
            Lanterns = lanterns;
        }

        public string CaseId { get; }

        /// <summary>The night's case is being played (first play or replay): its lanterns light as questions are solved.</summary>
        public bool Open { get; }

        /// <summary>Small lanterns in question order, then the spare ones, then the big one.</summary>
        public IReadOnlyList<SegmentLantern> Lanterns { get; }

        public bool BigLit => Find(SegmentLanternKind.Big, null)?.Lit ?? false;

        public bool SmallLit(string questionId) => Find(SegmentLanternKind.Small, questionId)?.Lit ?? false;

        private SegmentLantern Find(SegmentLanternKind kind, string questionId)
        {
            foreach (var lantern in Lanterns)
            {
                if (lantern.Kind == kind && (questionId == null || lantern.QuestionId == questionId))
                {
                    return lantern;
                }
            }

            return null;
        }
    }

    public enum AlbumPictureKind
    {
        /// <summary>Pip's porch after the night's stamp.</summary>
        Porch,

        /// <summary>The night's friend's portrait.</summary>
        Friend,

        /// <summary>The badge piece pinned that night.</summary>
        Badge,

        /// <summary>The friend's gift.</summary>
        Gift,

        /// <summary>The place that opened.</summary>
        Place,
    }

    /// <summary>A picture pasted on a spread: staged from shot data (D32), with its caption.</summary>
    public sealed class AlbumPicture
    {
        internal AlbumPicture(AlbumPictureKind kind, string id, string captionKey)
        {
            Kind = kind;
            Id = id;
            CaptionKey = captionKey;
        }

        public AlbumPictureKind Kind { get; }

        /// <summary>What to stage: the case ID (porch), friend, badge piece, gift or place ID.</summary>
        public string Id { get; }

        public string CaptionKey { get; }
    }

    /// <summary>
    /// An empty paper photo corner on tonight's spread (D40): all the same, no silhouette, no label. <see cref="Kind"/>
    /// is the picture the stamp will paste there; it is for the game, never drawn.
    /// </summary>
    public sealed class AlbumFrame
    {
        internal AlbumFrame(AlbumPictureKind kind)
        {
            Kind = kind;
        }

        public AlbumPictureKind Kind { get; }
    }

    /// <summary>A night's double page in the Lantern Week album (plan §3.7).</summary>
    public sealed class AlbumSpread
    {
        internal AlbumSpread(string caseId, string titleKey, bool tonight, IReadOnlyList<AlbumPicture> pictures,
            IReadOnlyList<AlbumFrame> emptyFrames, IReadOnlyList<string> finds, IReadOnlyList<SeasonComic> comics)
        {
            CaseId = caseId;
            TitleKey = titleKey;
            Tonight = tonight;
            Pictures = pictures;
            EmptyFrames = emptyFrames;
            Finds = finds;
            Comics = comics;
        }

        public string CaseId { get; }

        public string TitleKey { get; }

        /// <summary>The night whose case is open and not yet stamped.</summary>
        public bool Tonight { get; }

        /// <summary>Only what happened (a past spread never shows a gap).</summary>
        public IReadOnlyList<AlbumPicture> Pictures { get; }

        /// <summary>Tonight only: corners the stamp is sure to fill. Empty on every past spread.</summary>
        public IReadOnlyList<AlbumFrame> EmptyFrames { get; }

        /// <summary>The spot IDs pasted on this spread, in the order found. No space is kept for others.</summary>
        public IReadOnlyList<string> Finds { get; }

        /// <summary>The child's own comics of the night's solved questions.</summary>
        public IReadOnlyList<SeasonComic> Comics { get; }

        /// <summary>A past night offers the "watch" disc that replays its ending.</summary>
        public bool CanWatch => !Tonight;
    }

    /// <summary>
    /// What Pip has earned across the season, as the child meets it (D38: no numbers). Every member is a picture to
    /// draw: a step, keys, IDs, lit or plain lanterns, and lists that hold only what is there. Counts for grown-ups
    /// live apart, on <see cref="SpookyStreet.Core.Parent.SeasonParentLines"/>, behind the gate.
    /// </summary>
    public sealed class SeasonView
    {
        private readonly HashSet<string> _spotsInReach;
        private readonly HashSet<string> _found;

        internal SeasonView(BadgeStep badge, IReadOnlyList<string> badgePieces, IReadOnlyList<StringSegment> segments,
            IReadOnlyList<AlbumSpread> album, string tonight, IReadOnlyList<string> shelfGifts, IReadOnlyList<string> tools,
            IReadOnlyList<string> placesOpen, IReadOnlyList<string> placesToAnnounce, IReadOnlyList<string> parcelsWaiting,
            IReadOnlyList<string> ribbonsTied, HashSet<string> spotsInReach, HashSet<string> found)
        {
            Badge = badge;
            BadgePieces = badgePieces;
            Segments = segments;
            Album = album;
            TonightCaseId = tonight;
            ShelfGifts = shelfGifts;
            ToolsOwned = tools;
            PlacesOpen = placesOpen;
            PlacesToAnnounce = placesToAnnounce;
            ParcelsWaiting = parcelsWaiting;
            RibbonsTied = ribbonsTied;
            _spotsInReach = spotsInReach;
            _found = found;
        }

        /// <summary>The badge's title step (notebook cover, title screen, greetings).</summary>
        public BadgeStep Badge { get; }

        public string BadgeTitleKey => LanternProgress.BadgeTitleKey(Badge);

        /// <summary>Badge parts shown on the felt badge, in story order (DetectiveBadge node names).</summary>
        public IReadOnlyList<string> BadgePieces { get; }

        /// <summary>Hung segments in story order: solved nights and the open one. Future nights are never hung.</summary>
        public IReadOnlyList<StringSegment> Segments { get; }

        /// <summary>Spreads in story order: solved nights and tonight. Future nights are never shown.</summary>
        public IReadOnlyList<AlbumSpread> Album { get; }

        /// <summary>The night whose case is open and not yet stamped, or null (after case 01's stamp, until case 02).</summary>
        public string TonightCaseId { get; }

        /// <summary>
        /// The spread a new find is pasted on (plan §3.7): tonight's, else the latest past night's; null before any spread
        /// exists. Pass it to <see cref="SeasonStore.RecordFind"/>.
        /// </summary>
        public string FindsPasteOn => TonightCaseId ?? (Album.Count > 0 ? Album[Album.Count - 1].CaseId : null);

        /// <summary>Gifts on the shelf in Pip's room (one per friend made).</summary>
        public IReadOnlyList<string> ShelfGifts { get; }

        /// <summary>Tools Pip owns (never lost, never spent).</summary>
        public IReadOnlyList<string> ToolsOwned { get; }

        /// <summary>Places that opened at a stamp and stay open (a replay keeps them).</summary>
        public IReadOnlyList<string> PlacesOpen { get; }

        /// <summary>Open places whose friend has not said their line at the threshold yet.</summary>
        public IReadOnlyList<string> PlacesToAnnounce { get; }

        /// <summary>Parcels waiting on Pip's doormat (from the stamp on, until opened; they wait forever).</summary>
        public IReadOnlyList<string> ParcelsWaiting { get; }

        /// <summary>Opened parcels whose ribbon stays tied to the porch rail.</summary>
        public IReadOnlyList<string> RibbonsTied { get; }

        /// <summary>Pip's door stands ajar (D44.3): her room is open.</summary>
        public bool PipDoorOpen => Contains(PlacesOpen, SeasonNights.PipRoom);

        /// <summary>June's parcel waits on the doormat (D44.2).</summary>
        public bool JuneParcelWaiting => Contains(ParcelsWaiting, SeasonNights.JuneParcel);

        /// <summary>June's parcel was opened: its ribbon stays on the porch rail.</summary>
        public bool JuneRibbonTied => Contains(RibbonsTied, SeasonNights.JuneParcel);

        public bool Owns(string toolId) => Contains(ToolsOwned, toolId);

        /// <summary>The Use verb of a tool Pip owns works at this spot.</summary>
        public bool CanLookCloser(string spotId) => spotId != null && _spotsInReach.Contains(spotId);

        public bool Found(string spotId) => spotId != null && _found.Contains(spotId);

        public bool PlaceOpen(string placeId) => Contains(PlacesOpen, placeId);

        public bool NeedsAnnouncing(string placeId) => Contains(PlacesToAnnounce, placeId);

        public StringSegment Segment(string caseId)
        {
            foreach (var segment in Segments)
            {
                if (segment.CaseId == caseId)
                {
                    return segment;
                }
            }

            return null;
        }

        public AlbumSpread Spread(string caseId)
        {
            foreach (var spread in Album)
            {
                if (spread.CaseId == caseId)
                {
                    return spread;
                }
            }

            return null;
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            foreach (string item in list)
            {
                if (string.Equals(item, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// The one place that says what Pip has earned across the season (plan §3.1). Pure: derived from the street, the
    /// case saves and season.json each time, so a child who quits mid-ending sees every reward on the next load, and
    /// nothing is counted or stored as a number.
    /// <list type="bullet">
    /// <item>A night is solved when the street remembers it or its own save carries the stamp; its rewards (badge piece,
    /// title, gift, place, tool or parcel, album pictures) exist from then on and a replay never takes them.</item>
    /// <item>A night is open when its case is the one being played and its save is not stamped. Open and not solved is
    /// "tonight": its segment hangs unlit and its spread shows the empty corners. Open and solved is a replay: only its
    /// segment rests, lighting again from the replay's own solved questions and stamp (D29).</item>
    /// <item>Future nights are neither hung nor shown.</item>
    /// </list>
    /// </summary>
    public static class SeasonProgress
    {
        public static SeasonView Derive(SeasonTable table, SeasonInputs inputs)
        {
            table = table ?? throw new ArgumentNullException(nameof(table));
            inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
            var season = inputs.Season;

            var badge = BadgeStep.NewKid;
            var pieces = new List<string>();
            var segments = new List<StringSegment>();
            var album = new List<AlbumSpread>();
            var gifts = new List<string>();
            var tools = new List<string>();
            var places = new List<string>();
            var announce = new List<string>();
            var parcels = new List<string>();
            var ribbons = new List<string>();
            var inReach = new HashSet<string>(StringComparer.Ordinal);
            string tonight = null;

            foreach (var night in table.Nights)
            {
                bool solved = Solved(night, inputs);
                bool open = Open(night, inputs);
                if (!solved && !open)
                {
                    continue;
                }

                segments.Add(Segment(night, inputs.Save(night.CaseId), solved, open));
                if (!solved)
                {
                    tonight = night.CaseId;
                    continue;
                }

                pieces.Add(night.BadgePiece);
                if (night.Title.HasValue && night.Title.Value > badge)
                {
                    badge = night.Title.Value;
                }

                if (night.Gift != null)
                {
                    gifts.Add(night.Gift);
                }

                if (night.Place != null)
                {
                    places.Add(night.Place.Id);
                    if (!season.PlaceAnnounced(night.Place.Id))
                    {
                        announce.Add(night.Place.Id);
                    }
                }

                if (night.Tool != null)
                {
                    bool owned = night.ToolParcel == null || season.ParcelOpened(night.ToolParcel);
                    if (night.ToolParcel != null)
                    {
                        (owned ? ribbons : parcels).Add(night.ToolParcel);
                    }

                    if (owned)
                    {
                        tools.Add(night.Tool.Id);
                        foreach (var spot in night.Tool.Spots)
                        {
                            inReach.Add(spot.Id);
                        }
                    }
                }
            }

            // Spreads after the loop: a find shows only once its tool is owned, whatever night's spread it sits on.
            var found = new HashSet<string>(StringComparer.Ordinal);
            foreach (var night in table.Nights)
            {
                bool solved = Solved(night, inputs);
                if (!solved && night.CaseId != tonight)
                {
                    continue;
                }

                var finds = new List<string>();
                foreach (var find in season.Finds)
                {
                    if (find.CaseId == night.CaseId && inReach.Contains(find.SpotId))
                    {
                        finds.Add(find.SpotId);
                        found.Add(find.SpotId);
                    }
                }

                album.Add(solved ? PastSpread(night, inputs, finds) : TonightSpread(night, inputs, finds));
            }

            return new SeasonView(badge, pieces, segments, album, tonight, gifts, tools, places, announce, parcels,
                ribbons, inReach, found);
        }

        /// <summary>The shipped season for the lantern case today (case 01's row only).</summary>
        public static SeasonView ForLantern(StreetState street, LanternState current, LanternAnswers answers,
            SeasonSaveData season) =>
            Derive(SeasonNights.Season, SeasonInputs.ForLantern(street, current, answers, season));

        /// <summary>The badge's title step once <paramref name="solvedCases"/> are solved: the highest milestone reached.</summary>
        public static BadgeStep BadgeFor(SeasonTable table, IEnumerable<string> solvedCases)
        {
            var solved = new HashSet<string>(solvedCases ?? Array.Empty<string>(), StringComparer.Ordinal);
            var badge = BadgeStep.NewKid;
            foreach (var night in table.Nights)
            {
                if (solved.Contains(night.CaseId) && night.Title.HasValue && night.Title.Value > badge)
                {
                    badge = night.Title.Value;
                }
            }

            return badge;
        }

        /// <summary>
        /// A night's segment, from its own save: a small lantern per solved question, the big and spare ones with its
        /// stamp. Without a save on the device, a night the street remembers (and that is not being replayed) shows its
        /// big and spare lanterns lit.
        /// </summary>
        public static StringSegment Segment(SeasonNight night, SeasonPlay play, bool solvedOnStreet, bool open)
        {
            night = night ?? throw new ArgumentNullException(nameof(night));
            bool stamp = play != null ? play.Stamped : solvedOnStreet && !open;
            var lanterns = new List<SegmentLantern>(night.Questions.Count + night.SpareLanterns + 1);
            foreach (string question in night.Questions)
            {
                lanterns.Add(new SegmentLantern(SegmentLanternKind.Small, question, play != null && play.HasSolved(question)));
            }

            for (int i = 0; i < night.SpareLanterns; i++)
            {
                lanterns.Add(new SegmentLantern(SegmentLanternKind.Spare, null, stamp));
            }

            lanterns.Add(new SegmentLantern(SegmentLanternKind.Big, null, stamp));
            return new StringSegment(night.CaseId, open, lanterns);
        }

        private static bool Solved(SeasonNight night, SeasonInputs inputs) =>
            inputs.StreetSolved(night.CaseId) || (inputs.Save(night.CaseId)?.Stamped ?? false);

        private static bool Open(SeasonNight night, SeasonInputs inputs) =>
            string.Equals(inputs.CurrentCaseId, night.CaseId, StringComparison.Ordinal) &&
            !(inputs.Save(night.CaseId)?.Stamped ?? false);

        private static AlbumSpread PastSpread(SeasonNight night, SeasonInputs inputs, IReadOnlyList<string> finds)
        {
            var keys = night.Album;
            var pictures = new List<AlbumPicture>
            {
                new AlbumPicture(AlbumPictureKind.Porch, night.CaseId, keys.Porch),
                new AlbumPicture(AlbumPictureKind.Friend, night.Friend, keys.Friend),
                new AlbumPicture(AlbumPictureKind.Badge, night.BadgePiece, keys.Badge),
            };
            if (night.Gift != null)
            {
                pictures.Add(new AlbumPicture(AlbumPictureKind.Gift, night.Gift, keys.Gift));
            }

            if (night.Place != null)
            {
                pictures.Add(new AlbumPicture(AlbumPictureKind.Place, night.Place.Id, keys.Place));
            }

            // Per question: the stamped save's comic is the latest word; the kept page covers the rest (a replay open
            // or re-stamped with fewer questions, or no save on the device). Comics follow the notebook's order.
            var play = inputs.Save(night.CaseId);
            var merged = SeasonPage.Merge(night.CaseId, play != null && play.Stamped ? play.Comics : null,
                inputs.Season.Page(night.CaseId)?.Comics);
            var comics = new List<SeasonComic>(merged.Comics.Count);
            foreach (string question in night.Questions)
            {
                foreach (var comic in merged.Comics)
                {
                    if (comic.QuestionId == question)
                    {
                        comics.Add(comic);
                    }
                }
            }
            return new AlbumSpread(night.CaseId, keys.Title, false, pictures, Array.Empty<AlbumFrame>(), finds, comics);
        }

        private static AlbumSpread TonightSpread(SeasonNight night, SeasonInputs inputs, IReadOnlyList<string> finds)
        {
            // Only for things that are not clues and that the stamp is sure to bring: the porch, the friend, the gift.
            var frames = new List<AlbumFrame> { new AlbumFrame(AlbumPictureKind.Porch), new AlbumFrame(AlbumPictureKind.Friend) };
            if (night.Gift != null)
            {
                frames.Add(new AlbumFrame(AlbumPictureKind.Gift));
            }

            var comics = inputs.Save(night.CaseId)?.Comics ?? Array.Empty<SeasonComic>();
            return new AlbumSpread(night.CaseId, night.Album.Title, true, Array.Empty<AlbumPicture>(), frames, finds, comics);
        }
    }
}
