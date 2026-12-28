using UnityEngine;

namespace ArenaSurvivor.Core
{
    public static class UtilityFunctions
    {
        // Checks whether a non-looping clip on layer 0 has played through at least one full cycle
        public static bool IsAnimationFinished(Animator animator, string animationName)
        {
            if (animator == null || string.IsNullOrEmpty(animationName)) return false;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return stateInfo.IsName(animationName) && stateInfo.normalizedTime >= 1.0f;
        }
    }
}
