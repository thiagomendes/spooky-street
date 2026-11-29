"""The crowd costume kit for the living street (docs/living-street.md §7, slice of Phase 1; D34): the data.

Pure data, no Blender: the palette, the parts each body carries and the walker recipes. crowd_export.py builds
the parts, crowd_review.py renders the walkers, and `Assets/SpookyStreet/Core/Crowd/CrowdKit.cs` holds the same
recipes for the game (CrowdArtImportTests checks that the two agree with the committed FBX files).

Two bodies on Pip's skeleton (same bone names and axes) with their own bind proportions:
  CrowdChild   ~1.05 m, 4.5 heads (Pip's and Bea's proportions, a little younger)
  CrowdAdult   ~1.70 m, 6 heads (Mr. Vale's and Aunt Kit's proportions)
Each FBX holds the skeleton, the clips (Idle, Walk, Wave, Talk) and every part of that body as its own skinned
mesh, all on one shared atlas (Crowd_BaseColor / _Normal / _Emission). A walker is one part per slot, merged into
one skinned mesh at spawn: one draw call. Every part also has a `<Part>_Lo` mesh (LOD1).

Reserved looks (living-street §3.4 rule 6) are kept out: no cloth silver, no lavender foil, no bat cape, no
pumpkin, no star witch, no mummy, no fortune teller, no scarecrow, dragon, pirate, gingerbread witch, wizard or
ghost-in-overalls, no owl, fox, moth, moon or bell motif, and no capes at all. Witches are left out of the slice on
purpose: a pointed hat is June's silhouette at phone size.
"""

H = lambda v: (((v >> 16) & 255) / 255.0, ((v >> 8) & 255) / 255.0, (v & 255) / 255.0)  # noqa: E731

# Art bible §2 families, a step calmer than the cast's vivid costume colours so the crowd stays background.
PAL = {
    "night": H(0x2A2550), "purple": H(0x5B3A7A), "plum": H(0x7A3E6E), "orange": H(0xEE7F2D), "candy": H(0xF6D365),
    "green": H(0x8DBF3F), "bone": H(0xF4E6C8), "ink": H(0x1E1A26), "indigo": H(0x394461),
    "kraft": H(0xB98A5A), "kraft_dark": H(0x8E6440), "berry": H(0xA83A5C), "rose": H(0xE89AA6),
    "white": H(0xFBF4E6), "sole": H(0xEDE3D0),
    # the black cat's felt: a soft charcoal plum, a step lighter than ink so the cat keeps its shape at night
    "soot": H(0x3D3644),
}
SKIN = {  # tone: (skin, blush)
    "t1": (H(0xF8D9C0), H(0xF2959A)), "t2": (H(0xF0C29E), H(0xE88A80)), "t3": (H(0xD9A27A), H(0xD9776A)),
    "t4": (H(0xC98C5E), H(0xCF6A55)), "t5": (H(0x9A6440), H(0xB85645)), "t6": (H(0x6E4129), H(0x9A4638)),
}
HAIR = {"dark": H(0x2A1712), "black": H(0x1E1220), "auburn": H(0xA9441F), "brown": H(0x6A3F24),
        "fair": H(0xD9B26A)}
IRIS = {"brown": H(0x7A4520), "hazel": H(0x8A6A2A), "green": H(0x4E7A3A), "blue": H(0x3F6A9A),
        "dark": H(0x3A2416)}

BODIES = ("CrowdChild", "CrowdAdult")

# Slots: a walker takes at most one part per slot. `Head` is empty under the ghost sheet (its hood is the head).
SLOTS = ("Body", "Hands", "Shoes", "Head", "Hair", "HeadPiece", "Costume", "Tail", "Prop")

