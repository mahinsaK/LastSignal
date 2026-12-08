using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>Journal: objectives (current and done), carried items, and every discovered clue, rereadable.</summary>
    public sealed class JournalView : MonoBehaviour
    {
        [SerializeField] Text objectivesText;
        [SerializeField] Text inventoryText;
        [SerializeField] RectTransform clueList;
        [SerializeField] Button clueButtonTemplate;
        [SerializeField] Button closeButton;

        readonly List<Button> buttons = new List<Button>();
        GameSession session;

        public int ClueButtonCount => buttons.Count;

        public void Open(GameSession owner)
        {
            session = owner;
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => session.UI.CloseModal());
            clueButtonTemplate.gameObject.SetActive(false);
            Rebuild();
            gameObject.SetActive(true);
        }

        public void Close() => gameObject.SetActive(false);

        void Rebuild()
        {
            var state = session.State;
            var text = new StringBuilder();
            foreach (var objective in session.Config.Objectives)
            {
                if (objective == null || !objective.IsVisible(state.Progression) && !objective.IsComplete(state.Progression)) continue;
                text.Append(objective.IsComplete(state.Progression) ? "[done]  " : "[    ]  ").AppendLine(objective.Text);
            }
            objectivesText.text = text.ToString();

            text.Clear();
            foreach (var id in state.Inventory.ItemIdsInPickupOrder)
            {
                var def = session.Config.FindItem(id);
                text.Append("- ").Append(def != null ? def.DisplayName : id);
                var count = state.Inventory.Count(id);
                if (count > 1) text.Append(" x").Append(count);
                text.AppendLine();
            }
            inventoryText.text = text.Length > 0 ? text.ToString() : "(nothing yet)";

            foreach (var b in buttons) Destroy(b.gameObject);
            buttons.Clear();
            foreach (var clueId in state.Journal.ClueIds)
            {
                var clue = session.Config.FindClue(clueId);
                if (clue == null) continue;
                var button = Instantiate(clueButtonTemplate, clueList);
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>();
                label.text = (clue.Kind == ClueKind.Recording ? "RECORDING: " : clue.Kind == ClueKind.Evidence ? "SEEN: " : "NOTE: ") + clue.Title;
                button.onClick.AddListener(() => session.UI.OpenClue(clue));
                buttons.Add(button);
            }
        }
    }
}
