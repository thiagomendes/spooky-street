using System;

namespace SpookyStreet.Core.World
{
    /// <summary>
    /// Names and measures of Pip's family house behind the arrival porch (docs/living-street.md "Pip's house"): the
    /// family has just moved in, so it is a warm, lit, welcoming cottage with moving boxes in its windows. It stands
    /// behind and around the shipped porch kit (which it does not replace): it brings the back half of the porch (a deck
    /// at the kit's 0.6 m from the kit deck's back edge to the front door, the kit's rails continued to the wall, a
    /// shallow porch roof on two posts) and a planted bed either side that closes the gap to the boundary hedges. The
    /// numbers mirror the Blender builder (tools/blender/env/pip_house.py) and its manifest (pip_house_manifest.json).
    /// <para>Reserved looks (living-street §3.4 rule 6): no round window and no attic window at all; its lit parts stay at
    /// the street's levels (<see cref="GlowLevels.RoomCard"/>, <see cref="GlowLevels.JackFace"/>).</para>
    /// <para>Frames: the model faces -Z in its own frame (Blender builder (x, y, z) is Unity model (x, z, y)); it is placed
    /// at yaw 180, so a model point (x, z) lands at world (<see cref="X"/> - x, <see cref="Z"/> - z).</para>
    /// </summary>
    public static class PipHouseArt
    {
        /// <summary>Resources folder of the model and its atlas.</summary>
        public const string Folder = "Models/Environment";

        /// <summary>
        /// The model: an empty root at the ground under the placement point with <see cref="Lod0Suffix"/> and
        /// <see cref="Lod1Suffix"/> children (Unity's LOD group) and the lit parts both levels share (<see cref="RoomGlow"/>:
        /// the windows with the moving boxes, the door's panes and the door lantern; <see cref="FaceGlow"/>: the
        /// jack-o'-lantern by the door). Its atlas carries its own name, so <c>ModelKit</c> finds it without a fallback.
        /// </summary>
        public const string House = "PipHouse";

        /// <summary>The texture set (<c>PipHouse_BaseColor</c> 2048, <c>_Normal</c> 1024, <c>_Emission</c> 512).</summary>
        public const string Atlas = House;

        public const int AtlasSize = 2048;

        public const string Lod0Suffix = LaneHouseArt.Lod0Suffix;
        public const string Lod1Suffix = LaneHouseArt.Lod1Suffix;

        /// <summary>The same switch as the lane's houses: LOD0 while the house is taller than this share of the screen.</summary>
        public const float Lod0ScreenHeight = LaneHouseArt.Lod0ScreenHeight;

        public const float Lod1ScreenHeight = LaneHouseArt.Lod1ScreenHeight;

        public const string RoomGlow = "RoomCard" + GlowLevels.Suffix;
        public const string FaceGlow = "Face" + GlowLevels.Suffix;

        /// <summary>Triangle budget (the lane's houses: 14-19k near, 3-4k far; the owl house about 26k).</summary>
        public const int MaxLod0Triangles = LaneHouseArt.MaxLod0Triangles;
        public const int MaxLod1Triangles = LaneHouseArt.MaxLod1Triangles;

        // ---- placement (world) -------------------------------------------------------------------------------------

        public const float X = 0f;
        public const float Z = -21.8f;
        public const float Yaw = 180f;

        /// <summary>The ground floor, at the arrival porch's deck height (the porch kit's 0.6 m).</summary>
        public const float Floor = 0.6f;

        /// <summary>The front wall's face (the door), behind the block's south boundary wall at z = -18.</summary>
        public const float FrontZ = -18.3f;

        public const float BackZ = -25.3f;

        /// <summary>Half the walls' width; the roof's rakes reach <see cref="RoofHalfWidth"/>.</summary>
        public const float HalfWidth = 5f;

        public const float RoofHalfWidth = 5.3f;

        /// <summary>The eave (wall top), the ridge over the middle of the house, the roof's pitch and its overhangs.</summary>
        public const float EaveY = 3.6f;

