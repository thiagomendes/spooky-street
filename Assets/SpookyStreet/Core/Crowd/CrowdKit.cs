using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.Crowd
{
    /// <summary>A swappable part of a crowd body: the slot it fills and its mesh name in the body's FBX.</summary>
    public readonly struct CrowdPart
    {
        public CrowdPart(string slot, string name)
        {
            Slot = slot;
            Name = name;
        }

        public string Slot { get; }
        public string Name { get; }
    }

    /// <summary>One walker of the living street: a body model and one part per slot, merged into one mesh.</summary>
    public sealed class CrowdWalkerRecipe
    {
        public CrowdWalkerRecipe(string id, string model, params string[] parts)
        {
            Id = id;
            Model = model;
            Parts = parts;
        }

        /// <summary>Stable id (never shown to the player).</summary>
        public string Id { get; }

        /// <summary><see cref="CrowdKit.ChildModel"/> or <see cref="CrowdKit.AdultModel"/>.</summary>
        public string Model { get; }

        /// <summary>LOD0 mesh names in the model; LOD1 adds <see cref="CrowdKit.Lod1Suffix"/>.</summary>
        public IReadOnlyList<string> Parts { get; }

        /// <summary>The grown-up body: the walkers' <see cref="CrowdKit.AdultModel"/> or the door neighbours'
        /// <see cref="CrowdKit.NeighbourModel"/> and <see cref="CrowdKit.NeighbourWestModel"/> (the same body, skeleton and
        /// clips with their own parts and atlas).</summary>
        public bool IsGrownUp => CrowdKit.IsGrownUpModel(Model);
    }

    /// <summary>
    /// The art contract of the crowd costume kit (docs/living-street.md §7 and §8, D34; made by
    /// tools/blender/crowd/crowd_export.py, documented in docs/living-street-crowd-art.md). Two bodies on Pip's
    /// skeleton, each one FBX under <see cref="Folder"/> holding the skeleton, the clips and every part as its own
    /// skinned mesh (plus a <see cref="Lod1Suffix"/> copy), all on the one shared atlas <see cref="Atlas"/>
    /// (<c>Crowd_BaseColor</c>, <c>_Normal</c>, <c>_Emission</c>). A walker shows only its recipe's parts, merged at
    /// spawn into one skinned mesh: one draw call. The same table is in tools/blender/crowd/crowd_kit.py.
    /// No part uses a reserved look (living-street §3.4 rule 6): no silver, foil, cape, pumpkin, witch, mummy,
    /// fortune teller, future residents' themes or Players' motifs.
    /// </summary>
    public static class CrowdKit
    {
        public const string Folder = "Models/Characters/Crowd";
        public const string Atlas = "Crowd";
        public const string ChildModel = "CrowdChild";
        public const string AdultModel = "CrowdAdult";
        public const string Lod1Suffix = "_Lo";

        /// <summary>
        /// The door neighbours of the east lane (docs/living-street-houses-art.md): the grown-up body (the same
        /// proportions, skeleton, bind pose and clips as <see cref="AdultModel"/>) exported as its own FBX with their
        /// house clothes, on its own atlas named after it (<c>CrowdNeighbours_BaseColor</c>, which <c>ModelKit</c> finds by
        /// the model's name), so the shipped walkers' file and atlas stay as they are. A neighbour merges and animates
        /// exactly like a walker.
        /// </summary>
        public const string NeighbourModel = "CrowdNeighbours";

        /// <summary>
        /// The west lane's people (docs/living-street-west-lane.md): the door neighbours of its three houses (the two
        /// Hallorans, the saltbox's and the cedar house's neighbours), the two Bramble Row grown-ups at the cider table and the
        /// grown-up walking the west lane's trick-or-treat round with the skeleton child. The grown-up body again (skeleton,
        /// bind pose and every clip of <see cref="AdultModel"/>), exported as its own FBX on its own atlas
        /// (<c>CrowdNeighboursWest_BaseColor</c>), so the shipped files stay as they are.
        /// </summary>
        public const string NeighbourWestModel = "CrowdNeighboursWest";

        /// <summary>True for the grown-up body's files (the walkers', the east lane's and the west lane's neighbours).</summary>
        public static bool IsGrownUpModel(string model) =>
            model == AdultModel || model == NeighbourModel || model == NeighbourWestModel;

        public const string SlotBody = "Body";
        public const string SlotHands = "Hands";
        public const string SlotShoes = "Shoes";
        public const string SlotHead = "Head";
        public const string SlotHair = "Hair";
        public const string SlotHeadPiece = "HeadPiece";
        public const string SlotCostume = "Costume";
        public const string SlotTail = "Tail";
        public const string SlotProp = "Prop";

        /// <summary>Costume bones on top of Pip's skeleton: the prop hangs plumb from <c>Pail</c> (child of Hand_R);
        /// <c>Blink</c> (child of Head) brings the lids out of the skull; <c>Tail_1</c>/<c>Tail_2</c> swing a tail.</summary>
        public static readonly string[] CostumeBones = { "Pail", "Blink", "Tail_1", "Tail_2" };

        /// <summary>The shipped clips in every crowd FBX file (names from <c>CharacterClips</c>): Idle, Walk and Talk
        /// loop, Wave plays once and starts and ends on Idle frame 0. The trick-or-treat clips each body adds (GiveTreat,
        /// OpenDoorPeek, HoldPail, Cheer, WalkStart, WalkStop) are listed with their timing in
        /// <see cref="CrowdClipTimings"/>.</summary>
        public static readonly string[] Clips = { "Idle", "Walk", "Wave", "Talk" };

        /// <summary>LOD budget per merged walker (living-street §8).</summary>
        public const int MaxLod0Triangles = 7000;
        public const int MaxLod1Triangles = 2500;
        public const int AtlasSize = 2048;

        /// <summary>Standing heights in metres (top of the skull), for spacing and the paper standees.</summary>
        public const float ChildHeight = 1.05f;
        public const float AdultHeight = 1.70f;

        /// <summary>Ground speed (m/s) the Walk clip was animated for at playback speed 1: the child walks 24 frames
        /// per cycle and the grown-up 41, so a parent and a child stroll side by side at the same pace. Move a
        /// walker at this speed (or scale the clip's speed by actual / this) so the feet do not slide.</summary>
        public static float WalkSpeed(string model) => IsGrownUpModel(model) ? 1.173f : 1.167f;

        public static readonly CrowdPart[] ChildParts =
        {
            new CrowdPart(SlotBody, "Body_Indigo"), new CrowdPart(SlotBody, "Body_Skeleton"),
            new CrowdPart(SlotBody, "Body_Cat"), new CrowdPart(SlotBody, "Body_Purple"),
            new CrowdPart(SlotBody, "Body_Night"), new CrowdPart(SlotBody, "Body_Plum"),
            new CrowdPart(SlotHands, "Hands_T1"), new CrowdPart(SlotHands, "Hands_T2"),
            new CrowdPart(SlotHands, "Hands_T3"), new CrowdPart(SlotHands, "Hands_T5"),
            new CrowdPart(SlotHands, "Hands_Bone"), new CrowdPart(SlotHands, "Hands_Ink"),
            new CrowdPart(SlotShoes, "Shoes_Orange"), new CrowdPart(SlotShoes, "Shoes_Ink"),
            new CrowdPart(SlotShoes, "Shoes_Plum"), new CrowdPart(SlotShoes, "Shoes_Candy"),
            new CrowdPart(SlotShoes, "Shoes_Green"),
            new CrowdPart(SlotHead, "Head_Skull"), new CrowdPart(SlotHead, "Head_Cat"),
            new CrowdPart(SlotHead, "Head_Robot"), new CrowdPart(SlotHead, "Head_Corn"),
            new CrowdPart(SlotHead, "Head_Queen"),
            new CrowdPart(SlotHair, "Hair_Puffs"), new CrowdPart(SlotHair, "Hair_Long"),
            new CrowdPart(SlotCostume, "Ghost_Sheet"), new CrowdPart(SlotHeadPiece, "Skeleton_Hood"),
            new CrowdPart(SlotHeadPiece, "Cat_Hood"), new CrowdPart(SlotTail, "Cat_Tail"),
            new CrowdPart(SlotCostume, "Robot_Box"), new CrowdPart(SlotHeadPiece, "Robot_Helmet"),
            new CrowdPart(SlotCostume, "CandyCorn_Tunic"), new CrowdPart(SlotHeadPiece, "Crown_Paper"),
            new CrowdPart(SlotCostume, "Queen_Dress"),
            new CrowdPart(SlotProp, "Pail_Plum"), new CrowdPart(SlotProp, "Pail_Indigo"),
            new CrowdPart(SlotProp, "Bag_Paper"), new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        public static readonly CrowdPart[] AdultParts =
        {
            new CrowdPart(SlotBody, "Body_King"), new CrowdPart(SlotBody, "Body_CatMum"),
            new CrowdPart(SlotBody, "Body_Skeleton"),
            new CrowdPart(SlotHands, "Hands_T2"), new CrowdPart(SlotHands, "Hands_T4"),
            new CrowdPart(SlotHands, "Hands_T6"),
            new CrowdPart(SlotShoes, "Shoes_Ink"), new CrowdPart(SlotShoes, "Shoes_Orange"),
            new CrowdPart(SlotShoes, "Shoes_Bone"),
            new CrowdPart(SlotHead, "Head_King"), new CrowdPart(SlotHead, "Head_CatMum"),
            new CrowdPart(SlotHead, "Head_Skull"),
            new CrowdPart(SlotHair, "Hair_Short"), new CrowdPart(SlotHair, "Hair_Bun"),
            new CrowdPart(SlotHair, "Hair_Crop"),
            new CrowdPart(SlotHeadPiece, "Crown_Paper"), new CrowdPart(SlotHeadPiece, "Cat_Ears"),
            new CrowdPart(SlotTail, "Cat_Tail"), new CrowdPart(SlotCostume, "King_Tunic"),
            new CrowdPart(SlotProp, "Pail_Indigo"), new CrowdPart(SlotProp, "Bag_Paper"),
            new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        /// <summary>The slice's nine walkers: six costume themes (ghost sheet, skeleton suit, black cat, cardboard
        /// robot, candy corn, paper-crown king and queen) on two bodies.</summary>
        public static readonly CrowdWalkerRecipe[] Walkers =
        {
            new CrowdWalkerRecipe("GhostKid", ChildModel, "Body_Indigo", "Hands_T2", "Shoes_Orange", "Ghost_Sheet",
                "Pail_Plum"),
            new CrowdWalkerRecipe("SkeletonKid", ChildModel, "Body_Skeleton", "Hands_Bone", "Shoes_Ink", "Head_Skull",
                "Skeleton_Hood", "Pail_Indigo"),
            new CrowdWalkerRecipe("CatKid", ChildModel, "Body_Cat", "Hands_Ink", "Shoes_Plum", "Head_Cat", "Cat_Hood",
                "Cat_Tail", "Bag_Paper"),
            new CrowdWalkerRecipe("RobotKid", ChildModel, "Body_Purple", "Hands_T5", "Shoes_Candy", "Head_Robot",
                "Robot_Helmet", "Robot_Box", "Pail_Plum"),
            new CrowdWalkerRecipe("CandyCornKid", ChildModel, "Body_Night", "Hands_T3", "Shoes_Green", "Head_Corn",
                "Hair_Puffs", "CandyCorn_Tunic", "Bag_Paper"),
            new CrowdWalkerRecipe("QueenKid", ChildModel, "Body_Plum", "Hands_T1", "Shoes_Plum", "Head_Queen",
                "Hair_Long", "Crown_Paper", "Queen_Dress", "Lantern_Paper"),
            new CrowdWalkerRecipe("KingGrownUp", AdultModel, "Body_King", "Hands_T4", "Shoes_Ink", "Head_King",
                "Hair_Short", "Crown_Paper", "King_Tunic", "Lantern_Paper"),
            new CrowdWalkerRecipe("CatGrownUp", AdultModel, "Body_CatMum", "Hands_T2", "Shoes_Orange", "Head_CatMum",
                "Hair_Bun", "Cat_Ears", "Cat_Tail", "Bag_Paper"),
            new CrowdWalkerRecipe("SkeletonGrownUp", AdultModel, "Body_Skeleton", "Hands_T6", "Shoes_Bone", "Head_Skull",
                "Hair_Crop", "Pail_Indigo"),
        };

        /// <summary>Words no crowd part may carry: the cast's and future residents' themes and the Players' motifs
        /// (living-street §3.4 rule 6).</summary>
        public static readonly string[] ReservedWords =
        {
            "Silver", "Foil", "Cape", "Bat", "Pumpkin", "Witch", "Star", "Mummy", "Bandage", "Fortune", "Scarecrow",
            "Dragon", "Pirate", "Gingerbread", "Wizard", "Overalls", "Owl", "Fox", "Moth", "Moon", "Bell",
        };

        /// <summary>The door neighbours' parts (house clothes on the grown-up body, <see cref="NeighbourModel"/>).</summary>
        public static readonly CrowdPart[] NeighbourParts =
        {
            new CrowdPart(SlotBody, "Body_Fogg"), new CrowdPart(SlotBody, "Body_Pearl"),
            new CrowdPart(SlotBody, "Body_AbbottA"), new CrowdPart(SlotBody, "Body_AbbottB"),
            new CrowdPart(SlotHands, "Hands_T1"), new CrowdPart(SlotHands, "Hands_T2"),
            new CrowdPart(SlotHands, "Hands_T4"), new CrowdPart(SlotHands, "Hands_T6"),
            new CrowdPart(SlotShoes, "Slippers_Plum"), new CrowdPart(SlotShoes, "Slippers_Berry"),
            new CrowdPart(SlotShoes, "Slippers_Green"),
            new CrowdPart(SlotHead, "Head_Fogg"), new CrowdPart(SlotHead, "Head_Pearl"),
            new CrowdPart(SlotHead, "Head_AbbottA"), new CrowdPart(SlotHead, "Head_AbbottB"),
            new CrowdPart(SlotHair, "Hair_Brown"), new CrowdPart(SlotHair, "Hair_GreyBun"),
            new CrowdPart(SlotHair, "Hair_Short"), new CrowdPart(SlotHair, "Hair_Auburn"),
            new CrowdPart(SlotHeadPiece, "Beanie_Orange"),
            new CrowdPart(SlotCostume, "Apron_Bone"), new CrowdPart(SlotCostume, "Apron_Candy"),
            new CrowdPart(SlotProp, "Tin_Treats"), new CrowdPart(SlotProp, "Basket_Treats"),
        };

        /// <summary>
        /// The neighbours who answer the lane's doors, by the slice's ids (<c>LivingStreetLayout.NeighboursAt</c>): Mr. Fogg
        /// (a cream cable jumper, an orange bobble beanie, a big brown beard, a tin of sweets), Nana Pearl (a rose cardigan, her
        /// apron, glasses, a grey bun, a basket of sweets) and the two Abbotts in matching striped jumpers and slippers.
        /// House clothes only: no costume theme, so nothing a crowd rule reserves.
        /// </summary>
        public static readonly CrowdWalkerRecipe[] Neighbours =
        {
            new CrowdWalkerRecipe("Neighbour_Fogg", NeighbourModel, "Body_Fogg", "Hands_T1", "Slippers_Plum", "Head_Fogg",
                "Hair_Brown", "Beanie_Orange", "Tin_Treats"),
            new CrowdWalkerRecipe("Neighbour_Pearl", NeighbourModel, "Body_Pearl", "Hands_T4", "Slippers_Berry", "Head_Pearl",
                "Hair_GreyBun", "Apron_Bone", "Basket_Treats"),
            new CrowdWalkerRecipe("Neighbour_AbbottA", NeighbourModel, "Body_AbbottA", "Hands_T6", "Slippers_Green",
                "Head_AbbottA", "Hair_Short", "Tin_Treats"),
            new CrowdWalkerRecipe("Neighbour_AbbottB", NeighbourModel, "Body_AbbottB", "Hands_T2", "Slippers_Green",
                "Head_AbbottB", "Hair_Auburn", "Apron_Candy"),
        };

        /// <summary>The west lane's people's parts (house and outdoor clothes on the grown-up body, <see cref="NeighbourWestModel"/>).</summary>
        public static readonly CrowdPart[] NeighbourWestParts =
        {
            new CrowdPart(SlotBody, "Body_HalloranA"), new CrowdPart(SlotBody, "Body_HalloranB"),
            new CrowdPart(SlotBody, "Body_Saltbox"), new CrowdPart(SlotBody, "Body_Cedar"),
            new CrowdPart(SlotBody, "Body_BrambleA"), new CrowdPart(SlotBody, "Body_BrambleB"),
            new CrowdPart(SlotBody, "Body_Uncle"),
            new CrowdPart(SlotHands, "Hands_T1"), new CrowdPart(SlotHands, "Hands_T3"),
            new CrowdPart(SlotHands, "Hands_T5"), new CrowdPart(SlotHands, "Hands_T6"),
            new CrowdPart(SlotShoes, "Slippers_Orange"), new CrowdPart(SlotShoes, "Slippers_Indigo"),
            new CrowdPart(SlotShoes, "Shoes_Kraft"), new CrowdPart(SlotShoes, "Shoes_Ink"),
            new CrowdPart(SlotHead, "Head_HalloranA"), new CrowdPart(SlotHead, "Head_HalloranB"),
            new CrowdPart(SlotHead, "Head_Saltbox"), new CrowdPart(SlotHead, "Head_Cedar"),
            new CrowdPart(SlotHead, "Head_BrambleA"), new CrowdPart(SlotHead, "Head_BrambleB"),
            new CrowdPart(SlotHead, "Head_Uncle"),
            new CrowdPart(SlotHair, "Hair_LongAuburn"), new CrowdPart(SlotHair, "Hair_CropBlack"),
            new CrowdPart(SlotHair, "Hair_PuffsBlack"), new CrowdPart(SlotHair, "Hair_ShortWhite"),
            new CrowdPart(SlotHair, "Hair_BunBrown"), new CrowdPart(SlotHair, "Hair_ShortDark"),
            new CrowdPart(SlotHair, "Hair_ShortFair"),
            new CrowdPart(SlotHeadPiece, "Beanie_Green"),
            new CrowdPart(SlotProp, "Basket_Treats"), new CrowdPart(SlotProp, "Bag_Paper"),
            new CrowdPart(SlotProp, "Tin_Treats"), new CrowdPart(SlotProp, "Mug_Cider"),
            new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        /// <summary>
        /// The west lane's door neighbours (<c>LivingStreetLayout.NeighboursAt</c>): Mrs. Halloran (a candy-and-orange striped
        /// jumper, long auburn hair, a basket of sweets) and Mr. Halloran (a green jumper, a black crop and a beard); the
        /// saltbox's neighbour (an orange jumper, big black curls, a paper bag of sweets); the cedar house's grandpa (a berry
        /// cardigan, white hair, round glasses, a tin of sweets). House clothes and slippers, no costume theme.
        /// </summary>
        public static readonly CrowdWalkerRecipe[] NeighboursWest =
        {
            new CrowdWalkerRecipe("Neighbour_HalloranA", NeighbourWestModel, "Body_HalloranA", "Hands_T3", "Slippers_Orange",
                "Head_HalloranA", "Hair_LongAuburn", "Basket_Treats"),
            new CrowdWalkerRecipe("Neighbour_HalloranB", NeighbourWestModel, "Body_HalloranB", "Hands_T5", "Slippers_Indigo",
                "Head_HalloranB", "Hair_CropBlack"),
            new CrowdWalkerRecipe("Neighbour_Saltbox", NeighbourWestModel, "Body_Saltbox", "Hands_T6", "Slippers_Orange",
                "Head_Saltbox", "Hair_PuffsBlack", "Bag_Paper"),
            new CrowdWalkerRecipe("Neighbour_Cedar", NeighbourWestModel, "Body_Cedar", "Hands_T1", "Slippers_Indigo",
                "Head_Cedar", "Hair_ShortWhite", "Tin_Treats"),
        };

        /// <summary>
        /// The two Bramble Row grown-ups chatting at the cider table (living-street §2.2), in outdoor clothes with a mug of
        /// cider each: a plum coat and a brown bun; an indigo jumper, a green beanie and a beard. Never a costume theme,
        /// never Mrs. Ortega (she comes down only after case 01's stamp, §3.2).
        /// </summary>
        public static readonly CrowdWalkerRecipe[] Bramble =
        {
            new CrowdWalkerRecipe("Bramble_A", NeighbourWestModel, "Body_BrambleA", "Hands_T1", "Shoes_Kraft", "Head_BrambleA",
                "Hair_BunBrown", "Mug_Cider"),
            new CrowdWalkerRecipe("Bramble_B", NeighbourWestModel, "Body_BrambleB", "Hands_T6", "Shoes_Ink", "Head_BrambleB",
                "Hair_ShortDark", "Beanie_Green", "Mug_Cider"),
        };

        /// <summary>
        /// The grown-up who walks the west lane's trick-or-treat round with the skeleton child: an uncle in a mustard
        /// jumper (grown-ups taking children round often wear no costume) with a paper lantern.
        /// </summary>
        public static readonly CrowdWalkerRecipe UncleWalker =
            new CrowdWalkerRecipe("UncleGrownUp", NeighbourWestModel, "Body_Uncle", "Hands_T3", "Shoes_Kraft", "Head_Uncle",
                "Hair_ShortFair", "Lantern_Paper");

        /// <summary>Every recipe on <see cref="NeighbourWestModel"/>.</summary>
        public static IEnumerable<CrowdWalkerRecipe> WestPeople
        {
            get
            {
                foreach (var r in NeighboursWest)
                {
                    yield return r;
                }

                foreach (var r in Bramble)
                {
                    yield return r;
                }

                yield return UncleWalker;
            }
        }

        public static IReadOnlyList<CrowdPart> PartsOf(string model) =>
            model == AdultModel ? AdultParts : model == NeighbourModel ? NeighbourParts
            : model == NeighbourWestModel ? NeighbourWestParts : ChildParts;

        /// <summary>The slot of <paramref name="part"/> in <paramref name="model"/>, or null when the model has no
        /// such part.</summary>
        public static string SlotOf(string model, string part)
        {
            foreach (var p in PartsOf(model))
            {
                if (p.Name == part)
                {
                    return p.Slot;
                }
            }

            return null;
        }

        /// <summary>The recipe with <paramref name="id"/>, or null.</summary>
        /// <summary>The walker or door neighbour with <paramref name="id"/>, or null.</summary>
        public static CrowdWalkerRecipe Find(string id)
        {
            var found = Array.Find(Walkers, w => w.Id == id) ?? Array.Find(Neighbours, w => w.Id == id);
            if (found != null)
            {
                return found;
            }

            foreach (var r in WestPeople)
            {
                if (r.Id == id)
                {
                    return r;
                }
            }

            return null;
        }

        /// <summary>The props a sweet can drop into (the pails and the paper bag); a paper lantern is not one.</summary>
        public static readonly string[] TreatContainers = { "Pail_Plum", "Pail_Indigo", "Bag_Paper" };

        /// <summary>
        /// True when the child carries no pail or bag (the little queen's lantern): she takes her sweet in her free hand
        /// (the left; every prop hangs from the right hand's <c>Pail</c> bone), never beside the lantern.
        /// </summary>
        public static bool TakesTreatInHand(CrowdWalkerRecipe walker)
        {
            foreach (string part in walker.Parts)
            {
                if (Array.IndexOf(TreatContainers, part) >= 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The free hand's bone a sweet lands on when the child <see cref="TakesTreatInHand"/> (Pip's skeleton:
        /// the left fingers, the same bone the givers' sweets ride on).</summary>
        public const string FreeHandBone = "Fingers_L";

        /// <summary>Mesh names to merge for a walker at a level of detail (0 or 1).</summary>
        public static string[] MeshNames(CrowdWalkerRecipe walker, int lod)
        {
            var names = new string[walker.Parts.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = lod == 0 ? walker.Parts[i] : walker.Parts[i] + Lod1Suffix;
            }

            return names;
        }
    }
}
