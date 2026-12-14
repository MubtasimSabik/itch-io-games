using System.Collections.Generic;
using Enemy;
using Managers;
using Player;
using Switches;
using UnityEngine;

namespace Shooters
{
    /// <summary>
    /// Everything a laser does, shared by the five laser types. Each frame the beam is cast from laserSource
    /// along its right vector; reflect barriers bounce it (up to MaxReflections times), and whatever it ends
    /// on is handled:
    /// - laser receiver: activated; hit at the last allowed bounce it completes the puzzle (the laser and the
    ///   last reflect barrier are removed shortly after);
    /// - player or enemy: killed (the main beam can be harmless, see MainBeamKills);
    /// - basic and bounce barriers, and reflect barriers on lasers that can't reflect: broken.
    ///
    /// The beam is firing while its LineRenderer is enabled (pressure plates and the periodic timers switch it).
    /// Sounds and barrier breaks happen once per new hit, not every frame, and deaths go through
    /// DeathManager.ReportDeath, which keeps only the first.
    /// </summary>
    public abstract class LaserBase : MonoBehaviour
    {
        public AudioClip laserAudioClip;
        public AudioClip reflectAudioClip;
        public AudioClip breakAudioClip;

        [Header("Laser Settings")]
        public Transform laserSource;
        public LayerMask acceptedLayers;
        public float maxLaserLength = 30f;

        const float BeamWidth = 0.3f;
        // Starts each bounce slightly off the barrier so the ray doesn't hit the surface it left.
        const float BounceOffset = 0.01f;
        const float DeathDelay = 1.1f;
        const float BreakDelay = 1.5f;
        const float CompleteDelay = 2f;
        const float CompleteBarrierDelay = 2.5f;

        /// <summary>How many times the beam can bounce off reflect barriers.</summary>
        protected abstract int MaxReflections { get; }

        /// <summary>Whether the beam straight from the source kills (bounced beams always do).</summary>
        protected virtual bool MainBeamKills => true;

        /// <summary>Whether the laser is firing this frame.</summary>
        protected virtual bool IsFiring => Line.enabled;

        protected LineRenderer Line;
        [SerializeField] private AudioSource _loopAudio;
        [SerializeField] private AudioSource _impactAudio;

        private readonly List<LineRenderer> _segments = new List<LineRenderer>();
        private readonly List<Collider2D> _reflectingOff = new List<Collider2D>();
        private readonly HashSet<GameObject> _breaking = new HashSet<GameObject>();
        private bool _completed;

        protected virtual void Start()
        {
            if (!TryGetComponent(out Line)) Line = gameObject.AddComponent<LineRenderer>();
            Line.startWidth = BeamWidth;
            Line.endWidth = BeamWidth;
            Line.positionCount = 2;
            Line.useWorldSpace = true;
            _segments.Add(Line);


            if (laserSource == null)
            {
                Debug.LogError($"[{GetType().Name}] {name}: Laser Source is not assigned.", this);
                enabled = false;
            }
        }

        protected virtual void Update()
        {
            if (!IsFiring)
            {
                HideSegmentsFrom(1);
                ClearReflections(0);
                if (_loopAudio != null && _loopAudio.isPlaying) _loopAudio.Stop();
                return;
            }

            if (_loopAudio != null && laserAudioClip != null && !_loopAudio.isPlaying)
            {
                _loopAudio.clip = laserAudioClip;
                _loopAudio.loop = true;
                _loopAudio.Play();
            }

            CastBeam();
        }

        private void CastBeam()
        {
            Vector2 origin = laserSource.position;
            Vector2 direction = laserSource.right;
            GameObject lastReflectBarrier = null;
            var segment = 0;

            while (true)
            {
                var start = segment == 0 ? origin : origin + direction * BounceOffset;
                var hit = Physics2D.Raycast(start, direction, maxLaserLength, acceptedLayers);
                var end = hit.collider != null ? hit.point : origin + direction * maxLaserLength;
                DrawSegment(segment, origin, end);

                if (hit.collider == null)
                {
                    ClearReflections(segment);
                    break;
                }

                var outcome = LaserRules.Resolve(Classify(hit.collider), segment, MaxReflections, MainBeamKills);
                if (outcome == LaserOutcome.Bounce)
                {
                    SetReflection(segment, hit.collider);
                    lastReflectBarrier = hit.collider.gameObject;
                    origin = hit.point;
                    direction = Vector2.Reflect(direction, hit.normal);
                    segment++;
                    continue;
                }

                ClearReflections(segment);
                Apply(outcome, hit.collider, lastReflectBarrier);
                break;
            }

            HideSegmentsFrom(segment + 1);
        }

