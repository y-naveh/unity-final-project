using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Core;
using ArenaSurvivor.Upgrades;

namespace ArenaSurvivor.UI
{
    public class UpgradeMenuUI : MonoBehaviour
    {
        [Serializable]
        public struct UpgradeCardRefs
        {
            public Button cardButton;
            public Image accentBarImage;
            public Image iconImage;
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI badgeText;
            public TextMeshProUGUI descriptionText;
        }

        [Header("Panel & References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private UpgradeCardRefs[] cards = new UpgradeCardRefs[5];

        [Header("Header Colors")]
        [SerializeField] private Color levelUpHeaderColor = new Color(1f, 0.86f, 0.34f, 1f);
        [SerializeField] private Color waveBonusHeaderColor = new Color(0.32f, 0.96f, 0.72f, 1f);

        [Header("Card X Layout Positions")]
        [SerializeField] private float[] fiveCardPositionsX = { -652f, -326f, 0f, 326f, 652f };
        [SerializeField] private float[] threeCardPositionsX = { -344f, 0f, 344f };

        private bool isShowing;

        private void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int slotIndex = i;
                if (cards[i].cardButton != null)
                {
                    cards[i].cardButton.onClick.AddListener(() => OnCardSelected(slotIndex));
                }
            }
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i].cardButton != null) cards[i].cardButton.onClick.RemoveAllListeners();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnUpgradeOptionsPresented += HandleOptionsPresented;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnUpgradeOptionsPresented -= HandleOptionsPresented;
        }

        private void HandleGameStateChanged(GameState state)
        {
            isShowing = state == GameState.LevelUp;
            if (panelRoot != null) panelRoot.SetActive(isShowing);
        }

        private void HandleOptionsPresented(List<UpgradeOption> options, string header, string subtitle, bool isWaveBonus)
        {
            if (headerText != null)
            {
                headerText.text = !string.IsNullOrEmpty(header) ? header : "CHOOSE AN UPGRADE";
                headerText.color = isWaveBonus ? waveBonusHeaderColor : levelUpHeaderColor;
            }

            if (subtitleText != null)
            {
                subtitleText.text = !string.IsNullOrEmpty(subtitle) ? subtitle : "Click an upgrade to continue";
            }

            if (options == null) return;

            float[] xLayout = options.Count <= 3 ? threeCardPositionsX : fiveCardPositionsX;

            for (int i = 0; i < cards.Length; i++)
            {
                bool hasOption = i < options.Count;
                if (cards[i].cardButton != null)
                {
                    cards[i].cardButton.gameObject.SetActive(hasOption);
                    if (hasOption && xLayout != null && i < xLayout.Length &&
                        cards[i].cardButton.TryGetComponent(out RectTransform cardRt))
                    {
                        Vector2 pos = cardRt.anchoredPosition;
                        pos.x = xLayout[i];
                        cardRt.anchoredPosition = pos;
                    }
                }
                if (!hasOption) continue;

                UpgradeOption opt = options[i];
                if (cards[i].iconImage != null)
                {
                    cards[i].iconImage.sprite = opt.Icon;
                    cards[i].iconImage.preserveAspect = true;
                    cards[i].iconImage.enabled = opt.Icon != null;
                }
                if (cards[i].titleText != null) cards[i].titleText.text = opt.Title;
                if (cards[i].badgeText != null)
                {
                    cards[i].badgeText.text = opt.BadgeText;
                    cards[i].badgeText.color = opt.AccentColor;
                }
                if (cards[i].descriptionText != null) cards[i].descriptionText.text = opt.Description;
                if (cards[i].accentBarImage != null) cards[i].accentBarImage.color = opt.AccentColor;
            }
        }

        private void OnCardSelected(int index)
        {
            if (!isShowing || upgradeManager == null) return;
            upgradeManager.SelectUpgrade(index);
        }
    }
}
