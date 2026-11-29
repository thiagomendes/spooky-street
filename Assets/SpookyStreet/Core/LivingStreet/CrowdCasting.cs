using System;
using System.Collections.Generic;
using SpookyStreet.Core.Crowd;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// Who walks each crowd route, lap by lap (crowd kit v2, docs/living-street-crowd-art.md "Kit v2"; living-street §3.1,
    /// §7). A route keeps its walkers' places and bodies (the gameplay code's <see cref="CrowdRoute"/> and
    /// <see cref="CrowdClock"/> are untouched), but the family on it changes from one lap to the next: each lap draws the
    /// next family of the route's own list, and the street shows it once the old family is out of view. Lap 0 is the
    /// route's own <see cref="CrowdRoute.Members"/>.
    /// <list type="bullet">
    /// <item>No two families on the street are ever alike: every route draws from its own families, and no walker recipe is
    /// in two routes' lists, so neither a family nor a walker can be seen twice at once.</item>
    /// <item>Every family is a trick-or-treat or strolling family of the design: one grown-up with one or two children,
    /// each a different costume; some families dress alike (the bees, the frogs, the royals), as real ones do.</item>
    /// <item>A member keeps its body from lap to lap (a small child's place takes a small child, an older child's an older
    /// child, a grown-up's a grown-up), so the walk's numbers (<see cref="CrowdKit.WalkSpeed"/>, the walk transitions)
    /// stay the ones the clock was built with.</item>
    /// <item>The named future-case residents walk as families of their own: the Penn twins with their mum on the first
    /// door round, Theo with his dad among the strollers. Coach Amara leads the Lantern Walk instead.</item>
    /// </list>
    /// </summary>
    public static class CrowdCasting
    {
        /// <summary>Each route's families in lap order (recipe ids in the route's member order).</summary>
        public static readonly IReadOnlyDictionary<string, string[][]> Families = new Dictionary<string, string[][]>
        {
            // two older children and a grown-up
            ["group_a"] = new[]
            {
                new[] { "PennTwinSkeleton", "PennTwinGhost", "PennMum" },
                new[] { "BeeOlder", "RobotOlder", "GiantGrownUp" },
                new[] { "CatOlder", "PrincessOlder", "BearGrownUp" },
                new[] { "SpiderOlder", "CandyCornOlder", "SpiderGrownUp" },
            },
            // two small children and a grown-up
            ["group_b"] = new[]
            {
                new[] { "RobotKid", "QueenKid", "SkeletonGrownUp" },
                new[] { "BeeKid", "BeeKidB", "BeeGrownUp" },
                new[] { "GhostKid", "CatKid", "CatGrownUp" },
                new[] { "PandaKid", "BearKid", "GrandmaGrownUp" },
            },
            // a grown-up and a small child, strolling
            ["strollers"] = new[]
            {
                new[] { "KingGrownUp", "CandyCornKid" },
                new[] { "TheoDad", "Theo" },
                new[] { "StripesGrownUp", "SpiderKidB" },
                new[] { "GhostGrownUp", "FrogKidB" },
            },
            // a small child and a grown-up on the west lane's door round
            ["group_west"] = new[]
            {
                new[] { "SkeletonKid", "UncleGrownUp" },
                new[] { "FrogKid", "FrogGrownUp" },
                new[] { "SpiderKid", "RobotGrownUp" },
                new[] { "PrinceKid", "QueenGrownUp" },
            },
        };

        /// <summary>The families of <paramref name="route"/> (one family, its own members, for a route with no list).</summary>
        public static string[][] FamiliesOf(CrowdRoute route)
        {
            if (Families.TryGetValue(route.Id, out var list))
            {
                return list;
            }

            var ids = new string[route.Members.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = route.Members[i].Look.Recipe;
            }

            return new[] { ids };
        }

        /// <summary>Which of the route's families walks lap <paramref name="lap"/> (0 is the route's own members).</summary>
        public static int FamilyIndex(CrowdRoute route, int lap)
        {
            int n = FamiliesOf(route).Length;
            return ((lap % n) + n) % n;
        }

        /// <summary>The look of member <paramref name="member"/> in family <paramref name="family"/> of the route.</summary>
        public static WalkerLook Look(CrowdRoute route, int family, int member) =>
            new WalkerLook(FamiliesOf(route)[family][member]);

        /// <summary>Every recipe id any route draws, in no particular order.</summary>
        public static IEnumerable<string> AllRecipes()
        {
            foreach (var kv in Families)
            {
                foreach (var family in kv.Value)
                {
                    foreach (string id in family)
                    {
                        yield return id;
                    }
                }
            }
        }

        /// <summary>True when the two looks share a body (and so the walk's numbers), the rule a member's place keeps.</summary>
        public static bool SameBody(string modelA, string modelB) =>
            string.Equals(CrowdKit.BaseBody(modelA), CrowdKit.BaseBody(modelB), StringComparison.Ordinal);
    }
}