# Parts per body: name -> (slot, builder, options). Names are the mesh names in the FBX (LOD1: name + "_Lo").
CHILD_PARTS = {
    # bodies: top (torso and sleeves) and legs; `print` paints a pattern over them
    "Body_Indigo": ("Body", "body", dict(top="indigo", legs="night")),
    "Body_Skeleton": ("Body", "body", dict(top="ink", legs="ink", print="skeleton")),
    "Body_Cat": ("Body", "body", dict(top="soot", legs="soot", print="cat_belly", cuff="bone")),
    "Body_Purple": ("Body", "body", dict(top="purple", legs="ink")),
    "Body_Night": ("Body", "body", dict(top="night", legs="bone_stripe")),
    "Body_Plum": ("Body", "body", dict(top="plum", legs="purple")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T2": ("Hands", "hands", dict(tone="t2")),
    "Hands_T3": ("Hands", "hands", dict(tone="t3")),
    "Hands_T5": ("Hands", "hands", dict(tone="t5")),
    "Hands_Bone": ("Hands", "hands", dict(glove="bone")),
    "Hands_Ink": ("Hands", "hands", dict(glove="ink")),
    "Shoes_Orange": ("Shoes", "shoes", dict(upper="orange", accent="purple")),
    "Shoes_Ink": ("Shoes", "shoes", dict(upper="ink", accent="bone")),
    "Shoes_Plum": ("Shoes", "shoes", dict(upper="plum", accent="candy")),
    "Shoes_Candy": ("Shoes", "shoes", dict(upper="candy", accent="indigo")),
    "Shoes_Green": ("Shoes", "shoes", dict(upper="green", accent="night")),
    "Head_Skull": ("Head", "head", dict(tone="t2", iris="blue", paint="skull")),
    "Head_Cat": ("Head", "head", dict(tone="t3", iris="green", paint="cat")),
    "Head_Robot": ("Head", "head", dict(tone="t5", iris="dark", paint="plain", mouth="grin")),
    "Head_Corn": ("Head", "head", dict(tone="t4", iris="dark", paint="plain", freckles=False)),
    "Head_Queen": ("Head", "head", dict(tone="t1", iris="hazel", paint="plain", freckles=True)),
    "Hair_Puffs": ("Hair", "hair", dict(style="puffs", colour="black")),
    "Hair_Long": ("Hair", "hair", dict(style="long", colour="auburn")),
    "Ghost_Sheet": ("Costume", "ghost_sheet", {}),
    "Skeleton_Hood": ("HeadPiece", "hood", dict(colour="ink", ears=False, skull=True)),
    "Cat_Hood": ("HeadPiece", "hood", dict(colour="soot", ears=True, collar="candy")),
    "Cat_Tail": ("Tail", "tail", dict(colour="soot", tip="bone", tip_scale=1.4)),
    "Robot_Box": ("Costume", "robot_box", {}),
    "Robot_Helmet": ("HeadPiece", "robot_helmet", {}),
    "CandyCorn_Tunic": ("Costume", "candy_corn", {}),
    "Crown_Paper": ("HeadPiece", "crown", {}),
    "Queen_Dress": ("Costume", "tunic", dict(colour="purple", trim="candy", length=0.62, flare=1.5)),
    "Pail_Plum": ("Prop", "pail", dict(colour="plum")),
    "Pail_Indigo": ("Prop", "pail", dict(colour="indigo")),
    "Bag_Paper": ("Prop", "bag", {}),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="candy")),
}
ADULT_PARTS = {
    "Body_King": ("Body", "body", dict(top="bone", legs="ink")),
    "Body_CatMum": ("Body", "body", dict(top="purple_knit", legs="ink")),
    "Body_Skeleton": ("Body", "body", dict(top="ink", legs="ink", print="skeleton")),
    "Hands_T2": ("Hands", "hands", dict(tone="t2")),
    "Hands_T4": ("Hands", "hands", dict(tone="t4")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Shoes_Ink": ("Shoes", "shoes", dict(upper="ink", accent="bone")),
    "Shoes_Orange": ("Shoes", "shoes", dict(upper="orange", accent="night")),
    "Shoes_Bone": ("Shoes", "shoes", dict(upper="bone", accent="plum")),
    "Head_King": ("Head", "head", dict(tone="t4", iris="dark", paint="plain", beard=True)),
    "Head_CatMum": ("Head", "head", dict(tone="t2", iris="brown", paint="cat")),
    "Head_Skull": ("Head", "head", dict(tone="t6", iris="dark", paint="skull")),
    "Hair_Short": ("Hair", "hair", dict(style="short", colour="dark")),
    "Hair_Bun": ("Hair", "hair", dict(style="bun", colour="brown")),
    "Hair_Crop": ("Hair", "hair", dict(style="crop", colour="black")),
    "Crown_Paper": ("HeadPiece", "crown", {}),
    "Cat_Ears": ("HeadPiece", "ears_band", dict(colour="ink")),
    "Cat_Tail": ("Tail", "tail", dict(colour="ink", tip="bone")),
    "King_Tunic": ("Costume", "tunic", dict(colour="plum", trim="bone", length=0.5, flare=1.18, belt="orange",
                                           ermine=True)),
    "Pail_Indigo": ("Prop", "pail", dict(colour="indigo")),
    "Bag_Paper": ("Prop", "bag", {}),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="bone")),
}
PARTS = {"CrowdChild": CHILD_PARTS, "CrowdAdult": ADULT_PARTS}

# The slice's walkers: id -> (body, [parts]). Nine walkers, six costume themes (ghost sheet, skeleton suit,
# black cat, cardboard robot, candy corn, paper-crown king and queen), two bodies.
WALKERS = {
    "GhostKid": ("CrowdChild", ["Body_Indigo", "Hands_T2", "Shoes_Orange", "Ghost_Sheet", "Pail_Plum"]),
    "SkeletonKid": ("CrowdChild", ["Body_Skeleton", "Hands_Bone", "Shoes_Ink", "Head_Skull", "Skeleton_Hood",
                                   "Pail_Indigo"]),
    "CatKid": ("CrowdChild", ["Body_Cat", "Hands_Ink", "Shoes_Plum", "Head_Cat", "Cat_Hood", "Cat_Tail",
                              "Bag_Paper"]),
    "RobotKid": ("CrowdChild", ["Body_Purple", "Hands_T5", "Shoes_Candy", "Head_Robot", "Robot_Helmet",
                                "Robot_Box", "Pail_Plum"]),
    "CandyCornKid": ("CrowdChild", ["Body_Night", "Hands_T3", "Shoes_Green", "Head_Corn", "Hair_Puffs",
                                    "CandyCorn_Tunic", "Bag_Paper"]),
    "QueenKid": ("CrowdChild", ["Body_Plum", "Hands_T1", "Shoes_Plum", "Head_Queen", "Hair_Long", "Crown_Paper",
                                "Queen_Dress", "Lantern_Paper"]),
    "KingGrownUp": ("CrowdAdult", ["Body_King", "Hands_T4", "Shoes_Ink", "Head_King", "Hair_Short", "Crown_Paper",
                                   "King_Tunic", "Lantern_Paper"]),
    "CatGrownUp": ("CrowdAdult", ["Body_CatMum", "Hands_T2", "Shoes_Orange", "Head_CatMum", "Hair_Bun", "Cat_Ears",
                                  "Cat_Tail", "Bag_Paper"]),
    "SkeletonGrownUp": ("CrowdAdult", ["Body_Skeleton", "Hands_T6", "Shoes_Bone", "Head_Skull", "Hair_Crop",
                                       "Pail_Indigo"]),
}

CLIPS = ("Idle", "Walk", "Wave", "Talk")
LOD1_SUFFIX = "_Lo"
BUDGET = {"lod0": 7000, "lod1": 2500, "atlas": 2048}
ATLAS = {"CrowdChild": "Crowd", "CrowdAdult": "Crowd"}

