using System.Collections.Generic;
using SpookyStreet.Core.LivingStreet;
using UnityEngine;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// Culls a lane end as a whole while the camera stands in the other lane (living-street §8, Core
    /// <see cref="StreetSectors"/>): its houses, hedges, lamps, props, lawn and the bend. Renderers are sorted into the
    /// heart and the two lanes once, by where their bounds sit; the heart's never change. Uses
    /// <see cref="Renderer.forceRenderingOff"/>, so it never fights the code that shows and hides a door's lamp, shadow or
    /// neighbour (<see cref="Renderer.enabled"/>). The crowd reads <see cref="Viewer"/> for its walkers.
    /// </summary>
    public sealed class StreetSectorCulling : MonoBehaviour
    {
        private readonly List<Renderer> _east = new List<Renderer>();
        private readonly List<Renderer> _west = new List<Renderer>();
        private readonly HashSet<Renderer> _known = new HashSet<Renderer>();
        private bool _applied;

        /// <summary>The camera whose position decides (null: <see cref="Camera.main"/>).</summary>
        public Camera View { get; set; }

        /// <summary>The viewer's sector now (the heart until the camera is a metre into a lane).</summary>
        public StreetSector Viewer { get; private set; } = StreetSector.Heart;

        /// <summary>Live renderers in each lane (tests, the log).</summary>
        public int EastCount => _east.Count;

        public int WestCount => _west.Count;

        /// <summary>Renderers culled right now.</summary>
        public int Culled { get; private set; }

        public static StreetSectorCulling Create(Transform parent)
        {
            var go = new GameObject("StreetSectors");
            go.transform.SetParent(parent, false);
            return go.AddComponent<StreetSectorCulling>();
        }

        /// <summary>Sorts every renderer under <paramref name="root"/> into its sector (once each).</summary>
        public void Add(Transform root)
        {
            if (root == null)
            {
                return;
            }

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!_known.Add(r))
                {
                    continue;
                }

                switch (StreetSectors.SectorOf(r.bounds.center.x))
                {
                    case StreetSector.EastLane:
                        _east.Add(r);
                        break;
                    case StreetSector.WestLane:
                        _west.Add(r);
                        break;
                }
            }

            _applied = false;
        }

        /// <summary>True when <paramref name="r"/> is one of the lane renderers this component culls.</summary>
        public bool Manages(Renderer r) => r != null && _known.Contains(r) && (_east.Contains(r) || _west.Contains(r));

        /// <summary>Decides from a camera on the lane's line at <paramref name="cameraX"/> (tests).</summary>
        public void Decide(float cameraX) => Decide(cameraX, 0f);

        /// <summary>Decides from the camera's plan position (tests drive it; the game calls it from LateUpdate).</summary>
        public void Decide(float cameraX, float cameraZ)
        {
            // Parts the crowd kit's factory destroys after spawning (a body's unused parts) leave dead entries.
            _east.RemoveAll(r => r == null);
            _west.RemoveAll(r => r == null);
            var viewer = StreetSectors.ViewerSector(cameraX, cameraZ, Viewer);
            if (viewer == Viewer && _applied)
            {
                return;
            }

            Viewer = viewer;
            _applied = true;
            int culled = 0;
            culled += Apply(_east, !StreetSectors.Renders(StreetSector.EastLane, viewer));
            culled += Apply(_west, !StreetSectors.Renders(StreetSector.WestLane, viewer));
            Culled = culled;
        }

        private static int Apply(List<Renderer> list, bool off)
        {
            int n = 0;
            foreach (var r in list)
            {
                if (r != null)
                {
                    r.forceRenderingOff = off;
                    n += off ? 1 : 0;
                }
            }

            return n;
        }

        private void LateUpdate()
        {
            var cam = View != null ? View : Camera.main;
            if (cam != null)
            {
                Decide(cam.transform.position.x, cam.transform.position.z);
            }
        }
    }
}
