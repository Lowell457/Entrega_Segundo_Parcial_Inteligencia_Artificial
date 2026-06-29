using UnityEngine;

public class NoiseEmitter : MonoBehaviour
{
    public float radius = 8f;

    public void Emit() => NoiseManager.EmitNoise(transform.position, radius);
    public void Emit(float customRadius) => NoiseManager.EmitNoise(transform.position, customRadius);
}