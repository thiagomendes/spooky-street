using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.Street;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Core
{
    /// <summary>Real files of a player of the knocks case (D42), as its builds wrote them.</summary>
    internal static class KnocksFixtures
    {
        public const string Dir = "saves";

        /// <summary>A schema-1 save (before the deduction notebook): mid-case, in the attic.</summary>
        public const string Schema1 = "{\"schemaVersion\":1,\"caseId\":\"c01\"," +
            "\"facts\":[\"c01.arrival.knocks_heard\",\"c01.plaza.bea_spoke\",\"c01.attic.entered\",\"c01.attic.sill_examined\"]," +
            "\"anchorId\":\"c01.anchor.attic\",\"notebook\":[]}";

        /// <summary>A schema-2 save, stamped (written by CaseSaveCodec.Serialize).</summary>
        public const string Schema2 = "{\n  \"schemaVersion\": 2,\n  \"caseId\": \"c01\",\n  \"facts\": [\n" +
            "    \"c01.arrival.knocks_heard\",\n    \"c01.plaza.bea_spoke\",\n    \"c01.plaza.vale_spoke\",\n" +
            "    \"c01.bench.view_checked\",\n    \"c01.attic.entered\",\n    \"c01.attic.june_found\",\n" +
            "    \"c01.foyer.front_open\",\n    \"c01.foyer.floor_hum\",\n    \"c01.workshop.cam_seen\",\n" +
            "    \"c01.workshop.arm_loose\",\n    \"c01.workshop.linked\",\n    \"c01.porch.owl_seen\",\n" +
            "    \"c01.workshop.owl_tested\",\n    \"c01.porch.case_closed\",\n    \"c01.solved.source\",\n" +
            "    \"c01.solved.entry\",\n    \"c01.solved.moved\",\n    \"c01.case.stamped\"\n  ],\n" +
            "  \"anchorId\": \"c01.anchor.blue_porch\",\n  \"notebook\": [],\n  \"answers\": []\n}";

        public const string Street = "{\"schemaVersion\": 1, \"solvedCases\": [\"c01\"], \"memories\": [" +
            "\"street.c01.booth_open\", \"street.c01.owl_bows\", \"street.c01.bea_owl_sticker\", " +
            "\"street.c01.front_door_open\", \"street.c01.june_outside\"]}";

        public const string Cutscenes = "{\"schemaVersion\": 1, \"seen\": [\"cs.c01.opening\", \"cs.c01.reveal\"]}";

        public const string Keepsakes = "{\"schemaVersion\": 1, \"foundBats\": [\"bat.lantern_lane.02\", \"bat.lantern_lane.09\"]}";

        public const string Neighbourhood = "{\"schemaVersion\": 1, \"lanternShape\": \"owl\", \"lanternColour\": \"plum\", " +
            "\"doorVisits\": [\"street.free.door.ghost\", \"street.free.door.pearl\"]}";

        public static string P(string name) => Path.Combine(Dir, name);

        public static MemorySaveFileSystem Player(string caseSave, bool withPrevious = false)
        {
            var fs = new MemorySaveFileSystem();
            fs.Files[P("case-c01.json")] = caseSave;
            if (withPrevious)
            {
                fs.Files[P("case-c01.prev.json")] = Schema1;
            }

            fs.Files[P("street.json")] = Street;
            fs.Files[P("case-c01-cutscenes.json")] = Cutscenes;
            fs.Files[P("keepsakes.json")] = Keepsakes;
            fs.Files[P("neighbourhood.json")] = Neighbourhood;
            return fs;
        }
    }

    public class LanternSaveCodecTests
    {
        [Test]
        public void RoundTripsEveryField()
        {
            var play = LanternPlay.Canonical();
            var answers = LanternAnswers.Empty.With(N.QuestionWho, new[] { N.WindowGirl, N.StarLantern, N.SmallPrints })
                .With(N.QuestionWay, new[] { N.ValeWatch, N.SmallPrints });
            string json = LanternSaveCodec.Serialize(LanternSaveData.FromState(play.State, LanternAnchors.Loft, answers));
            StringAssert.Contains("\"schemaVersion\": 1", json);
            StringAssert.Contains("\"caseId\": \"c01-lantern\"", json);
            StringAssert.Contains("\"c01.side.gate_examined\"", json);
            StringAssert.Contains("\"anchorId\": \"c01.anchor.loft\"", json);
            StringAssert.Contains("\"c01.note.q_who=c01.sticker.window_girl+c01.sticker.star_lantern+c01.sticker.small_prints\"", json);

            var read = LanternSaveCodec.Read(json);
            Assert.AreEqual(CaseSaveStatus.Ok, read.Status);
            Assert.IsEmpty(read.Issues);
            CollectionAssert.AreEqual(play.State.Facts, read.Data.ToState().Facts);
            CollectionAssert.AreEqual(answers.Get(N.QuestionWho), read.Data.ToAnswers().Get(N.QuestionWho));
            Assert.AreEqual(json, LanternSaveCodec.Serialize(read.Data), "deterministic output");
        }

        [Test]
        public void AKnocksSaveIsNeverReadAsLanternProgress()
        {
            // Both shipped knocks schemas are real (the knocks codec still reads them) and foreign to the lantern codec,
            // even though three fact IDs are spelled the same.
            foreach (string knocks in new[] { KnocksFixtures.Schema1, KnocksFixtures.Schema2 })
            {
                Assert.AreEqual(CaseSaveStatus.Ok, CaseSaveCodec.Read(knocks).Status);
                Assert.AreEqual(CaseSaveStatus.Corrupt, LanternSaveCodec.Read(knocks).Status);
                Assert.AreEqual(SaveCheck.Invalid, LanternSaveCodec.Check(knocks));
            }

            // Even copied into the lantern slot (latest and previous), it is not continued.
            var fs = new MemorySaveFileSystem();
            var paths = LanternSaveStore.PathsFor(KnocksFixtures.Dir);
            fs.Files[paths.Latest] = KnocksFixtures.Schema2;
            fs.Files[paths.Previous] = KnocksFixtures.Schema1;
            var resume = new LanternSaveStore(fs, KnocksFixtures.Dir).Load();
            Assert.IsFalse(resume.CanContinue);
            Assert.AreEqual(SaveLoadStatus.Unreadable, resume.Status);
            Assert.AreEqual(0, resume.State.Count);
        }

        [Test]
        public void ValidationDropsUnknownFactsRepairsTheAnchorAndTheStamp()
        {
            string json = "{\"schemaVersion\": 1, \"caseId\": \"c01-lantern\", \"facts\": [\"c01.porch.window_girl\", " +
                          "\"c01.workshop.linked\", \"c01.case.stamped\", \"c01.porch.window_girl\"], \"anchorId\": \"c01.anchor.workshop\", " +
                          "\"notebook\": [\"c01.sticker.cloth\"], \"answers\": [\"c01.note.q_who=c01.sticker.window_girl\"]}";
            var read = LanternSaveCodec.Read(json);
            Assert.AreEqual(CaseSaveStatus.Ok, read.Status);
            var state = read.Data.ToState();
            Assert.IsTrue(state.Has(LanternFact.WindowGirl));
            Assert.IsFalse(state.Stamped, "a stamp without both deductions and June is dropped");
            Assert.AreEqual(LanternAnchors.Fallback, read.Data.AnchorId);
            CollectionAssert.AreEqual(new[] { N.WindowGirl }, read.Data.NotebookEntries);
            Assert.IsEmpty(read.Data.Answers);
            Assert.IsTrue(read.Issues.Any(i => i.Contains("dropped unknown fact c01.workshop.linked")), string.Join("; ", read.Issues));
            Assert.IsTrue(read.Issues.Any(i => i.StartsWith("dropped answer")), string.Join("; ", read.Issues));
        }

        [Test]
        public void NewerAndBrokenFilesAreToldApart()
        {
            Assert.AreEqual(CaseSaveStatus.NewerSchema,
                LanternSaveCodec.Read("{\"schemaVersion\": 2, \"caseId\": \"c01-lantern\"}").Status);
            Assert.AreEqual(CaseSaveStatus.Corrupt, LanternSaveCodec.Read("{\"schemaVersion\": 1, \"caseId\": \"c01-lan").Status);
            Assert.AreEqual(CaseSaveStatus.Corrupt, LanternSaveCodec.Read("{\"schemaVersion\": 1, \"caseId\": \"c01-lantern\"}").Status);
            Assert.AreEqual(CaseSaveStatus.Corrupt, LanternSaveCodec.Read("[]").Status);
        }

        [Test]
        public void TheStoreSurvivesACrashAtEveryStepOfAWrite()
        {
            var baseline = new MemorySaveFileSystem();
            var first = new LanternSaveStore(baseline, KnocksFixtures.Dir);
            var half = new LanternPlay();
            half.Do(LanternActionKind.Intro);
            half.Do(LanternActionKind.LookUp);
            Assert.IsTrue(first.Save(half.State, LanternAnchors.Porch));
            var done = LanternPlay.Canonical().State;
            for (int crashAt = 0; crashAt < 6; crashAt++)
            {
                var fs = baseline.Clone();
                var store = new LanternSaveStore(fs, KnocksFixtures.Dir);
                fs.CrashAfter = fs.Operations + crashAt;
                try
                {
                    store.Save(done, LanternAnchors.Loft);
                }
                catch (SimulatedCrash)
                {
                }

                fs.CrashAfter = -1;
                var after = new LanternSaveStore(fs, KnocksFixtures.Dir).Load();
                Assert.IsTrue(after.CanContinue, "crash at " + crashAt);
                Assert.IsTrue(after.State.Has(LanternFact.WindowGirl), "crash at " + crashAt);
                Assert.IsTrue(!after.State.Stamped || after.State.HasAll(LanternCase.StampRequires));
            }
        }

        [Test]
        public void ReplayStartsTheCaseFreshAtThePorch()
        {
            var fs = new MemorySaveFileSystem();
            var store = new LanternSaveStore(fs, KnocksFixtures.Dir);
            store.Save(LanternPlay.Canonical().State, LanternAnchors.Loft);
            store.Replay();
            var resume = store.Load();
            Assert.IsTrue(resume.CanContinue);
            Assert.AreEqual(0, resume.State.Count);
            Assert.AreEqual(LanternAnchors.Start, resume.AnchorId);
        }
    }

    public class KnocksCaseRetirementTests
    {
        private const string Dir = KnocksFixtures.Dir;

        private static string P(string name) => KnocksFixtures.P(name);

        private static void AssertRetired(MemorySaveFileSystem fs, string expectedRetired, string because)
        {
            Assert.IsFalse(KnocksCaseRetirement.Pending(fs, Dir), because);
            Assert.AreEqual(expectedRetired, fs.Files[P("case-c01.retired.json")], because + ": the knocks save is kept as it was");
            foreach (string gone in new[]
                     {
                         "case-c01.json", "case-c01.prev.json", "case-c01.tmp", "case-c01-cutscenes.json",
                         "case-c01-cutscenes.prev.json", "case-c01-cutscenes.tmp",
                     })
            {
                Assert.IsFalse(fs.Exists(P(gone)), because + ": " + gone);
            }

            var street = new StreetStore(fs, Dir).Load();
            Assert.IsTrue(street.IsEmpty, because + ": the street forgets the knocks case " + street);

            // No stale copy can bring the knocks case back: lose the latest street file and recover from what is left.
            var lost = fs.Clone();
            lost.Files.Remove(P("street.json"));
            Assert.IsTrue(new StreetStore(lost, Dir).Load().IsEmpty, because + ": recovery after losing street.json");
            Assert.AreEqual(KnocksFixtures.Keepsakes, fs.Files[P("keepsakes.json")], because + ": keepsakes kept");
            Assert.AreEqual(KnocksFixtures.Neighbourhood, fs.Files[P("neighbourhood.json")], because + ": doors and lantern kept");
            Assert.IsFalse(new LanternSaveStore(fs, Dir).Load().CanContinue, because + ": the new case starts fresh");
            Assert.IsTrue(KnocksCaseRetirement.NewMysteryWaiting(fs, Dir), because + ": the Continue card");
        }

        [Test]
        public void Schema1AndSchema2KnocksSavesRetireWithAFreshLanternCase()
        {
            foreach (string save in new[] { KnocksFixtures.Schema1, KnocksFixtures.Schema2 })
            {
                var fs = KnocksFixtures.Player(save);
                Assert.IsTrue(KnocksCaseRetirement.Pending(fs, Dir));
                var result = KnocksCaseRetirement.Run(fs, Dir);
                Assert.IsTrue(result.Ran);
                Assert.IsTrue(result.StreetChanged);
                AssertRetired(fs, save, "schema " + (save == KnocksFixtures.Schema1 ? 1 : 2));

                var again = KnocksCaseRetirement.Run(fs, Dir);
                Assert.IsFalse(again.Ran, "it runs once");
                Assert.IsEmpty(again.Steps);
            }
        }

        [Test]
        public void ACrashAtEveryFileStepIsFinishedByTheNextLoad()
        {
            foreach (bool withPrevious in new[] { false, true })
            {
                var reference = KnocksFixtures.Player(KnocksFixtures.Schema2, withPrevious);
                KnocksCaseRetirement.Run(reference, Dir);
                int steps = reference.Operations;
                Assert.Greater(steps, 4);

                for (int crashAt = 0; crashAt <= steps; crashAt++)
                {
                    var fs = KnocksFixtures.Player(KnocksFixtures.Schema2, withPrevious);
                    fs.CrashAfter = crashAt;
                    bool crashed = false;
                    try
                    {
                        KnocksCaseRetirement.Run(fs, Dir);
                    }
                    catch (SimulatedCrash)
                    {
                        crashed = true;
                    }

                    fs.CrashAfter = -1;
                    string because = "crash at " + crashAt + (withPrevious ? " (with previous copy)" : "");
                    Assert.IsTrue(KnocksCaseRetirement.NewMysteryWaiting(fs, Dir), because);
                    if (crashed)
                    {
                        // Until the commit, the knocks slot is still there, so the retirement is still pending.
                        Assert.IsTrue(KnocksCaseRetirement.Pending(fs, Dir) || fs.Exists(P("case-c01.retired.json")), because);
                    }

                    KnocksCaseRetirement.Run(fs, Dir);
                    AssertRetired(fs, KnocksFixtures.Schema2, because);
                }
            }
        }

        [Test]
        public void OnlyAPreviousCopyLeftIsRetiredToo()
        {
            var fs = KnocksFixtures.Player(KnocksFixtures.Schema2, withPrevious: true);
            fs.Files.Remove(P("case-c01.json"));
            Assert.IsTrue(KnocksCaseRetirement.Pending(fs, Dir));
            KnocksCaseRetirement.Run(fs, Dir);
            AssertRetired(fs, KnocksFixtures.Schema1, "previous only");
        }

        [Test]
        public void NoKnocksSaveMeansNothingToDo()
        {
            var fs = new MemorySaveFileSystem();
            fs.Files[P("keepsakes.json")] = KnocksFixtures.Keepsakes;
            var result = KnocksCaseRetirement.Run(fs, Dir);
            Assert.IsFalse(result.Ran);
            Assert.AreEqual(0, fs.Operations);
            Assert.IsFalse(KnocksCaseRetirement.NewMysteryWaiting(fs, Dir), "a new player sees no card");
        }

        [Test]
        public void TheLanternCasesOwnProgressIsNeverTouchedAfterwards()
        {
            var fs = KnocksFixtures.Player(KnocksFixtures.Schema2);
            KnocksCaseRetirement.Run(fs, Dir);

            // Continue on the card starts the lantern case; the child plays it to the stamp; the street remembers it.
            var store = new LanternSaveStore(fs, Dir);
            store.StartFresh();
            Assert.IsFalse(KnocksCaseRetirement.NewMysteryWaiting(fs, Dir), "the card goes once the new case is started");
            var stamped = LanternPlay.Canonical().State;
            store.Save(stamped, LanternAnchors.Porch);
            var street = new StreetStore(fs, Dir);
            street.Load();
            Assert.IsTrue(street.Observe(stamped));
            fs.Files[P("case-c01-lantern-cutscenes.json")] = KnocksFixtures.Cutscenes;
            var before = new Dictionary<string, string>(fs.Files);

            var later = KnocksCaseRetirement.Run(fs, Dir);
            Assert.IsFalse(later.Ran);
            CollectionAssert.AreEquivalent(before, fs.Files);
            var remembered = new StreetStore(fs, Dir).Load();
            Assert.IsTrue(remembered.HasSolved(LanternCase.CaseId));
            Assert.IsTrue(remembered.Remembers(StreetMemory.OwlShow));
            Assert.IsTrue(new LanternSaveStore(fs, Dir).Load().State.Stamped);
        }

        [Test]
        public void TheStreetKeepsEveryMemoryThatIsNotTheKnocksCases()
        {
            var lantern = StreetState.Empty.Remember(LanternCase.CaseId);
            var both = StreetState.From(new[] { CaseDefinition.CaseId, LanternCase.CaseId },
                StreetMemories.ForCase(CaseDefinition.CaseId).Concat(StreetMemories.ForCase(LanternCase.CaseId)));
            var without = StreetRules.WithoutKnocksCase(both);
            Assert.AreEqual(lantern, without);
            Assert.AreSame(without, StreetRules.WithoutKnocksCase(without), "idempotent");
            Assert.IsFalse(without.HasSolved(CaseDefinition.CaseId));
        }
    }
}
