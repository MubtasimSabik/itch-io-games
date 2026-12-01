using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Test helper (editor and development builds only): a button row at the top of the screen, one per enemy
    /// prefab. Clicking swaps the respawner's enemies for one fresh instance of that prefab, so each boss can be
    /// fought without leaving Play mode. Debug code: IMGUI allocations are fine.
    /// </summary>
    [RequireComponent(typeof(EnemyRespawner))]
    public class DebugEnemySwapper : MonoBehaviour
    {
        [SerializeField] private EnemyController[] prefabs;
        [SerializeField] private string[] labels;
        [Tooltip("Where the swapped-in enemy appears, relative to the player.")]
        [SerializeField] private float spawnDistance = 6f;

        private EnemyRespawner respawner;
        private EnemyController current;
        private int currentIndex = -1;
        private GUIStyle button;
        private GUIStyle selected;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            respawner = GetComponent<EnemyRespawner>();
        }

        private void OnGUI()
        {
            if (prefabs == null || prefabs.Length == 0) return;
            if (button == null)
            {
                button = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
                selected = new GUIStyle(button);
                selected.normal.textColor = selected.hover.textColor = new Color(1f, 0.17f, 0.84f);
            }

            // Rows of up to 9, centred, starting under the beat indicator (bosses first, then the grunt variants).
            const float w = 104f, h = 24f, gap = 5f;
            const int perRow = 9;
            for (int i = 0; i < prefabs.Length; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, prefabs.Length - row * perRow);
                float x = (Screen.width - (inRow * w + (inRow - 1) * gap)) * 0.5f + col * (w + gap);
                float y = 62f + row * (h + gap);
                string text = labels != null && i < labels.Length ? labels[i] : prefabs[i].name;
                if (GUI.Button(new Rect(x, y, w, h), text, i == currentIndex ? selected : button)) Swap(i);
            }
        }

        private void Swap(int index)
        {
            var player = FindAnyObjectByType<Player.PlayerController>();
            Vector3 position = transform.position;
            if (player != null)
            {
                // Spawn on the side with more room, at the player's height.
                float side = player.Body.position.x > 0f ? -1f : 1f;
                position = player.Body.position + new Vector3(side * spawnDistance, 0.2f, 0f);
            }

            foreach (var e in respawner.Enemies)
                if (e != null) Destroy(e.gameObject);

            current = Instantiate(prefabs[index], position, Quaternion.identity, transform);
            current.name = prefabs[index].name;
            respawner.SetEnemies(new[] { current });
            currentIndex = index;
        }
    }
}
