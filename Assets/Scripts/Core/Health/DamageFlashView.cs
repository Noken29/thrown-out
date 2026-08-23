using System.Collections.Generic;
using UnityEngine;

namespace Core.Health
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthController))]
    public sealed class DamageFlashView : MonoBehaviour
    {
        [SerializeField]
        private HealthController healthController;

        [SerializeField]
        private Material overlayMaterial;

        [SerializeField, Min(0.01f)]
        private float flashDuration = 0.14f;

        [SerializeField, Range(0f, 1f)]
        private float maxOpacity = 0.7f;

        private readonly List<OverlayBinding> overlays = new();
        private SpriteRenderer[] sourceRenderers;
        private float flashEndTime;

        private void Awake()
        {
            if (healthController == null)
                healthController = GetComponent<HealthController>();

            // Cache before overlays are created, so they can never become
            // sources for another overlay.
            sourceRenderers = GetComponentsInChildren<SpriteRenderer>(true);

            if (overlayMaterial == null)
            {
                Debug.LogError(
                    $"{nameof(DamageFlashView)} needs a white overlay material.",
                    this);
                enabled = false;
                return;
            }

        }

        private void OnEnable()
        {
            if (healthController != null)
                healthController.DamageReceived += OnDamageReceived;
        }

        private void OnDisable()
        {
            if (healthController != null)
                healthController.DamageReceived -= OnDamageReceived;

            SetOpacity(0f);
        }

        private void LateUpdate()
        {
            if (overlays.Count == 0)
                return;

            float remainingTime = flashEndTime - Time.time;
            float opacity = remainingTime <= 0f
                ? 0f
                : maxOpacity * Mathf.Clamp01(remainingTime / flashDuration);

            SetOpacity(opacity);
        }

        private void OnDamageReceived()
        {
            EnsureOverlaysCreated();
            flashEndTime = Time.time + flashDuration;
            SetOpacity(maxOpacity);
        }

        private void EnsureOverlaysCreated()
        {
            if (overlays.Count > 0)
                return;

            foreach (SpriteRenderer source in sourceRenderers)
            {
                if (source != null)
                    overlays.Add(new OverlayBinding(source, overlayMaterial));
            }
        }

        private void SetOpacity(float opacity)
        {
            foreach (OverlayBinding overlay in overlays)
                overlay.Sync(opacity);
        }

        private sealed class OverlayBinding
        {
            private readonly SpriteRenderer source;
            private readonly SpriteRenderer overlay;

            public OverlayBinding(SpriteRenderer sourceRenderer, Material material)
            {
                source = sourceRenderer;

                var overlayObject = new GameObject("Damage Flash Overlay");
                overlayObject.layer = source.gameObject.layer;
                overlayObject.transform.SetParent(source.transform, false);

                overlay = overlayObject.AddComponent<SpriteRenderer>();
                overlay.sharedMaterial = material;
                overlay.sortingLayerID = source.sortingLayerID;
                overlay.sortingOrder = source.sortingOrder + 1;
                overlay.maskInteraction = source.maskInteraction;
                overlay.spriteSortPoint = source.spriteSortPoint;
                overlay.enabled = false;
            }

            public void Sync(float opacity)
            {
                if (source == null || overlay == null)
                    return;

                overlay.sprite = source.sprite;
                overlay.flipX = source.flipX;
                overlay.flipY = source.flipY;
                overlay.drawMode = source.drawMode;
                overlay.size = source.size;

                float finalOpacity = opacity * source.color.a;
                overlay.color = new Color(1f, 1f, 1f, finalOpacity);
                overlay.enabled = source.enabled && finalOpacity > 0f;
            }
        }
    }
}
