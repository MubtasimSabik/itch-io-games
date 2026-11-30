using System;
using NeonRhythmBrawl.Combat;

namespace NeonRhythmBrawl.Core
{
    /// <summary>Cross-system signals. Listeners (feedback, UI, audio) subscribe; nobody needs a reference to anybody.</summary>
    public static class GameEvents
    {
        public static event Action<DamageInfo> OnHit;

        public static void RaiseHit(in DamageInfo info) => OnHit?.Invoke(info);
    }
}