        public const float RoofPitch = 40f;
        public const float FrontOverhang = 0.2f;
        public const float BackOverhang = 0.35f;
        public const float RidgeZ = (FrontZ + BackZ) * 0.5f;

        public static float RidgeY => EaveY + (FrontZ - RidgeZ) * Tan(RoofPitch);

        /// <summary>The house's deck: from the kit deck's back edge (z -15) to the front wall, as wide as the kit deck.</summary>
        public const float DeckFrontZ = -15f;

        public const float DeckHalfWidth = 2f;

        /// <summary>The side rails continue the kit's (x ±1.95) to the wall, 0.85 m over the deck.</summary>
        public const float RailX = 1.95f;

        public const float RailTop = Floor + 0.85f;

        /// <summary>The porch roof: from under the eave at the wall to its front edge, on posts at the rails.</summary>
        public const float PorchRoofFrontZ = -16.5f;

        public const float PorchRoofWallY = 3.15f;
        public const float PorchRoofPitch = 9f;
        public const float PorchRoofHalfWidth = 2.2f;
        public const float PostZ = -16.62f;

        /// <summary>Height of the porch roof's front edge, and the bottom of the striped valance hanging from it.</summary>
        public static float PorchRoofFrontY => PorchRoofWallY - (PorchRoofFrontZ - FrontZ) * Tan(PorchRoofPitch);

        public static float ValanceBottomY => PorchRoofFrontY - 0.03f - 0.2f;

        /// <summary>The planted beds between the rails and the boundary hedges (|x|), up to the hedges' front.</summary>
        public const float BedInnerX = 2.04f;

        public const float BedOuterX = 2.98f;
        public const float BedFrontZ = -17.05f;

        /// <summary>The chimney (world x), clear of the opening's crane shot over the porch (x 0.6 .. 1.2).</summary>
        public const float ChimneyX = -3f;

        /// <summary>The single placement (with the boundary hedges and the street set's other houses it spawns once).</summary>
        public static readonly Placement Placement =
            new Placement(House, X, 0f, Z, Yaw, collider: PlacementCollider.Bounds, halfX: RoofHalfWidth,
                halfZ: (FrontZ - BackZ) * 0.5f + BackOverhang, detail: false);

        /// <summary>
        /// True when the world point is inside the house's solid shape (the walls and the roof up to the ridge, the porch
        /// roof as a slab, the chimney's column), grown by <paramref name="margin"/>. The cameras of the cutscenes and the
        /// play camera behind Pip must stay outside it.
        /// </summary>
        public static bool Contains(float x, float y, float z, float margin = 0f)
        {
            // The body under the roof: walls to the eave, then the roof's two planes up to the ridge.
            if (Math.Abs(x - X) <= RoofHalfWidth + margin && z <= FrontZ + FrontOverhang + margin && z >= BackZ - BackOverhang - margin &&
                y >= -margin && y <= RoofY(z) + margin)
            {
                return true;
            }

            // The porch roof: a slab from the wall to its front edge, down to its beam and valance under the shingles.
            if (Math.Abs(x - X) <= PorchRoofHalfWidth + margin && z <= PorchRoofFrontZ + margin && z >= FrontZ - margin)
            {
                float top = PorchRoofWallY - (z - FrontZ) * Tan(PorchRoofPitch) + 0.15f;
                if (y <= top + margin && y >= top - 0.4f - margin)
                {
                    return true;
                }
            }

            // The chimney's column above the roof.
            return Math.Abs(x - ChimneyX) <= 0.5f + margin && Math.Abs(z - (Z - 0.65f)) <= 0.5f + margin && y <= RidgeY + 1.1f + margin;
        }

        /// <summary>The roof's height over a world z (the wall top's line, rising to the ridge), or below ground off the roof.</summary>
        public static float RoofY(float z)
        {
            if (z > FrontZ + FrontOverhang || z < BackZ - BackOverhang)
            {
                return -1f;
            }

            float fromEave = z >= RidgeZ ? FrontZ - z : z - BackZ;
            return EaveY + fromEave * Tan(RoofPitch);
        }

        private static float Tan(float degrees) => (float)Math.Tan(degrees * Math.PI / 180.0);
    }
}