# --- The door neighbours of the east lane (docs/living-street-houses-art.md; living-street §4.1) -----------------
# Mr. Fogg, Nana Pearl and the two Abbotts answer their doors in house clothes. They are the grown-up body (same
# proportions, skeleton, bind pose and clips as CrowdAdult) exported as its own FBX with its own atlas,
# `CrowdNeighbours_*`, so the shipped walkers' file and atlas stay as they are; a neighbour merges into one skinned
# mesh and animates exactly like a walker. No reserved look: no silver (the grey hair is a warm cream grey), no
# costume theme at all, no owl, fox, moth, moon, star or bell motif.
NEIGHBOUR_BODY = "CrowdNeighbours"
ATLAS[NEIGHBOUR_BODY] = NEIGHBOUR_BODY
HAIR.update({"grey": H(0xCFC3B0), "white": H(0xE6DCCB)})
PAL.update({"green_dark": H(0x3D6B40), "rose": H(0xB86E8E)})
NEIGHBOUR_PARTS = {
    "Body_Fogg": ("Body", "body", dict(top="bone_cable", legs="indigo")),
    "Body_Pearl": ("Body", "body", dict(top="rose_knit", legs="night", print="cardigan")),
    "Body_AbbottA": ("Body", "body", dict(top="orange_stripe", legs="ink")),
    "Body_AbbottB": ("Body", "body", dict(top="plum_stripe", legs="kraft_dark")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T2": ("Hands", "hands", dict(tone="t2")),
    "Hands_T4": ("Hands", "hands", dict(tone="t4")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Slippers_Plum": ("Shoes", "slippers", dict(colour="plum", cuff="white")),
    "Slippers_Berry": ("Shoes", "slippers", dict(colour="berry", cuff="white")),
    "Slippers_Green": ("Shoes", "slippers", dict(colour="green_dark", cuff="bone")),
    "Head_Fogg": ("Head", "head", dict(tone="t1", iris="blue", paint="plain", beard=True, moustache="big", hair="brown")),
    "Head_Pearl": ("Head", "head", dict(tone="t4", iris="brown", paint="plain", glasses=True, hair="grey")),
    "Head_AbbottA": ("Head", "head", dict(tone="t6", iris="dark", paint="plain", beard=True, hair="black")),
    "Head_AbbottB": ("Head", "head", dict(tone="t2", iris="green", paint="plain", glasses=True, freckles=True,
                                          hair="auburn")),
    "Hair_Brown": ("Hair", "hair", dict(style="crop", colour="brown")),
    "Hair_GreyBun": ("Hair", "hair", dict(style="bun", colour="grey")),
    "Hair_Short": ("Hair", "hair", dict(style="short", colour="black")),
    "Hair_Auburn": ("Hair", "hair", dict(style="short", colour="auburn")),
    "Beanie_Orange": ("HeadPiece", "beanie", dict(colour="orange", band="plum")),
    "Apron_Bone": ("Costume", "apron", dict(colour="bone", trim="berry", pocket="berry")),
    "Apron_Candy": ("Costume", "apron", dict(colour="candy", trim="plum", pocket="orange")),
    "Tin_Treats": ("Prop", "tin", dict(colour="plum", band="bone")),
    "Basket_Treats": ("Prop", "basket", {}),
}
PARTS[NEIGHBOUR_BODY] = NEIGHBOUR_PARTS

# id -> (body, [parts]); the ids are the slice's (LivingStreetLayout.NeighboursAt), the same table as
# CrowdKit.Neighbours in Assets/SpookyStreet/Core/Crowd/CrowdKit.cs
NEIGHBOURS = {
    # booming and silly: a big cream cable jumper, an orange bobble beanie, a big brown beard and moustache, a tin of sweets
    "Neighbour_Fogg": (NEIGHBOUR_BODY, ["Body_Fogg", "Hands_T1", "Slippers_Plum", "Head_Fogg", "Hair_Brown",
                                        "Beanie_Orange", "Tin_Treats"]),
    # slow and warm: a rose cardigan, her bone apron, glasses, a grey bun, a basket of sweets
    "Neighbour_Pearl": (NEIGHBOUR_BODY, ["Body_Pearl", "Hands_T4", "Slippers_Berry", "Head_Pearl", "Hair_GreyBun",
                                         "Apron_Bone", "Basket_Treats"]),
    # the two dads in matching striped jumpers (orange with plum, plum with orange) and matching slippers
    "Neighbour_AbbottA": (NEIGHBOUR_BODY, ["Body_AbbottA", "Hands_T6", "Slippers_Green", "Head_AbbottA", "Hair_Short",
                                           "Tin_Treats"]),
    "Neighbour_AbbottB": (NEIGHBOUR_BODY, ["Body_AbbottB", "Hands_T2", "Slippers_Green", "Head_AbbottB", "Hair_Auburn",
                                           "Apron_Candy"]),
}


# --- The west lane's people (docs/living-street-west-lane.md; living-street §2.2, §4.1, §5.1) ---------------------
# The door neighbours of the west lane's three houses (the two Hallorans of the party house, the saltbox's neighbour,
# the cedar house's grandpa), the two Bramble Row grown-ups chatting at the cider table, and the uncle walking the
# west lane's trick-or-treat round with the skeleton child. The grown-up body again (skeleton, bind pose and every clip
# of CrowdAdult), exported as its own FBX with its own atlas, `CrowdNeighboursWest_*`, so the shipped files stay as
# they are. House clothes and slippers at the doors, outdoor shoes for the others; no costume theme at all, no silver
# (the white hair is a warm cream), no owl, fox, moth, moon, star or bell motif, and never Mrs. Ortega (she comes down
# from Bramble Row only after case 01's stamp, §3.2).
NEIGHBOUR_WEST_BODY = "CrowdNeighboursWest"
ATLAS[NEIGHBOUR_WEST_BODY] = NEIGHBOUR_WEST_BODY
PAL.update({"mustard": H(0xC9A040), "teal": H(0x3E6E72)})
NEIGHBOUR_WEST_PARTS = {
    "Body_HalloranA": ("Body", "body", dict(top="candy_stripe", legs="plum")),
    "Body_HalloranB": ("Body", "body", dict(top="green_knit", legs="ink")),  # witch green: reads at night beside the lit hall
    "Body_Saltbox": ("Body", "body", dict(top="orange_knit", legs="night")),
    "Body_Cedar": ("Body", "body", dict(top="berry_knit", legs="kraft_dark", print="cardigan")),
    "Body_BrambleA": ("Body", "body", dict(top="plum", legs="ink", cuff="bone")),
    "Body_BrambleB": ("Body", "body", dict(top="teal_knit", legs="kraft_dark")),
    "Body_Uncle": ("Body", "body", dict(top="mustard_knit", legs="indigo")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T3": ("Hands", "hands", dict(tone="t3")),
    "Hands_T5": ("Hands", "hands", dict(tone="t5")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Slippers_Orange": ("Shoes", "slippers", dict(colour="orange", cuff="bone")),
    "Slippers_Indigo": ("Shoes", "slippers", dict(colour="indigo", cuff="white")),
    "Shoes_Kraft": ("Shoes", "shoes", dict(upper="kraft_dark", accent="bone")),
    "Shoes_Ink": ("Shoes", "shoes", dict(upper="ink", accent="orange")),
    "Head_HalloranA": ("Head", "head", dict(tone="t3", iris="hazel", paint="plain", freckles=True, hair="auburn")),
    "Head_HalloranB": ("Head", "head", dict(tone="t5", iris="dark", paint="plain", beard=True, hair="black")),
    "Head_Saltbox": ("Head", "head", dict(tone="t6", iris="brown", paint="plain", hair="black")),
    "Head_Cedar": ("Head", "head", dict(tone="t1", iris="blue", paint="plain", glasses=True, hair="white")),
    "Head_BrambleA": ("Head", "head", dict(tone="t1", iris="green", paint="plain", freckles=True, hair="brown")),
    "Head_BrambleB": ("Head", "head", dict(tone="t6", iris="dark", paint="plain", beard=True, hair="dark")),
    "Head_Uncle": ("Head", "head", dict(tone="t3", iris="brown", paint="plain", hair="fair")),
    "Hair_LongAuburn": ("Hair", "hair", dict(style="long", colour="auburn")),
    "Hair_CropBlack": ("Hair", "hair", dict(style="crop", colour="black")),
    "Hair_PuffsBlack": ("Hair", "hair", dict(style="puffs", colour="black")),
    "Hair_ShortWhite": ("Hair", "hair", dict(style="short", colour="white")),
    "Hair_BunBrown": ("Hair", "hair", dict(style="bun", colour="brown")),
    "Hair_ShortDark": ("Hair", "hair", dict(style="short", colour="dark")),
    "Hair_ShortFair": ("Hair", "hair", dict(style="short", colour="fair")),
    "Beanie_Green": ("HeadPiece", "beanie", dict(colour="green_dark", band="orange")),
    "Basket_Treats": ("Prop", "basket", {}),
    "Bag_Paper": ("Prop", "bag", {}),
    "Tin_Treats": ("Prop", "tin", dict(colour="orange", band="bone")),
    "Mug_Cider": ("Prop", "mug", dict(colour="bone", band="orange")),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="candy")),
}
PARTS[NEIGHBOUR_WEST_BODY] = NEIGHBOUR_WEST_PARTS

# id -> (body, [parts]); the same tables as CrowdKit.NeighboursWest, CrowdKit.Bramble and CrowdKit.UncleWalker
NEIGHBOURS.update({
    # the party hosts: Mrs. Halloran (candy-and-orange stripes, long auburn hair, a basket of sweets) and Mr. Halloran
    "Neighbour_HalloranA": (NEIGHBOUR_WEST_BODY, ["Body_HalloranA", "Hands_T3", "Slippers_Orange", "Head_HalloranA",
                                                  "Hair_LongAuburn", "Basket_Treats"]),
    "Neighbour_HalloranB": (NEIGHBOUR_WEST_BODY, ["Body_HalloranB", "Hands_T5", "Slippers_Indigo", "Head_HalloranB",
                                                  "Hair_CropBlack"]),
    # the saltbox's gentle neighbour: an orange jumper, big black curls, a paper bag of sweets
    "Neighbour_Saltbox": (NEIGHBOUR_WEST_BODY, ["Body_Saltbox", "Hands_T6", "Slippers_Orange", "Head_Saltbox",
                                                "Hair_PuffsBlack", "Bag_Paper"]),
    # the cedar house's grandpa: a berry cardigan, white hair, round glasses, a tin of sweets
    "Neighbour_Cedar": (NEIGHBOUR_WEST_BODY, ["Body_Cedar", "Hands_T1", "Slippers_Indigo", "Head_Cedar", "Hair_ShortWhite",
                                              "Tin_Treats"]),
    # Bramble Row's two grown-ups at the cider table, a mug each
    "Bramble_A": (NEIGHBOUR_WEST_BODY, ["Body_BrambleA", "Hands_T1", "Shoes_Kraft", "Head_BrambleA", "Hair_BunBrown",
                                        "Mug_Cider"]),
    "Bramble_B": (NEIGHBOUR_WEST_BODY, ["Body_BrambleB", "Hands_T6", "Shoes_Ink", "Head_BrambleB", "Hair_ShortDark",
                                        "Beanie_Green", "Mug_Cider"]),
    # the uncle on the west lane's round with the skeleton child: a mustard jumper and a paper lantern
    "UncleGrownUp": (NEIGHBOUR_WEST_BODY, ["Body_Uncle", "Hands_T3", "Shoes_Kraft", "Head_Uncle", "Hair_ShortFair",
                                           "Lantern_Paper"]),
})


# --- Crowd kit v2 (phase 2 "Scale A": living-street §7 Targets, §9; docs/living-street-crowd-art.md "Kit v2") ----
# Three more files, one per base body, each on its own atlas named after it (`<Body>_BaseColor`, which ModelKit finds by
# the model's name), so every shipped file and atlas stays as it is:
#   CrowdChildV2   the small child again (the same proportions, skeleton, bind pose and clips as CrowdChild) with new
#                  costumes: friendly spider, bumblebee, frog prince, teddy bear, panda, paper-crown prince; and Theo
#   CrowdOlder     the older child, about 10-12 (~1.36 m, 5 heads, between Bea's and June's proportions), on the same
#                  skeleton conventions with every child clip fitted to it; and the Penn twins
#   CrowdAdultV2   the grown-up again (the same skeleton and clips as CrowdAdult): patchwork giant, bumblebee, bear ears,
#                  box robot, sheet ghost, frog, paper-crown queen, spider, grandma and stripes; Coach Amara the
#                  scarecrow, Theo's dad and the Penns' mum
# A walker is still one part per slot of one file, merged into one skinned mesh: one draw call.
# Reserved looks (§3.4 rule 6) stay out of every generic walker: no silver, foil, cape, wings, pumpkin, witch, pirate,
# mummy, fortune teller, wizard or gingerbread witch, no scarecrow or dragon (those are Coach Amara's and Theo's own),
# no ghost-in-overalls, no owl, fox, moth, moon, star or bell motif. A named resident's parts carry its own theme and
# no generic walker wears them.
CHILD2_BODY, OLDER_BODY, ADULT2_BODY = "CrowdChildV2", "CrowdOlder", "CrowdAdultV2"
V2_BODIES = (CHILD2_BODY, OLDER_BODY, ADULT2_BODY)
for _b in V2_BODIES:
    ATLAS[_b] = _b
PAL.update({"honey": H(0xD9A441), "denim": H(0x4A5A86), "straw": H(0xE2C06A), "ink_soft": H(0x2C2636),
            "dragon": H(0x4E9A3C)})  # Theo's dragon: a leafy mid green, lighter than the night, darker than the frog's

# The body kinds, for the scripts that differ by body (clip set, walk cadence, face layout).
KIND = {"CrowdChild": "child", CHILD2_BODY: "child", OLDER_BODY: "older"}


def kind(body):
    """'child', 'older' or 'adult' (every grown-up file: the walkers', the neighbours', v2)."""
    return KIND.get(body, "adult")


CHILD2_PARTS = {
    # onesies and suits: top (torso and sleeves) and legs; `print` paints a pattern (belly patch, web, panda)
    "Body_Spider": ("Body", "body", dict(top="purple", legs="purple", print="web")),
    "Body_Bee": ("Body", "body", dict(top="ink_soft", legs="ink_soft", cuff="candy")),
    "Body_Frog": ("Body", "body", dict(top="green", legs="green", print="belly", belly="candy")),
    "Body_Bear": ("Body", "body", dict(top="kraft", legs="kraft", print="belly", belly="bone")),
    "Body_Panda": ("Body", "body", dict(top="bone", legs="ink_soft", print="panda")),
    "Body_Prince": ("Body", "body", dict(top="teal", legs="ink")),
    "Body_Theo": ("Body", "body", dict(top="dragon", legs="dragon", print="belly", belly="candy")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T3": ("Hands", "hands", dict(tone="t3")),
    "Hands_T4": ("Hands", "hands", dict(tone="t4")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Hands_Ink": ("Hands", "hands", dict(glove="ink_soft")),
    "Hands_Green": ("Hands", "hands", dict(glove="green")),
    "Hands_Kraft": ("Hands", "hands", dict(glove="kraft_dark")),
    "Shoes_Orange": ("Shoes", "shoes", dict(upper="orange", accent="purple")),
    "Shoes_Candy": ("Shoes", "shoes", dict(upper="candy", accent="ink")),
    "Shoes_Plum": ("Shoes", "shoes", dict(upper="plum", accent="candy")),
    "Shoes_Green": ("Shoes", "shoes", dict(upper="green", accent="night")),
    "Shoes_Ink": ("Shoes", "shoes", dict(upper="ink", accent="bone")),
    "Head_A": ("Head", "head", dict(tone="t1", iris="hazel", paint="plain", freckles=True)),
    "Head_B": ("Head", "head", dict(tone="t4", iris="dark", paint="plain")),
    "Head_C": ("Head", "head", dict(tone="t6", iris="brown", paint="plain", mouth="grin")),
    "Head_D": ("Head", "head", dict(tone="t2", iris="blue", paint="plain")),
    "Head_Bear": ("Head", "head", dict(tone="t3", iris="brown", paint="bear")),
    "Head_Panda": ("Head", "head", dict(tone="t2", iris="dark", paint="panda")),
    "Head_Theo": ("Head", "head", dict(tone="t3", iris="green", paint="plain", freckles=True, mouth="small")),
    "Hair_Puffs": ("Hair", "hair", dict(style="puffs", colour="black")),
    "Hair_Short": ("Hair", "hair", dict(style="short", colour="fair")),
    "Hair_Long": ("Hair", "hair", dict(style="long", colour="dark")),
    "Spider_Hood": ("HeadPiece", "hood", dict(colour="purple", eyes="spider")),
    "Bee_Antennae": ("HeadPiece", "antennae", dict(colour="ink_soft", ball="candy")),
    "Frog_Hood": ("HeadPiece", "hood", dict(colour="green", eyes="frog", crown=True)),
    "Bear_Hood": ("HeadPiece", "hood", dict(colour="kraft", ears="round", inner="honey")),
    "Panda_Hood": ("HeadPiece", "hood", dict(colour="bone", ears="round", ear_colour="ink_soft", inner="ink_soft")),
    "Crown_Paper": ("HeadPiece", "crown", {}),
    "Dragon_Hood": ("HeadPiece", "hood", dict(colour="dragon", spikes="orange", horns="candy")),
    "Bee_Tunic": ("Costume", "bee_tunic", {}),
    "Spider_Legs": ("Costume", "spider_legs", dict(colour="purple", tip="orange")),
    "Prince_Tunic": ("Costume", "tunic", dict(colour="teal", trim="candy", length=0.42, flare=1.3, belt="candy")),
    "Dragon_Tail": ("Tail", "tail", dict(colour="dragon", tip="orange", curve="dragon", spikes="orange")),
    "Pail_Plum": ("Prop", "pail", dict(colour="plum")),
    "Pail_Indigo": ("Prop", "pail", dict(colour="indigo")),
    "Bag_Paper": ("Prop", "bag", {}),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="candy")),
}
OLDER_PARTS = {
    "Body_Skeleton": ("Body", "body", dict(top="ink", legs="ink", print="skeleton")),
    "Body_PennTights": ("Body", "body", dict(top="indigo", legs="candy_stripe")),
    "Body_Bee": ("Body", "body", dict(top="ink_soft", legs="ink_soft", cuff="candy")),
    "Body_Robot": ("Body", "body", dict(top="orange", legs="ink")),
    "Body_Cat": ("Body", "body", dict(top="soot", legs="soot", print="cat_belly", cuff="bone")),
    "Body_Spider": ("Body", "body", dict(top="night", legs="night", print="web")),
    "Body_Princess": ("Body", "body", dict(top="berry", legs="plum")),
    "Body_Corn": ("Body", "body", dict(top="night", legs="bone_stripe")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T2": ("Hands", "hands", dict(tone="t2")),
    "Hands_T5": ("Hands", "hands", dict(tone="t5")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Hands_Bone": ("Hands", "hands", dict(glove="bone")),
    "Hands_Ink": ("Hands", "hands", dict(glove="ink_soft")),
    "Shoes_Candy": ("Shoes", "shoes", dict(upper="candy", accent="plum")),
    "Shoes_Plum": ("Shoes", "shoes", dict(upper="plum", accent="candy")),
    "Shoes_Green": ("Shoes", "shoes", dict(upper="green", accent="night")),
    "Shoes_Orange": ("Shoes", "shoes", dict(upper="orange", accent="ink")),
    "Head_PennSkull": ("Head", "head", dict(tone="t1", iris="green", paint="skull", hair="auburn")),
    "Head_A": ("Head", "head", dict(tone="t2", iris="blue", paint="plain")),
    "Head_B": ("Head", "head", dict(tone="t5", iris="dark", paint="plain", mouth="grin")),
    "Head_C": ("Head", "head", dict(tone="t6", iris="brown", paint="plain")),
    "Head_D": ("Head", "head", dict(tone="t1", iris="hazel", paint="plain", freckles=True)),
    "Head_Cat": ("Head", "head", dict(tone="t3", iris="green", paint="cat")),
    "Hair_PennBunches": ("Hair", "hair", dict(style="puffs", colour="auburn")),
    "Hair_Long": ("Hair", "hair", dict(style="long", colour="dark")),
    "Hair_Short": ("Hair", "hair", dict(style="short", colour="brown")),
    "Penn_Scarf": ("HeadPiece", "scarf", dict(colour="candy", stripe="plum")),
    "Penn_SheetScarf": ("HeadPiece", "scarf", dict(colour="candy", stripe="plum", over="sheet")),
    "Bee_Antennae": ("HeadPiece", "antennae", dict(colour="ink_soft", ball="candy")),
    "Robot_Helmet": ("HeadPiece", "robot_helmet", {}),
    "Cat_Hood": ("HeadPiece", "hood", dict(colour="soot", ears=True, collar="candy")),
    "Spider_Hood": ("HeadPiece", "hood", dict(colour="night", eyes="spider")),
    "Crown_Paper": ("HeadPiece", "crown", {}),
    "Penn_Sheet": ("Costume", "ghost_sheet", dict(face="drawn")),
    "Bee_Tunic": ("Costume", "bee_tunic", {}),
    "Robot_Box": ("Costume", "robot_box", {}),
    "Spider_Legs": ("Costume", "spider_legs", dict(colour="night", tip="candy")),
    "Princess_Dress": ("Costume", "tunic", dict(colour="berry", trim="candy", length=0.7, flare=1.5)),
    "CandyCorn_Tunic": ("Costume", "candy_corn", {}),
    "Cat_Tail": ("Tail", "tail", dict(colour="soot", tip="bone", tip_scale=1.4)),
    "Pail_Plum": ("Prop", "pail", dict(colour="plum")),
    "Pail_Indigo": ("Prop", "pail", dict(colour="indigo")),
    "Bag_Paper": ("Prop", "bag", {}),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="candy")),
}
ADULT2_PARTS = {
    "Body_Amara": ("Body", "body", dict(top="berry", legs="denim", print="plaid")),
    "Body_TheoDad": ("Body", "body", dict(top="teal_knit", legs="kraft_dark")),
    "Body_PennMum": ("Body", "body", dict(top="plum_knit", legs="ink")),
    "Body_Bee": ("Body", "body", dict(top="bee_stripe", legs="ink")),
    "Body_Indigo": ("Body", "body", dict(top="indigo", legs="night")),
    "Body_Frog": ("Body", "body", dict(top="green_knit", legs="ink")),
    "Body_Honey": ("Body", "body", dict(top="honey_knit", legs="indigo")),
    "Body_Rose": ("Body", "body", dict(top="rose_knit", legs="night", print="cardigan")),
    "Body_Stripes": ("Body", "body", dict(top="orange_stripe", legs="denim")),
    "Body_Spider": ("Body", "body", dict(top="purple", legs="ink", print="web")),
    "Hands_T1": ("Hands", "hands", dict(tone="t1")),
    "Hands_T2": ("Hands", "hands", dict(tone="t2")),
    "Hands_T3": ("Hands", "hands", dict(tone="t3")),
    "Hands_T4": ("Hands", "hands", dict(tone="t4")),
    "Hands_T5": ("Hands", "hands", dict(tone="t5")),
    "Hands_T6": ("Hands", "hands", dict(tone="t6")),
    "Shoes_Kraft": ("Shoes", "shoes", dict(upper="kraft_dark", accent="bone")),
    "Shoes_Ink": ("Shoes", "shoes", dict(upper="ink", accent="orange")),
    "Shoes_Bone": ("Shoes", "shoes", dict(upper="bone", accent="plum")),
    "Shoes_Plum": ("Shoes", "shoes", dict(upper="plum", accent="candy")),
    "Head_Amara": ("Head", "head", dict(tone="t5", iris="dark", paint="rosy", freckles=True, hair="black")),
    "Head_TheoDad": ("Head", "head", dict(tone="t3", iris="green", paint="plain", beard=True, glasses=True,
                                          hair="dark")),
    "Head_PennMum": ("Head", "head", dict(tone="t1", iris="green", paint="plain", freckles=True, hair="auburn")),
    "Head_Giant": ("Head", "head", dict(tone="t4", iris="dark", paint="stitch", hair="black")),
    "Head_A": ("Head", "head", dict(tone="t2", iris="blue", paint="plain", hair="brown")),
    "Head_B": ("Head", "head", dict(tone="t6", iris="dark", paint="plain", beard=True, hair="black")),
    "Head_C": ("Head", "head", dict(tone="t1", iris="blue", paint="plain", glasses=True, hair="grey")),
    "Head_D": ("Head", "head", dict(tone="t5", iris="brown", paint="plain", hair="dark")),
    "Hair_Braids": ("Hair", "hair", dict(style="braids", colour="black")),
    "Hair_ShortDark": ("Hair", "hair", dict(style="short", colour="dark")),
    "Hair_LongAuburn": ("Hair", "hair", dict(style="long", colour="auburn")),
    "Hair_Flat": ("Hair", "hair", dict(style="flat", colour="black")),
    "Hair_Bun": ("Hair", "hair", dict(style="bun", colour="brown")),
    "Hair_GreyBun": ("Hair", "hair", dict(style="bun", colour="grey")),
    "Hair_Crop": ("Hair", "hair", dict(style="crop", colour="black")),
    "Hair_LongDark": ("Hair", "hair", dict(style="long", colour="dark")),
    "Scarecrow_Hat": ("HeadPiece", "straw_hat", {}),
    "Beanie_Spikes": ("HeadPiece", "beanie", dict(colour="green_dark", band="green", spikes="orange")),
    "Penn_Scarf": ("HeadPiece", "scarf", dict(colour="candy", stripe="plum")),
    "Bee_Antennae": ("HeadPiece", "antennae", dict(colour="ink_soft", ball="candy")),
    "Bear_Ears": ("HeadPiece", "ears_band", dict(colour="kraft_dark", round=True, inner="honey")),
    "Robot_Helmet": ("HeadPiece", "robot_helmet", {}),
    "Frog_Hood": ("HeadPiece", "hood", dict(colour="green", eyes="frog", crown=False)),
    "Crown_Paper": ("HeadPiece", "crown", {}),
    "Spider_Hood": ("HeadPiece", "hood", dict(colour="purple", eyes="spider")),
    "Scarecrow_Vest": ("Costume", "straw_vest", {}),
    "Patch_Coat": ("Costume", "tunic", dict(colour="green_dark", trim="kraft_dark", length=0.62, flare=1.12,
                                           patches=True)),
    "Robot_Box": ("Costume", "robot_box", {}),
    "Ghost_Sheet": ("Costume", "ghost_sheet", {}),
    "Spider_Legs": ("Costume", "spider_legs", dict(colour="purple", tip="orange")),
    "Pail_Indigo": ("Prop", "pail", dict(colour="indigo")),
    "Bag_Paper": ("Prop", "bag", {}),
    "Lantern_Paper": ("Prop", "lantern", dict(colour="bone")),
}
PARTS[CHILD2_BODY] = CHILD2_PARTS
PARTS[OLDER_BODY] = OLDER_PARTS
PARTS[ADULT2_BODY] = ADULT2_PARTS

# The v2 walkers: id -> (body, [parts]). The same table as CrowdKit.WalkersV2 in Assets/SpookyStreet/Core/Crowd/CrowdKit.cs.
V2_WALKERS = {
    # small children (CrowdChildV2)
    "SpiderKid": (CHILD2_BODY, ["Body_Spider", "Hands_Ink", "Shoes_Orange", "Head_C", "Spider_Hood", "Spider_Legs",
                                "Pail_Plum"]),
    "BeeKid": (CHILD2_BODY, ["Body_Bee", "Hands_T1", "Shoes_Candy", "Head_A", "Hair_Puffs", "Bee_Antennae", "Bee_Tunic",
                             "Bag_Paper"]),
    "FrogKid": (CHILD2_BODY, ["Body_Frog", "Hands_Green", "Shoes_Plum", "Head_D", "Frog_Hood", "Pail_Indigo"]),
    "BearKid": (CHILD2_BODY, ["Body_Bear", "Hands_Kraft", "Shoes_Green", "Head_Bear", "Bear_Hood", "Pail_Plum"]),
    "PandaKid": (CHILD2_BODY, ["Body_Panda", "Hands_Ink", "Shoes_Candy", "Head_Panda", "Panda_Hood", "Bag_Paper"]),
    "PrinceKid": (CHILD2_BODY, ["Body_Prince", "Hands_T6", "Shoes_Plum", "Head_B", "Hair_Short", "Crown_Paper",
                                "Prince_Tunic", "Lantern_Paper"]),
    "BeeKidB": (CHILD2_BODY, ["Body_Bee", "Hands_T4", "Shoes_Orange", "Head_C", "Hair_Long", "Bee_Antennae",
                              "Bee_Tunic", "Pail_Indigo"]),
    "SpiderKidB": (CHILD2_BODY, ["Body_Spider", "Hands_T1", "Shoes_Green", "Head_A", "Spider_Hood", "Spider_Legs",
                                 "Bag_Paper"]),
    "FrogKidB": (CHILD2_BODY, ["Body_Frog", "Hands_T6", "Shoes_Ink", "Head_B", "Frog_Hood", "Bag_Paper"]),
    # older children (CrowdOlder)
    "BeeOlder": (OLDER_BODY, ["Body_Bee", "Hands_T2", "Shoes_Candy", "Head_A", "Hair_Long", "Bee_Antennae", "Bee_Tunic",
                              "Bag_Paper"]),
    "RobotOlder": (OLDER_BODY, ["Body_Robot", "Hands_T6", "Shoes_Green", "Head_C", "Robot_Helmet", "Robot_Box",
                                "Pail_Plum"]),
    "CatOlder": (OLDER_BODY, ["Body_Cat", "Hands_Ink", "Shoes_Plum", "Head_Cat", "Cat_Hood", "Cat_Tail", "Pail_Indigo"]),
    "SpiderOlder": (OLDER_BODY, ["Body_Spider", "Hands_Ink", "Shoes_Orange", "Head_B", "Spider_Hood", "Spider_Legs",
                                 "Bag_Paper"]),
    "PrincessOlder": (OLDER_BODY, ["Body_Princess", "Hands_T5", "Shoes_Plum", "Head_B", "Hair_Long", "Crown_Paper",
                                   "Princess_Dress", "Pail_Plum"]),
    "CandyCornOlder": (OLDER_BODY, ["Body_Corn", "Hands_T1", "Shoes_Green", "Head_D", "Hair_Short", "CandyCorn_Tunic",
                                    "Pail_Indigo"]),
    # grown-ups (CrowdAdultV2)
    "GiantGrownUp": (ADULT2_BODY, ["Body_Indigo", "Hands_T4", "Shoes_Kraft", "Head_Giant", "Hair_Flat", "Patch_Coat",
                                   "Pail_Indigo"]),
    "BeeGrownUp": (ADULT2_BODY, ["Body_Bee", "Hands_T2", "Shoes_Ink", "Head_A", "Hair_Bun", "Bee_Antennae", "Bag_Paper"]),
    "BearGrownUp": (ADULT2_BODY, ["Body_Honey", "Hands_T5", "Shoes_Plum", "Head_D", "Hair_LongDark", "Bear_Ears",
                                  "Lantern_Paper"]),
    "RobotGrownUp": (ADULT2_BODY, ["Body_Indigo", "Hands_T6", "Shoes_Ink", "Head_B", "Robot_Helmet", "Robot_Box",
                                   "Bag_Paper"]),
    "GhostGrownUp": (ADULT2_BODY, ["Body_Indigo", "Hands_T1", "Shoes_Bone", "Ghost_Sheet", "Pail_Indigo"]),
    "FrogGrownUp": (ADULT2_BODY, ["Body_Frog", "Hands_T3", "Shoes_Kraft", "Head_D", "Frog_Hood", "Bag_Paper"]),
    "QueenGrownUp": (ADULT2_BODY, ["Body_Rose", "Hands_T6", "Shoes_Plum", "Head_B", "Hair_LongDark", "Crown_Paper",
                                   "Lantern_Paper"]),
    "SpiderGrownUp": (ADULT2_BODY, ["Body_Spider", "Hands_T2", "Shoes_Bone", "Head_A", "Spider_Hood", "Spider_Legs",
                                    "Pail_Indigo"]),
    "GrandmaGrownUp": (ADULT2_BODY, ["Body_Rose", "Hands_T1", "Shoes_Kraft", "Head_C", "Hair_GreyBun", "Bear_Ears",
                                     "Bag_Paper"]),
    "StripesGrownUp": (ADULT2_BODY, ["Body_Stripes", "Hands_T4", "Shoes_Ink", "Head_B", "Hair_Crop", "Bee_Antennae",
                                     "Lantern_Paper"]),
}

# The named future-case residents (living-street §3.1, §3.2), in the design's looks, each kept apart from the generic
# crowd: Coach Amara the scarecrow (for the Lantern Walk), Theo the little dragon with his dad (whose green beanie wears
# three orange felt spikes, like Theo's), and the Penn twins (an older skeleton and an older sheet ghost with a drawn-on
# face, matching candy-and-plum striped scarves, matching shoes and pails) with their mum in the same scarf.
RESIDENTS = {
    "CoachAmara": (ADULT2_BODY, ["Body_Amara", "Hands_T5", "Shoes_Kraft", "Head_Amara", "Hair_Braids", "Scarecrow_Hat",
                                 "Scarecrow_Vest"]),
    "Theo": (CHILD2_BODY, ["Body_Theo", "Hands_T3", "Shoes_Orange", "Head_Theo", "Dragon_Hood", "Dragon_Tail",
                           "Bag_Paper"]),
    "TheoDad": (ADULT2_BODY, ["Body_TheoDad", "Hands_T3", "Shoes_Kraft", "Head_TheoDad", "Hair_ShortDark",
                              "Beanie_Spikes", "Lantern_Paper"]),
    "PennTwinSkeleton": (OLDER_BODY, ["Body_Skeleton", "Hands_Bone", "Shoes_Candy", "Head_PennSkull",
                                      "Hair_PennBunches", "Penn_Scarf", "Pail_Indigo"]),
    "PennTwinGhost": (OLDER_BODY, ["Body_PennTights", "Hands_T1", "Shoes_Candy", "Penn_Sheet", "Penn_SheetScarf",
                                   "Pail_Indigo"]),
    "PennMum": (ADULT2_BODY, ["Body_PennMum", "Hands_T1", "Shoes_Ink", "Head_PennMum", "Hair_LongAuburn", "Penn_Scarf",
                              "Bag_Paper"]),
}
# the reserved theme each resident's own parts may carry (CrowdKit.Residents)
RESIDENT_THEME = {"CoachAmara": "Scarecrow", "Theo": "Dragon"}
