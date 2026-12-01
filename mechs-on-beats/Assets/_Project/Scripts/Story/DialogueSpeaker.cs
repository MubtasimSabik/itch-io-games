using UnityEngine;

namespace NeonRhythmBrawl.Story
{
    /// <summary>
    /// Who's talking in a dialogue box: name, portrait and colour. The player's portrait faces left and sits at the
    /// box's top-left; everyone else faces right and sits at the top-right (developer layout 2026-12-02).
    /// </summary>
    [CreateAssetMenu(menuName = "NRB/Dialogue Speaker", fileName = "Speaker")]
    public class DialogueSpeaker : ScriptableObject
    {
        [SerializeField] private string displayName = "???";
        [SerializeField] private Sprite portrait;
        [Tooltip("The player: portrait on the left. Everyone else: on the right.")]
        [SerializeField] private bool isPlayer;
        [Tooltip("Name plate and box border colour.")]
        [SerializeField] private Color color = new Color(0f, 0.94f, 1f);

        public string DisplayName => displayName;
        public Sprite Portrait => portrait;
        public bool IsPlayer => isPlayer;
        public Color Color => color;
    }
}
