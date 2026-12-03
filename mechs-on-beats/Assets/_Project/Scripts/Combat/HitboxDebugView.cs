using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// F2 debug overlay drawn in the Game view (editor and development builds only): green = hurtboxes, red = a
    /// live hitbox, and after each swing its box lingers yellow if it connected or white if it whiffed. For
    /// checking why an attack didn't register (range, height, timing). Debug code: GL immediate mode is fine.
    /// </summary>
    public class HitboxDebugView : MonoBehaviour
    {
        [Tooltip("Start visible in the editor (F2 toggles). Always starts hidden in development builds.")]
        [SerializeField] private bool visibleInEditor = true;
        [Tooltip("Show the boxes as soon as Play starts (otherwise F2 shows them).")]
        [SerializeField] private bool startVisible;
        [Tooltip("How long a finished swing's box stays on screen.")]
        [SerializeField] private float linger = 0.4f;

        private static readonly Color HurtColor = new Color(0.2f, 1f, 0.4f, 0.9f);
        private static readonly Color LiveColor = new Color(1f, 0.15f, 0.15f, 1f);
        private static readonly Color HitColor = new Color(1f, 0.9f, 0.1f, 1f);
        private static readonly Color WhiffColor = new Color(1f, 1f, 1f, 0.8f);

        private bool visible;
        private Material lineMaterial;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            // Off until F2, editor included (developer 2026-12-03); Visible In Editor turns it on at start again.
            visible = Application.isEditor && visibleInEditor && startVisible;
            var shader = Shader.Find("Hidden/Internal-Colored");
            lineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            lineMaterial.SetInt("_ZTest", (int)CompareFunction.Always); // draw on top of the characters
            lineMaterial.SetInt("_Cull", (int)CullMode.Off);
        }

        private void OnEnable() => RenderPipelineManager.endCameraRendering += Draw;
        private void OnDisable() => RenderPipelineManager.endCameraRendering -= Draw;

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) visible = !visible;
        }

        private void Draw(ScriptableRenderContext context, Camera cam)
        {
            if (!visible || lineMaterial == null || cam.cameraType != CameraType.Game) return;

            lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;
            GL.Begin(GL.LINES);

            foreach (var hurt in Hurtbox.All)
            {
                if (hurt == null || hurt.Collider == null) continue;
                var b = hurt.Collider.bounds;
                Box(b.center, b.extents, hurt.Invulnerable ? HurtColor * 0.4f : HurtColor);
            }

            float now = Time.unscaledTime;
            foreach (var hit in Hitbox.All)
            {
                if (hit == null) continue;
                if (hit.IsActive) Box(hit.LastCenter, hit.LastHalfExtents, LiveColor);
                else if (now - hit.LastActiveTime < linger)
                    Box(hit.LastCenter, hit.LastHalfExtents, hit.LastSwingHits > 0 ? HitColor : WhiffColor);
            }

            GL.End();
            GL.PopMatrix();
        }

        private static void Box(Vector3 c, Vector3 e, Color color)
        {
            GL.Color(color);
            // Front and back faces plus the connecting edges.
            for (int z = -1; z <= 1; z += 2)
            {
                var a = c + new Vector3(-e.x, -e.y, z * e.z);
                var b = c + new Vector3(e.x, -e.y, z * e.z);
                var d = c + new Vector3(e.x, e.y, z * e.z);
                var f = c + new Vector3(-e.x, e.y, z * e.z);
                Line(a, b); Line(b, d); Line(d, f); Line(f, a);
            }
            Line(c + new Vector3(-e.x, -e.y, -e.z), c + new Vector3(-e.x, -e.y, e.z));
            Line(c + new Vector3(e.x, -e.y, -e.z), c + new Vector3(e.x, -e.y, e.z));
            Line(c + new Vector3(e.x, e.y, -e.z), c + new Vector3(e.x, e.y, e.z));
            Line(c + new Vector3(-e.x, e.y, -e.z), c + new Vector3(-e.x, e.y, e.z));
        }

        private static void Line(Vector3 a, Vector3 b)
        {
            GL.Vertex(a);
            GL.Vertex(b);
        }
    }
}
