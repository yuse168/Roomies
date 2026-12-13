
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleRandomColor : MonoBehaviour
{
    [Header("色の変化設定")]
    [SerializeField, Min(0.01f)]
    private float changeInterval = 0.3f;

    [SerializeField, Range(0f, 1f)]
    private float saturation = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float brightness = 1f;

    [SerializeField]
    private bool smoothTransition = true;

    [Header("ランダム化設定")]
    [SerializeField]
    private bool randomPerParticle = false;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;

    private float elapsedTime;
    private uint sharedSeed;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        particles = new ParticleSystem.Particle[
            ps.main.maxParticles
        ];
    }

    private void OnEnable()
    {
        elapsedTime = 0f;
        sharedSeed = (uint)Random.Range(1, int.MaxValue);
    }

    private void LateUpdate()
    {
        elapsedTime += Time.deltaTime;

        if (particles.Length < ps.main.maxParticles)
        {
            particles = new ParticleSystem.Particle[
                ps.main.maxParticles
            ];
        }

        int count = ps.GetParticles(particles);

        Color sharedColor = GetAnimatedColor(
            sharedSeed, 0f
        );

        for (int i = 0; i < count; i++)
        {
            Color color;

            if (randomPerParticle)
            {
                // パーティクル固有のランダム値
                uint seed = particles[i].randomSeed;

                // 色が変わるタイミングもずらす
                float phase = Hash01(seed ^ 12345u);

                color = GetAnimatedColor(seed, phase);
            }
            else
            {
                // 全パーティクルに同じ色を適用
                color = sharedColor;
            }

            // 元の透明度を維持
            color.a = ((Color)particles[i].startColor).a;

            particles[i].startColor = color;
        }

        ps.SetParticles(particles, count);
    }

    private Color GetAnimatedColor(uint seed, float phase)
    {
        float interval = Mathf.Max(changeInterval, 0.01f);

        float time = elapsedTime / interval + phase;

        int index = Mathf.FloorToInt(time);
        float t = time - index;

        float hueA = Hash01(
            unchecked(seed + (uint)index * 747796405u)
        );

        float hueB = Hash01(
            unchecked(seed + (uint)(index + 1) * 747796405u)
        );

        float hue = hueA;

        if (smoothTransition)
        {
            t = Mathf.SmoothStep(0f, 1f, t);

            hue = Mathf.Repeat(
                Mathf.LerpAngle(hueA * 360f, hueB * 360f, t),
                360f
            ) / 360f;
        }

        return Color.HSVToRGB(
            hue,
            saturation,
            brightness
        );
    }

    private float Hash01(uint value)
    {
        unchecked
        {
            value ^= value >> 16;
            value *= 0x7feb352du;
            value ^= value >> 15;
            value *= 0x846ca68bu;
            value ^= value >> 16;
        }

        return (value & 0x00ffffffu) / 16777216f;
    }
}
