using UnityEngine;

// One place to call when something is loud. Any guard close enough comes to look.
// Walls don't block it, which is what makes noise different from sight.
public static class Noise
{
    public static void Make(Vector3 position, float radius)
    {
        NoiseRing.Show(position, radius);

        foreach (GuardBrain guard in GuardBrain.All)
        {
            if (Vector3.Distance(guard.transform.position, position) <= radius)
                guard.HearNoise(position);
        }
    }
}
