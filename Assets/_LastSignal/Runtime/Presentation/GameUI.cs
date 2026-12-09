using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>
    /// Screen flow: title, HUD, pause, help, reader, journal, tuning, collapse and win panels. Panels follow
    /// <see cref="GameSession.Mode"/>; modal panels ask the session to enter/exit modal mode, which disables world input.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] HudView hud;
        [SerializeField] JournalView journal;
        [SerializeField] TuningView tuning;
        [Tooltip("Optional island map. When set, the Map action opens it as a modal panel.")]
        [SerializeField] IslandMapView map;
        [Header("Panels")]
        [SerializeField] GameObject titlePanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject helpPanel;
        [SerializeField] GameObject readerPanel;
        [SerializeField] GameObject collapsePanel;
        [SerializeField] GameObject winPanel;
        [Header("Text")]
        [SerializeField] Text premiseText;
        [SerializeField] Text readerTitle;
        [SerializeField] Text readerHeader;
        [SerializeField] Text readerBody;
        [SerializeField] Text collapseText;
        [SerializeField] Text winText;
        [Header("Buttons")]
        [SerializeField] Button startButton;
        [SerializeField] Button titleHelpButton;
        [SerializeField] Button titleQuitButton;
        [SerializeField] Button resumeButton;
        [SerializeField] Button pauseHelpButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button pauseQuitButton;
        [SerializeField] Button helpBackButton;
        [SerializeField] Button readerCloseButton;
        [SerializeField] Button winRestartButton;
        [SerializeField] Button winQuitButton;
        [Header("Options")]
        [SerializeField] Slider sensitivitySlider;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Toggle invertYToggle;
        [Header("Audio")]
        [SerializeField] AudioSource recordingSource;

        GameSession session;
        GameObject openModal;
        bool helpOpen;
        AudioClip recordingClip;

        public HudView Hud => hud;
        public bool IsModalOpen => openModal != null;
        public string ReaderBody => readerBody != null ? readerBody.text : string.Empty;
        public string ReaderHeader => readerHeader != null ? readerHeader.text : string.Empty;
        public TuningView Tuning => tuning;
        public JournalView Journal => journal;
        public IslandMapView Map => map;
        public bool HasMap => map != null && map.IsReady;
        public bool IsMapOpen => map != null && openModal != null && openModal == map.FullPanel;

        public void Bind(GameSession owner)
        {
            session = owner;
            hud.Bind(owner);
            if (map != null) map.Bind(owner);
            premiseText.text = owner.Config.Premise;

            startButton.onClick.AddListener(owner.BeginPlay);
            titleHelpButton.onClick.AddListener(() => ShowHelp(true));
            titleQuitButton.onClick.AddListener(owner.Quit);
            resumeButton.onClick.AddListener(owner.Resume);
            pauseHelpButton.onClick.AddListener(() => ShowHelp(true));
            restartButton.onClick.AddListener(owner.Restart);
            pauseQuitButton.onClick.AddListener(owner.Quit);
            helpBackButton.onClick.AddListener(() => ShowHelp(false));
            readerCloseButton.onClick.AddListener(CloseModal);
            winRestartButton.onClick.AddListener(owner.Restart);
            winQuitButton.onClick.AddListener(owner.Quit);

            sensitivitySlider.minValue = LastSignalSettings.MinSensitivity;
            sensitivitySlider.maxValue = LastSignalSettings.MaxSensitivity;
            sensitivitySlider.SetValueWithoutNotify(LastSignalSettings.LookSensitivity);
            sensitivitySlider.onValueChanged.AddListener(v => LastSignalSettings.LookSensitivity = v);
            volumeSlider.SetValueWithoutNotify(LastSignalSettings.MasterVolume);
            volumeSlider.onValueChanged.AddListener(v => LastSignalSettings.MasterVolume = v);
            invertYToggle.SetIsOnWithoutNotify(LastSignalSettings.InvertY);
            invertYToggle.onValueChanged.AddListener(v => LastSignalSettings.InvertY = v);

            if (recordingSource != null)
            {
                recordingSource.ignoreListenerPause = true;
                recordingClip = ProceduralAudio.Noise("recording_hiss", 2.5f, 0.25f, 0.6f, false, 21);
            }

            foreach (var panel in new[] { pausePanel, helpPanel, readerPanel, collapsePanel, winPanel })
                panel.SetActive(false);
            journal.gameObject.SetActive(false);
            tuning.gameObject.SetActive(false);
            owner.ModeChanged += OnModeChanged;
            OnModeChanged(owner.Mode);
        }

        void OnDestroy()
        {
            if (session != null) session.ModeChanged -= OnModeChanged;
        }

        void OnModeChanged(GameMode mode)
        {
            titlePanel.SetActive(mode == GameMode.Title && !helpOpen);
            pausePanel.SetActive(mode == GameMode.Paused && !helpOpen);
            hud.SetVisible(mode != GameMode.Title && mode != GameMode.Won);
            if (mode != GameMode.Paused && mode != GameMode.Title && helpOpen) ShowHelp(false);
            winPanel.SetActive(mode == GameMode.Won);
        }

        void ShowHelp(bool show)
        {
            helpOpen = show;
            helpPanel.SetActive(show);
            OnModeChanged(session.Mode);
        }

        // ---------------------------------------------------------------- modal panels

        public void OpenClue(ClueDefinition clue)
        {
            string header;
            switch (clue.Kind)
            {
                case ClueKind.Recording:
                    header = "RECORDED, NOT LIVE  |  " + clue.Header;
                    if (recordingSource != null) recordingSource.PlayOneShot(recordingClip);
                    hud.ShowCaption("RECORDED", "Playback of an old message. Transcript on screen.", 4f);
                    break;
                case ClueKind.Evidence: header = "WHAT YOU SEE  |  " + clue.Header; break;
                default: header = clue.Header; break;
            }
            OpenReader(clue.Title, header, clue.Body);
        }

        public void OpenReader(string title, string header, string body)
        {
            readerTitle.text = title;
            readerHeader.text = header ?? string.Empty;
            readerBody.text = body;
            ShowModal(readerPanel);
        }

        public void OpenJournal()
        {
            journal.Open(session);
            ShowModal(journal.gameObject);
        }

        public void OpenMap()
        {
            if (!HasMap) return;
            map.Open();
            ShowModal(map.FullPanel);
        }

        public void OpenTuning(RadioStation station)
        {
            tuning.Open(session, station);
            ShowModal(tuning.gameObject);
        }

        void ShowModal(GameObject panel)
        {
            if (openModal != null && openModal != panel) HideModalPanel(openModal);
            openModal = panel;
            panel.SetActive(true);
            session.EnterModal();
        }

        public void CloseModal()
        {
            if (openModal == null) return;
            HideModalPanel(openModal);
            openModal = null;
            session.ExitModal();
        }

        void HideModalPanel(GameObject panel)
        {
            if (panel == tuning.gameObject) tuning.Close();
            else if (panel == journal.gameObject) journal.Close();
            else if (map != null && panel == map.FullPanel) map.Close();
            else panel.SetActive(false);
            if (recordingSource != null) recordingSource.Stop();
        }

        // ---------------------------------------------------------------- recovery and ending

        public void ShowCollapse(string reason)
        {
            if (openModal != null) CloseModalSilently();
            collapseText.text = reason + "\n\nRecovering at the last safe spot...";
            collapsePanel.SetActive(true);
        }

        public void HideCollapse() => collapsePanel.SetActive(false);

        void CloseModalSilently()
        {
            HideModalPanel(openModal);
            openModal = null;
        }

        public IEnumerator PlayLiveResponse(string speaker, IReadOnlyList<string> lines)
        {
            if (openModal != null) CloseModalSilently();
            foreach (var line in lines)
            {
                var seconds = Mathf.Clamp(2.5f + line.Length * 0.05f, 3f, 7f);
                hud.ShowCaption(speaker, line, seconds);
                yield return new WaitForSecondsRealtime(seconds);
            }
        }

        public void ShowWin(float runSeconds)
        {
            var minutes = Mathf.FloorToInt(runSeconds / 60f);
            var seconds = Mathf.FloorToInt(runSeconds % 60f);
            winText.text = "RESCUE CONFIRMED\n\nA live voice answered your call. A boat is on its way to the beach.\n\n"
                           + $"Time on the island: {minutes}m {seconds:00}s";
            winPanel.SetActive(true);
        }
    }
}
