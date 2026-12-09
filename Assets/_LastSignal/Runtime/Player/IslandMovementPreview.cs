using UnityEngine;
using UnityEngine.InputSystem;
namespace LastSignal
{
    /// <summary>
    /// Standalone movement preview; does not create or advance mission state. Survival does not apply here, so
    /// swimming has no stamina cost. R (keyboard only) and clicking to resume are preview-only developer conveniences.
    /// </summary>
    public sealed class IslandMovementPreview : MonoBehaviour
    {
        [SerializeField] InputRouter input;
        [SerializeField] PlayerController player;
        [SerializeField] Terrain terrain;
        [SerializeField] Vector3 spawn;
        [SerializeField] float spawnYaw;
        [SerializeField] IslandMapView map;
        [SerializeField] string previewTitle = "Scene 5 — Remy movement preview";
        string notice;
        float noticeUntil;
        void Start()
        {
            Application.targetFrameRate = 60;
            input.Initialize(); player.BindPreview(input); Resume();
            player.WaterStateChanged += s => { if (s == WaterState.Swimming) Notice("Swimming — Shift swims faster. (No stamina cost in the preview.)"); };
            player.SwimWarning += () => Notice("Too far from shore — the current pushes you back toward land.");
            player.Teleport(spawn, Quaternion.Euler(0, spawnYaw, 0));
        }
        void Notice(string text) { notice = text; noticeUntil = Time.unscaledTime + 4f; }
        void Update()
        {
            if (map != null && map.IsOpen) return;
            if (input.BackPressed) Release();
            if (input.Current == InputRouter.Context.UI && Application.isFocused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Resume();
            if (input.Current != InputRouter.Context.Gameplay) return;
            var p = player.transform.position - terrain.transform.position;
            if ((Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) || p.x < 1 || p.z < 1 || p.x > terrain.terrainData.size.x-1 || p.z > terrain.terrainData.size.z-1 || p.y < -30)
                player.Teleport(spawn, Quaternion.Euler(0, spawnYaw, 0));
        }
        void Resume() { input.SetContext(InputRouter.Context.Gameplay); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        void Release() { input.SetContext(InputRouter.Context.UI); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnGUI()
        {
            if (map != null && map.IsOpen) return;
            GUI.Box(new Rect(16,16,560,52), input.Current == InputRouter.Context.Gameplay
                ? previewTitle + "\nWASD move · Mouse orbit · Wheel zoom · Shift run · Space jump · R return · M map · Esc cursor"
                : "Movement paused — click the Game view to resume");
            if (notice != null && Time.unscaledTime < noticeUntil) GUI.Box(new Rect(16,74,560,26), notice);
        }
    }
}
