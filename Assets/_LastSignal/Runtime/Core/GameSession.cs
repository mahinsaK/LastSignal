using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastSignal
{
    public enum GameMode
    {
        Title,
        Playing,
        Paused,
        /// <summary>A reader, journal or puzzle panel is open. World input is off.</summary>
        Modal,
        Collapsed,
        /// <summary>The live rescue reply is playing.</summary>
        Ending,
        Won,
    }

    /// <summary>
    /// Composition root and run owner. Creates the <see cref="SessionState"/>, binds scene systems in a fixed order,
    /// owns game mode (time scale, cursor, input context), recovery, and restart.
    /// Restart reloads the scene, so every system starts from a fresh state instead of many partial resets.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] InputRouter input;
        [SerializeField] PlayerController player;
        [SerializeField] Interactor interactor;
        [SerializeField] GameUI ui;
        [SerializeField] FeedbackPresenter feedback;
        [SerializeField] Checkpoint startCheckpoint;
        [SerializeField] float collapseRecoverySeconds = 2.5f;
        [Tooltip("Safety net: a player below this height (fell through the world) returns to the last checkpoint.")]
        [SerializeField] float respawnBelowY = -60f;

        static bool s_StartPlayingOnLoad;

        public GameConfig Config => config;
        public SessionState State { get; private set; }
        public GameMode Mode { get; private set; } = GameMode.Title;
        public InputRouter Input => input;
        public PlayerController Player => player;
        public Interactor Interactor => interactor;
        public GameUI UI => ui;
        public FeedbackPresenter Feedback => feedback;
        public Checkpoint CurrentCheckpoint { get; private set; }
        public float RunTime { get; private set; }
        public bool IsValid { get; private set; }

        public event Action<GameMode> ModeChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_StartPlayingOnLoad = false;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var problems = ValidateReferences();
            if (problems.Count > 0)
            {
                foreach (var problem in problems) Debug.LogError($"[LastSignal] {problem}", this);
                IsValid = false;
                enabled = false;
                return;
            }
            IsValid = true;
            State = new SessionState(config.Survival);
            input.Initialize();
            AudioListener.volume = LastSignalSettings.MasterVolume;
            State.Progression.FactSet += OnFactSet;
        }

        void Start()
        {
            if (!IsValid) return;
            // Explicit bind order: systems that observe state come after the state exists.
            player.Bind(this);
            player.WaterStateChanged += OnWaterStateChanged;
            player.SwimWarning += OnSwimWarning;
            interactor.Bind(this);
            feedback.Bind(this);
            ui.Bind(this);
            CurrentCheckpoint = startCheckpoint;

            if (s_StartPlayingOnLoad)
            {
                s_StartPlayingOnLoad = false;
                BeginPlay();
            }
            else
            {
                SetMode(GameMode.Title);
            }
        }

        void OnDestroy()
        {
            if (State != null) State.Progression.FactSet -= OnFactSet;
            if (player != null)
            {
                player.WaterStateChanged -= OnWaterStateChanged;
                player.SwimWarning -= OnSwimWarning;
            }
        }

        public List<string> ValidateReferences()
        {
            var problems = new List<string>();
            if (config == null) problems.Add("GameSession.config is not assigned (Assets/_LastSignal/Data/GameConfig.asset).");
            else problems.AddRange(config.Validate());
            if (input == null) problems.Add("GameSession.input is not assigned.");
            if (player == null) problems.Add("GameSession.player is not assigned.");
            if (interactor == null) problems.Add("GameSession.interactor is not assigned.");
            if (ui == null) problems.Add("GameSession.ui is not assigned.");
            if (feedback == null) problems.Add("GameSession.feedback is not assigned.");
            if (startCheckpoint == null) problems.Add("GameSession.startCheckpoint is not assigned; collapse recovery needs a spawn point.");
            return problems;
        }

        void Update()
        {
            switch (Mode)
            {
                case GameMode.Playing:
                    RunTime += Time.deltaTime;
                    if (input.BackPressed) { Pause(); return; }
                    if (input.JournalPressed) { ui.OpenJournal(); return; }
                    if (input.MapPressed && ui.HasMap) { ui.OpenMap(); return; }
                    if (input.MedkitPressed) TryUseMedkit();
                    if (State.Survival.IsCollapsed)
                        BeginCollapse(player.IsSwimming ? "You were too exhausted to keep swimming." : "You collapsed.");
                    else if (player.transform.position.y < respawnBelowY)
                    {
                        feedback.Info("You lost your footing. Back to the last safe spot.");
                        RespawnAtCheckpoint();
                    }
                    break;
                case GameMode.Paused:
                    if (input.BackPressed) Resume();
                    break;
                case GameMode.Modal:
                    if (input.BackPressed || (input.MapPressed && ui.IsMapOpen)) ui.CloseModal();
                    break;
            }
        }

        // ---------------------------------------------------------------- modes

        public void SetMode(GameMode mode)
        {
            Mode = mode;
            var worldActive = mode == GameMode.Playing;
            input.SetContext(worldActive ? InputRouter.Context.Gameplay : InputRouter.Context.UI);
            Cursor.lockState = worldActive ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !worldActive;
            // The ending keeps time running for its captions; every other non-play mode freezes hazards.
            Time.timeScale = mode == GameMode.Playing || mode == GameMode.Ending ? 1f : 0f;
            AudioListener.pause = mode == GameMode.Paused;
            ModeChanged?.Invoke(mode);
        }

        public void BeginPlay()
        {
            if (!IsValid) return;
            SetMode(GameMode.Playing);
            feedback.Info(ui.HasMap
                ? "Find a way off the island. [WASD] move, [E] interact, [J] journal, [M] map, [Esc] pause."
                : "Find a way off the island. [WASD] move, [E] interact, [J] journal, [Esc] pause.");
        }

        public void Pause()
        {
            if (Mode == GameMode.Playing) SetMode(GameMode.Paused);
        }

        public void Resume()
        {
            if (Mode == GameMode.Paused) SetMode(GameMode.Playing);
        }

        /// <summary>Called by UI when a reader, journal or puzzle panel opens.</summary>
        public void EnterModal()
        {
            if (Mode == GameMode.Playing || Mode == GameMode.Modal) SetMode(GameMode.Modal);
        }

        public void ExitModal()
        {
            if (Mode == GameMode.Modal) SetMode(GameMode.Playing);
        }

        public void Restart()
        {
            s_StartPlayingOnLoad = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            var scene = gameObject.scene;
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- interaction

        /// <summary>The one path every interaction takes: check the target's prompt, then act or explain why not.</summary>
        public bool TryInteract(IInteractable target)
        {
            if (target == null || Mode != GameMode.Playing) return false;
            var prompt = target.GetPrompt(this);
            if (prompt.IsNone) return false;
            if (!prompt.Available)
            {
                feedback.Blocked(prompt.Detail);
                return false;
            }
            target.Interact(this);
            return true;
        }

        public bool TryUseMedkit()
        {
            var survival = State.Survival;
            ItemDefinition kit = null;
            foreach (var item in config.Items)
            {
                if (item != null && item.Kind == ItemKind.Consumable && item.HealthRestore > 0f && State.Inventory.Has(item.Id))
                {
                    kit = item;
                    break;
                }
            }
            if (kit == null) { feedback.Blocked("No first-aid supplies. Search the camp."); return false; }
            if (survival.Health >= survival.MaxHealth) { feedback.Blocked("Already at full health."); return false; }
            if (!State.Inventory.TryConsume(new[] { new ItemCost(kit.Id, 1) })) return false;
            var healed = survival.Heal(kit.HealthRestore);
            feedback.Success($"Used {kit.DisplayName}: +{healed:0} health.");
            return true;
        }

        // ---------------------------------------------------------------- recovery

        public void ReachCheckpoint(Checkpoint checkpoint)
        {
            if (checkpoint == null || checkpoint == CurrentCheckpoint) return;
            CurrentCheckpoint = checkpoint;
            if (checkpoint.Announce) feedback.Info($"Checkpoint: {checkpoint.DisplayName}");
        }

        /// <summary>
        /// Recovery semantics: the survivor returns to the last checkpoint. Inventory, facts and clues are kept,
        /// because failure must never remove essential progress.
        /// </summary>
        public void RespawnAtCheckpoint()
        {
            var checkpoint = CurrentCheckpoint != null ? CurrentCheckpoint : startCheckpoint;
            player.Teleport(checkpoint.SpawnPosition, checkpoint.SpawnRotation);
        }

        public void HandleFall(float damage)
        {
            if (Mode != GameMode.Playing) return;
            State.Survival.Damage(damage, Time.time);
            if (State.Survival.IsCollapsed)
            {
                BeginCollapse("You fell and lost consciousness.");
                return;
            }
            feedback.Damage($"You fell into the ravine (-{damage:0} health).");
            RespawnAtCheckpoint();
        }

        void BeginCollapse(string reason)
        {
            if (Mode == GameMode.Collapsed) return;
            SetMode(GameMode.Collapsed);
            ui.ShowCollapse(reason);
            feedback.PlayDamage();
            StartCoroutine(RecoverAfterCollapse());
        }

        IEnumerator RecoverAfterCollapse()
        {
            yield return new WaitForSecondsRealtime(collapseRecoverySeconds);
            State.Survival.RestoreAfterCollapse();
            RespawnAtCheckpoint();
            ui.HideCollapse();
            SetMode(GameMode.Playing);
            feedback.Info("You come to at the last safe spot. Your belongings are still with you.");
        }

        // ---------------------------------------------------------------- water

        bool swimHintShown;

        void OnWaterStateChanged(WaterState state)
        {
            if (state != WaterState.Swimming || swimHintShown || Mode != GameMode.Playing) return;
            swimHintShown = true;
            feedback.Info("Swimming drains stamina. With none left you lose health, so head for shallow water. [Shift] swim faster.");
        }

        void OnSwimWarning()
        {
            if (Mode == GameMode.Playing) feedback.Blocked("Too far from shore. The current pulls you back toward land.");
        }

        // ---------------------------------------------------------------- ending

        void OnFactSet(string factId)
        {
            if (config.RescueFact != null && factId == config.RescueFact.Id) StartCoroutine(PlayEnding());
        }

        IEnumerator PlayEnding()
        {
            if (Mode == GameMode.Modal) ui.CloseModal();
            SetMode(GameMode.Ending);
            yield return ui.PlayLiveResponse(config.LiveResponseSpeaker, config.LiveResponseLines);
            SetMode(GameMode.Won);
            ui.ShowWin(RunTime);
        }
    }
}
