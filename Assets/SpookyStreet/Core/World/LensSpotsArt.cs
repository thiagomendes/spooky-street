using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.World
{
    /// <summary>One magnifier find (docs/progression-finds.md): its model, where it is proposed to lie, and its close shot.
    /// Points in the find's own frame are metres to its right, toward its front (where the child looks from) and up, from
    /// its origin.</summary>
    public sealed class LensSpotArt
    {
        internal LensSpotArt(string id, float x, float y, float z, float yaw, bool onSolidFace, float targetRight,
            float targetForward, float targetUp, float closeDistance, float closePitch, float closeFov, string[] parts)
        {
            Id = id;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            OnSolidFace = onSolidFace;
            TargetRight = targetRight;
            TargetForward = targetForward;
            TargetUp = targetUp;
            CloseDistance = closeDistance;
            ClosePitch = closePitch;
            CloseFov = closeFov;
            Parts = parts;
        }

        /// <summary>The spot ID (<c>LocalizationKeys.Season.LensFind(id)</c> is its line; the save keys off it).</summary>
        public string Id { get; }

        /// <summary>The FBX in <see cref="LensSpotsArt.Folder"/> (atlas <see cref="LensSpotsArt.Atlas"/>).</summary>
        public string Model => LensSpotsArt.ModelOf(Id);

        /// <summary>Proposed placement, Unity world: the model's origin and its yaw (0 = its front toward −z).</summary>
        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float Yaw { get; }

        /// <summary>True when the find is mounted flat on a solid face (the owl crest on the porch base's side): its back is
        /// against that face, so no camera behind its front plane can see it.</summary>
        public bool OnSolidFace { get; }

        /// <summary>The point the close shot looks at, in the find's frame.</summary>
        public float TargetRight { get; }
        public float TargetForward { get; }
        public float TargetUp { get; }

        /// <summary>The close camera's distance from the target (m), how far it looks down (degrees) and its vertical field
        /// of view (degrees). It looks straight at the find's front.</summary>
        public float CloseDistance { get; }
        public float ClosePitch { get; }
        public float CloseFov { get; }

        /// <summary>Children that move on their own (an attraction may animate them; none is needed for the find to read).</summary>
        public IReadOnlyList<string> Parts { get; }

        /// <summary>The find's front on the ground (unit x, z): the side the child looks from.</summary>
        public void Front(out float fx, out float fz)
        {
            double a = Yaw * Math.PI / 180.0;
            fx = (float)-Math.Sin(a);
            fz = (float)-Math.Cos(a);
        }

        /// <summary>A point of the find's frame in Unity world.</summary>
        public void ToWorld(float right, float forward, float up, out float x, out float y, out float z)
        {
            double a = Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            x = X + right * c - forward * s;
            y = Y + up;
            z = Z - right * s - forward * c;
        }

        /// <summary>The close shot's look-at point, Unity world.</summary>
        public void CloseLookAt(out float x, out float y, out float z) => ToWorld(TargetRight, TargetForward, TargetUp, out x, out y, out z);

        /// <summary>The close shot's eye, Unity world: <see cref="CloseDistance"/> from the target, in front of it,
        /// <see cref="ClosePitch"/> above level.</summary>
        public void CloseEye(out float x, out float y, out float z)
        {
            double e = ClosePitch * Math.PI / 180.0;
            ToWorld(TargetRight, TargetForward + CloseDistance * (float)Math.Cos(e), TargetUp + CloseDistance * (float)Math.Sin(e),
                out x, out y, out z);
        }

        /// <summary>Where Pip stands to look closer (ground), facing the find: <see cref="SeasonArt.LookCloserSpotAhead"/>
        /// in front of it, so the clip's spot falls on it.</summary>
        public void Stand(out float x, out float z, out float yaw)
        {
            Front(out float fx, out float fz);
            x = X + fx * SeasonArt.LookCloserSpotAhead;
            z = Z + fz * SeasonArt.LookCloserSpotAhead;
            yaw = (float)(Math.Atan2(-fx, -fz) * 180.0 / Math.PI);
        }

        public override string ToString() => Id + " (" + X + ", " + Y + ", " + Z + ")";
    }

    /// <summary>
    /// The eight magnifier finds' art (docs/progression-finds.md; docs/progression-art.md): tiny dioramas, each readable in
    /// its close shot and calm at play distance (a few centimetres, dark-toned, no glow). Made by
    /// <c>tools/blender/env/lens_finds.py</c>, exported with the season kit (<see cref="SeasonArt"/>). The placements are
    /// proposals the world package (P4) settles; the tests hold them to the finds' rules: 1.5 m from case 01's Use targets,
    /// hint areas and walker routes, and out of case 01's held shots (D43).
    /// <para>The close shot: a camera at <see cref="LensSpotArt.CloseEye"/> looking at <see cref="LensSpotArt.CloseLookAt"/>
    /// with <see cref="LensSpotArt.CloseFov"/>, <see cref="SeasonArt.MagnifierLens"/> framing it
    /// (<see cref="SeasonArt.LensDistance"/>), and a small warm light (<see cref="CloseLightColor"/>) a little above and
    /// in front of the camera, <see cref="CloseLightRaise"/> up and <see cref="CloseLightAhead"/> of the way to the target.
    /// The street's night alone leaves a 4 cm find too dark to read.</para>
    /// </summary>
    public static class LensSpotsArt
    {
        public const string Folder = SeasonArt.Folder;
        public const string Atlas = SeasonArt.FindsAtlas;

        public const string Ants = "ants";
        public const string Snail = "snail";
        public const string LeafCup = "leaf_cup";
        public const string OwlCrest = "owl_crest";
        public const string Ladybird = "ladybird";
        public const string Bee = "bee";
        public const string Mushrooms = "mushrooms";
        public const string Frog = "frog";

        /// <summary>The ants' children <c>Ant1..6</c>, nose to tail along the find's x (right); the last three carry crumbs.
        /// An ant march slides each a few millimetres along x and back.</summary>
        public const int AntCount = 6;

        public static string Ant(int n) => "Ant" + n;

        /// <summary>The ladybird on its leaf (pivot at her middle): a crawl turns or nudges it.</summary>
        public const string LadybirdPart = "Ladybird";

        /// <summary>The frog's eyes, open and shut (both at one pivot): show one, hide the other; "it blinked!".</summary>
        public const string FrogEyesOpen = "FrogEyesOpen";
        public const string FrogEyesShut = "FrogEyesShut";

        /// <summary>The close shot's light: warm, small, from just above the camera.</summary>
        public const string CloseLightColor = "#FFDBA8";
        public const float CloseLightRaise = 0.25f;
        public const float CloseLightAhead = 0.3f;

        public static readonly IReadOnlyList<LensSpotArt> All = new[]
        {
            // The south kerb at the west lane's far end, past the round's turn.
            new LensSpotArt(Ants, -44.5f, 0f, -2.6f, 180f, false, -0.03f, 0f, 0.03f, 0.26f, 50f, 40f,
                new[] { Ant(1), Ant(2), Ant(3), Ant(4), Ant(5), Ant(6) }),
            // On a stone of the side alley's planter wall, between its pumpkins (the cap is 0.485 m up).
            new LensSpotArt(Snail, -32.55f, 0.485f, -8.75f, -90f, false, 0f, 0f, 0.045f, 0.22f, 28f, 40f, new string[0]),
            // On the lawn of the cedar house's back garden.
            new LensSpotArt(LeafCup, -33.4f, 0f, -16.95f, 180f, false, 0f, 0f, 0.015f, 0.22f, 56f, 40f, new string[0]),
            // On the west side of the owl booth's porch base (turned away from Mr. Vale's bench), facing west.
            new LensSpotArt(OwlCrest, -1.9f, 0.3f, 11.4f, 90f, true, 0.04f, 0.02f, 0f, 0.24f, 2f, 40f, new string[0]),
            // A fallen leaf in the saltbox's back garden.
            new LensSpotArt(Ladybird, -26.2f, 0f, -16.6f, 0f, false, 0.012f, 0f, 0.015f, 0.2f, 46f, 40f, new[] { LadybirdPart }),
            // A flower in the side alley's other planter, across from the snail.
            new LensSpotArt(Bee, -29.85f, 0.485f, -8.3f, 90f, false, 0f, 0f, 0.115f, 0.2f, 26f, 40f, new string[0]),
            // The west lane side of the heart's west hedge, south of the gap.
            new LensSpotArt(Mushrooms, -22.25f, 0f, -6.0f, 180f, false, -0.01f, 0.01f, 0.035f, 0.26f, 18f, 40f, new string[0]),
            // Under the garden shed's door step, in the yard behind the pumpkin patch.
            new LensSpotArt(Frog, -9.9f, 0f, -22.15f, 0f, false, 0.05f, 0.17f, 0.02f, 0.22f, 14f, 40f,
                new[] { FrogEyesOpen, FrogEyesShut }),
        };

        /// <summary>The FBX name of a spot: <c>LensFind</c> and the ID in PascalCase (<c>leaf_cup</c> → <c>LensFindLeafCup</c>).</summary>
        public static string ModelOf(string id)
        {
            var name = new System.Text.StringBuilder("LensFind");
            foreach (string word in id.Split('_'))
            {
                if (word.Length > 0)
                {
                    name.Append(char.ToUpperInvariant(word[0])).Append(word.Substring(1));
                }
            }

            return name.ToString();
        }

        public static LensSpotArt Get(string id)
        {
            foreach (var spot in All)
            {
                if (spot.Id == id)
                {
                    return spot;
                }
            }

            return null;
        }
    }
}
