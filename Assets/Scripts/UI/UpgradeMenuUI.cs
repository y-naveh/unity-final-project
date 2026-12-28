using System;
using System.Collections.Generic;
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
            public Text titleText;
            public Text badgeText;
            public Text descriptionText;
            public Text hotkeyText;
        }

        [Header("Panel & References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private UpgradeCardRefs[] cards = new UpgradeCardRefs[5];

        [Header("Header Colors")]
        [SerializeField] private Color levelUpHeaderColor = new Color(1f, 0.86f, 0.34f, 1f);
        [SerializeField] private Color waveBonusHeaderColor = new Color(0.32f, 0.96f, 0.72f, 1f);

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

        private void Update()
        {
            if (!isShowing) return;

            int hotkey = InputHelper.GetUpgradeHotkeyIndex();
            if (hotkey >= 0 && hotkey < cards.Length) OnCardSelected(hotkey);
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
                subtitleText.text = !string.IsNullOrEmpty(subtitle) ? subtitle : "Choose an upgrade ([1] [2] [3] [4] [5])";
            }

            if (options == null) return;

            for (int i = 0; i < cards.Length; i++)
            {
                bool hasOption = i < options.Count;
                if (cards[i].cardButton != null) cards[i].cardButton.gameObject.SetActive(hasOption);
                if (!hasOption) continue;

                UpgradeOption opt = options[i];
                if (cards[i].titleText != null) cards[i].titleText.text = opt.Title;
                if (cards[i].badgeText != null)
                {
                    cards[i].badgeText.text = opt.BadgeText;
                    cards[i].badgeText.color = opt.AccentColor;
                }
                if (cards[i].descriptionText != null) cards[i].descriptionText.text = opt.Description;
                if (cards[i].accentBarImage != null) cards[i].accentBarImage.color = opt.AccentColor;
                if (cards[i].hotkeyText != null) cards[i].hotkeyText.text = $"[ {i + 1} ]";
            }
        }

        private void OnCardSelected(int index)
        {
            if (!isShowing || upgradeManager == null) return;
            upgradeManager.SelectUpgrade(index);
        }
    }
}
