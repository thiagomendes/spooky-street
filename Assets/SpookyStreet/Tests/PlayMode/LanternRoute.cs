using SpookyStreet.Core.Case;
using SpookyStreet.Core.World;
using UnityEngine;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Where Pip stands to use each of the lantern case's targets (docs/case01-lantern.md): a step from it on the side a
    /// child comes from, so the Use disc picks it the way it does in play. Shared by the case's route tests.
    /// </summary>
    public static class LanternRoute
    {
        public static Vector3 Of(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        public static Vector3 Target(string id) => Of(LanternWorld.Find(id).Position);

        public static Vector3 StandFor(string id)
        {
            var p = Target(id);
            switch (id)
            {
                case LanternStage.StarLantern:
                    return new Vector3(p.x, 0.75f, p.z + 0.9f);
                case LanternStage.WindowLook:
                    return new Vector3(p.x, 0.75f, p.z + 0.7f);
                case LanternStage.SideGate:
                    return new Vector3(p.x, 0.1f, p.z + 1.1f);
                case LanternStage.SmallPrints:
                    return new Vector3(EnvironmentLayout.SideGateX, 0.1f, p.z + 0.9f);
                case LanternStage.LanternTable:
                    // At its lane side, where a child stands to fold (the Green's anchor is too far to reach it).
                    return new Vector3(SpookyStreet.Core.LivingStreet.LivingStreetLayout.TableUseX, 0.1f,
                        SpookyStreet.Core.LivingStreet.LivingStreetLayout.TableUseZ);
                case LanternStage.Bench:
                {
                    // In front of the bench's free end: along the bench away from Mr. Vale, then out in front of it.
                    var vale = Target(LanternStage.Vale);
                    var along = new Vector3(p.x - vale.x, 0f, p.z - vale.z).normalized;
                    var front = new Vector3(-along.z, 0f, along.x);
                    return new Vector3(p.x, 0.1f, p.z) + front * 0.9f + along * 0.3f;
                }
                case LanternStage.JuneLookout:
                    return new Vector3(p.x - 1f, p.y + 0.05f, p.z);
                case LanternStage.WindowView:
                    return new Vector3(p.x, p.y + 0.05f, p.z + 0.9f);
                default:
                    // Witnesses and the street's clues: a metre from them toward the middle of the lane.
                    var toward = Mathf.Abs(p.z) > 0.8f ? new Vector3(0f, 0f, -Mathf.Sign(p.z)) : new Vector3(-Mathf.Sign(p.x), 0f, 0f);
                    return new Vector3(p.x, 0.1f, p.z) + toward * 1.1f;
            }
        }

        /// <summary>The loft, where June keeps her lookout (inside the owl house).</summary>
        public static Vector3 Loft
        {
            get
            {
                LanternWorld.TryGetAnchor(LanternAnchors.Loft, out var loft);
                return Of(loft);
            }
        }
    }
}
