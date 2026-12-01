using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// The tutorial room (the player's house). After the kidnapping the floor breaks in the middle and at the side:
    /// <see cref="Collapse"/> hides the intact pieces and switches on the chasm respawn and the drop exit into Stage 1.
    /// For now the pieces just disappear (a proper break animation can come later).
    /// </summary>
    public class TutorialRoom : MonoBehaviour
    {
        [Tooltip("Floor/wall pieces that vanish when the floor breaks.")]
        [SerializeField] private GameObject[] collapsePieces;
        [Tooltip("Things that only exist after the break: the chasm respawn trigger, the exit trigger, broken edges.")]
        [SerializeField] private GameObject[] afterCollapse;

        public bool Collapsed { get; private set; }

        private void Awake()
        {
            foreach (var go in afterCollapse) if (go != null) go.SetActive(false);
        }

        [ContextMenu("Collapse Floor")]
        public void Collapse()
        {
            if (Collapsed) return;
            Collapsed = true;
            foreach (var go in collapsePieces) if (go != null) go.SetActive(false);
            foreach (var go in afterCollapse) if (go != null) go.SetActive(true);
        }
    }
}
