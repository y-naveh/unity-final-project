using UnityEngine;

namespace ArenaSurvivor.Core
{
    /// <summary>
    /// General-purpose Unity utility helpers taught in the course.
    /// </summary>
    public static class UtilityFunctions
    {
        /// <summary>
        /// Returns true when the given Animator is currently playing <paramref name="animationName"/>
        /// on layer 0 and has finished at least one full cycle.
        /// </summary>
        public static bool IsAnimationFinished(Animator animator, string animationName)
        {
            if (animator == null || string.IsNullOrEmpty(animationName)) return false;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return stateInfo.IsName(animationName) && stateInfo.normalizedTime >= 1.0f;
        }
    }
}
