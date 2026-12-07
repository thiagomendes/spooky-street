using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.Season;

namespace SpookyStreet.Tests.Core
{
    /// <summary>season.json (plan §3.4, P1): codec, old and newer files, New game and Replay, and a crash at every file step.</summary>
    public class SeasonSaveTests
    {
        private const string Dir = "saves";

        private static string P(string name) => System.IO.Path.Combine(Dir, name);

        private static readonly SeasonSaveData Rich = SeasonSaveData.Empty
            .WithParcelOpened(SeasonNights.JuneParcel)
            .WithFind("ants", LanternCase.CaseId)
            .WithFind("owl_crest", LanternCase.CaseId)
            .WithPlaceAnnounced(SeasonNights.PipRoom)
            .WithPage(LanternCase.CaseId, new[]
            {
                new SeasonComic(LanternNotebook.QuestionWho, new[] { "c01.st.a", "c01.st.b" }),
                new SeasonComic(LanternNotebook.QuestionWay, new[] { "c01.st.c" }),
            });

        [Test]
        public void CodecRoundTripsEveryField()
        {
            string json = SeasonCodec.Serialize(Rich);
            StringAssert.Contains("\"schemaVersion\": 1", json);
            StringAssert.Contains("\"ants@c01-lantern\"", json);
            StringAssert.Contains("\"parcel.june_magnifier\"", json);
            StringAssert.Contains("\"place.pip_room\"", json);
            StringAssert.Contains("\"c01-lantern|c01.note.q_who=c01.st.a+c01.st.b\"", json);
            Assert.IsTrue(SeasonCodec.TryRead(json, out var read, out bool newer));
            Assert.IsFalse(newer);
            Assert.AreEqual(Rich, read);
            Assert.AreEqual(json, SeasonCodec.Serialize(read), "deterministic output");
            Assert.AreEqual(SaveCheck.Valid, SeasonCodec.Check(json));

            // A page kept with no comics (a night stamped with none placed) survives too.
            var bare = SeasonSaveData.Empty.WithPage("fx02", new SeasonComic[0]);
            Assert.IsTrue(SeasonCodec.TryRead(SeasonCodec.Serialize(bare), out var back, out _));
            Assert.AreEqual(bare, back);
        }

        [Test]
        public void TheFileHoldsIdsOnlyAndNoNumberButItsSchema()
        {
            string json = SeasonCodec.Serialize(Rich);
            var root = SaveJsonReader.ParseObject(json);
            CollectionAssert.AreEquivalent(new[] { "schemaVersion", "lensFinds", "openedParcels", "announcedPlaces", "albumPages" },
                root.Keys);
            foreach (var pair in root)
            {
                if (pair.Key != "schemaVersion")
                {
                    Assert.IsInstanceOf<List<object>>(pair.Value, pair.Key + ": lists of stable IDs, no counter");
                }
            }
        }

        [Test]
        public void BrokenNewerAndOddFilesAreJudged()
        {
            Assert.AreEqual(SaveCheck.Invalid, SeasonCodec.Check("{"));
            Assert.AreEqual(SaveCheck.Invalid, SeasonCodec.Check("[]"));
            Assert.AreEqual(SaveCheck.Invalid, SeasonCodec.Check("{\"schemaVersion\": 1}"));
            Assert.AreEqual(SaveCheck.Invalid, SeasonCodec.Check("{\"lensFinds\": []}"));
            Assert.AreEqual(SaveCheck.Newer, SeasonCodec.Check("{\"schemaVersion\": 2, \"future\": true}"));

            // Malformed entries are dropped, never thrown on; a spot stays on the first spread it was pasted on.
            const string odd = "{\"schemaVersion\": 1, \"lensFinds\": [\"ants@c01-lantern\", \"@x\", \"y@\", \"a@b@c\", \"p|q@r\", \"ants@fx02\"]," +
                               " \"openedParcels\": [\"\", \"a|b\", \"parcel.june_magnifier\"], \"announcedPlaces\": []," +
                               " \"albumPages\": [\"|q=a\", \"x@y|q=a\", \"c01-lantern|nonsense\", \"c01-lantern|q=\", \"c01-lantern|q=a\"]}";
            Assert.IsTrue(SeasonCodec.TryRead(odd, out var read, out _));
            CollectionAssert.AreEqual(new[] { new SeasonFind("ants", LanternCase.CaseId) }, read.Finds);
            CollectionAssert.AreEqual(new[] { SeasonNights.JuneParcel }, read.OpenedParcels);
            Assert.AreEqual(1, read.Pages.Count);
            CollectionAssert.AreEqual(new[] { new SeasonComic("q", new[] { "a" }) }, read.Pages[0].Comics);
        }

