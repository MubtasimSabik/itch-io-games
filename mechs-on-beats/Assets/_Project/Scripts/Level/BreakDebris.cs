using System.Collections.Generic;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// A one-off burst of pieces (the punching bag breaking): each piece flies ballistically, bounces on the ground,
    /// rests, then shrinks away; the whole object removes itself when the last piece is gone. Plain transforms with
    /// a raycast against the ground (no Rigidbodies), like the scrap pieces. Spawned once per break, so the small
    /// setup allocation is fine.
    /// </summary>
    public class BreakDebris : MonoBehaviour
    {
        private class Piece
        {
            public Transform transform;
            public Vector3 velocity;
            public Vector3 spin;
            public Vector3 baseScale;
            public float halfHeight;
            public float timer;
            public int state; // 0 flying, 1 resting, 2 shrinking, 3 gone
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private LayerMask ground;
        private float gravity = 20f;
        private float bounce = 0.35f;
        private float restTime = 1.5f;
        private float shrinkTime = 0.6f;

        public void Setup(LayerMask groundMask, float gravityAcceleration, float bounciness, float rest, float shrink)
        {
            ground = groundMask;
            gravity = gravityAcceleration;
            bounce = bounciness;
            restTime = rest;
            shrinkTime = shrink;
        }

        public void Add(Transform piece, Vector3 velocity, Vector3 spin)
        {
            piece.SetParent(transform, true);
            var r = piece.GetComponentInChildren<Renderer>();
            pieces.Add(new Piece
            {
                transform = piece,
                velocity = velocity,
                spin = spin,
                baseScale = piece.localScale,
                halfHeight = r != null ? Mathf.Min(r.bounds.extents.x, r.bounds.extents.y) * 0.6f : 0.05f,
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            int alive = 0;
            foreach (var p in pieces)
            {
                switch (p.state)
                {
                    case 0: Fly(p, dt); break;
                    case 1:
                        p.timer -= dt;
                        if (p.timer <= 0f) { p.state = 2; p.timer = shrinkTime; }
                        break;
                    case 2:
                        p.timer -= dt;
                        p.transform.localScale = p.baseScale * Mathf.Clamp01(shrinkTime > 0f ? p.timer / shrinkTime : 0f);
                        if (p.timer <= 0f) { p.state = 3; p.transform.gameObject.SetActive(false); }
                        break;
                }
                if (p.state != 3) alive++;
            }
            if (alive == 0 && pieces.Count > 0) Destroy(gameObject);
        }

        private void Fly(Piece p, float dt)
        {
            p.velocity.y -= gravity * dt;
            Vector3 from = p.transform.position;
            Vector3 step = p.velocity * dt;
            if (p.velocity.y < 0f && Physics.Raycast(from, Vector3.down, out RaycastHit hit, -step.y + p.halfHeight,
                    ground, QueryTriggerInteraction.Ignore))
            {
                p.transform.position = new Vector3(from.x + step.x, hit.point.y + p.halfHeight, from.z + step.z);
                if (-p.velocity.y > 2.5f)
                {
                    // Bounce: lose most of the energy, keep tumbling a little.
                    p.velocity = new Vector3(p.velocity.x * 0.6f, -p.velocity.y * bounce, p.velocity.z * 0.6f);
                    p.spin *= 0.5f;
                }
                else
                {
                    p.state = 1;
                    p.timer = restTime * Random.Range(0.7f, 1.3f);
                }
                return;
            }
            p.transform.position = from + step;
            p.transform.rotation = Quaternion.Euler(p.spin * dt) * p.transform.rotation;
            if (p.transform.position.y < -20f) { p.state = 3; p.transform.gameObject.SetActive(false); }
        }
    }
}
