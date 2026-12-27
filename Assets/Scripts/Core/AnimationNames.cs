using UnityEngine;

namespace ArenaSurvivor.Core
{
    public static class AnimationNames
    {
        public const string PlayerIsMoving = "IsMoving";
        public const string EggExplosionState = "EggExplosion";
        public static readonly int PlayerIsMovingHash = Animator.StringToHash(PlayerIsMoving);
    }
}