        [Test]
        public void AnAbsentFileMeansNothingFoundYet()
        {
            var fs = new MemorySaveFileSystem();
            var store = new SeasonStore(fs, Dir);
            Assert.AreEqual(SeasonSaveData.Empty, store.Load());
            Assert.AreEqual(SaveLoadStatus.Empty, store.LoadStatus);
            Assert.IsEmpty(fs.Files, "loading writes nothing");
            Assert.IsTrue(store.AnnouncePlace(SeasonNights.PipRoom));
            Assert.IsTrue(fs.Files.ContainsKey(P("season.json")));
            Assert.IsFalse(store.AnnouncePlace(SeasonNights.PipRoom), "nothing new, nothing written");
        }

        [Test]
        public void RecordsAreWrittenOnceAndReadBack()
        {
            var fs = new MemorySaveFileSystem();
            var store = new SeasonStore(fs, Dir);
            store.Load();
            Assert.IsTrue(store.OpenParcel(SeasonNights.JuneParcel));
            Assert.IsTrue(store.RecordFind("ants", LanternCase.CaseId));
            int ops = fs.Operations;
            Assert.IsFalse(store.RecordFind("ants", "fx02"), "found once, pasted once");
            Assert.IsFalse(store.OpenParcel(SeasonNights.JuneParcel));
            Assert.AreEqual(ops, fs.Operations, "no write when nothing changed");

            var unstamped = SeasonPlay.FromLantern(LanternState.Empty);
            Assert.IsFalse(store.KeepPage(unstamped), "only a stamped night keeps a page");
            var stamped = LanternPlay.Canonical().State;
            var answers = LanternAnswers.Empty.With(LanternNotebook.QuestionWho, LanternPlay.SolveWho.Stickers);
            Assert.IsTrue(store.KeepPage(SeasonPlay.FromLantern(stamped, answers)));
            Assert.IsFalse(store.KeepPage(SeasonPlay.FromLantern(stamped, answers)));

            var again = new SeasonStore(fs, Dir).Load();
            Assert.AreEqual(store.Data, again);
            Assert.IsTrue(again.ParcelOpened(SeasonNights.JuneParcel));
            Assert.AreEqual(LanternCase.CaseId, again.FindOf("ants").CaseId);
            CollectionAssert.AreEqual(LanternPlay.SolveWho.Stickers, again.Page(LanternCase.CaseId).Comics[0].Stickers);
        }

        [Test]
        public void AReStampWithFewerComicsNeverTakesAComicAway()
        {
            var who = new SeasonComic(LanternNotebook.QuestionWho, new[] { "a" });
            var way = new SeasonComic(LanternNotebook.QuestionWay, new[] { "b" });
            var why = new SeasonComic(LanternNotebook.QuestionWhy, new[] { "c" });
            var whoAgain = new SeasonComic(LanternNotebook.QuestionWho, new[] { "a", "d" });
            var data = SeasonSaveData.Empty.WithPage(LanternCase.CaseId, new[] { who, way, why })
                .WithPage(LanternCase.CaseId, new[] { whoAgain, way });
            CollectionAssert.AreEquivalent(new[] { whoAgain, way, why }, data.Page(LanternCase.CaseId).Comics,
                "the newer comic replaces its question's; the extra solved the first time stays");
            Assert.AreSame(data, data.WithPage(LanternCase.CaseId, new[] { way }), "nothing new");
        }

        [Test]
        public void ReplayKeepsTheSeasonAndNewGameClearsIt()
        {
            var fs = new MemorySaveFileSystem();
            var store = new SeasonStore(fs, Dir);
            store.Load();
            store.OpenParcel(SeasonNights.JuneParcel);
            store.RecordFind("ants", LanternCase.CaseId);
            var before = new Dictionary<string, string>(fs.Files);
            Assert.AreEqual(store.Data, store.Replay(SeasonPlay.FromLantern(LanternState.Empty)));
            Assert.AreEqual(store.Data, store.Replay(null));
            CollectionAssert.AreEquivalent(before, fs.Files, "a replay of an unfinished night writes nothing");

            // A night finished before season.json existed: the replay keeps its comics before the case save resets.
            var answers = LanternAnswers.Empty.With(LanternNotebook.QuestionWho, LanternPlay.SolveWho.Stickers);
            var kept = store.Replay(SeasonPlay.FromLantern(LanternPlay.Canonical().State, answers));
            Assert.IsNotNull(kept.Page(LanternCase.CaseId));
            Assert.AreEqual(kept, new SeasonStore(fs, Dir).Load());

            store.Reset();
            Assert.AreEqual(SeasonSaveData.Empty, store.Data);
            Assert.AreEqual(SeasonSaveData.Empty, new SeasonStore(fs, Dir).Load(), "D31: a New game forgets the season");
        }

