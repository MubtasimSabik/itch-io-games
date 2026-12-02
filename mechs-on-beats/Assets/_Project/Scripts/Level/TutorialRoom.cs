using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// The tutorial room (the player's house) and its destruction in the kidnapping cutscene:
    /// <see cref="RoofBurst"/> (debris raining from where a villain crashes through the roof), <see cref="BlowWall"/>
    /// (the right wall explodes), <see cref="BreakChasm"/> (the floor block nearest the player falls away and the
    /// chasm respawn + exit triggers switch on) and <see cref="OpenExit"/> (the far floor block goes, opening the drop
    /// into Stage 1). Pieces shatter into <see cref="BreakDebris"/> chunks made from the block's own material.
    /// <see cref="Collapse"/> does the floor part in one go (old entry point).
    /// </summary>
    public class TutorialRoom : MonoBehaviour
    {
        [Tooltip("Floor/wall pieces that vanish when the floor breaks (used by Collapse when the fields below are empty).")]
        [SerializeField] private GameObject[] collapsePieces;
        [Tooltip("Things that only exist after the break: the chasm respawn trigger, the exit trigger, broken edges.")]
        [SerializeField] private GameObject[] afterCollapse;

        [Header("Breakable pieces")]
        [SerializeField] private GameObject wall;
        [SerializeField] private GameObject chasmFloor;
        [SerializeField] private GameObject exitFloor;
        [Tooltip("Its material is used for the roof debris.")]
        [SerializeField] private Renderer ceiling;
        [Tooltip("What debris lands on. Empty = the Ground and OneWay layers.")]
        [SerializeField] private LayerMask debrisGround;

        [Header("Wall")]
        [SerializeField] private int wallChunks = 26;
        [SerializeField] private Vector2 wallChunkSize = new Vector2(0.3f, 0.8f);
        [SerializeField] private float wallBlastSpeed = 12f;
        [SerializeField, Range(0f, 1f)] private float wallShake = 0.9f;
        [SerializeField] private AudioClip[] wallSounds;

        [Header("Floor")]
        [SerializeField] private int floorChunks = 18;
        [SerializeField] private Vector2 floorChunkSize = new Vector2(0.35f, 0.9f);
        [SerializeField, Range(0f, 1f)] private float floorShake = 0.7f;
        [SerializeField] private AudioClip[] floorSounds;

        [Header("Roof")]
        [SerializeField] private int roofChunks = 10;
        [SerializeField] private Vector2 roofChunkSize = new Vector2(0.2f, 0.6f);
        [SerializeField] private float roofY = 7.2f;
        [SerializeField] private AudioClip[] roofSounds;

        [SerializeField, Range(0f, 1f)] private float volume = 0.9f;

        public bool Collapsed { get; private set; }
        /// <summary>Right edge of the chasm block: whoever is past it is safe from the floor breaking.</summary>
        public float ChasmFarX => chasmFloor != null ? Bounds(chasmFloor).max.x : 0f;
        /// <summary>Left edge of the chasm block: where the floor ends for Kruft once it breaks.</summary>
        public float ChasmNearX => chasmFloor != null ? Bounds(chasmFloor).min.x : 0f;

        private void Awake()
        {
            foreach (var go in afterCollapse) if (go != null) go.SetActive(false);
        }

        /// <summary>Debris rains down around <paramref name="x"/> from the (off-screen) roof.</summary>
        public void RoofBurst(float x, float z = 0f)
        {
            var debris = NewDebris(0.4f);
            var mat = ceiling != null ? ceiling.sharedMaterial : null;
            for (int i = 0; i < roofChunks; i++)
            {
                var pos = new Vector3(x + Random.Range(-0.9f, 0.9f), roofY + Random.Range(-0.3f, 0.3f), z + Random.Range(-0.6f, 0.6f));
                var v = new Vector3(Random.Range(-2f, 2f), Random.Range(-6f, -1f), Random.Range(-0.5f, 0.5f));
                debris.Add(Chunk(mat, pos, Random.Range(roofChunkSize.x, roofChunkSize.y)), v, Random.insideUnitSphere * 600f);
            }
            Play(roofSounds);
        }

        /// <summary>The right wall explodes outwards (a little debris flies back into the room).</summary>
        public void BlowWall()
        {
            if (wall == null || !wall.activeSelf) return;
            Shatter(wall, wallChunks, wallChunkSize, () =>
            {
                float dir = Random.value < 0.75f ? 1f : -0.6f;
                return new Vector3(dir * Random.Range(0.4f, 1f) * wallBlastSpeed, Random.Range(1f, 8f), Random.Range(-2f, 2f));
            });
            Shake(wallShake);
            Play(wallSounds);
        }

        /// <summary>The floor block nearest the player drops into the void; the chasm respawn and exit triggers go live.</summary>
        public void BreakChasm()
        {
            if (chasmFloor != null && chasmFloor.activeSelf)
                Shatter(chasmFloor, floorChunks, floorChunkSize,
                    () => new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 3f), Random.Range(-1f, 1f)));
            foreach (var go in afterCollapse) if (go != null) go.SetActive(true);
            Collapsed = true;
            Shake(floorShake);
            Play(floorSounds);
        }

        /// <summary>The far floor block (the drop into Stage 1) disappears; call once nobody is standing on it.</summary>
        public void OpenExit()
        {
            if (exitFloor != null && exitFloor.activeSelf)
                Shatter(exitFloor, floorChunks / 2, floorChunkSize,
                    () => new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 2f), Random.Range(-1f, 1f)));
        }

        [ContextMenu("Collapse Floor")]
        public void Collapse()
        {
            if (Collapsed && (exitFloor == null || !exitFloor.activeSelf)) return;
            if (chasmFloor == null && exitFloor == null)
            {
                foreach (var go in collapsePieces) if (go != null) go.SetActive(false);
                foreach (var go in afterCollapse) if (go != null) go.SetActive(true);
                Collapsed = true;
                return;
            }
            BreakChasm();
            OpenExit();
        }

        // ---------- Helpers ----------

        private BreakDebris NewDebris(float restTime)
        {
            var debris = new GameObject("RoomDebris").AddComponent<BreakDebris>();
            int mask = debrisGround.value != 0 ? debrisGround.value : LayerMask.GetMask("Ground", "OneWay");
            debris.Setup(mask, 25f, 0.3f, restTime, 0.6f);
            return debris;
        }

        private void Shatter(GameObject block, int count, Vector2 size, System.Func<Vector3> velocity)
        {
            var debris = NewDebris(1.6f);
            var r = block.GetComponent<Renderer>();
            var mat = r != null ? r.sharedMaterial : null;
            var b = Bounds(block);
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z) * 0.5f);
                debris.Add(Chunk(mat, pos, Random.Range(size.x, size.y)), velocity(), Random.insideUnitSphere * 500f);
            }
            block.SetActive(false);
        }

        private static Transform Chunk(Material mat, Vector3 position, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "Chunk";
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var t = go.transform;
            t.position = position;
            t.rotation = Random.rotation;
            t.localScale = new Vector3(size, size * Random.Range(0.5f, 1f), size * Random.Range(0.6f, 1f));
            return t;
        }

        private static Bounds Bounds(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) return r.bounds;
            var c = go.GetComponent<Collider>();
            return c != null ? c.bounds : new Bounds(go.transform.position, Vector3.one);
        }

        private static void Shake(float amount)
        {
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(amount);
        }

        private void Play(AudioClip[] clips)
        {
            if (clips == null) return;
            var at = Camera.main != null ? Camera.main.transform.position : transform.position;
            foreach (var clip in clips)
                if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume * GameSettings.FxVolume);
        }
    }
}
