using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>Everything about one landed hit, already scaled by the on-beat bonus.</summary>
    public struct DamageInfo
    {
        public Transform Attacker;
        public Hurtbox Target;
        public AttackData Attack;
        public float Damage;
        /// <summary>World-space knockback velocity (direction already applied).</summary>
        public Vector2 Knockback;
        public float HitStop;
        public float ShakeTrauma;
        public bool OnBeat;
        public float BeatAccuracy;
        public Vector3 Point;
        /// <summary>The target guarded (block): reduced damage, lighter feedback, a metallic clank.</summary>
        public bool Blocked;
        /// <summary>A chained combo hit (second step onward). On-beat + combo kills send the enemy flying.</summary>
        public bool InCombo;
        /// <summary>The last hit of a combo (the uppercut, either route). On beat + killing = health drop.</summary>
        public bool Finisher;
    }
}
