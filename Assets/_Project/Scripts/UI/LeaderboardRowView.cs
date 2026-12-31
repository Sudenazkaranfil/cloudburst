using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.UI
{
    public sealed class LeaderboardRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text initialsText;
        [SerializeField] private TMP_Text altitudeText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Image highlightImage;

        public void Set(string initials, int altitude, string time, bool isHighlighted, Color highlightColor)
        {
            initialsText.text = initials;
            altitudeText.text = $"{altitude} m";
            timeText.text = time;
            if (highlightImage != null)
            {
                highlightImage.color = highlightColor;
                highlightImage.enabled = isHighlighted;
            }
        }
    }
}