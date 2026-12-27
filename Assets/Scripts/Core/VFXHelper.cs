using UnityEngine;

namespace ArenaSurvivor.Core
{
    public static class VFXHelper
    {
        public static void SpawnBurst(GameObject vfxPrefab, Vector3 position, Color tintColor)
        {
            if (vfxPrefab == null || Time.timeScale <= 0f) return;

            GameObject instance = Object.Instantiate(vfxPrefab, position, Quaternion.identity);
            ParticleSystem ps = instance.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.startColor = tintColor;
                main.stopAction = ParticleSystemStopAction.Destroy;
                ps.Play();
            }
            else
            {
                Object.Destroy(instance, 2f);
            }
        }
    }
}
