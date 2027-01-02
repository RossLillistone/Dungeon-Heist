using UnityEngine;

// Makes a torch's light waver like a real flame.
// Goes on: the Light inside Torch.
public class TorchFlicker : MonoBehaviour
{
    [SerializeField] private float amount = 0.2f; // 0.2 means up to 20% brighter or dimmer
    [SerializeField] private float speed = 4f;

    private Light flame;
    private float baseIntensity;
    private float offset; // a random start, so torches don't flicker in step

    private void Awake()
    {
        flame = GetComponent<Light>();
        baseIntensity = flame.intensity;
        offset = Random.value * 100f;
    }

    private void Update()
    {
        // Perlin noise changes smoothly, where Random would just buzz.
        float wave = Mathf.PerlinNoise(Time.time * speed, offset) * 2f - 1f;
        flame.intensity = baseIntensity * (1f + wave * amount);
    }
}
