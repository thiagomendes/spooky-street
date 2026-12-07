using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.World;
using NotebookKeys = SpookyStreet.Core.Localization.LocalizationKeys.Notebook;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The lantern case's pieces the world package wires (build plan WP4): every sticker has a memory and pictures in the
    /// puppet atlas, every place has a picture, Continue's recap and line follow the lantern save, and the side gate's
    /// creak calls only while it is still unseen.
    /// </summary>
    public class LanternWiringTests
    {
        private static LanternAction A(LanternActionKind kind) => LanternAction.Of(kind);

        private static readonly LanternAction[] Canonical =
        {
            A(LanternActionKind.Intro), A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp),
            LanternAction.Talk(LanternWitness.Vale), A(LanternActionKind.LookAtGate), A(LanternActionKind.LookAtPrints),
            LanternAction.Solve(N.QuestionWho, new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }),
            LanternAction.Solve(N.QuestionWay, new[] { N.ValeWatch, N.SideGate }),
            LanternAction.Talk(LanternWitness.June),
        };

        private static LanternState Play(int count)
        {
            var state = LanternState.Empty;
            for (int i = 0; i < count && i < Canonical.Length; i++)
            {
                state = state.Apply(Canonical[i]).State;
            }

            return state;
        }

        [Test]
        public void EveryStickerHasAMemoryWithACaption()
        {
            foreach (var sticker in N.Stickers)
            {
                var memory = LanternMemories.For(sticker.Id);
                Assert.IsNotNull(memory, sticker.Id + " has a memory");
                Assert.IsFalse(string.IsNullOrEmpty(memory.CaptionKey), sticker.Id + " memory has a caption");
            }
        }

        [Test]
        public void EveryStickerAndPlaceIsDrawnWithPartsTheAtlasHas()
        {
            foreach (var sticker in N.Stickers)
            {
                var parts = LanternWorld.StickerArt(sticker.Id);
                Assert.IsNotEmpty(parts, sticker.Id);
                CollectionAssert.DoesNotContain(parts, "pg.question", sticker.Id + " is drawn, not a \"?\"");
                foreach (string part in parts)
                {
                    Assert.IsTrue(PuppetAtlasLayout.TryGet(part, out _), $"{sticker.Id}: {part} is in the atlas");
                }
            }

            foreach (string anchor in new[]
                     {
                         LanternAnchors.Porch, LanternAnchors.Plaza, LanternAnchors.BeaCorner, LanternAnchors.Bench,
                         LanternAnchors.SideGate, LanternAnchors.NanaPorch, LanternAnchors.Green, LanternAnchors.SideYard,
                         LanternAnchors.Treehouse, LanternAnchors.Loft,
                     })
            {
                string part = LanternWorld.PlacePart(anchor);
                Assert.IsTrue(PuppetAtlasLayout.TryGet(part, out _), $"{anchor}: {part} is in the atlas");
            }
        }

        [Test]
        public void TheRecapCountsSolvedQuestionsAndAClosedSaveFillsEveryDot()
        {
            var opening = ContinueRecap.Build(Play(1), LanternAnchors.Porch);
            Assert.AreEqual(1, opening.Chapter);
            Assert.IsFalse(opening.CaseClosed);

            var whoSolved = ContinueRecap.Build(Play(7), LanternAnchors.Bench);
            Assert.AreEqual(2, whoSolved.Chapter, "one solved question: the second dot");
            Assert.AreEqual(N.Question(N.QuestionWay).QuestionKey, whoSolved.QuestionKey, "the way is still open");

            var stamped = Play(Canonical.Length);
            Assert.IsTrue(stamped.Stamped);
            var closed = ContinueRecap.Build(stamped, LanternAnchors.Loft);
            Assert.IsTrue(closed.CaseClosed);
            Assert.AreEqual(ContinueRecap.ChapterCount, closed.Chapter, "a closed case fills every dot");
            Assert.IsNull(closed.QuestionKey);
        }

        [Test]
        public void ContinueSaysTheFirstOpenQuestionThenTheStamp()
        {
            Assert.IsNull(LanternWorld.ContinueLineKey(null));
            Assert.AreEqual(N.Question(N.QuestionWho).QuestionKey, LanternWorld.ContinueLineKey(Play(1)),
                "the lantern on the hook asks who hung it");
            Assert.AreEqual(N.Question(N.QuestionWay).QuestionKey, LanternWorld.ContinueLineKey(Play(7)));
            Assert.AreEqual(NotebookKeys.CaseClosedStamp, LanternWorld.ContinueLineKey(Play(Canonical.Length)));
        }

        [Test]
        public void TheSideGateCreaksNearbyOnlyUntilItIsSeen()
        {
            var gate = LanternStage.SideGateSpot;
            var state = Play(4);
            Assert.IsTrue(LanternWorld.GateCreaks(state, gate.X, gate.Z + 2f), "near it on the lane");
            Assert.IsTrue(LanternWorld.GateCreaks(state, gate.X, gate.Z + LanternWorld.GateAttractionRadius - 0.1f));
            Assert.IsFalse(LanternWorld.GateCreaks(state, gate.X, gate.Z + LanternWorld.GateAttractionRadius + 0.5f),
                "out of earshot");
            Assert.IsFalse(LanternWorld.GateCreaks(null, gate.X, gate.Z + 2f));

            var inside = new StagePoint(0f, CaseRouteLayout.FloorY, CaseRouteLayout.InteriorFrontZ + 2f);
            Assert.IsTrue(CaseRouteLayout.Inside(inside.X, inside.Z));
            Assert.IsFalse(LanternWorld.GateCreaks(state, inside.X, inside.Z), "never heard from indoors");

            var seen = state.Apply(A(LanternActionKind.LookAtGate)).State;
            Assert.IsFalse(LanternWorld.GateCreaks(seen, gate.X, gate.Z + 2f), "found, it stops calling");
            Assert.IsFalse(LanternWorld.GateCreaks(Play(Canonical.Length), gate.X, gate.Z + 2f), "never after the stamp");
        }

        [Test]
        public void TheHeldShotsFrameTheirCluesOnEveryScreen()
        {
            // What each shot must show, on the narrowest and the widest screen and a 16:9 one between (their width is held,
            // so a wider phone sees the same porch): the bench, the last stretch of Pip's front path up to her porch steps and
            // her door (no one came up it); the window, Pip's dark porch, its hook with the star lantern's place, the deck, her
            // door and the lamp that was not lit; Look up, the round window.
            var hook = LanternStage.StarLanternSpot;
            foreach (float aspect in new[] { LanternShots.NarrowestAspect, 16f / 9f, LanternShots.WidestAspect })
            {
                // The bench pans along the whole front path, from where it leaves the sidewalk to the steps (Mr. Vale's
                // "nobody came up your path"): every half metre of it is in some frame of the pan, and it starts at the
                // sidewalk end.
                Assert.IsTrue(LanternShots.BenchAt(0f).InFrame(aspect, 0f, 0.02f, EnvironmentLayout.SidewalkFrontZ),
                    $"the pan starts where the path leaves the sidewalk ({aspect:F2})");
                for (float z = EnvironmentLayout.PathStartZ; z <= EnvironmentLayout.SidewalkFrontZ + 1e-3f; z += 0.5f)
                {
                    bool shown = false;
                    foreach (var sample in LanternShots.BenchPan)
                    {
                        shown |= sample.InFrame(aspect, 0f, 0.02f, z) && sample.InFrame(aspect, -EnvironmentLayout.PathHalfWidth, 0.02f, z) &&
                                 sample.InFrame(aspect, EnvironmentLayout.PathHalfWidth, 0.02f, z);
                    }

                    Assert.IsTrue(shown, $"the path at z {z} is in the bench pan, side to side ({aspect:F2})");
                }

                var bench = LanternShots.Bench;
                Assert.AreEqual(bench.LookAt.Z, LanternShots.BenchAt(1f).LookAt.Z, 1e-4f, "the pan comes to rest on the porch");
                Assert.IsTrue(bench.InFrame(aspect, 0f, 0f, -12f), $"the path's last stretch ({aspect:F2})");
                Assert.IsTrue(bench.InFrame(aspect, 0f, 0f, EnvironmentLayout.PathStartZ), $"the path at the steps ({aspect:F2})");
                Assert.IsTrue(bench.InFrame(aspect, 0f, 1.2f, PipHouseArt.FrontZ), $"Pip's door ({aspect:F2})");

                var window = LanternShots.WindowView;
                Assert.IsTrue(window.InFrame(aspect, hook.X, hook.Y, hook.Z), $"the hook's foot ({aspect:F2})");
                Assert.IsTrue(window.InFrame(aspect, hook.X - LanternArt.HangX, hook.Y + LanternArt.HangHeight, hook.Z), $"the hook's arm ({aspect:F2})");
                Assert.IsTrue(window.InFrame(aspect, -PipHouseArt.DeckHalfWidth, hook.Y, hook.Z), $"the deck's west corner ({aspect:F2})");
                Assert.IsTrue(window.InFrame(aspect, PipHouseArt.DeckHalfWidth, hook.Y, hook.Z), $"the deck's east corner ({aspect:F2})");
                Assert.IsTrue(window.InFrame(aspect, 0f, 1.2f, PipHouseArt.FrontZ), $"Pip's door ({aspect:F2})");
                Assert.IsTrue(window.InFrame(aspect, 0.45f, 2.6f, PipHouseArt.FrontZ + 1f), $"the porch lamp ({aspect:F2})");

                var up = LanternShots.LookUp;
                Assert.IsTrue(up.InFrame(aspect, LanternShots.RoundWindow.X, LanternShots.RoundWindow.Y, LanternShots.RoundWindow.Z),
                    $"the round window ({aspect:F2})");
            }

            foreach (var shot in LanternShots.All)
            {
                Assert.LessOrEqual(shot.HalfWidthDegrees, 11f, shot.Name + " is a telephoto");
                Assert.Greater(shot.VerticalFov(LanternShots.NarrowestAspect), shot.VerticalFov(LanternShots.WidestAspect),
                    "the width is held: a wider screen narrows the vertical angle instead");
            }
        }
    }
}
