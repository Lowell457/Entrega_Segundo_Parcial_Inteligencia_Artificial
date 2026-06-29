using System.Collections.Generic;
using UnityEngine;

// Anything that can "hear" implements this.
public interface INoiseListener
{
    void HearNoise(Vector3 noisePosition);
    Vector3 GetListenerPosition();
    float GetHearingRange();
}

public static class NoiseManager
{
    public static bool DebugDraw = true; // draws a line from noise -> who heard it

    private static readonly List<INoiseListener> listeners = new List<INoiseListener>();

    // Statics survive Play sessions when Domain Reload is off — wipe on load to be safe.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => listeners.Clear();

    public static void Register(INoiseListener l)
    {
        if (l != null && !listeners.Contains(l)) listeners.Add(l);
    }

    public static void Unregister(INoiseListener l) => listeners.Remove(l);

    /// Fire a noise pulse. Every listener within `radius` of `position` hears it.
    public static void EmitNoise(Vector3 position, float radius)
    {

        // backwards so a listener can safely unregister inside its callback
        for (int i = listeners.Count - 1; i >= 0; i--)
        {
            INoiseListener l = listeners[i];
            if (l == null) { listeners.RemoveAt(i); continue; }

            Vector3 listenerPos = l.GetListenerPosition();

            float effectiveRadius = radius * l.GetHearingRange();
            if ((listenerPos - position).sqrMagnitude <= effectiveRadius * effectiveRadius)
            {
                if (DebugDraw) Debug.DrawLine(position, listenerPos, Color.red, 0.4f);
                l.HearNoise(position);
            }
        }
    }
}