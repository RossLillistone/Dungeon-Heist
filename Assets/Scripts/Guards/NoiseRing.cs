using UnityEngine;

// A ring that spreads across the floor to show how far a noise carried.
// Noise creates these in code, so this doesn't go on anything in the scene.
public class NoiseRing : MonoBehaviour
{
    private const int Points = 48;
    private const float Duration = 0.5f;

    private static Material material; // shared by every ring

    private LineRenderer line;
    private float radius;
    private float age;

    public static void Show(Vector3 position, float radius)
    {
        NoiseRing ring = new GameObject("NoiseRing").AddComponent<NoiseRing>();
        ring.transform.position = new Vector3(position.x, 0.15f, position.z);
        ring.radius = radius;
    }

    private void Awake()
    {
        if (material == null) material = Resources.Load<Material>("NoiseRing");

        line = gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Points;
        line.widthMultiplier = 0.12f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float progress = age / Duration;
        if (progress >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        float size = radius * progress;
        for (int i = 0; i < Points; i++)
        {
            float angle = i * Mathf.PI * 2f / Points;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * size, 0f, Mathf.Sin(angle) * size));
        }

        // Fade out as it spreads.
        Color colour = new Color(1f, 0.9f, 0.7f, 0.7f * (1f - progress));
        line.startColor = colour;
        line.endColor = colour;
    }
}
