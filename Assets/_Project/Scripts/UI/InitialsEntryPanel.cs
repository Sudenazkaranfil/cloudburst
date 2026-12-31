using System;
using Cloudburst.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Cloudburst.UI
{
    public sealed class InitialsEntryPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] letterTexts = new TMP_Text[LeaderboardRules.InitialsLength];
        [SerializeField] private Button[] increaseButtons = new Button[LeaderboardRules.InitialsLength];
        [SerializeField] private Button[] decreaseButtons = new Button[LeaderboardRules.InitialsLength];
        [SerializeField] private Button confirmButton;

        private readonly char[] _letters =
        {
            LeaderboardRules.FirstLetter,
            LeaderboardRules.FirstLetter,
            LeaderboardRules.FirstLetter
        };
        private readonly UnityAction[] _increaseActions = new UnityAction[LeaderboardRules.InitialsLength];
        private readonly UnityAction[] _decreaseActions = new UnityAction[LeaderboardRules.InitialsLength];

        public event Action<string> InitialsChanged;
        public event Action Confirmed;

        public string Initials => new string(_letters);

        private void Awake()
        {
            if (letterTexts == null || letterTexts.Length != LeaderboardRules.InitialsLength ||
                increaseButtons == null || increaseButtons.Length != LeaderboardRules.InitialsLength ||
                decreaseButtons == null || decreaseButtons.Length != LeaderboardRules.InitialsLength || confirmButton == null)
            {
                Debug.LogError("InitialsEntryPanel requires three letter labels, six letter buttons, and an OK button.", this);
                enabled = false;
                return;
            }

            for (int index = 0; index < LeaderboardRules.InitialsLength; index++)
            {
                int letterIndex = index;
                if (letterTexts[index] == null || increaseButtons[index] == null || decreaseButtons[index] == null)
                {
                    Debug.LogError("InitialsEntryPanel has an unassigned letter control.", this);
                    enabled = false;
                    return;
                }

                _increaseActions[index] = () => ChangeLetter(letterIndex, LeaderboardRules.LetterStep);
                _decreaseActions[index] = () => ChangeLetter(letterIndex, -LeaderboardRules.LetterStep);
                increaseButtons[index].onClick.AddListener(_increaseActions[index]);
                decreaseButtons[index].onClick.AddListener(_decreaseActions[index]);
            }

            confirmButton.onClick.AddListener(Confirm);
            RenderLetters();
        }

        private void OnDestroy()
        {
            if (increaseButtons != null)
            {
                for (int index = 0; index < Mathf.Min(increaseButtons.Length, _increaseActions.Length); index++)
                {
                    if (increaseButtons[index] != null && _increaseActions[index] != null)
                    {
                        increaseButtons[index].onClick.RemoveListener(_increaseActions[index]);
                    }
                }
            }

            if (decreaseButtons != null)
            {
                for (int index = 0; index < Mathf.Min(decreaseButtons.Length, _decreaseActions.Length); index++)
                {
                    if (decreaseButtons[index] != null && _decreaseActions[index] != null)
                    {
                        decreaseButtons[index].onClick.RemoveListener(_decreaseActions[index]);
                    }
                }
            }

            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveListener(Confirm);
            }
        }

        public void Show(string initials, float minimumButtonSize)
        {
            if (LeaderboardRules.HasValidInitials(initials))
            {
                for (int index = 0; index < LeaderboardRules.InitialsLength; index++)
                {
                    _letters[index] = initials[index];
                }
            }

            EnsureButtonSize(minimumButtonSize);
            RenderLetters();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void ChangeLetter(int index, int offset)
        {
            int letterValue = _letters[index] - LeaderboardRules.FirstLetter;
            letterValue = (letterValue + offset + LeaderboardRules.AlphabetLength) % LeaderboardRules.AlphabetLength;
            _letters[index] = (char)(LeaderboardRules.FirstLetter + letterValue);
            RenderLetters();
            InitialsChanged?.Invoke(Initials);
        }

        private void Confirm()
        {
            Confirmed?.Invoke();
        }

        private void RenderLetters()
        {
            if (letterTexts == null || letterTexts.Length != LeaderboardRules.InitialsLength)
            {
                return;
            }

            for (int index = 0; index < LeaderboardRules.InitialsLength; index++)
            {
                if (letterTexts[index] != null)
                {
                    letterTexts[index].text = _letters[index].ToString();
                }
            }
        }

        private void EnsureButtonSize(float minimumButtonSize)
        {
            for (int index = 0; index < LeaderboardRules.InitialsLength; index++)
            {
                EnsureButtonSize(increaseButtons[index], minimumButtonSize);
                EnsureButtonSize(decreaseButtons[index], minimumButtonSize);
            }
        }

        private static void EnsureButtonSize(Button button, float minimumButtonSize)
        {
            RectTransform buttonTransform = button.GetComponent<RectTransform>();
            buttonTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Max(buttonTransform.rect.width, minimumButtonSize));
            buttonTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Max(buttonTransform.rect.height, minimumButtonSize));
        }
    }
}