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

        /// <summary>The body file: <see cref="CrowdKit.ChildModel"/>, <see cref="CrowdKit.AdultModel"/>, a neighbours' file or a
        /// v2 file (<see cref="CrowdKit.ChildV2Model"/>, <see cref="CrowdKit.OlderModel"/>, <see cref="CrowdKit.AdultV2Model"/>).</summary>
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

        /// <summary>
        /// Crowd kit v2 (phase 2 "Scale A", docs/living-street-crowd-art.md "Kit v2"): the small child again (the same
        /// proportions, skeleton, bind pose and clips as <see cref="ChildModel"/>) with new costumes and Theo, exported as
        /// its own FBX on its own atlas (<c>CrowdChildV2_BaseColor</c>), so the shipped files stay as they are.
        /// </summary>
        public const string ChildV2Model = "CrowdChildV2";

        /// <summary>
        /// Crowd kit v2: the older child, about 10–12 (<see cref="OlderHeight"/>, 5 heads), on the same skeleton conventions
        /// (Pip's bone names and axes, the four costume bones) with every child clip fitted to it (Idle, Walk, Wave, Talk,
        /// HoldPail, Cheer, WalkStart, WalkStop) and the Penn twins; its own atlas (<c>CrowdOlder_BaseColor</c>). Its Walk
        /// keeps the small child's ground speed, so a big and a small sibling walk at the group's pace.
        /// </summary>
        public const string OlderModel = "CrowdOlder";

        /// <summary>Crowd kit v2: the grown-up again (the same skeleton and clips as <see cref="AdultModel"/>) with new
        /// looks, Coach Amara, Theo's dad and the Penns' mum; its own atlas (<c>CrowdAdultV2_BaseColor</c>).</summary>
        public const string AdultV2Model = "CrowdAdultV2";

        /// <summary>True for the grown-up body's files (the walkers', the east lane's and the west lane's neighbours, v2).</summary>
        public static bool IsGrownUpModel(string model) =>
            model == AdultModel || model == NeighbourModel || model == NeighbourWestModel || model == AdultV2Model;

        /// <summary>True for the older child's file.</summary>
        public static bool IsOlderChildModel(string model) => model == OlderModel;

        /// <summary>True for the small child's files (the slice's and v2's).</summary>
        public static bool IsSmallChildModel(string model) => model == ChildModel || model == ChildV2Model;

        /// <summary>The body a model is built on, for the numbers that differ by body: <see cref="ChildModel"/>,
        /// <see cref="OlderModel"/> or <see cref="AdultModel"/> (every file of a body shares its skeleton and clips).</summary>
        public static string BaseBody(string model) =>
            IsGrownUpModel(model) ? AdultModel : IsOlderChildModel(model) ? OlderModel : ChildModel;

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

        /// <summary>The older child's standing height (kit v2): chosen so its Walk, at 31 frames a cycle, keeps the small
        /// child's ground speed.</summary>
        public const float OlderHeight = 1.357f;

        /// <summary>Standing height of a model's body (top of the skull).</summary>
        public static float Height(string model) =>
            IsGrownUpModel(model) ? AdultHeight : IsOlderChildModel(model) ? OlderHeight : ChildHeight;

        /// <summary>Ground speed (m/s) the Walk clip was animated for at playback speed 1: the small child walks 24 frames
        /// per cycle, the older child 31 and the grown-up 41, so a parent and children stroll side by side at the same
        /// pace. Move a walker at this speed (or scale the clip's speed by actual / this) so the feet do not slide.</summary>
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

        // --- Crowd kit v2 (phase 2 "Scale A"; tools/blender/crowd/crowd_kit.py V2_*, docs/living-street-crowd-art.md) ---

        /// <summary>The small child's v2 parts (<see cref="ChildV2Model"/>): friendly spider, bumblebee, frog prince,
        /// teddy bear, panda and paper-crown prince, and Theo's dragon.</summary>
        public static readonly CrowdPart[] ChildV2Parts =
        {
            new CrowdPart(SlotBody, "Body_Spider"), new CrowdPart(SlotBody, "Body_Bee"),
            new CrowdPart(SlotBody, "Body_Frog"), new CrowdPart(SlotBody, "Body_Bear"),
            new CrowdPart(SlotBody, "Body_Panda"), new CrowdPart(SlotBody, "Body_Prince"),
            new CrowdPart(SlotBody, "Body_Theo"), new CrowdPart(SlotHands, "Hands_T1"),
            new CrowdPart(SlotHands, "Hands_T3"), new CrowdPart(SlotHands, "Hands_T4"),
            new CrowdPart(SlotHands, "Hands_T6"), new CrowdPart(SlotHands, "Hands_Ink"),
            new CrowdPart(SlotHands, "Hands_Green"), new CrowdPart(SlotHands, "Hands_Kraft"),
            new CrowdPart(SlotShoes, "Shoes_Orange"), new CrowdPart(SlotShoes, "Shoes_Candy"),
            new CrowdPart(SlotShoes, "Shoes_Plum"), new CrowdPart(SlotShoes, "Shoes_Green"),
            new CrowdPart(SlotShoes, "Shoes_Ink"), new CrowdPart(SlotHead, "Head_A"),
            new CrowdPart(SlotHead, "Head_B"), new CrowdPart(SlotHead, "Head_C"), new CrowdPart(SlotHead, "Head_D"),
            new CrowdPart(SlotHead, "Head_Bear"), new CrowdPart(SlotHead, "Head_Panda"),
            new CrowdPart(SlotHead, "Head_Theo"), new CrowdPart(SlotHair, "Hair_Puffs"),
            new CrowdPart(SlotHair, "Hair_Short"), new CrowdPart(SlotHair, "Hair_Long"),
            new CrowdPart(SlotHeadPiece, "Spider_Hood"), new CrowdPart(SlotHeadPiece, "Bee_Antennae"),
            new CrowdPart(SlotHeadPiece, "Frog_Hood"), new CrowdPart(SlotHeadPiece, "Bear_Hood"),
            new CrowdPart(SlotHeadPiece, "Panda_Hood"), new CrowdPart(SlotHeadPiece, "Crown_Paper"),
            new CrowdPart(SlotHeadPiece, "Dragon_Hood"), new CrowdPart(SlotCostume, "Bee_Tunic"),
            new CrowdPart(SlotCostume, "Spider_Legs"), new CrowdPart(SlotCostume, "Prince_Tunic"),
            new CrowdPart(SlotTail, "Dragon_Tail"), new CrowdPart(SlotProp, "Pail_Plum"),
            new CrowdPart(SlotProp, "Pail_Indigo"), new CrowdPart(SlotProp, "Bag_Paper"),
            new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        /// <summary>The older child's parts (<see cref="OlderModel"/>): bumblebee, box robot, black cat, spider, princess
        /// and candy corn, and the Penn twins' skeleton, drawn-face sheet and striped scarves.</summary>
        public static readonly CrowdPart[] OlderParts =
        {
            new CrowdPart(SlotBody, "Body_Skeleton"), new CrowdPart(SlotBody, "Body_PennTights"),
            new CrowdPart(SlotBody, "Body_Bee"), new CrowdPart(SlotBody, "Body_Robot"),
            new CrowdPart(SlotBody, "Body_Cat"), new CrowdPart(SlotBody, "Body_Spider"),
            new CrowdPart(SlotBody, "Body_Princess"), new CrowdPart(SlotBody, "Body_Corn"),
            new CrowdPart(SlotHands, "Hands_T1"), new CrowdPart(SlotHands, "Hands_T2"),
            new CrowdPart(SlotHands, "Hands_T5"), new CrowdPart(SlotHands, "Hands_T6"),
            new CrowdPart(SlotHands, "Hands_Bone"), new CrowdPart(SlotHands, "Hands_Ink"),
            new CrowdPart(SlotShoes, "Shoes_Candy"), new CrowdPart(SlotShoes, "Shoes_Plum"),
            new CrowdPart(SlotShoes, "Shoes_Green"), new CrowdPart(SlotShoes, "Shoes_Orange"),
            new CrowdPart(SlotHead, "Head_PennSkull"), new CrowdPart(SlotHead, "Head_A"),
            new CrowdPart(SlotHead, "Head_B"), new CrowdPart(SlotHead, "Head_C"), new CrowdPart(SlotHead, "Head_D"),
            new CrowdPart(SlotHead, "Head_Cat"), new CrowdPart(SlotHair, "Hair_PennBunches"),
            new CrowdPart(SlotHair, "Hair_Long"), new CrowdPart(SlotHair, "Hair_Short"),
            new CrowdPart(SlotHeadPiece, "Penn_Scarf"), new CrowdPart(SlotHeadPiece, "Penn_SheetScarf"),
            new CrowdPart(SlotHeadPiece, "Bee_Antennae"), new CrowdPart(SlotHeadPiece, "Robot_Helmet"),
            new CrowdPart(SlotHeadPiece, "Cat_Hood"), new CrowdPart(SlotHeadPiece, "Spider_Hood"),
            new CrowdPart(SlotHeadPiece, "Crown_Paper"), new CrowdPart(SlotCostume, "Penn_Sheet"),
            new CrowdPart(SlotCostume, "Bee_Tunic"), new CrowdPart(SlotCostume, "Robot_Box"),
            new CrowdPart(SlotCostume, "Spider_Legs"), new CrowdPart(SlotCostume, "Princess_Dress"),
            new CrowdPart(SlotCostume, "CandyCorn_Tunic"), new CrowdPart(SlotTail, "Cat_Tail"),
            new CrowdPart(SlotProp, "Pail_Plum"), new CrowdPart(SlotProp, "Pail_Indigo"),
            new CrowdPart(SlotProp, "Bag_Paper"), new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        /// <summary>The grown-up's v2 parts (<see cref="AdultV2Model"/>): patchwork giant, bumblebee, bear ears, box
        /// robot, sheet ghost, frog, paper-crown queen, spider, grandma and stripes; Coach Amara's scarecrow, Theo's dad's
        /// spiked beanie and the Penns' mum's scarf.</summary>
        public static readonly CrowdPart[] AdultV2Parts =
        {
            new CrowdPart(SlotBody, "Body_Amara"), new CrowdPart(SlotBody, "Body_TheoDad"),
            new CrowdPart(SlotBody, "Body_PennMum"), new CrowdPart(SlotBody, "Body_Bee"),
            new CrowdPart(SlotBody, "Body_Indigo"), new CrowdPart(SlotBody, "Body_Frog"),
            new CrowdPart(SlotBody, "Body_Honey"), new CrowdPart(SlotBody, "Body_Rose"),
            new CrowdPart(SlotBody, "Body_Stripes"), new CrowdPart(SlotBody, "Body_Spider"),
            new CrowdPart(SlotHands, "Hands_T1"), new CrowdPart(SlotHands, "Hands_T2"),
            new CrowdPart(SlotHands, "Hands_T3"), new CrowdPart(SlotHands, "Hands_T4"),
            new CrowdPart(SlotHands, "Hands_T5"), new CrowdPart(SlotHands, "Hands_T6"),
            new CrowdPart(SlotShoes, "Shoes_Kraft"), new CrowdPart(SlotShoes, "Shoes_Ink"),
            new CrowdPart(SlotShoes, "Shoes_Bone"), new CrowdPart(SlotShoes, "Shoes_Plum"),
            new CrowdPart(SlotHead, "Head_Amara"), new CrowdPart(SlotHead, "Head_TheoDad"),
            new CrowdPart(SlotHead, "Head_PennMum"), new CrowdPart(SlotHead, "Head_Giant"),
            new CrowdPart(SlotHead, "Head_A"), new CrowdPart(SlotHead, "Head_B"), new CrowdPart(SlotHead, "Head_C"),
            new CrowdPart(SlotHead, "Head_D"), new CrowdPart(SlotHair, "Hair_Braids"),
            new CrowdPart(SlotHair, "Hair_ShortDark"), new CrowdPart(SlotHair, "Hair_LongAuburn"),
            new CrowdPart(SlotHair, "Hair_Flat"), new CrowdPart(SlotHair, "Hair_Bun"),
            new CrowdPart(SlotHair, "Hair_GreyBun"), new CrowdPart(SlotHair, "Hair_Crop"),
            new CrowdPart(SlotHair, "Hair_LongDark"), new CrowdPart(SlotHeadPiece, "Scarecrow_Hat"),
            new CrowdPart(SlotHeadPiece, "Beanie_Spikes"), new CrowdPart(SlotHeadPiece, "Penn_Scarf"),
            new CrowdPart(SlotHeadPiece, "Bee_Antennae"), new CrowdPart(SlotHeadPiece, "Bear_Ears"),
            new CrowdPart(SlotHeadPiece, "Robot_Helmet"), new CrowdPart(SlotHeadPiece, "Frog_Hood"),
            new CrowdPart(SlotHeadPiece, "Crown_Paper"), new CrowdPart(SlotHeadPiece, "Spider_Hood"),
            new CrowdPart(SlotCostume, "Scarecrow_Vest"), new CrowdPart(SlotCostume, "Patch_Coat"),
            new CrowdPart(SlotCostume, "Robot_Box"), new CrowdPart(SlotCostume, "Ghost_Sheet"),
            new CrowdPart(SlotCostume, "Spider_Legs"), new CrowdPart(SlotProp, "Pail_Indigo"),
            new CrowdPart(SlotProp, "Bag_Paper"), new CrowdPart(SlotProp, "Lantern_Paper"),
        };

        /// <summary>
        /// The v2 crowd's 25 costume combinations on three bodies (nine small children, six older children, ten grown-ups),
        /// made by swapping parts and colourways, every one readable from behind at night. None wears a reserved look
        /// (living-street §3.4 rule 6): no part of theirs carries a <see cref="ReservedWords"/> word.
        /// </summary>
        public static readonly CrowdWalkerRecipe[] WalkersV2 =
        {
            new CrowdWalkerRecipe("SpiderKid", ChildV2Model, "Body_Spider", "Hands_Ink", "Shoes_Orange", "Head_C",
                "Spider_Hood", "Spider_Legs", "Pail_Plum"),
            new CrowdWalkerRecipe("BeeKid", ChildV2Model, "Body_Bee", "Hands_T1", "Shoes_Candy", "Head_A",
                "Hair_Puffs", "Bee_Antennae", "Bee_Tunic", "Bag_Paper"),
            new CrowdWalkerRecipe("FrogKid", ChildV2Model, "Body_Frog", "Hands_Green", "Shoes_Plum", "Head_D",
                "Frog_Hood", "Pail_Indigo"),
            new CrowdWalkerRecipe("BearKid", ChildV2Model, "Body_Bear", "Hands_Kraft", "Shoes_Green", "Head_Bear",
                "Bear_Hood", "Pail_Plum"),
            new CrowdWalkerRecipe("PandaKid", ChildV2Model, "Body_Panda", "Hands_Ink", "Shoes_Candy", "Head_Panda",
                "Panda_Hood", "Bag_Paper"),
            new CrowdWalkerRecipe("PrinceKid", ChildV2Model, "Body_Prince", "Hands_T6", "Shoes_Plum", "Head_B",
                "Hair_Short", "Crown_Paper", "Prince_Tunic", "Lantern_Paper"),
            new CrowdWalkerRecipe("BeeKidB", ChildV2Model, "Body_Bee", "Hands_T4", "Shoes_Orange", "Head_C",
                "Hair_Long", "Bee_Antennae", "Bee_Tunic", "Pail_Indigo"),
            new CrowdWalkerRecipe("SpiderKidB", ChildV2Model, "Body_Spider", "Hands_T1", "Shoes_Green", "Head_A",
                "Spider_Hood", "Spider_Legs", "Bag_Paper"),
            new CrowdWalkerRecipe("FrogKidB", ChildV2Model, "Body_Frog", "Hands_T6", "Shoes_Ink", "Head_B",
                "Frog_Hood", "Bag_Paper"),
            new CrowdWalkerRecipe("BeeOlder", OlderModel, "Body_Bee", "Hands_T2", "Shoes_Candy", "Head_A",
                "Hair_Long", "Bee_Antennae", "Bee_Tunic", "Bag_Paper"),
            new CrowdWalkerRecipe("RobotOlder", OlderModel, "Body_Robot", "Hands_T6", "Shoes_Green", "Head_C",
                "Robot_Helmet", "Robot_Box", "Pail_Plum"),
            new CrowdWalkerRecipe("CatOlder", OlderModel, "Body_Cat", "Hands_Ink", "Shoes_Plum", "Head_Cat",
                "Cat_Hood", "Cat_Tail", "Pail_Indigo"),
            new CrowdWalkerRecipe("SpiderOlder", OlderModel, "Body_Spider", "Hands_Ink", "Shoes_Orange", "Head_B",
                "Spider_Hood", "Spider_Legs", "Bag_Paper"),
            new CrowdWalkerRecipe("PrincessOlder", OlderModel, "Body_Princess", "Hands_T5", "Shoes_Plum", "Head_B",
                "Hair_Long", "Crown_Paper", "Princess_Dress", "Pail_Plum"),
            new CrowdWalkerRecipe("CandyCornOlder", OlderModel, "Body_Corn", "Hands_T1", "Shoes_Green", "Head_D",
                "Hair_Short", "CandyCorn_Tunic", "Pail_Indigo"),
            new CrowdWalkerRecipe("GiantGrownUp", AdultV2Model, "Body_Indigo", "Hands_T4", "Shoes_Kraft",
                "Head_Giant", "Hair_Flat", "Patch_Coat", "Pail_Indigo"),
            new CrowdWalkerRecipe("BeeGrownUp", AdultV2Model, "Body_Bee", "Hands_T2", "Shoes_Ink", "Head_A",
                "Hair_Bun", "Bee_Antennae", "Bag_Paper"),
            new CrowdWalkerRecipe("BearGrownUp", AdultV2Model, "Body_Honey", "Hands_T5", "Shoes_Plum", "Head_D",
                "Hair_LongDark", "Bear_Ears", "Lantern_Paper"),
            new CrowdWalkerRecipe("RobotGrownUp", AdultV2Model, "Body_Indigo", "Hands_T6", "Shoes_Ink", "Head_B",
                "Robot_Helmet", "Robot_Box", "Bag_Paper"),
            new CrowdWalkerRecipe("GhostGrownUp", AdultV2Model, "Body_Indigo", "Hands_T1", "Shoes_Bone",
                "Ghost_Sheet", "Pail_Indigo"),
            new CrowdWalkerRecipe("FrogGrownUp", AdultV2Model, "Body_Frog", "Hands_T3", "Shoes_Kraft", "Head_D",
                "Frog_Hood", "Bag_Paper"),
            new CrowdWalkerRecipe("QueenGrownUp", AdultV2Model, "Body_Rose", "Hands_T6", "Shoes_Plum", "Head_B",
                "Hair_LongDark", "Crown_Paper", "Lantern_Paper"),
            new CrowdWalkerRecipe("SpiderGrownUp", AdultV2Model, "Body_Spider", "Hands_T2", "Shoes_Bone", "Head_A",
                "Spider_Hood", "Spider_Legs", "Pail_Indigo"),
            new CrowdWalkerRecipe("GrandmaGrownUp", AdultV2Model, "Body_Rose", "Hands_T1", "Shoes_Kraft", "Head_C",
                "Hair_GreyBun", "Bear_Ears", "Bag_Paper"),
            new CrowdWalkerRecipe("StripesGrownUp", AdultV2Model, "Body_Stripes", "Hands_T4", "Shoes_Ink", "Head_B",
                "Hair_Crop", "Bee_Antennae", "Lantern_Paper"),
        };

        /// <summary>
        /// The named future-case residents in the design's looks (living-street §3.1, §3.2), each apart from the generic
        /// crowd: Coach Amara the scarecrow (her straw hat, braids, plaid shirt and patched vest, straw at the cuffs, a
        /// coach's whistle), Theo the little dragon (spiked hood, long spiked tail, no wings) with his dad (a green beanie
        /// with three orange spikes, like Theo's), and the Penn twins (older children: a skeleton with auburn bunches and an
        /// sheet ghost with a drawn-on face) with their mum, all three in the same candy-and-plum striped scarf.
        /// A resident's own parts may carry its own theme (<see cref="ResidentTheme"/>); no generic walker wears them.
        /// </summary>
        public static readonly CrowdWalkerRecipe[] Residents =
        {
            new CrowdWalkerRecipe("CoachAmara", AdultV2Model, "Body_Amara", "Hands_T5", "Shoes_Kraft", "Head_Amara",
                "Hair_Braids", "Scarecrow_Hat", "Scarecrow_Vest"),
            new CrowdWalkerRecipe("Theo", ChildV2Model, "Body_Theo", "Hands_T3", "Shoes_Orange", "Head_Theo",
                "Dragon_Hood", "Dragon_Tail", "Bag_Paper"),
            new CrowdWalkerRecipe("TheoDad", AdultV2Model, "Body_TheoDad", "Hands_T3", "Shoes_Kraft", "Head_TheoDad",
                "Hair_ShortDark", "Beanie_Spikes", "Lantern_Paper"),
            new CrowdWalkerRecipe("PennTwinSkeleton", OlderModel, "Body_Skeleton", "Hands_Bone", "Shoes_Candy",
                "Head_PennSkull", "Hair_PennBunches", "Penn_Scarf", "Pail_Indigo"),
            new CrowdWalkerRecipe("PennTwinGhost", OlderModel, "Body_PennTights", "Hands_T1", "Shoes_Candy",
                "Penn_Sheet", "Penn_SheetScarf", "Pail_Indigo"),
            new CrowdWalkerRecipe("PennMum", AdultV2Model, "Body_PennMum", "Hands_T1", "Shoes_Ink", "Head_PennMum",
                "Hair_LongAuburn", "Penn_Scarf", "Bag_Paper"),
        };

        /// <summary>The reserved theme a resident's own parts carry (living-street §3.4 rule 6 reserves it for them).</summary>
        public static string ResidentTheme(string id) =>
            id == "CoachAmara" ? "Scarecrow" : id == "Theo" ? "Dragon" : null;

        /// <summary>True for a named resident's recipe.</summary>
        public static bool IsResident(string id) => Array.Find(Residents, r => r.Id == id) != null;

        public static IReadOnlyList<CrowdPart> PartsOf(string model) =>
            model == AdultModel ? AdultParts : model == NeighbourModel ? NeighbourParts
            : model == NeighbourWestModel ? NeighbourWestParts : model == ChildV2Model ? ChildV2Parts
            : model == OlderModel ? OlderParts : model == AdultV2Model ? AdultV2Parts : ChildParts;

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
            var found = Array.Find(Walkers, w => w.Id == id) ?? Array.Find(Neighbours, w => w.Id == id) ??
                        Array.Find(WalkersV2, w => w.Id == id) ?? Array.Find(Residents, w => w.Id == id);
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