        [Test]
        public void ANewerFileIsKeptUntouchedUntilANewGame()
        {
            var fs = new MemorySaveFileSystem();
            const string future = "{\"schemaVersion\": 9, \"lensFinds\": [\"ants@c01-lantern\"]}";
            fs.Files[P("season.json")] = future;
            var store = new SeasonStore(fs, Dir);
            Assert.AreEqual(SeasonSaveData.Empty, store.Load());
            Assert.AreEqual(SaveLoadStatus.Newer, store.LoadStatus);
            Assert.IsTrue(store.WritesBlocked);
            Assert.IsTrue(store.OpenParcel(SeasonNights.JuneParcel), "the session remembers it");
            Assert.AreEqual(future, fs.Files[P("season.json")], "never written over");

            store.Reset();
            Assert.AreEqual(future, fs.Files[P("season.kept.json")], "set aside, not lost");
            Assert.AreEqual(SeasonSaveData.Empty, new SeasonStore(fs, Dir).Load());
        }

        [Test]
        public void TheSeasonSurvivesACrashAtEveryFileStep()
        {
            var stamped = SeasonPlay.FromLantern(LanternPlay.Canonical().State,
                LanternAnswers.Empty.With(LanternNotebook.QuestionWho, LanternPlay.SolveWho.Stickers));
            var steps = new (string Name, Action<SeasonStore> Act)[]
            {
                ("parcel", s => s.OpenParcel(SeasonNights.JuneParcel)),
                ("find", s => s.RecordFind("ants", LanternCase.CaseId)),
                ("announce", s => s.AnnouncePlace(SeasonNights.PipRoom)),
                ("page", s => s.KeepPage(stamped)),
                ("new game", s => s.Reset()),
            };

            foreach (var step in steps)
            {
                for (int warmups = 0; warmups < 3; warmups++)
                {
                    // warmups: earlier writes (0: no file yet; 1: no previous copy; 2: a full rotation).
                    var baseline = new MemorySaveFileSystem();
                    var setup = new SeasonStore(baseline, Dir);
                    setup.Load();
                    if (warmups > 0)
                    {
                        setup.RecordFind("frog", LanternCase.CaseId);
                    }

                    if (warmups > 1)
                    {
                        setup.RecordFind("bee", LanternCase.CaseId);
                    }

                    var before = new SeasonStore(baseline.Clone(), Dir).Load();
                    var clean = baseline.Clone();
                    var cleanStore = new SeasonStore(clean, Dir);
                    cleanStore.Load();
                    step.Act(cleanStore);
                    var after = new SeasonStore(clean, Dir).Load();
                    Assert.IsTrue(!before.Equals(after) || (step.Name == "new game" && warmups == 0),
                        step.Name + ": the step records something");

                    for (int crashAt = 0; crashAt < 8; crashAt++)
                    {
                        var fs = baseline.Clone();
                        fs.CrashAfter = crashAt;
                        var store = new SeasonStore(fs, Dir);
                        store.Load();
                        bool crashed = false;
                        try
                        {
                            step.Act(store);
                        }
                        catch (SimulatedCrash)
                        {
                            crashed = true;
                        }

                        fs.CrashAfter = -1;
                        var resume = new SeasonStore(fs, Dir);
                        var data = resume.Load();
                        string where = $"{step.Name}, warmups {warmups}, crash at {crashAt}";
                        Assert.AreNotEqual(SaveLoadStatus.Unreadable, resume.LoadStatus, where);
                        Assert.AreNotEqual(SaveLoadStatus.Newer, resume.LoadStatus, where);
                        if (!crashed)
                        {
                            Assert.AreEqual(after, data, where);
                        }
                        else
                        {
                            // Interrupted: the season is as before the step or as after it, never anything else.
                            Assert.IsTrue(data.Equals(before) || data.Equals(after), where + " → " + data);
                        }

                        // And the next write after the crash goes through and reads back.
                        resume.RecordFind("mushrooms", LanternCase.CaseId);
                        Assert.IsTrue(new SeasonStore(fs, Dir).Load().Found("mushrooms"), where + ": writes again");
                    }
                }
            }
        }
    }
}
