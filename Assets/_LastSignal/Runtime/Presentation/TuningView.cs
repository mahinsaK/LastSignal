using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>
    /// Tuning panel for the powered radio. Signal strength is shown as a bar, a percentage and a text reading, so the
    /// puzzle is fully solvable muted and without colour. Audio (static vs carrier) mirrors the same value.
    /// Keys: A/D or arrows to tune (hold Shift for coarse), Enter to transmit, Esc to close.
    /// </summary>
    public sealed class TuningView : MonoBehaviour
    {
        [SerializeField] Text frequencyText;
        [SerializeField] Text strengthText;
        [SerializeField] Text readingText;
        [SerializeField] Text resultText;
        [SerializeField] Image strengthFill;
        [SerializeField] Button coarseDown, fineDown, fineUp, coarseUp, transmitButton, closeButton;
        [SerializeField] AudioSource staticSource;
        [SerializeField] AudioSource carrierSource;
        [SerializeField] int coarseSteps = 5;

        GameSession session;
        RadioStation station;
        float repeatAt;
        bool wired;

        public RadioStation Station => station;
        public string ResultText => resultText != null ? resultText.text : string.Empty;

        public void Open(GameSession owner, RadioStation target)
        {
            session = owner;
            station = target;
            if (!wired)
            {
                wired = true;
                coarseDown.onClick.AddListener(() => Step(-coarseSteps));
                fineDown.onClick.AddListener(() => Step(-1));
                fineUp.onClick.AddListener(() => Step(1));
                coarseUp.onClick.AddListener(() => Step(coarseSteps));
                transmitButton.onClick.AddListener(Transmit);
                closeButton.onClick.AddListener(() => session.UI.CloseModal());
            }
            if (staticSource != null && staticSource.clip == null) staticSource.clip = ProceduralAudio.Noise("static", 1f, 0.4f, 0.4f, true);
            if (carrierSource != null && carrierSource.clip == null) carrierSource.clip = ProceduralAudio.Carrier("carrier", 440f, 0.35f);
            resultText.text = "Use the clues you found to choose a frequency, then transmit.";
            gameObject.SetActive(true);
            PlayLoop(staticSource);
            PlayLoop(carrierSource);
            Refresh();
        }

        public void Close()
        {
            if (staticSource != null) staticSource.Stop();
            if (carrierSource != null) carrierSource.Stop();
            gameObject.SetActive(false);
        }

        static void PlayLoop(AudioSource source)
        {
            if (source == null) return;
            source.loop = true;
            source.ignoreListenerPause = true;
            if (!source.isPlaying) source.Play();
        }

        void Update()
        {
            if (session == null || station == null || session.Mode != GameMode.Modal) return;
            var x = session.Input.Navigate.x;
            if (Mathf.Abs(x) > 0.5f)
            {
                if (Time.unscaledTime >= repeatAt)
                {
                    var coarse = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.shiftKey.isPressed;
                    Step((x > 0 ? 1 : -1) * (coarse ? coarseSteps : 1));
                    repeatAt = Time.unscaledTime + (repeatAt == 0f ? 0.35f : 0.09f);
                }
            }
            else repeatAt = 0f;
            if (session.Input.SubmitPressed) Transmit();
        }

        public void Step(int steps)
        {
            if (station == null) return;
            station.Tuning.Step(steps);
            Refresh();
        }

        public void Transmit()
        {
            if (station == null) return;
            switch (station.Transmit(session))
            {
                case TransmitOutcome.Accepted:
                    resultText.text = "TRANSMITTING... a voice answers. This is LIVE.";
                    session.Feedback.Success("Transmission sent.");
                    break;
                case TransmitOutcome.NoOperator:
                    resultText.text = "Only the same repeating tone answers. It's an automated beacon. No one is listening here.";
                    session.Feedback.Blocked("No operator on this channel.");
                    break;
                default:
                    resultText.text = "You transmit into static. Nobody answers. Find a carrier first.";
                    session.Feedback.Blocked("No reply.");
                    break;
            }
        }

        void Refresh()
        {
            var tuning = station.Tuning;
            var reading = tuning.Read();
            frequencyText.text = tuning.FrequencyMHz.ToString("0.00") + " MHz";
            strengthFill.fillAmount = reading.Strength;
            var bars = Mathf.RoundToInt(reading.Strength * 10f);
            strengthText.text = "SIGNAL  " + new string('|', bars) + new string('.', 10 - bars) + "  " + Mathf.RoundToInt(reading.Strength * 100f) + "%"
                                + (reading.Strength >= TuningModel.LockStrength ? "  LOCKED" : string.Empty);
            readingText.text = reading.Description;
            if (staticSource != null) staticSource.volume = Mathf.Lerp(0.5f, 0.05f, reading.Strength);
            if (carrierSource != null) carrierSource.volume = reading.Strength * 0.5f;
        }
    }
}
