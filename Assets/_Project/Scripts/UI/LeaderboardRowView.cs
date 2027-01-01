using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.UI
{
    public sealed class LeaderboardRowView : MonoBehaviour
    {
        private static readonly Color32 HighlightYellow = new(255, 200, 61, 255);
        private static readonly Color32 HighlightNavy = new(14, 42, 82, 255);

        [SerializeField] private TMP_Text initialsText;
        [SerializeField] private TMP_Text altitudeText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Image highlightImage;

        private Color _initialInitialsColor;
        private Color _initialAltitudeColor;
        private Color _initialTimeColor;
        private bool _initialTextColorsCaptured;
        private Sprite _highlightSprite;

        public void Set(string initials, int altitude, string time, bool isHighlighted)
        {
            CaptureInitialTextColors();
            initialsText.text = initials;
            altitudeText.text = $"{altitude} m";
            timeText.text = time;
            if (highlightImage != null)
            {
                EnsureHighlightSprite();
                highlightImage.color = HighlightYellow;
                highlightImage.enabled = isHighlighted;
            }

            initialsText.color = isHighlighted ? HighlightNavy : _initialInitialsColor;
            altitudeText.color = isHighlighted ? HighlightNavy : _initialAltitudeColor;
            timeText.color = isHighlighted ? HighlightNavy : _initialTimeColor;
        }

        private void OnDestroy()
        {
            if (_highlightSprite == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_highlightSprite);
            }
            else
            {
                DestroyImmediate(_highlightSprite);
            }
        }

        private void CaptureInitialTextColors()
        {
            if (_initialTextColorsCaptured)
            {
                return;
            }

            _initialInitialsColor = initialsText.color;
            _initialAltitudeColor = altitudeText.color;
            _initialTimeColor = timeText.color;
            _initialTextColorsCaptured = true;
        }

        private void EnsureHighlightSprite()
        {
            if (highlightImage.sprite != null)
            {
                return;
            }

            _highlightSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);
            highlightImage.sprite = _highlightSprite;
        }
    }
}