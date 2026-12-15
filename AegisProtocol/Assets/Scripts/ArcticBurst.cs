using UnityEngine;

// A single world-space emitter per scene. Each shard spins, falls and shrinks.
public sealed class ArcticBurst : MonoBehaviour
{
    static ParticleSystem emitter;
    static Material surface;
    public static Material Surface => surface != null ? surface :
        surface = new Material(Shader.Find("Sprites/Default"));

    public static void Emit(Vector3 origin, Color tint, int count)
    {
        if (emitter == null)
        {
            emitter = new GameObject("Ice and sparks").AddComponent<ParticleSystem>();
            emitter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = emitter.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.9f;
            main.maxParticles = 512;
            var emission = emitter.emission;
            emission.enabled = false;
            var size = emitter.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0,1,1,0));
            emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial = Surface;
            emitter.Play();
        }
        for (int i = 0; i < count; i++)
        {
            var velocity = Random.insideUnitSphere * 2f;
            velocity.y = Mathf.Abs(velocity.y) + 0.7f;
            emitter.Emit(new ParticleSystem.EmitParams {
                position = origin, velocity = velocity, startColor = Color.Lerp(tint,Color.white,Random.value*.5f),
                startSize = Random.Range(.055f,.145f), rotation = Random.Range(0f,360f),
                angularVelocity = 320f, startLifetime = count == 3 ? .11f : Random.Range(.25f,.48f)
            },1);
        }
    }
}
