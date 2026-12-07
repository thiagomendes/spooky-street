using System;
using System.Collections.Generic;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// The lantern case's sticker memories (D32): one per tray sticker, the honest orange scrap included, so no sticker
    /// is singled out (D26 §2.7). Each is a short drift in on the place where the child found the clue, captioned with
    /// the sticker's own note (what it was, never what it means). Pure.
    /// </summary>
    public static class LanternMemories
    {
        /// <summary>Every memory starts this far from its place and drifts in to <see cref="NearDistance"/>.</summary>
        public const float FarDistance = 3.2f;

        /// <summary>The star lantern hangs this far under the hook arm's hang point (the world package's set).</summary>
        public const float StarHangDrop = 0.25f;

        public const float NearDistance = 2.4f;

        /// <summary>The lens stands this high over the place it looks at (a child's look, a little from above).</summary>
        public const float EyeRise = 1.1f;

        public const float FieldOfView = 34f;

        public static readonly IReadOnlyList<StickerMemory> All = Build();

        /// <summary>The memory of a sticker, or null.</summary>
        public static StickerMemory For(string stickerId)
        {
            foreach (var memory in All)
            {
                if (memory.StickerId == stickerId)
                {
                    return memory;
                }
            }

            return null;
        }

        /// <summary>What inspecting a sticker shows: its memory once the child has found it, else null. Reads only.</summary>
        public static StickerMemory Open(string stickerId, LanternState state)
        {
            var sticker = LanternNotebook.Sticker(stickerId);
            return sticker != null && sticker.Found(state) ? For(stickerId) : null;
        }

        private static IReadOnlyList<StickerMemory> Build()
        {
            var hook = LanternStage.StarLanternSpot;
            var window = new StagePoint(EnvironmentLayout.HouseX, 4.3f, EnvironmentLayout.HouseZ - 2f);
            var list = new List<StickerMemory>
            {
                Toward(LanternNotebook.StarLantern, new StagePoint(hook.X - LanternArt.HangX,
                    hook.Y + LanternArt.HangHeight - StarHangDrop, hook.Z)),
                // From the porch rail up the lane, as the child looked up (a long lens on the round window).
                new StickerMemory(LanternNotebook.WindowGirl, NoteOf(LanternNotebook.WindowGirl),
                    new CamPose(Rail(), window, 20f), new CamPose(Rail(), window, 16f), MemoryLook.None),
                Toward(LanternNotebook.ValeWatch, Spot(LanternStage.Vale), 1.2f),
                // From the bench, along the front path to Pip's porch.
                new StickerMemory(LanternNotebook.BenchView, NoteOf(LanternNotebook.BenchView),
                    new CamPose(Bench(1.35f), new StagePoint(0f, 0.7f, -11.2f), 50f),
                    new CamPose(Bench(1.25f), new StagePoint(0f, 0.7f, -11.2f), 46f), MemoryLook.None),
                Toward(LanternNotebook.SideGate, Spot(LanternStage.SideGate)),
                Toward(LanternNotebook.SmallPrints, Spot(LanternStage.SmallPrints), 0.35f),
                Toward(LanternNotebook.NanaHat, Spot(LanternStage.NanaDoor), 1f),
                Toward(LanternNotebook.StarScraps, Spot(LanternStage.LanternTable)),
                Toward(LanternNotebook.DarkPorch, Spot(LanternStage.Bea), 1.2f),
                // From the round window down the lane to the hook, as from the loft.
                new StickerMemory(LanternNotebook.WindowView, NoteOf(LanternNotebook.WindowView),
                    new CamPose(new StagePoint(window.X, window.Y + 0.25f, window.Z - 0.4f), hook, 30f),
                    new CamPose(new StagePoint(window.X, window.Y + 0.15f, window.Z - 0.7f), hook, 26f), MemoryLook.None),
                Toward(LanternNotebook.OrangeScrap, Spot(LanternStage.OrangeScrap), 0.1f),
            };
            return list;
        }

        private static string NoteOf(string stickerId) => LanternNotebook.Sticker(stickerId).NoteKey;

        private static StagePoint Spot(string targetId) => LanternStage.Find(targetId).Position;

        private static StagePoint Rail() =>
            new StagePoint(LanternStage.WindowLookSpot.X, 1.65f, LanternStage.WindowLookSpot.Z);

        private static StagePoint Bench(float eyeHeight)
        {
            var bench = Spot(LanternStage.Bench);
            return new StagePoint(bench.X, eyeHeight, bench.Z);
        }

        /// <summary>A drift in on <paramref name="at"/> from the lane's side of it (the lane runs along z = 0).</summary>
        private static StickerMemory Toward(string stickerId, StagePoint at, float aimHeight = -1f)
        {
            var aim = aimHeight >= 0f ? new StagePoint(at.X, aimHeight, at.Z) : at;
            float side = at.Z > 0f ? -1f : 1f;
            var far = new StagePoint(aim.X, aim.Y + EyeRise, aim.Z + side * FarDistance);
            var near = new StagePoint(aim.X, aim.Y + EyeRise * 0.85f, aim.Z + side * NearDistance);
            return new StickerMemory(stickerId, NoteOf(stickerId), new CamPose(far, aim, FieldOfView),
                new CamPose(near, aim, FieldOfView - 3f), MemoryLook.None);
        }
    }
}
