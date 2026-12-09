using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>
    /// When this camera is below a <see cref="WaterBody"/> surface, swaps in dense blue-green fog and a screen tint.
    /// The water surface mesh is one-sided, so without this the sea would vanish from below.
    /// Scene fog settings are restored as soon as the camera leaves the water or this component is disabled.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class UnderwaterView : MonoBehaviour
    {
        [SerializeField] Color fogColor = new Color(0.05f, 0.24f, 0.28f);
        [SerializeField] float fogDensity = 0.09f;
        [SerializeField] Color tint = new Color(0.02f, 0.2f, 0.25f, 0.45f);

        bool underwater;
        bool savedFog;
        FogMode savedMode;
        Color savedColor;
        float savedDensity;
        Canvas overlay;

        public bool IsUnderwater => underwater;

        void LateUpdate()
        {
            var below = WaterBody.TryGetSurface(transform.position, out var surface) && transform.position.y < surface;
            if (below != underwater) Apply(below);
        }

        void OnDisable() { if (underwater) Apply(false); }

        void Apply(bool enter)
        {
            underwater = enter;
            if (enter)
            {
                savedFog = RenderSettings.fog;
                savedMode = RenderSettings.fogMode;
                savedColor = RenderSettings.fogColor;
                savedDensity = RenderSettings.fogDensity;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;
            }
            else
            {
                RenderSettings.fog = savedFog;
                RenderSettings.fogMode = savedMode;
                RenderSettings.fogColor = savedColor;
                RenderSettings.fogDensity = savedDensity;
            }
            EnsureOverlay();
            overlay.enabled = enter;
        }

        void EnsureOverlay()
        {
            if (overlay != null) return;
            var go = new GameObject("Underwater tint", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            overlay = go.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 1; // below the HUD (10) and the map (5..15)
            var image = new GameObject("Tint", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(go.transform, false);
            image.color = tint;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
