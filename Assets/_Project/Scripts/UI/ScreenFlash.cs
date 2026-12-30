using System.Collections;
using Cloudburst.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.UI
{
    public sealed class ScreenFlash : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private Image flashImage;

        private Coroutine _flashCoroutine;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || flashImage == null)
            {
                Debug.LogError("ScreenFlash requires a CloudSpawner and a UI Image.", this);
                enabled = false;
                return;
            }

            flashImage.raycastTarget = false;
            SetAlpha(0f);
        }

        private void OnEnable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.StormTriggered += OnStormTriggered;
                cloudSpawner.SessionReset += StopFlash;
            }
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.StormTriggered -= OnStormTriggered;
                cloudSpawner.SessionReset -= StopFlash;
            }

            StopFlash();
        }

        private void OnStormTriggered(Vector2 position)
        {
            StopFlash();
            _flashCoroutine = StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            float duration = cloudSpawner.Config.FlashDuration;
            SetAlpha(1f);

            if (duration <= 0f)
            {
                SetAlpha(0f);
                _flashCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(1f - Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            SetAlpha(0f);
            _flashCoroutine = null;
        }

        private void StopFlash()
        {
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                _flashCoroutine = null;
            }

            if (flashImage != null)
            {
                SetAlpha(0f);
            }
        }

        private void SetAlpha(float alpha)
        {
            Color color = Color.white;
            color.a = alpha;
            flashImage.color = color;
        }
    }
}