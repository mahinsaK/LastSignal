using UnityEngine;

namespace LastSignal
{
    public enum ClueKind
    {
        Note,
        /// <summary>A recording made in the past. Always presented as RECORDED, never as a live broadcast.</summary>
        Recording,
        /// <summary>Something observed in the world (an arrangement of objects, a label, damage).</summary>
        Evidence,
    }

    /// <summary>Short replayable clue text. Discovered clues are listed in the journal and can be reread.</summary>
    [CreateAssetMenu(menuName = "Last Signal/Clue", fileName = "Clue_")]
    public sealed class ClueDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string title;
        [SerializeField] ClueKind kind;
        [Tooltip("Shown above the body, e.g. 'RECORDED - night of the storm, 02:13'.")]
        [SerializeField] string header;
        [SerializeField, TextArea(4, 12)] string body;

        public string Id => id;
        public string Title => title;
        public ClueKind Kind => kind;
        public string Header => header;
        public string Body => body;

        /// <summary>Authoring/test helper. Do not call on shared assets during play.</summary>
        public void Configure(string newId, string newTitle, ClueKind newKind, string newHeader, string newBody)
        {
            id = newId;
            title = newTitle;
            kind = newKind;
            header = newHeader;
            body = newBody;
        }

        public static ClueDefinition Create(string id, string title, ClueKind kind, string body, string header = "")
        {
            var clue = CreateInstance<ClueDefinition>();
            clue.Configure(id, title, kind, header, body);
            clue.name = id;
            return clue;
        }
    }
}
