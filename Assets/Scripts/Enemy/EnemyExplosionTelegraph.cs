using Core.Noise;
using UnityEngine;

namespace Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NoiseTargetSelector))]
    public sealed class EnemyExplosionTelegraph : MonoBehaviour
    {
        [SerializeField]
        private NoiseTargetSelector targetSelector;

        [SerializeField]
        private Transform visualRoot;

        [SerializeField, Min(0.1f)]
        private float warningDistance = 4f;

        [SerializeField, Min(0f)]
        private float fullWarningDistance = 1.1f;

        [SerializeField]
        private Color warningColor = new(1f, 0.08f, 0.03f, 1f);

        [SerializeField, Min(0f)]
        private float minPulseFrequency = 2f;

        [SerializeField, Min(0f)]
        private float maxPulseFrequency = 9f;

        [SerializeField, Range(0f, 0.25f)]
        private float maxPulseScale = 0.08f;

        private SpriteRenderer[] renderers;
        private Color[] originalColors;
        private Vector3 originalScale;
        private float pulsePhase;

        private void Awake()
        {
            if (targetSelector == null)
                targetSelector = GetComponent<NoiseTargetSelector>();

            if (visualRoot == null)
            {
                SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;
            }

            renderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
            originalColors = new Color[renderers.Length];

            for (int index = 0; index < renderers.Length; index++)
                originalColors[index] = renderers[index].color;

            originalScale = visualRoot.localScale;
        }

        private void OnValidate()
        {
            warningDistance = Mathf.Max(0.1f, warningDistance);
            fullWarningDistance = Mathf.Clamp(
                fullWarningDistance,
                0f,
                warningDistance);
            maxPulseFrequency = Mathf.Max(minPulseFrequency, maxPulseFrequency);
        }

        private void Update()
        {
            Transform target = targetSelector.CurrentTarget;

            if (target == null)
            {
                ApplyDanger(0f, 0f);
                return;
            }

            float distance = Vector2.Distance(transform.position, target.position);
            float danger = distance >= warningDistance
                ? 0f
                : 1f - Mathf.InverseLerp(
                    fullWarningDistance,
                    warningDistance,
                    distance);

            float pulseFrequency = Mathf.Lerp(
                minPulseFrequency,
                maxPulseFrequency,
                danger);
            pulsePhase += Time.deltaTime * pulseFrequency * Mathf.PI * 2f;
            float pulse = 0.5f + Mathf.Sin(pulsePhase) * 0.5f;

            ApplyDanger(danger, pulse);
        }

        private void OnDisable()
        {
            ApplyDanger(0f, 0f);
        }

        private void ApplyDanger(float danger, float pulse)
        {
            float tintStrength = danger * Mathf.Lerp(0.35f, 1f, pulse);

            for (int index = 0; index < renderers.Length; index++)
            {
                if (renderers[index] == null)
                    continue;

                Color color = Color.Lerp(
                    originalColors[index],
                    warningColor,
                    tintStrength);
                color.a = originalColors[index].a;
                renderers[index].color = color;
            }

            float scale = 1f + danger * pulse * maxPulseScale;
            visualRoot.localScale = originalScale * scale;
        }
    }
}
