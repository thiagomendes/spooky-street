using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Parent;
using SpookyStreet.Core.Season;
using SpookyStreet.Core.Street;
using F = SpookyStreet.Tests.Core.SeasonFixtures;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// P1 of docs/progression-plan.md: the season core. Every subset of the fixture nights solved, with no night open,
    /// with tonight open and with each solved night replayed, proves the rules of §3.1–§3.7 and D38–D41, D44.
    /// </summary>
    public class SeasonProgressTests
    {
        /// <summary>One situation of the season: who is solved, which night is open, and what season.json holds.</summary>
        private sealed class Case
        {
            public int Mask;
            public string Open;
            public bool Replay;
            public bool ParcelOpened;
            public SeasonInputs Inputs;
            public SeasonView View;

            public bool Solved(SeasonNight night) => (Mask & (1 << Index(night))) != 0;

            public override string ToString() =>
                "solved {" + string.Join(", ", F.Nights.Where(Solved).Select(n => n.CaseId)) + "} open " + (Open ?? "none") +
                (Replay ? " (replay)" : "") + (ParcelOpened ? " parcel opened" : "");
        }

        private static int Index(SeasonNight night) => F.Nights.ToList().IndexOf(night);

        /// <summary>
        /// season.json as the game would leave it: every solved night's page kept, the parcel opened or not, and a find
        /// pasted on night 1's spread and on the latest one when the tool to make it is owned.
        /// </summary>
        private static SeasonSaveData SeasonFor(int mask, bool parcelOpened)
        {
            var data = SeasonSaveData.Empty;
            foreach (var night in F.Nights)
            {
                if ((mask & (1 << Index(night))) != 0)
                {
                    data = data.WithPage(night.CaseId, F.Finished(night).Comics);
                }
            }

            if (parcelOpened && (mask & 1) != 0)
            {
                data = data.WithParcelOpened(SeasonNights.JuneParcel).WithFind("ants", LanternCase.CaseId);
                data = data.WithFind("frog", Latest(mask).CaseId);
            }

            if ((mask & (1 << Index(F.Night3))) != 0)
            {
                data = data.WithFind("fx_glow", F.N3);
            }

            return data;
        }

        private static SeasonNight Latest(int mask) => F.Nights.Last(n => (mask & (1 << Index(n))) != 0);

        private static SeasonInputs Inputs(int mask, string open, SeasonPlay openPlay, SeasonSaveData season)
        {
            var street = new List<string>();
            var saves = new List<SeasonPlay>();
            foreach (var night in F.Nights)
            {
                bool solved = (mask & (1 << Index(night))) != 0;
                if (night.CaseId == open)
                {
                    if (solved)
                    {
                        street.Add(night.CaseId);
                    }

                    if (openPlay != null)
                    {
                        saves.Add(openPlay);
                    }
                }
                else if (solved)
                {
                    street.Add(night.CaseId);
                    saves.Add(F.Finished(night));
                }
            }

            return new SeasonInputs(street, saves, open, season);
        }

        /// <summary>Every subset × (no night open | each night open, as tonight or as a replay) × parcel opened or not.</summary>
        private static IEnumerable<Case> AllCases()
        {
            int nights = F.Nights.Count;
            for (int mask = 0; mask < 1 << nights; mask++)
            {
                foreach (bool parcel in new[] { false, true })
                {
                    var season = SeasonFor(mask, parcel);
                    yield return Make(mask, null, false, parcel, Inputs(mask, null, null, season));
                    foreach (var night in F.Nights)
                    {
                        bool replay = (mask & (1 << Index(night))) != 0;
                        // Open with its first question solved (a replay starts over; tonight is under way).
                        var play = F.Play(night, false, night.Questions.Take(1));
                        yield return Make(mask, night.CaseId, replay, parcel, Inputs(mask, night.CaseId, play, season));
                    }
                }
            }
        }

        private static Case Make(int mask, string open, bool replay, bool parcel, SeasonInputs inputs) =>
            new Case
            {
                Mask = mask, Open = open, Replay = replay, ParcelOpened = parcel, Inputs = inputs,
                View = SeasonProgress.Derive(F.Table, inputs),
            };

        [Test]
        public void NoRewardBeforeItsStamp()
        {
            foreach (var c in AllCases())
            {
                var v = c.View;
                foreach (var night in F.Nights)
                {
                    if (c.Solved(night))
                    {
                        continue;
                    }

                    string where = c + ", night " + night.CaseId;
                    CollectionAssert.DoesNotContain(v.BadgePieces, night.BadgePiece, where);
                    if (night.Gift != null)
                    {
                        CollectionAssert.DoesNotContain(v.ShelfGifts, night.Gift, where);
                    }

                    if (night.Place != null)
                    {
                        Assert.IsFalse(v.PlaceOpen(night.Place.Id), where);
                        CollectionAssert.DoesNotContain(v.PlacesToAnnounce, night.Place.Id, where);
                    }

                    if (night.Tool != null)
                    {
                        Assert.IsFalse(v.Owns(night.Tool.Id), where);
                        foreach (var spot in night.Tool.Spots)
                        {
                            Assert.IsFalse(v.CanLookCloser(spot.Id), where + " " + spot.Id);
                            Assert.IsFalse(v.Found(spot.Id), where + " " + spot.Id);
                        }
                    }

                    if (night.ToolParcel != null)
                    {
                        CollectionAssert.DoesNotContain(v.ParcelsWaiting, night.ToolParcel, where);
                        CollectionAssert.DoesNotContain(v.RibbonsTied, night.ToolParcel, where);
                    }

                    var spread = v.Spread(night.CaseId);
                    Assert.IsTrue(spread == null || (spread.Tonight && spread.Pictures.Count == 0), where);
                    var segment = v.Segment(night.CaseId);
                    Assert.IsTrue(segment == null || !segment.BigLit, where + ": the big lantern is the stamp");
                }

                var reached = F.Nights.Where(c.Solved).Select(n => n.Title).Where(t => t.HasValue).Select(t => t.Value);
                Assert.AreEqual(reached.Any() ? reached.Max() : BadgeStep.NewKid, v.Badge, c.ToString());
            }
        }

        [Test]
        public void EveryStampBringsItsNightsRewards()
        {
            foreach (var c in AllCases().Where(c => c.ParcelOpened == false))
            {
                foreach (var night in F.Nights.Where(c.Solved))
                {
                    string where = c + ", night " + night.CaseId;
                    CollectionAssert.Contains(c.View.BadgePieces, night.BadgePiece, where);
                    if (night.Gift != null)
                    {
                        CollectionAssert.Contains(c.View.ShelfGifts, night.Gift, where);
                    }

                    if (night.Place != null)
                    {
                        Assert.IsTrue(c.View.PlaceOpen(night.Place.Id), where);
                    }

                    if (night.Tool != null)
                    {
                        // A parcel's tool waits on the doormat until opened; a tool given in the ending is owned at once.
                        Assert.AreEqual(night.ToolParcel == null, c.View.Owns(night.Tool.Id), where);
                        Assert.AreEqual(night.ToolParcel != null, c.View.ParcelsWaiting.Contains(night.ToolParcel), where);
                    }
                }
            }
        }

        [Test]
        public void NothingIsLostOnReplayExceptThatNightsSegment()
        {
            foreach (var c in AllCases().Where(c => c.Replay))
            {
                var baseline = SeasonProgress.Derive(F.Table, Inputs(c.Mask, null, null, c.Inputs.Season));
                string where = c.ToString();
                Assert.AreEqual(baseline.Badge, c.View.Badge, where);
                CollectionAssert.AreEqual(baseline.BadgePieces, c.View.BadgePieces, where);
                CollectionAssert.AreEqual(baseline.ShelfGifts, c.View.ShelfGifts, where);
                CollectionAssert.AreEqual(baseline.ToolsOwned, c.View.ToolsOwned, where);
                CollectionAssert.AreEqual(baseline.PlacesOpen, c.View.PlacesOpen, where);
                CollectionAssert.AreEqual(baseline.PlacesToAnnounce, c.View.PlacesToAnnounce, where);
                CollectionAssert.AreEqual(baseline.ParcelsWaiting, c.View.ParcelsWaiting, where);
                CollectionAssert.AreEqual(baseline.RibbonsTied, c.View.RibbonsTied, where);
                Assert.IsNull(c.View.TonightCaseId, where + ": a replayed night is not tonight");
                Assert.AreEqual(Describe(baseline.Album), Describe(c.View.Album), where + ": album pages are kept");

                Assert.AreEqual(baseline.Segments.Count, c.View.Segments.Count, where);
                foreach (var segment in baseline.Segments)
                {
                    var now = c.View.Segment(segment.CaseId);
                    if (segment.CaseId == c.Open)
                    {
                        // The replayed segment rests: it lights again from the replay's own answers and stamp.
                        Assert.IsTrue(now.Open, where);
                        Assert.IsFalse(now.BigLit, where);
                        var night = F.Table.Night(c.Open);
                        foreach (string q in night.Questions)
                        {
                            Assert.AreEqual(q == night.Questions[0], now.SmallLit(q), where + " " + q);
                        }

                        Assert.IsFalse(now.Lanterns.Any(l => l.Kind == SegmentLanternKind.Spare && l.Lit), where);
                    }
                    else
                    {
                        Assert.AreEqual(Describe(segment), Describe(now), where + ": other segments stay lit");
                    }
                }
            }
        }

        [Test]
        public void ToolsAndRewardsOnlyGrowWithMoreNightsSolved()
        {
            // Monotonic over every pair S ⊆ T, including subsets that skip a night: a later title never loses an earlier
            // piece, and a tool once owned is never lost.
            var views = new Dictionary<(int, bool), SeasonView>();
            foreach (var c in AllCases().Where(c => c.Open == null))
            {
                views[(c.Mask, c.ParcelOpened)] = c.View;
            }

            foreach (var a in views)
            {
                foreach (var b in views)
                {
                    bool subset = (a.Key.Item1 & ~b.Key.Item1) == 0 && (!a.Key.Item2 || b.Key.Item2);
                    if (!subset)
                    {
                        continue;
                    }

                    string where = a.Key + " ⊆ " + b.Key;
                    Assert.LessOrEqual(a.Value.Badge, b.Value.Badge, where);
                    CollectionAssert.IsSubsetOf(a.Value.BadgePieces, b.Value.BadgePieces, where);
                    CollectionAssert.IsSubsetOf(a.Value.ShelfGifts, b.Value.ShelfGifts, where);
                    CollectionAssert.IsSubsetOf(a.Value.ToolsOwned, b.Value.ToolsOwned, where);
                    CollectionAssert.IsSubsetOf(a.Value.PlacesOpen, b.Value.PlacesOpen, where);
                    CollectionAssert.IsSubsetOf(a.Value.Album.Select(s => s.CaseId).ToList(),
                        b.Value.Album.Select(s => s.CaseId).ToList(), where);
                }
            }
        }

        [Test]
        public void TonightsFramesShowOnlyForTheOpenNightAndItsStampFillsEveryOne()
        {
            foreach (var c in AllCases())
            {
                string where = c.ToString();
                foreach (var spread in c.View.Album)
                {
                    if (!spread.Tonight)
                    {
                        Assert.IsEmpty(spread.EmptyFrames, where + ": a past night shows no gap");
                        Assert.IsTrue(spread.CanWatch, where);
                        continue;
                    }

                    Assert.AreEqual(c.Open, spread.CaseId, where + ": tonight is the open night");
                    Assert.IsFalse(c.Replay, where + ": a replayed night is a past spread");
                    Assert.IsFalse(spread.CanWatch, where);
                    Assert.IsEmpty(spread.Pictures, where);
                    CollectionAssert.AllItemsAreUnique(spread.EmptyFrames.Select(f => f.Kind).ToList(), where);
                    Assert.IsFalse(spread.EmptyFrames.Any(f => f.Kind == AlbumPictureKind.Badge), where);

                    // The stamp: tonight's save stamped. Every corner shown before is now a picture.
                    var night = F.Table.Night(c.Open);
                    var stamped = SeasonProgress.Derive(F.Table,
                        Inputs(c.Mask, c.Open, F.Finished(night), c.Inputs.Season));
                    var after = stamped.Spread(c.Open);
                    Assert.IsFalse(after.Tonight, where);
                    Assert.IsNull(stamped.TonightCaseId, where);
                    foreach (var frame in spread.EmptyFrames)
                    {
                        Assert.IsTrue(after.Pictures.Any(p => p.Kind == frame.Kind), where + " " + frame.Kind);
                    }
                }

                int tonight = c.View.Album.Count(s => s.Tonight);
                Assert.AreEqual(c.Open != null && !c.Replay ? 1 : 0, tonight, where);
                Assert.AreEqual(c.Open != null && !c.Replay ? c.Open : null, c.View.TonightCaseId, where);
            }
        }

        [Test]
        public void NoFutureNightIsHungOrShown()
        {
            foreach (var c in AllCases())
            {
                var expected = F.Nights.Where(n => c.Solved(n) || n.CaseId == c.Open).Select(n => n.CaseId).ToList();
                string where = c.ToString();
                CollectionAssert.AreEqual(expected, c.View.Album.Select(s => s.CaseId).ToList(), where + ": album in story order");
                CollectionAssert.AreEqual(expected, c.View.Segments.Select(s => s.CaseId).ToList(), where + ": string in story order");
                string paste = c.Open != null && !c.Replay ? c.Open : expected.LastOrDefault();
                Assert.AreEqual(paste, c.View.FindsPasteOn, where + ": a new find goes on tonight's spread, else the latest");
                foreach (var spread in c.View.Album)
                {
                    foreach (string find in spread.Finds)
                    {
                        Assert.IsTrue(c.View.Found(find), where + " " + find);
                    }
                }
            }
        }

        [Test]
        public void ASegmentHasOneSmallLanternPerQuestionAndTheBigOne()
        {
            foreach (var c in AllCases())
            {
                foreach (var segment in c.View.Segments)
                {
                    var night = F.Table.Night(segment.CaseId);
                    var small = segment.Lanterns.Where(l => l.Kind == SegmentLanternKind.Small).Select(l => l.QuestionId);
                    CollectionAssert.AreEqual(night.Questions, small.ToList(), c.ToString());
                    Assert.AreEqual(1, segment.Lanterns.Count(l => l.Kind == SegmentLanternKind.Big), c.ToString());
                    Assert.AreEqual(night.SpareLanterns, segment.Lanterns.Count(l => l.Kind == SegmentLanternKind.Spare));
                    foreach (var spare in segment.Lanterns.Where(l => l.Kind == SegmentLanternKind.Spare))
                    {
                        Assert.AreEqual(segment.BigLit, spare.Lit, "a spare lantern lights with the big one");
                    }

                    if (!segment.Open)
                    {
                        // A finished night: the big one and every solved question; a skipped extra stays plain.
                        Assert.IsTrue(segment.BigLit, c.ToString());
                        var save = F.Finished(night);
                        foreach (string q in night.Questions)
                        {
                            Assert.AreEqual(save.HasSolved(q), segment.SmallLit(q), c + " " + q);
                        }
                    }
                }
            }
        }

        [Test]
        public void AStaleSeasonFileGrantsNothingBeforeTheStamp()
        {
            // season.json left over from a New game cut short (the street was cleared, the season file was not yet):
            // the parcel opened, the door announced, finds on every night. None of it shows before the stamps again.
            var stale = SeasonSaveData.Empty.WithParcelOpened(SeasonNights.JuneParcel).WithPlaceAnnounced(SeasonNights.PipRoom)
                .WithFind("ants", LanternCase.CaseId).WithFind("fx_glow", F.N3).WithFind("snail", F.N2)
                .WithPage(LanternCase.CaseId, F.Finished(SeasonNights.Case01).Comics);
            foreach (var night in F.Nights)
            {
                var view = SeasonProgress.Derive(F.Table, Inputs(0, night.CaseId, SeasonPlay.Fresh(night.CaseId), stale));
                string where = "fresh " + night.CaseId;
                Assert.AreEqual(BadgeStep.NewKid, view.Badge, where);
                Assert.IsEmpty(view.ToolsOwned, where);
                Assert.IsEmpty(view.RibbonsTied, where);
                Assert.IsEmpty(view.ParcelsWaiting, where);
                Assert.IsEmpty(view.PlacesOpen, where);
                Assert.IsFalse(view.PipDoorOpen, where);
                Assert.IsFalse(view.Found("ants"), where);
                Assert.AreEqual(1, view.Album.Count, where);
                Assert.IsTrue(view.Album[0].Tonight, where);
                Assert.IsEmpty(view.Album[0].Finds, where);
                Assert.IsEmpty(view.Album[0].Comics, where);
            }

            // Night 1 solved again (no replay): the parcel the stale file says was opened is owned; finds of tools not
            // owned (the torch) or on spreads not shown (night 2) stay hidden.
            var one = SeasonProgress.Derive(F.Table, Inputs(1, null, null, stale));
            Assert.IsTrue(one.Owns(SeasonNights.Magnifier));
            CollectionAssert.AreEqual(new[] { "ants" }, one.Spread(LanternCase.CaseId).Finds);
            Assert.IsFalse(one.Found("fx_glow"));
            Assert.IsFalse(one.Found("snail"), "pasted on a night not shown");
        }

        [Test]
        public void FindsStayOnTheSpreadTheyWerePastedOn()
        {
            var season = SeasonSaveData.Empty.WithParcelOpened(SeasonNights.JuneParcel)
                .WithFind("ants", LanternCase.CaseId).WithFind("bee", F.N2).WithFind("ants", F.N2);
            var view = SeasonProgress.Derive(F.Table, Inputs(1, F.N2, F.Play(F.Night2, false, new string[0]), season));
            Assert.AreEqual(F.N2, view.TonightCaseId);
            CollectionAssert.AreEqual(new[] { "ants" }, view.Spread(LanternCase.CaseId).Finds, "a spot stays where it was first pasted");
            CollectionAssert.AreEqual(new[] { "bee" }, view.Spread(F.N2).Finds, "tonight's finds, with no frame kept for them");
            Assert.IsTrue(view.CanLookCloser("frog") && !view.Found("frog"));
            Assert.IsFalse(view.CanLookCloser("fx_glow"), "the torch is night 3's");
        }

        [Test]
        public void PlacesAreAnnouncedOnceAndStayOpen()
        {
            var view = SeasonProgress.Derive(F.Table, Inputs(1, null, null, SeasonSaveData.Empty));
            Assert.IsTrue(view.PipDoorOpen);
            Assert.IsTrue(view.NeedsAnnouncing(SeasonNights.PipRoom));
            var announced = SeasonSaveData.Empty.WithPlaceAnnounced(SeasonNights.PipRoom);
            view = SeasonProgress.Derive(F.Table, Inputs(1, null, null, announced));
            Assert.IsTrue(view.PipDoorOpen);
            Assert.IsFalse(view.NeedsAnnouncing(SeasonNights.PipRoom));
            view = SeasonProgress.Derive(F.Table, Inputs(1, LanternCase.CaseId, SeasonPlay.Fresh(LanternCase.CaseId), announced));
            Assert.IsTrue(view.PipDoorOpen, "a replay keeps Pip's door open");
        }

        [Test]
        public void NoCountIsReachableFromAnyChildFacingValue()
        {
            // D38: the child sees pictures, never numbers. Walk every public property reachable from the view (and from
            // the items of its lists): no number type, nothing that names a count, a total, an order or what is left, and
            // the grown-ups' counted lines are not reachable from it. A list's own length is the row of pictures drawn.
            var seen = new HashSet<Type>();
            var forbiddenNames = new[] { "count", "total", "number", "remaining", "left", "index", "order", "progress", "percent", "max" };
            var queue = new Queue<Type>();
            queue.Enqueue(typeof(SeasonView));
            while (queue.Count > 0)
            {
                var type = queue.Dequeue();
                if (!seen.Add(type))
                {
                    continue;
                }

                Assert.AreNotEqual(typeof(SeasonParentLines), type);
                Assert.AreNotEqual(typeof(SeasonParentTool), type);
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    string where = type.Name + "." + property.Name;
                    var t = property.PropertyType;
                    foreach (string bad in forbiddenNames)
                    {
                        StringAssert.DoesNotContain(bad, property.Name.ToLowerInvariant(), where);
                    }

                    Assert.IsFalse(IsNumber(t), where + " is a number");
                    var element = ElementType(t);
                    if (element != null)
                    {
                        Assert.IsFalse(IsNumber(element), where + " holds numbers");
                        t = element;
                    }

                    if (t.Namespace != null && t.Namespace.StartsWith("SpookyStreet", StringComparison.Ordinal) && !t.IsEnum)
                    {
                        queue.Enqueue(t);
                    }
                }
            }

            CollectionAssert.Contains(seen, typeof(AlbumSpread));
            CollectionAssert.Contains(seen, typeof(SegmentLantern));
        }

        [Test]
        public void TheGrownUpsLinesCountWhatTheChildNeverSees()
        {
            var season = SeasonSaveData.Empty.WithParcelOpened(SeasonNights.JuneParcel).WithFind("ants", LanternCase.CaseId)
                .WithFind("frog", LanternCase.CaseId).WithFind("fx_glow", F.N3);
            var lines = SeasonParentLines.From(F.Table, Inputs(0b101, null, null, season));
            Assert.AreEqual(2, lines.NightsSolved);
            Assert.AreEqual(2, lines.Tools.Count);
            Assert.AreEqual(SeasonNights.Magnifier, lines.Tools[0].Id);
            Assert.AreEqual(2, lines.Tools[0].Found);
            Assert.AreEqual(SeasonNights.LensSpotIds.Count, lines.Tools[0].Total);
            Assert.AreEqual(F.Torch, lines.Tools[1].Id);
            Assert.AreEqual(1, lines.Tools[1].Found);
            CollectionAssert.AreEqual(new[] { SeasonKeyNames.ParentPlaceRoom }, lines.PlaceKeys);

            var replaying = SeasonParentLines.From(F.Table, Inputs(1, LanternCase.CaseId, SeasonPlay.Fresh(LanternCase.CaseId), season));
            Assert.AreEqual(1, replaying.NightsSolved, "a replay keeps the night solved for grown-ups too");
            var none = SeasonParentLines.From(F.Table, Inputs(0, LanternCase.CaseId, null, season));
            Assert.AreEqual(0, none.NightsSolved);
            Assert.IsEmpty(none.Tools);
        }

        [Test]
        public void TheTableRefusesDuplicatesAndBadIds()
        {
            Assert.Throws<ArgumentException>(() => new SeasonTable(new[] { SeasonNights.Case01, SeasonNights.Case01 }));
            Assert.Throws<ArgumentException>(() => new SeasonSpot("a@b", "k"));
            Assert.Throws<ArgumentException>(() => new SeasonSpot("a|b", "k"));
            Assert.Throws<ArgumentException>(() => new SeasonNight("fx", "f", "p", BadgeStep.NewKid, null, 0, null, null,
                null, null, new SeasonAlbumKeys("t", "p", "f", "b", null, null)));
            Assert.AreEqual(F.Night2, F.Table.NextNight(new[] { LanternCase.CaseId }));
            Assert.AreEqual(SeasonNights.Case01, SeasonNights.Season.NextNight(null));
            Assert.IsNull(SeasonNights.Season.NextNight(new[] { LanternCase.CaseId }), "no night 2 until case 02 exists");
            Assert.AreSame(SeasonNights.MagnifierTool, F.Table.ToolOfSpot("owl_crest"));
        }

        private static bool IsNumber(Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) || t == typeof(uint) ||
                   t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte) || t == typeof(float) ||
                   t == typeof(double) || t == typeof(decimal);
        }

        private static Type ElementType(Type t)
        {
            if (t == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(t))
            {
                return null;
            }

            var generic = t.IsGenericType ? t : t.GetInterfaces().FirstOrDefault(i => i.IsGenericType);
            return generic?.GetGenericArguments()[0];
        }

        private static string Describe(IEnumerable<AlbumSpread> album) =>
            string.Join(" / ", album.Select(s =>
                s.CaseId + (s.Tonight ? " tonight" : "") + " [" + string.Join(",", s.Pictures.Select(p => p.Kind + ":" + p.Id + ":" + p.CaptionKey)) +
                "] frames [" + string.Join(",", s.EmptyFrames.Select(f => f.Kind)) + "] finds [" + string.Join(",", s.Finds) +
                "] comics [" + string.Join(";", s.Comics) + "]"));

        private static string Describe(StringSegment segment) =>
            segment.CaseId + (segment.Open ? " open" : "") + ": " +
            string.Join(",", segment.Lanterns.Select(l => l.Kind + (l.QuestionId ?? "") + (l.Lit ? "*" : "")));
    }

    /// <summary>The shipped season (case 01's row) and the lantern case's badge and string, read through it.</summary>
    public class SeasonCase01Tests
    {
        /// <summary>The formulas of LanternProgress before the season existed, kept here as the oracle.</summary>
        private static BadgeStep OldBadge(bool street, LanternState current) =>
            street || (current != null && current.Stamped) ? BadgeStep.JuniorDetective : BadgeStep.NewKid;

        private static (bool, bool, bool, bool) OldString(LanternState state)
        {
            state = state ?? LanternState.Empty;
            return (state.Has(LanternFact.SolvedWho), state.Has(LanternFact.SolvedWay), state.Has(LanternFact.SolvedWhy), state.Stamped);
        }

        private static IEnumerable<LanternState> States()
        {
            yield return null;
            yield return LanternState.Empty;
            foreach (var step in LanternPlay.Canonical().Steps)
            {
                yield return step.State;
            }

            var full = new LanternPlay();
            foreach (var action in LanternPlay.ClueActions)
            {
                full.Do(action);
            }

            full.Do(LanternPlay.SolveWho);
            full.Do(LanternPlay.SolveWay);
            full.Do(LanternPlay.SolveWhy);
            foreach (var step in full.Steps)
            {
                yield return step.State;
            }
        }

        [Test]
        public void TheBadgeAndTheStringReadThroughTheSeasonWithUnchangedResults()
        {
            foreach (var state in States())
            {
                foreach (bool street in new[] { false, true })
                {
                    Assert.AreEqual(OldBadge(street, state), LanternProgress.Badge(street, state), state + " street " + street);
                }

                var s = LanternString.For(state);
                Assert.AreEqual(OldString(state), (s.WhoLit, s.WayLit, s.WhyLit, s.BigLit), state?.ToString());
            }
        }

        [Test]
        public void TheShippedSeasonMatchesTheLanternCaseOnEveryStep()
        {
            foreach (var state in States())
            {
                foreach (bool remembered in new[] { false, true })
                {
                    var street = remembered ? StreetState.Empty.Remember(LanternCase.CaseId) : StreetState.Empty;
                    var view = SeasonProgress.ForLantern(street, state, null, SeasonSaveData.Empty);
                    string where = state + " street " + remembered;
                    Assert.AreEqual(LanternProgress.Badge(remembered, state), view.Badge, where);
                    Assert.AreEqual(LanternProgress.BadgeTitleKey(view.Badge), view.BadgeTitleKey, where);
                    var segment = view.Segment(LanternCase.CaseId);
                    var s = LanternString.For(state);
                    Assert.AreEqual(s.BigLit, segment.BigLit, where);
                    Assert.AreEqual(s.WhoLit, segment.SmallLit(LanternNotebook.QuestionWho), where);
                    Assert.AreEqual(s.WayLit, segment.SmallLit(LanternNotebook.QuestionWay), where);
                    Assert.AreEqual(s.WhyLit, segment.SmallLit(LanternNotebook.QuestionWhy), where);

                    bool solved = remembered || (state != null && state.Stamped);
                    Assert.AreEqual(solved, view.PipDoorOpen, where);
                    Assert.AreEqual(solved, view.JuneParcelWaiting, where + ": the parcel waits from the stamp on");
                    Assert.IsFalse(view.JuneRibbonTied, where);
                    Assert.IsFalse(view.Owns(SeasonNights.Magnifier), where + ": owned once the parcel is opened");
                    Assert.AreEqual(solved ? new[] { SeasonNights.JuneStarDrawing } : new string[0], view.ShelfGifts.ToArray(), where);
                    Assert.AreEqual(solved ? null : LanternCase.CaseId, view.TonightCaseId, where);
                    Assert.AreEqual(1, view.Album.Count, where + ": night 1 only, nothing of later nights");
                }
            }
        }

        [Test]
        public void TheParcelOpensIntoTheMagnifierAndItsRibbon()
        {
            var stamped = LanternPlay.Canonical().State;
            var street = StreetRules.Observe(StreetState.Empty, stamped);
            var season = SeasonSaveData.Empty.WithParcelOpened(SeasonNights.JuneParcel);
            var view = SeasonProgress.ForLantern(street, stamped, null, season);
            Assert.IsTrue(view.Owns(SeasonNights.Magnifier));
            Assert.IsTrue(view.JuneRibbonTied);
            Assert.IsFalse(view.JuneParcelWaiting);
            foreach (string spot in SeasonNights.LensSpotIds)
            {
                Assert.IsTrue(view.CanLookCloser(spot), spot);
                Assert.AreEqual("lens.find." + spot, SeasonNights.MagnifierTool.Spot(spot).PerceptionKey);
            }

            // A replay keeps the magnifier and the ribbon; the parcel does not come back.
            var replay = SeasonProgress.ForLantern(street, LanternState.Empty, null, season);
            Assert.IsTrue(replay.Owns(SeasonNights.Magnifier));
            Assert.IsTrue(replay.JuneRibbonTied);
            Assert.IsFalse(replay.JuneParcelWaiting);
            Assert.IsTrue(replay.Segment(LanternCase.CaseId).Open);
            Assert.IsFalse(replay.Segment(LanternCase.CaseId).BigLit, "only the string rests (D29)");
            Assert.AreEqual(BadgeStep.JuniorDetective, replay.Badge);
        }

        [Test]
        public void Case01sRowFollowsTheOwnersChoices()
        {
            var night = SeasonNights.Case01;
            Assert.AreEqual(LanternCase.CaseId, night.CaseId);
            Assert.AreEqual(BadgeStep.JuniorDetective, night.Title, "D44.4: Junior Detective on night 1");
            Assert.AreEqual("BadgeStar1", night.BadgePiece);
            CollectionAssert.AreEqual(new[] { LanternNotebook.QuestionWho, LanternNotebook.QuestionWay, LanternNotebook.QuestionWhy },
                night.Questions);
            Assert.AreEqual(SpookyStreet.Core.World.Case01Art.StringLanternCount, night.Questions.Count + night.SpareLanterns + 1,
                "segment 1 is the five-lantern string on the eave");
            Assert.AreEqual(SeasonNights.JuneParcel, night.ToolParcel, "D44.2: the magnifier comes in June's parcel");
            Assert.AreEqual(SeasonNights.PipRoom, night.Place.Id, "D44.3: Pip's room opens");
            Assert.AreEqual(SeasonNights.Bea, night.Place.AnnouncedBy);
            Assert.AreEqual(8, night.Tool.Spots.Count);
            Assert.AreEqual(1, SeasonNights.Season.Nights.Count, "only case 01's row is content");

            Assert.AreEqual("ui.badge.street_detective", LanternProgress.BadgeTitleKey(BadgeStep.StreetDetective));
            Assert.AreEqual("ui.badge.lane_detective", LanternProgress.BadgeTitleKey(BadgeStep.LaneDetective));
            Assert.AreEqual("ui.badge.candlebrook_detective", LanternProgress.BadgeTitleKey(BadgeStep.CandlebrookDetective));
            var keys = Enum.GetValues(typeof(BadgeStep)).Cast<BadgeStep>().Select(LanternProgress.BadgeTitleKey).ToList();
            CollectionAssert.AllItemsAreUnique(keys);
        }

        [Test]
        public void TheAlbumKeepsTheChildsComicsThroughAReplay()
        {
            var stamped = LanternPlay.Canonical();
            var answers = LanternAnswers.Empty
                .With(LanternNotebook.QuestionWho, LanternPlay.SolveWho.Stickers)
                .With(LanternNotebook.QuestionWay, LanternPlay.SolveWay.Stickers);
            var play = SeasonPlay.FromLantern(stamped.State, answers);
            Assert.AreEqual(2, play.Comics.Count);
            var street = StreetRules.Observe(StreetState.Empty, stamped.State);

            // Before the page is kept (a child who finished case 01 before this build): the stamped save draws it.
            var before = SeasonProgress.ForLantern(street, stamped.State, answers, SeasonSaveData.Empty);
            CollectionAssert.AreEqual(play.Comics, before.Spread(LanternCase.CaseId).Comics);
            var replayWithout = SeasonProgress.ForLantern(street, LanternState.Empty, null, SeasonSaveData.Empty);
            Assert.IsEmpty(replayWithout.Spread(LanternCase.CaseId).Comics, "nothing kept, nothing invented");

            var kept = SeasonSaveData.Empty.WithPage(play.CaseId, play.Comics);
            var replay = SeasonProgress.ForLantern(street, LanternState.Empty, null, kept);
            CollectionAssert.AreEqual(play.Comics, replay.Spread(LanternCase.CaseId).Comics);
            Assert.IsFalse(replay.Spread(LanternCase.CaseId).Tonight);

            // The replay is stamped again with only "who" placed: "way" stays on the page from the first time.
            var whoOnly = LanternAnswers.Empty.With(LanternNotebook.QuestionWho, LanternPlay.SolveWho.Stickers);
            var again = SeasonProgress.ForLantern(street, stamped.State, whoOnly, kept);
            CollectionAssert.AreEqual(play.Comics, again.Spread(LanternCase.CaseId).Comics, "nothing lost on replay");
        }
    }
}
