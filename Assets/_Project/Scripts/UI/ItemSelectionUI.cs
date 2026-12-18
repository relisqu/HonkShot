using System;
using System.Collections.Generic;
using Scripts.Items;
using Scripts.Items.PlayerItemManager;
using Scripts.Services.Localization;
using Scripts.Services.Seed;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Scripts.UI
{
    public class ItemSelectionUI : MonoBehaviour
    {
        private ILocalizationService _localizationService;
        private RunSeedService _runSeedService;

        public ItemSelectionSlotUI[] slots;
        [SerializeField] private TMP_Text _itemNameText;
        [SerializeField] private TMP_Text _itemDescriptionText;
        public GameObject panel;

        [SerializeField] private ItemManager _itemManager;
        [SerializeField] private PlayerInventory _playerInventory;
        [SerializeField] private Button _rerollButton;
        [SerializeField] private TMP_Text _rerollCountText;

        [Inject]
        private void Construct(ILocalizationService localizationService, RunSeedService runSeedService)
        {
            _localizationService = localizationService;
            _runSeedService = runSeedService;
        }

        public bool IsActive { get; private set; }
        private PotionPortal _portal;
        private int _pick, _count;
        private float _time, _elapsed;
        private Action<int> _onItemSelected;

        // Per-screen counters keep offers deterministic.
        private int _screenIndex = -1;
        private int _refreshIndex;
        private int _pickIndex;

        public void ShowItems(Action<int> onItemSelected)
        {
            if (panel.activeSelf) return;
            IsActive = true;
            _elapsed = -1;
            _time = 0;
            _pick = 1;
            _onItemSelected = onItemSelected;
            panel.SetActive(true);
            _portal ??= new PotionPortal((RectTransform)panel.transform, (RectTransform)slots[0].transform.parent, _rerollButton);
            _screenIndex++;
            _refreshIndex = 0;
            _pickIndex = 0;
            if (ExtraPickSystem.Instance)
                ExtraPickSystem.Instance.CalculateExtraPicks(CreateExtraPickRandom());
            RefreshItems();
        }

        private void RefreshItems()
        {
            var items = _itemManager.GetRandomItems(slots.Length,
                _runSeedService.CreateRandom(SeedStream.ItemOffer, _screenIndex, _refreshIndex++));
            _count = items.Count;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.SetActive(i < _count);
                if (i < _count) slots[i].Setup(items[i], Select, Focus);
            }
            if (_count == 0)
            {
                IsActive = false;
                panel.SetActive(false);
                return;
            }
            Focus(Math.Min(_pick, _count - 1));
            int rerolls = RerollSystem.Instance ? RerollSystem.Instance.GetTotalRerolls() : 0;
            _rerollButton.transform.parent.gameObject.SetActive(rerolls > 0);
            _rerollButton.gameObject.SetActive(rerolls > 0);
            _rerollCountText.text = rerolls.ToString();
            _portal.Render(slots, _pick, _time, _elapsed, 1);
        }

        private System.Random CreateExtraPickRandom() =>
            _runSeedService.CreateRandom(SeedStream.ExtraPick, _screenIndex, _pickIndex);

        public void OnRerollButtonClicked()
        {
            if (IsActive && _elapsed < 0 && RerollSystem.Instance && RerollSystem.Instance.TryUseReroll())
                RefreshItems();
        }

        private void Focus(ItemSelectionSlotUI slot)
        {
            if (_elapsed < 0) Focus(Array.IndexOf(slots, slot));
        }

        private Dictionary<string, string> _fallback;

        private string ItemText(string key, string missing)
        {
            string value = _localizationService.Get(key);
            if (!string.IsNullOrWhiteSpace(value) && value != key) return value;
            // The English catalog currently has empty item entries.
            _fallback ??= LocalizationParser.ParseToDictionary(Resources.Load<TextAsset>("Data/RU").text);
            return _fallback.TryGetValue(key, out string text) ? text.Trim() : missing;
        }

        private void Focus(int index)
        {
            _pick = index;
            var item = slots[index].PlayerItemSO;
            _itemNameText.text = ItemText($"item_{item.Id}_title", item.name);
            _itemDescriptionText.text = ItemText($"item_{item.Id}_description", "");
            _itemNameText.alpha = _itemDescriptionText.alpha = 1;
        }

        private void Select(ItemSelectionSlotUI slot)
        {
            if (!IsActive || _elapsed >= 0) return;
            _elapsed = 0;
            _pick = Array.IndexOf(slots, slot);
            _playerInventory.AddItem(slot.PlayerItemSO);
            if (ExtraPickSystem.Instance)
            {
                _pickIndex++;
                ExtraPickSystem.Instance.CalculateExtraPicks(CreateExtraPickRandom());
                if (ExtraPickSystem.Instance.TryUseExtraPick())
                {
                    _elapsed = -1;
                    RefreshItems();
                    return;
                }
            }
            _rerollButton.transform.parent.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_portal == null || !panel.activeSelf) return;
            // Keep a slow frame or editor pause from skipping the whole dive.
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            _time += dt;
            if (_elapsed < 0)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) Focus((_pick + _count - 1) % _count);
                if (Input.GetKeyDown(KeyCode.RightArrow)) Focus((_pick + 1) % _count);
                if (Input.GetKeyDown(KeyCode.R)) OnRerollButtonClicked();
                else if (Input.GetKeyDown(KeyCode.Return)) Select(slots[_pick]);
            }
            else
            {
                _elapsed += dt;
                _itemNameText.alpha = _itemDescriptionText.alpha = 1 - Mathf.SmoothStep(0, 1, _elapsed / .48f);
                // Let LevelTransitionManager enter the next room under the opaque frame.
                if (IsActive && _elapsed >= PotionPortal.Cover)
                {
                    _elapsed = PotionPortal.Cover;
                    IsActive = false;
                    _onItemSelected?.Invoke(_pick);
                }
                if (_elapsed >= PotionPortal.End)
                {
                    panel.SetActive(false);
                    return;
                }
            }
            _portal.Render(slots, _pick, _time, _elapsed, dt);
        }

        private void OnDestroy() => _portal?.Dispose();
    }
}
