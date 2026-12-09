using System.Collections.Generic;
using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Marks a flat body of water whose surface is at this transform's height. Its horizontal extent is the attached
    /// renderer's bounds, or <see cref="size"/> when set. Movement and cameras query it through <see cref="TryGetSurface"/>.
    /// The renderer is only visual: water has no collider, so the player sinks in until the swim rules take over.
    /// </summary>
    public sealed class WaterBody : MonoBehaviour
    {
        static readonly List<WaterBody> Active = new List<WaterBody>();

        [Tooltip("Horizontal size in metres, centred on this transform. Zero uses the renderer's bounds.")]
        [SerializeField] Vector2 size = Vector2.zero;

        Rect area;

        public float SurfaceHeight => transform.position.y;

        void OnEnable()
        {
            RefreshArea();
            if (!Active.Contains(this)) Active.Add(this);
        }

        void OnDisable() => Active.Remove(this);

        public void RefreshArea()
        {
            var r = GetComponent<Renderer>();
            if (size.x > 0f && size.y > 0f)
                area = new Rect(transform.position.x - size.x / 2f, transform.position.z - size.y / 2f, size.x, size.y);
            else if (r != null)
                area = new Rect(r.bounds.min.x, r.bounds.min.z, r.bounds.size.x, r.bounds.size.z);
            else
                area = Rect.zero;
        }

        public bool Covers(Vector3 position) => area.Contains(new Vector2(position.x, position.z));

        /// <summary>The highest water surface covering this horizontal position, if any.</summary>
        public static bool TryGetSurface(Vector3 position, out float surfaceHeight)
        {
            surfaceHeight = float.NegativeInfinity;
            var found = false;
            for (var i = 0; i < Active.Count; i++)
            {
                var w = Active[i];
                if (w == null || !w.Covers(position)) continue;
                if (w.SurfaceHeight > surfaceHeight) surfaceHeight = w.SurfaceHeight;
                found = true;
            }
            return found;
        }

        /// <summary>Ground height for shore searches: the highest active terrain under the point, or -infinity.</summary>
        public static float GroundHeight(Vector2 xz)
        {
            var best = float.NegativeInfinity;
            var p = new Vector3(xz.x, 0f, xz.y);
            foreach (var t in Terrain.activeTerrains)
            {
                var o = t.transform.position;
                var s = t.terrainData.size;
                if (xz.x < o.x || xz.y < o.z || xz.x > o.x + s.x || xz.y > o.z + s.z) continue;
                best = Mathf.Max(best, t.SampleHeight(p) + o.y);
            }
            return best;
        }
    }
}
