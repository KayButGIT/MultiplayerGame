using UnityEngine;

public static class CombatEffects
{
    public static void Play(ParticleSystem effectPrefab, Color fallbackColor, Vector3 position, Vector3 direction)
    {
        Quaternion rotation = direction.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(direction.normalized)
            : Quaternion.identity;

        ParticleSystem effect;
        if (effectPrefab != null)
        {
            effect = Object.Instantiate(effectPrefab, position, rotation);
        }
        else
        {
            GameObject effectObject = new GameObject("CombatEffect");
            effectObject.transform.SetPositionAndRotation(position, rotation);
            effect = effectObject.AddComponent<ParticleSystem>();
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = effect.main;
            main.playOnAwake = false;
            main.duration = 0.35f;
            main.startLifetime = 0.35f;
            main.startSpeed = 2.5f;
            main.startSize = 0.12f;
            main.startColor = fallbackColor;
            main.loop = false;
            ParticleSystem.EmissionModule emission = effect.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            ParticleSystem.ShapeModule shape = effect.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
        }

        effect.Play();
        ParticleSystem.MainModule effectMain = effect.main;
        float life = effectMain.duration + effectMain.startLifetime.constantMax + 0.1f;
        Object.Destroy(effect.gameObject, life);
    }
}
