using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.PumpkinCarving;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Nana Pearl's pumpkin carving table (docs/living-street.md §4.5, docs/living-street-pumpkin-carving.md): the four
    /// faces and their reserved-motif rule, the picker, the carving's timeline and session (no fail state, no clock the
    /// child must beat), Nana coming out to her table and back in, where it all stands, the neighbourhood file (Replay
    /// keeps the pumpkin, New game clears it) and the strings.
    /// </summary>
    public class PumpkinCarvingTests
    {
        private const string Dir = "/saves";

        // ------------------------------------------------------------------------------------------------- faces

        [Test]
        public void FourFriendlyFacesWithStableIdsAndNoReservedMotif()
        {
            Assert.AreEqual(4, PumpkinCraft.Faces.Count);
            CollectionAssert.AreEqual(PumpkinCarvingArt.Faces, PumpkinCraft.Faces.Select(PumpkinCraft.FaceId).ToArray(),
                "the art has every face, in the picker's order");
            foreach (var face in PumpkinCraft.Faces)
            {
                string id = PumpkinCraft.FaceId(face);
                Assert.IsTrue(PumpkinCraft.TryFace(id, out var back));
                Assert.AreEqual(face, back);
                foreach (string motif in PumpkinCraft.ReservedMotifs)
                {
                    StringAssert.DoesNotContain(motif, id, "living-street §3.4 rule 6");
                }

                for (int k = 0; k < PumpkinCraft.Cuts; k++)
                {
                    StringAssert.StartsWith("Ink", PumpkinCarvingArt.Ink(id, k));
                    StringAssert.EndsWith(GlowLevels.Suffix, PumpkinCarvingArt.Hole(id, k));
                    // The holes glow at the street's jack-o'-lantern level, never brighter than the attic window.
                    Assert.AreEqual(GlowLevels.JackFace, GlowLevels.IntensityFor(PumpkinCarvingArt.Hole(id, k)));
                }
            }

            CollectionAssert.IsSubsetOf(new[] { "moon", "star" }, PumpkinCraft.ReservedMotifs.ToArray());
            Assert.IsFalse(PumpkinCraft.TryFace("moon", out _));
            Assert.IsFalse(PumpkinCraft.TryFace(null, out _));
            Assert.Throws<ArgumentException>(() => PumpkinCarvingArt.Ink("star", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PumpkinCarvingArt.Hole("happy", 3));
            Assert.Less(GlowLevels.JackFace, GlowLevels.AtticWindow);
        }

        [Test]
        public void ThePickerOpensOnHerFaceAndNothingIsCommittedUntilCarve()
        {
            var picker = new PumpkinPicker();
            Assert.IsFalse(picker.Choose(PumpkinFace.Sleepy), "closed: ignored");
            picker.Open(null);
            Assert.IsTrue(picker.IsOpen);
            Assert.AreEqual(PumpkinCraft.Default, picker.Chosen, "the first time: the default");
            foreach (var face in PumpkinCraft.Faces)
            {
                Assert.IsTrue(picker.Choose(face));
                Assert.AreEqual(face, picker.Chosen, "any number of changes of mind");
            }

            Assert.IsTrue(picker.Close());
            Assert.IsFalse(picker.TryCarve(out _), "closing carves nothing");
            picker.Open(PumpkinFace.Cheeky);
            Assert.AreEqual(PumpkinFace.Cheeky, picker.Chosen, "opens on her pumpkin's face");
            picker.Choose(PumpkinFace.Surprised);
            Assert.IsTrue(picker.TryCarve(out var carved));
            Assert.AreEqual(PumpkinFace.Surprised, carved);
            Assert.IsFalse(picker.IsOpen);
            Assert.IsFalse(picker.TryCarve(out _), "once");
        }

        [Test]
        public void ThePickerWalksByPadAndKeysFromTheFacesToCarveAndClose()
        {
            var graph = PumpkinCraft.FocusGraph();
            Assert.AreEqual(PumpkinCraft.FocusFace(PumpkinFace.Happy), graph.DefaultFocus);
            Assert.AreEqual(PumpkinCraft.FocusClose, graph.Exit, "Back closes");
            string at = graph.DefaultFocus;
            for (int i = 1; i < PumpkinCraft.Faces.Count; i++)
            {
                at = graph.Move(at, UiDirection.Right);
                Assert.AreEqual(PumpkinCraft.FocusFace(PumpkinCraft.Faces[i]), at);
            }

            Assert.AreEqual(PumpkinCraft.FocusCarve, graph.Move(PumpkinCraft.FocusFace(PumpkinFace.Surprised), UiDirection.Down));
            Assert.AreEqual(PumpkinCraft.FocusClose, graph.Move(PumpkinCraft.FocusFace(PumpkinFace.Cheeky), UiDirection.Up));
        }

        // ---------------------------------------------------------------------------------------------- timeline

        [Test]
        public void TheCarvingReadsInOrderLidScoopDrawCutLight()
        {
            float total = CarvingTimeline.Total;
            Assert.Greater(total, 8f, "long enough to read as a real action");
            Assert.Less(total, 15f, "short: a child watches it, and Back skips it");
            var first = CarvingTimeline.At(0f);
            Assert.AreEqual(0f, first.LidOff);
            Assert.AreEqual(1f, first.Pulp);
            Assert.AreEqual(0, first.Drawn);
            Assert.AreEqual(0, first.Cut);
            Assert.IsTrue(first.Knife, "Nana starts with her saw for the lid");
            Assert.AreEqual(WalkerClip.GiveTreat, first.NanaClip);

            var last = CarvingTimeline.At(total);
            Assert.IsTrue(last.Done);
            Assert.AreEqual(0f, last.LidOff, "the lid is back on with the candle inside");
            Assert.AreEqual(0f, last.Pulp);
            Assert.AreEqual(PumpkinCraft.Cuts, last.Drawn);
            Assert.AreEqual(PumpkinCraft.Cuts, last.Cut);
            Assert.AreEqual(1f, last.Glow);
            Assert.AreEqual(CarvingTool.None, last.Tool);
            Assert.IsFalse(last.Knife, "the saw is put down");

            var previous = first;
            bool sawSpoon = false, sawPen = false, sawOpen = false;
            for (float t = 0f; t <= total + 1e-3f; t += 1f / 60f)
            {
                var m = CarvingTimeline.At(t);
                Assert.GreaterOrEqual(previous.Pulp, m.Pulp, t + ": pulp only goes");
                Assert.GreaterOrEqual(m.Drawn, previous.Drawn, t + ": drawing only grows");
                Assert.GreaterOrEqual(m.Cut, previous.Cut, t + ": cuts only grow");
                Assert.GreaterOrEqual(m.Glow, previous.Glow, t + ": the light only grows");
                Assert.LessOrEqual(m.Cut, m.Drawn, t + ": Nana cuts only what Pip drew");
                if (m.Pulp < 1f || m.Drawn > 0 || m.Cut > 0)
                {
                    Assert.IsTrue(m.LidOff > 0.99f || m.Glow > 0f || t >= CarvingTimeline.LightStart, t + ": the lid is off while they work");
                }

                if (m.Drawn > 0)
                {
                    Assert.AreEqual(0f, m.Pulp, t + ": scooped before drawing");
                }

                if (m.Glow > 0f)
                {
                    Assert.AreEqual(PumpkinCraft.Cuts, m.Cut, t + ": lit only when every piece is cut");
                }

                if (m.Tool != CarvingTool.None)
                {
                    Assert.AreEqual(WalkerClip.Locomotion, m.NanaClip, t + ": Nana watches while Pip works (one at a time)");
                }

                sawSpoon |= m.Tool == CarvingTool.Spoon;
                sawPen |= m.Tool == CarvingTool.Pen;
                sawOpen |= m.LidOff >= 1f;
                previous = m;
            }

            Assert.IsTrue(sawSpoon && sawPen && sawOpen);
            Assert.AreEqual(4, CarvingTimeline.PipStrokes.Count, "two scoops, two strokes of the marker");
            Assert.AreEqual(2 + PumpkinCraft.Cuts, CarvingTimeline.NanaStrokes.Count, "the lid, each cut, the candle");
            foreach (var line in CarvingTimeline.Lines)
            {
                Assert.That(line.Time, Is.InRange(0f, total));
                CollectionAssert.Contains(Keys.All, line.Key);
            }
        }

        [Test]
        public void TheSessionNeverFailsAndBackSkipsToHerLitPumpkin()
        {
            var session = new CarvingSession();
            Assert.IsFalse(session.Carve(), "nothing to carve before Use");
            Assert.IsTrue(session.Open(null));
            Assert.AreEqual(CarvingPhase.Picking, session.Phase);
            Assert.IsFalse(session.Open(null), "already open");
            session.Picker.Choose(PumpkinFace.Sleepy);
            Assert.IsTrue(session.Carve());
            Assert.AreEqual(CarvingPhase.Waiting, session.Phase);
            Assert.AreEqual(PumpkinFace.Sleepy, session.Face);
            session.Tick(5f, false);
            Assert.AreEqual(CarvingPhase.Waiting, session.Phase, "the clock starts only with Nana at her table");
            Assert.AreEqual(0f, session.Time);
            session.Tick(0f, true);
            Assert.AreEqual(CarvingPhase.Carving, session.Phase);
            // The same at 30 and 60 fps: the moment is a function of the clock.
            var a = new CarvingSession();
            var b = new CarvingSession();
            foreach (var s in new[] { a, b })
            {
                s.Open(null);
                s.Carve();
                s.Tick(0f, true);
            }

            for (int i = 0; i < 150; i++)
            {
                a.Tick(1f / 30f, true);
                b.Tick(1f / 60f, true);
                b.Tick(1f / 60f, true);
            }

            Assert.AreEqual(a.Time, b.Time, 1e-3f);
            Assert.AreEqual(a.Moment.Cut, b.Moment.Cut);
            Assert.AreEqual(a.Moment.Drawn, b.Moment.Drawn);

            Assert.IsTrue(session.Skip(), "Back during the carving");
            Assert.AreEqual(CarvingPhase.Finished, session.Phase);
            Assert.IsTrue(session.Moment.Done);
            Assert.AreEqual(1f, session.Moment.Glow, "she still gets her pumpkin");
            session.Reset();
            Assert.AreEqual(CarvingPhase.Idle, session.Phase);

            // Closing the picker carves nothing and asks nothing more.
            session.Open(PumpkinFace.Cheeky);
            Assert.IsTrue(session.Close());
            Assert.AreEqual(CarvingPhase.Idle, session.Phase);
            Assert.IsFalse(session.Active);

            // Played to the end on its own.
            session.Open(null);
            session.Carve();
            for (float t = 0f; t < CarvingTimeline.Total + 1f; t += 0.1f)
            {
                session.Tick(0.1f, true);
            }

            Assert.AreEqual(CarvingPhase.Finished, session.Phase);
        }

        // ---------------------------------------------------------------------------------------------- Nana

        [Test]
        public void NanaComesOutToHerTableWorksThereAndGoesBackIn()
        {
            var doors = new NeighbourDoors();
            string pearl = LivingStreetLayout.Pearl;
            Assert.IsTrue(doors.CanInvite(pearl));
            Assert.IsTrue(doors.Invite(pearl, PumpkinCarvingLayout.NanaX, PumpkinCarvingLayout.NanaZ, PumpkinCarvingLayout.NanaYaw));
            Assert.IsFalse(doors.Invite(pearl, 0f, 0f, 0f), "once");
            Assert.IsTrue(doors.Crafting(pearl));
            Assert.IsFalse(doors.CanRing(pearl, Ringer.Group, 3), "no group rings while she is out with Pip");
            Assert.IsFalse(doors.TryHold(pearl, 3));
            Assert.IsTrue(doors.HallLight(pearl) >= 0f);

            float t = 0f;
            bool shown = false;
            while (!doors.AtCraft(pearl) && t < 20f)
            {
                doors.Advance(1f / 30f);
                t += 1f / 30f;
                shown |= doors.NeighbourShown(pearl);
                if (doors.NeighbourShown(pearl))
                {
                    doors.Figure(pearl, 0, out float fx, out float fz, out float fy, out _, out _, out _, out _, out _);
                    Assert.That(fy, Is.InRange(-1e-3f, DoorStoops.Sill + 1e-3f), "on the porch, the step or the ground");
                }
            }

            Assert.IsTrue(shown, "she opens the door and comes out");
            Assert.Less(t, 9f, "a short walk: about the time the child takes to pick a face");
            doors.Figure(pearl, 0, out float x, out float z, out float y, out float yaw, out _, out var clip, out _, out _);
            Assert.AreEqual(PumpkinCarvingLayout.NanaX, x, 0.02f);
            Assert.AreEqual(PumpkinCarvingLayout.NanaZ, z, 0.02f);
            Assert.AreEqual(0f, y, 1e-3f, "on the lawn");
            Assert.AreEqual(0f, Stride.DeltaYaw(yaw, PumpkinCarvingLayout.NanaYaw), 2f, "facing her table and Pip");

            doors.SetCraftPose(pearl, WalkerClip.GiveTreat, 0.7f);
            doors.Advance(1f / 30f);
            doors.Figure(pearl, 0, out _, out _, out _, out _, out _, out clip, out float clipTime, out _);
            Assert.AreEqual(WalkerClip.GiveTreat, clip, "her reach with the saw");
            Assert.AreEqual(0.7f, clipTime, 1e-4f);

            doors.EndCraft(pearl);
            t = 0f;
            while (doors.Phase(pearl) != DoorPhase.Closed && t < 20f)
            {
                doors.Advance(1f / 30f);
                t += 1f / 30f;
            }

            Assert.AreEqual(DoorPhase.Closed, doors.Phase(pearl));
            Assert.IsFalse(doors.Crafting(pearl));
            Assert.IsFalse(doors.NeighbourShown(pearl), "back inside");
            Assert.IsTrue(doors.CanRing(pearl, Ringer.Group, 3), "the door is free for the groups again");

            // Pip closes the picker before Nana arrives: she turns back as soon as she gets there.
            Assert.IsTrue(doors.Invite(pearl, PumpkinCarvingLayout.NanaX, PumpkinCarvingLayout.NanaZ, PumpkinCarvingLayout.NanaYaw));
            doors.Advance(0.5f);
            doors.EndCraft(pearl);
            for (int i = 0; i < 900 && doors.Phase(pearl) != DoorPhase.Closed; i++)
            {
                doors.Advance(1f / 30f);
            }

            Assert.AreEqual(DoorPhase.Closed, doors.Phase(pearl));
        }

        [Test]
        public void AGroupAtHerDoorKeepsItAndTheTableWaitsItsTurn()
        {
            var doors = new NeighbourDoors();
            string pearl = LivingStreetLayout.Pearl;
            Assert.IsTrue(doors.TryHold(pearl, 1));
            Assert.IsFalse(doors.CanInvite(pearl), "the group was first");
            doors.Release(pearl, 1);
            Assert.IsTrue(doors.TryQueue(pearl, 2));
            Assert.IsFalse(doors.CanInvite(pearl), "a group waiting its turn goes first too");
            doors.Unqueue(pearl, 2);
            Assert.IsTrue(doors.CanInvite(pearl));
        }

        // ------------------------------------------------------------------------------------------------ layout

        [Test]
        public void TheTableStandsOnTheEastLaneClearOfTheCaseTheDoorAndTheGroups()
        {
            float tx = PumpkinCarvingLayout.TableX;
            float tz = PumpkinCarvingLayout.TableZ;
            Assert.IsTrue(LivingStreetLayout.InEastLane(tx, tz));
            Assert.IsFalse(LivingStreetLayout.InHeart(tx, tz));
            foreach (var point in CaseStage.AllPoints)
            {
                float dx = point.Position.X - tx;
                float dz = point.Position.Z - tz;
                Assert.Greater(Math.Sqrt(dx * dx + dz * dz), 5.0, point.Id + ": far from every clue (§6 rules 1-2)");
            }

            Assert.IsTrue(LivingStreetLayout.Props.Any(p => p.Model == PumpkinCarvingArt.Table && Math.Abs(p.X - tx) < 1e-4f),
                "a placed prop, so walkers plan round it");
            var table = new StreetObstacles.Box("table", tx, tz, PumpkinCarvingLayout.TableHalfX, PumpkinCarvingLayout.TableHalfZ);

            // Pip's spot is free and in front of the table; Nana's is behind it, on the lawn under her porch.
            Assert.That(table.Distance(PumpkinCarvingLayout.PipX, PumpkinCarvingLayout.PipZ), Is.InRange(0.28f, 0.5f),
                "Pip stands right at the table's front (her radius is 0.28 m)");
            Assert.That(table.Distance(PumpkinCarvingLayout.NanaX, PumpkinCarvingLayout.NanaZ), Is.InRange(0.15f, 0.45f));
            Assert.Less(PumpkinCarvingLayout.NanaZ, PumpkinCarvingLayout.Door.DoorZ - DoorStoops.DeckDepth(PumpkinCarvingLayout.Door) - 0.3f,
                "in front of the porch, not on it");
            Assert.AreEqual(0f, DoorStoops.GroundY(PumpkinCarvingLayout.Door, PumpkinCarvingLayout.TableOut));
            float pipClear = StreetObstacles.Clearance(PumpkinCarvingLayout.PipX, PumpkinCarvingLayout.PipZ, out string nearest);
            Assert.GreaterOrEqual(pipClear, 0.28f, "Pip fits at her spot (nearest: " + nearest + ")");

            // The trick-or-treaters' places at Nana's door stay clear of the table.
            var door = PumpkinCarvingLayout.Door;
            for (int count = 1; count <= 3; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    DoorStoops.WaitSlot(door, i, count, out float wx, out float wz, out _);
                    Assert.Greater(table.Distance(wx, wz), 0.5f, "child " + i + " of " + count + " waits clear of the table");
                }
            }

            DoorStoops.GrownUpSlot(door, out float gx, out float gz, out _);
            Assert.Greater(table.Distance(gx, gz), 0.5f);
            Assert.Greater(table.Distance(door.StandX, door.StandZ), 1f, "the doorbell stand stays clear");

            // "Carve" is offered at her spot, "Ring" at the stand: never both for the same place.
            Assert.IsTrue(PumpkinCarvingLayout.InReach(PumpkinCarvingLayout.PipX, PumpkinCarvingLayout.PipZ));
            Assert.IsFalse(PumpkinCarvingLayout.InReach(door.StandX, door.StandZ));
        }

        [Test]
        public void HerPumpkinSitsOnTheTopStepAndLeavesTheWayUpWide()
        {
            Assert.AreEqual(0.4f, PumpkinCarvingLayout.StepPumpkinY, 1e-4f, "the top tread");
            Assert.That(PumpkinCarvingLayout.StepPumpkinZ, Is.InRange(-13f + PumpkinCarvingArt.Radius - 0.05f, -12.7f));
            Assert.LessOrEqual(PumpkinCarvingLayout.StepPumpkinX + PumpkinCarvingArt.Radius, PumpkinCarvingLayout.StepsHalfWidth);
            Assert.GreaterOrEqual(PumpkinCarvingLayout.StepWayLeft, 1.2f, "at least 1.2 m of the 1.8 m steps stay free");
            // It faces the path (+Z, toward the plaza) more than the house.
            Assert.Greater(Math.Cos(PumpkinCarvingLayout.StepPumpkinYaw * Math.PI / 180.0), -1.0);
            Assert.Less(Math.Abs(Stride.DeltaYaw(PumpkinCarvingLayout.StepPumpkinYaw, 180f)), 30f);
            float dx = PumpkinCarvingLayout.StepPumpkinX - LivingStreetLayout.PorchStandX;
            float dz = PumpkinCarvingLayout.StepPumpkinZ - LivingStreetLayout.PorchStandZ;
            Assert.Greater(Math.Sqrt(dx * dx + dz * dz), 1.2, "clear of where a group waits at her steps");
        }

        // ------------------------------------------------------------------------------------------------ save

        [Test]
        public void ThePumpkinIsSavedReplayKeepsItAndANewGameClearsIt()
        {
            var fs = new MemorySaveFileSystem();
            var store = new NeighbourhoodStore(fs, Dir);
            store.Load();
            Assert.IsNull(store.State.Pumpkin);
            Assert.IsTrue(store.CarvePumpkin(PumpkinFace.Cheeky));
            Assert.IsFalse(store.CarvePumpkin(PumpkinFace.Cheeky), "the same face changes nothing");
            Assert.IsFalse(store.State.IsEmpty);
            Assert.AreEqual(PumpkinFace.Cheeky, new NeighbourhoodStore(fs, Dir).Load().Pumpkin);
            Assert.IsTrue(store.CarvePumpkin(PumpkinFace.Happy), "a new carving replaces it (one pumpkin, never a count)");
            Assert.AreEqual(PumpkinFace.Happy, new NeighbourhoodStore(fs, Dir).Load().Pumpkin);
            store.Replay();
            Assert.AreEqual(PumpkinFace.Happy, store.State.Pumpkin, "Replay keeps the free world (D31)");
            Assert.AreEqual(PumpkinFace.Happy, new NeighbourhoodStore(fs, Dir).Load().Pumpkin);
            store.Reset();
            Assert.IsNull(store.State.Pumpkin);
            Assert.IsNull(new NeighbourhoodStore(fs, Dir).Load().Pumpkin, "New game clears it");

            // The other memories ride along unchanged.
            var full = NeighbourhoodState.Empty.WithLantern(new PipLantern(LanternShape.Cat, LanternColour.Plum))
                .WithVisit(LivingStreetLayout.Pearl).WithWalked().WithPumpkin(PumpkinFace.Surprised);
            Assert.IsTrue(NeighbourhoodCodec.TryRead(NeighbourhoodCodec.Serialize(full), out var back, out _));
            Assert.AreEqual(full, back);
            Assert.AreEqual(1, back.Visits(LivingStreetLayout.Pearl));
            Assert.IsTrue(back.Walked);
            Assert.AreNotEqual(full, full.WithPumpkin(PumpkinFace.Sleepy));
            StringAssert.Contains("\"" + NeighbourhoodCodec.PumpkinField + "\"", NeighbourhoodCodec.Serialize(full));
            StringAssert.Contains("surprised", NeighbourhoodCodec.Serialize(full), "a stable ID, never display text");

            // A file from before the carving reads as none; an unknown face reads as none and keeps the rest.
            StringAssert.DoesNotContain(NeighbourhoodCodec.PumpkinField, NeighbourhoodCodec.Serialize(NeighbourhoodState.Empty));
            Assert.IsTrue(NeighbourhoodCodec.TryRead("{\"schemaVersion\":1,\"doorVisits\":[]}", out var old, out _));
            Assert.IsNull(old.Pumpkin);
            Assert.IsTrue(NeighbourhoodCodec.TryRead("{\"schemaVersion\":1,\"doorVisits\":[],\"pumpkinFace\":\"moon\"," +
                                                     "\"lanternWalkDone\":true}", out var odd, out _));
            Assert.IsNull(odd.Pumpkin);
            Assert.IsTrue(odd.Walked);
        }

        // --------------------------------------------------------------------------------------------- strings

        [Test]
        public void EveryStringIsAKeyWithContextInEnglishAndPortugueseAndPipIsAGirl()
        {
            string enPath = LocalizationTests.BundledEnglishPath();
            var en = StringTable.Parse(File.ReadAllText(enPath));
            var pt = StringTable.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(enPath), "pt-BR.json")));
            CollectionAssert.IsSubsetOf(Keys.All, LocalizationKeys.All);
            foreach (string key in Keys.All)
            {
                Assert.IsTrue(en.TryGetEntry(key, out var e), key);
                Assert.IsTrue(pt.TryGetEntry(key, out var p), key + " in pt-BR");
                Assert.IsNotEmpty(e.Context, key + ": translator context");
                Assert.AreEqual(e.Context, p.Context, key + ": the same context in both");
                Assert.IsFalse(e.Value.Any(char.IsDigit), key + ": nothing counted in the child's flow");
                Assert.LessOrEqual(p.Value.Length, Math.Max(12, (int)Math.Ceiling(e.Value.Length * 1.5)), key + ": pt-BR fits");
                foreach (string word in new[] { "knock", "june", "owl", "blue house", "attic", "moon", "star" })
                {
                    StringAssert.DoesNotContain(word, e.Value.ToLowerInvariant(), key + ": nobody talks about the case");
                }

                if (key.StartsWith("line.", StringComparison.Ordinal))
                {
                    StringAssert.Contains("a girl", e.Context, key + ": D30");
                }
            }

            // Feminine forms where Portuguese marks gender: Nana calls Pip "querida".
            Assert.IsTrue(pt.TryGetEntry(Keys.PearlPick, out var pick));
            StringAssert.Contains("querida", pick.Value);
            Assert.IsTrue(pt.TryGetEntry(Keys.FaceSleepy, out var sleepy));
            Assert.AreEqual("Sonolenta", sleepy.Value, "the pumpkin (a abóbora) is feminine");
        }
    }
}