        // CompareTag doesn't allocate (reading .tag does), and this runs for every segment every frame.
        private static LaserTarget Classify(Collider2D target)
        {
            if (target.CompareTag("Barrier_Reflect")) return LaserTarget.ReflectBarrier;
            if (target.CompareTag("LaserReceiver")) return LaserTarget.Receiver;
            if (target.CompareTag("Player")) return LaserTarget.Player;
            if (target.CompareTag("Enemy")) return LaserTarget.Enemy;
            if (target.CompareTag("Barrier_Basic") || target.CompareTag("Barrier_Bouncy")) return LaserTarget.BreakableBarrier;
            return LaserTarget.Other;
        }

        private void Apply(LaserOutcome outcome, Collider2D target, GameObject lastReflectBarrier)
        {
            switch (outcome)
            {
                case LaserOutcome.ActivateReceiver:
                case LaserOutcome.CompletePuzzle:
                    if (target.TryGetComponent(out LaserReceiver receiver)) receiver.Activate();
                    if (outcome == LaserOutcome.CompletePuzzle) Complete(lastReflectBarrier);
                    break;
                case LaserOutcome.KillPlayer:
                    PlayerVariables.IsDead = true;
                    DeathManager.ReportDeath("Player", DeathDelay);
                    break;
                case LaserOutcome.KillEnemy:
                    if (!target.TryGetComponent(out EnemyDeath enemy)) break;
                    enemy.isDead = true;
                    DeathManager.ReportDeath("Enemy", DeathDelay);
                    break;
                case LaserOutcome.BreakBarrier:
                    Break(target.gameObject);
                    break;
            }
        }

        private void Break(GameObject barrier)
        {
            if (!_breaking.Add(barrier)) return;
            Destroy(barrier, BreakDelay);
            PlayImpact(breakAudioClip);
        }

        /// <summary>The beam reached a receiver at its last bounce: the puzzle is solved, clear the laser away.</summary>
        private void Complete(GameObject lastReflectBarrier)
        {
            if (_completed) return;
            _completed = true;
            Destroy(gameObject, CompleteDelay);
            if (lastReflectBarrier != null) Destroy(lastReflectBarrier, CompleteBarrierDelay);
        }

        // ---------- reflections (sound once per new bounce) ----------

        private void SetReflection(int segment, Collider2D barrier)
        {
            while (_reflectingOff.Count <= segment) _reflectingOff.Add(null);
            if (_reflectingOff[segment] == barrier) return;
            _reflectingOff[segment] = barrier;
            PlayImpact(reflectAudioClip);
        }

        private void ClearReflections(int fromSegment)
        {
            for (var i = fromSegment; i < _reflectingOff.Count; i++) _reflectingOff[i] = null;
        }

        // ---------- drawing ----------

        private void DrawSegment(int segment, Vector2 from, Vector2 to)
        {
            while (_segments.Count <= segment) _segments.Add(CreateSegment());
            var line = _segments[segment];
            line.enabled = true;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        private LineRenderer CreateSegment()
        {
            var go = new GameObject("ReflectedLaser");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Line.sharedMaterial != null ? Line.sharedMaterial : Resources.Load<Material>("Laser_Material");
            line.startWidth = BeamWidth;
            line.endWidth = BeamWidth;
            line.useWorldSpace = true;
            line.sortingLayerID = Line.sortingLayerID;
            line.sortingOrder = Line.sortingOrder;
            return line;
        }

        // Segment 0 is the laser's own LineRenderer; its on/off state belongs to whatever switches the laser.
        private void HideSegmentsFrom(int segment)
        {
            for (var i = Mathf.Max(1, segment); i < _segments.Count; i++) _segments[i].enabled = false;
        }

        // ---------- audio ----------

        private void PlayImpact(AudioClip clip)
        {
            if (_impactAudio != null && clip != null) _impactAudio.PlayOneShot(clip);
        }

    }
}
