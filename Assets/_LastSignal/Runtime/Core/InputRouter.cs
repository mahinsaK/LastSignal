using UnityEngine;
using UnityEngine.InputSystem;

namespace LastSignal
{
    /// <summary>
    /// Owns a private copy of the project's action asset and exposes exactly two contexts. In UI context the Player map
    /// is disabled, so menus, readers and the tuning panel can never move or turn the survivor.
    /// </summary>
    public sealed class InputRouter : MonoBehaviour
    {
        public enum Context { Gameplay, UI }

        [Tooltip("Assets/InputSystem_Actions.inputactions (Player + UI maps).")]
        [SerializeField] InputActionAsset actions;

        InputActionAsset runtimeActions;
        InputActionMap playerMap, uiMap;
        InputAction move, look, jump, sprint, interact, pause, journal, useMedkit;
        InputAction cancel, navigate, submit;
        // Optional actions: older copies of the action asset may not have them, so lookups are non-throwing.
        InputAction map, uiMapToggle, zoom;
        int contextChangedFrame = -1;

        public Context Current { get; private set; } = Context.UI;
        public bool IsReady => runtimeActions != null;

        void Awake() => Initialize();

        public bool Initialize()
        {
            if (runtimeActions != null) return true;
            if (actions == null)
            {
                Debug.LogError("[LastSignal] InputRouter has no InputActionAsset. Assign Assets/InputSystem_Actions.inputactions.", this);
                return false;
            }
            runtimeActions = Instantiate(actions);
            playerMap = runtimeActions.FindActionMap("Player", true);
            uiMap = runtimeActions.FindActionMap("UI", true);
            move = playerMap.FindAction("Move", true);
            look = playerMap.FindAction("Look", true);
            jump = playerMap.FindAction("Jump", true);
            sprint = playerMap.FindAction("Sprint", true);
            interact = playerMap.FindAction("Interact", true);
            pause = playerMap.FindAction("Pause", true);
            journal = playerMap.FindAction("Journal", true);
            useMedkit = playerMap.FindAction("UseMedkit", true);
            cancel = uiMap.FindAction("Cancel", true);
            navigate = uiMap.FindAction("Navigate", true);
            submit = uiMap.FindAction("Submit", true);
            map = playerMap.FindAction("Map");
            zoom = playerMap.FindAction("Zoom");
            uiMapToggle = uiMap.FindAction("Map");
            SetContext(Context.UI);
            return true;
        }

        public void SetContext(Context context)
        {
            if (!IsReady) return;
            Current = context;
            contextChangedFrame = Time.frameCount;
            if (context == Context.Gameplay)
            {
                uiMap.Disable();
                playerMap.Enable();
            }
            else
            {
                playerMap.Disable();
                uiMap.Enable();
            }
        }

        bool Gameplay => IsReady && Current == Context.Gameplay;
        bool Ui => IsReady && Current == Context.UI;
        // A press that caused a context switch must not also be read by the new context in the same frame.
        bool Fresh => Time.frameCount != contextChangedFrame;

        public Vector2 Move => Gameplay ? move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => Gameplay ? look.ReadValue<Vector2>() : Vector2.zero;
        public bool LookIsPointer => Gameplay && look.activeControl != null && look.activeControl.device is Pointer;
        public bool SprintHeld => Gameplay && sprint.IsPressed();
        public bool JumpPressed => Gameplay && Fresh && jump.WasPressedThisFrame();
        public bool InteractPressed => Gameplay && Fresh && interact.WasPressedThisFrame();
        public bool JournalPressed => Gameplay && Fresh && journal.WasPressedThisFrame();
        public bool MedkitPressed => Gameplay && Fresh && useMedkit.WasPressedThisFrame();
        /// <summary>Escape / Start: pause in gameplay, close or go back in UI.</summary>
        public bool BackPressed => Fresh && (Gameplay ? pause.WasPressedThisFrame() : Ui && cancel.WasPressedThisFrame());
        /// <summary>M / D-pad down: opens the map in gameplay, closes it in UI context.</summary>
        public bool MapPressed => Fresh && (Gameplay ? map != null && map.WasPressedThisFrame() : Ui && uiMapToggle != null && uiMapToggle.WasPressedThisFrame());
        /// <summary>Camera distance input. Positive zooms in. Mouse wheel gives per-frame deltas; shoulders give -1..1.</summary>
        public float Zoom => Gameplay && zoom != null ? zoom.ReadValue<float>() : 0f;
        public bool ZoomIsPointer => Gameplay && zoom != null && zoom.activeControl != null && zoom.activeControl.device is Pointer;
        public Vector2 Navigate => Ui ? navigate.ReadValue<Vector2>() : Vector2.zero;
        public bool SubmitPressed => Ui && Fresh && submit.WasPressedThisFrame();

        void OnDestroy()
        {
            if (runtimeActions == null) return;
            runtimeActions.Disable();
            Destroy(runtimeActions);
        }
    }
}
