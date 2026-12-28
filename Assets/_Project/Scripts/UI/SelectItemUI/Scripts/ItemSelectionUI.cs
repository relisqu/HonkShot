using System;
using System.Collections.Generic;
using Scripts.Items;
using Scripts.Items.PlayerItemManager;
using Scripts.Player;
using Scripts.Player.InputHandling;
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
        [Header("Item selection")]
        [SerializeField] private PotionPortal _portal;
        [UnityEngine.Serialization.FormerlySerializedAs("slots")]
        [SerializeField] private PotionBottleView[] _slots;
        [SerializeField] private TMP_Text _itemNameText;
        [SerializeField] private TMP_Text _itemDescriptionText;

        [Header("Reroll")]
        [SerializeField] private GameObject _rerollGroup;
        [SerializeField] private Button _rerollButton;
        [SerializeField] private TMP_Text _rerollCountText;

        [Header("Scene references")]
        [SerializeField] private ItemManager _itemManager;
        [SerializeField] private PlayerInventory _playerInventory;

        private ILocalizationService _localizationService;
        private RunSeedService _runSeedService;
        private InputHandler _inputHandler;
        private PlayerMovement _playerMovement;
        private Dictionary<string, string> _fallback;
        private Action<int> _onItemSelected;
        private bool _holdingPause;
        private int _selectedIndex;
        private int _offerCount;
        private int _screenIndex = -1;
        private int _refreshIndex;
        private int _pickIndex;
        private float _animationTime;
        private float _transitionTime;

        public bool IsActive { get; private set; }
        private bool CanPick => IsActive && _transitionTime < 0 && !TimeManager.Instance.IsMenuPaused;

        [Inject]
        private void Construct(ILocalizationService localizationService, RunSeedService runSeedService,
            InputHandler inputHandler, PlayerMovement playerMovement)
        {
            _localizationService = localizationService;
            _runSeedService = runSeedService;
            _inputHandler = inputHandler;
            _playerMovement = playerMovement;
        }

        private void Awake()
        {
            _portal.Close();
            _rerollButton.onClick.AddListener(RerollButton_Click);
            foreach (var slot in _slots)
            {
                if (!slot) continue;
                slot.OnHovered += PotionBottleView_Hovered;
                slot.OnSelected += PotionBottleView_Selected;
            }
        }

        private void OnDestroy()
        {
            _rerollButton.onClick.RemoveListener(RerollButton_Click);
            foreach (var slot in _slots)
            {
                if (!slot) continue;
                slot.OnHovered -= PotionBottleView_Hovered;
                slot.OnSelected -= PotionBottleView_Selected;
            }
        }

        public void ShowItems(Action<int> onItemSelected)
        {
            if (_holdingPause) return;
            if (!_portal.Style || _slots == null || _slots.Length == 0 ||
                Array.Exists(_slots, slot => !slot || !slot.Style || !slot.Style.Glass))
            {
                Debug.LogError("Assign a portal style and a glass style for each bottle.", this);
                return;
            }
            IsActive = true;
            _transitionTime = -1;
            _animationTime = 0;
            _selectedIndex = _slots.Length / 2;
            _onItemSelected = onItemSelected;
            _portal.Open();
            _screenIndex++;
            _refreshIndex = 0;
            _pickIndex = 0;
            if (ExtraPickSystem.Instance)
                ExtraPickSystem.Instance.CalculateExtraPicks(CreateExtraPickRandom());
            RefreshItems();
        }

        private void RefreshItems()
        {
            var items = _itemManager.GetRandomItems(_slots.Length,
                _runSeedService.CreateRandom(SeedStream.ItemOffer, _screenIndex, _refreshIndex++));
            _offerCount = items.Count;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].gameObject.SetActive(i < _offerCount);
                if (i < _offerCount) _slots[i].Setup(items[i]);
            }
            if (_offerCount == 0)
            {
                Close();
                return;
            }
            if (!_holdingPause)
            {
                _holdingPause = true;
                _inputHandler.SetInputEnabled(InputLayer.ItemSelection, false);
                _playerMovement.ResetMovement();
                TimeManager.Instance.SetItemSelectionPaused(true);
            }
            Focus(Math.Min(_selectedIndex, _offerCount - 1), instant: true);
            int rerolls = RerollSystem.Instance ? RerollSystem.Instance.GetTotalRerolls() : 0;
            _rerollGroup.SetActive(rerolls > 0);
            _rerollCountText.text = rerolls.ToString();
            Render();
        }

        private System.Random CreateExtraPickRandom() =>
            _runSeedService.CreateRandom(SeedStream.ExtraPick, _screenIndex, _pickIndex);

        private void RerollButton_Click()
        {
            if (CanPick && RerollSystem.Instance && RerollSystem.Instance.TryUseReroll())
                RefreshItems();
        }

        private void PotionBottleView_Hovered(PotionBottleView slot)
        {
            if (CanPick) Focus(Array.IndexOf(_slots, slot));
        }

        private string ItemText(string key, string missing)
        {
            string value = _localizationService.Get(key);
            if (!string.IsNullOrWhiteSpace(value) && value != key) return value;
            // The English catalog currently has empty item entries.
            _fallback ??= LocalizationParser.ParseToDictionary(Resources.Load<TextAsset>("Data/RU").text);
            return _fallback.TryGetValue(key, out string text) ? text.Trim() : missing;
        }

        private void Focus(int index, bool instant = false)
        {
            _selectedIndex = index;
            for (int slot = 0; slot < _offerCount; slot++)
                _slots[slot].SetFocus(slot == index, instant);
            var item = _slots[index].PlayerItemSO;
            _itemNameText.text = ItemText($"item_{item.Id}_title", item.name);
            _itemDescriptionText.text = ItemText($"item_{item.Id}_description", "");
            _itemNameText.alpha = _itemDescriptionText.alpha = 1;
        }

        private void PotionBottleView_Selected(PotionBottleView slot)
        {
            if (!CanPick) return;
            Focus(Array.IndexOf(_slots, slot));
            _transitionTime = 0;
            _playerInventory.AddItem(slot.PlayerItemSO);
            if (ExtraPickSystem.Instance)
            {
                _pickIndex++;
                ExtraPickSystem.Instance.CalculateExtraPicks(CreateExtraPickRandom());
                if (ExtraPickSystem.Instance.TryUseExtraPick())
                {
                    _transitionTime = -1;
                    RefreshItems();
                    return;
                }
            }
            _rerollGroup.SetActive(false);
        }

        private void Update()
        {
            if (!_holdingPause) return;
            if (!_portal.isActiveAndEnabled)
            {
                Close();
                return;
            }

            if (TimeManager.Instance.IsMenuPaused) return;

            var deltaTime = Mathf.Min(Time.unscaledDeltaTime, _portal.Style.MaxFrameTime);
            _animationTime += deltaTime;
            if (CanPick)
                HandleKeyboardInput();
            else
                UpdateTransition(deltaTime);

            if (_holdingPause) Render();
        }

        private void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) Focus((_selectedIndex + _offerCount - 1) % _offerCount);
            if (Input.GetKeyDown(KeyCode.RightArrow)) Focus((_selectedIndex + 1) % _offerCount);
            if (Input.GetKeyDown(KeyCode.R)) RerollButton_Click();
            else if (Input.GetKeyDown(KeyCode.Return)) PotionBottleView_Selected(_slots[_selectedIndex]);
        }

        private void UpdateTransition(float deltaTime)
        {
            _transitionTime += deltaTime;
            if (IsActive && _transitionTime >= _portal.Style.DiveDuration)
            {
                // LevelTransitionManager can load the next room once the portal covers the screen.
                _transitionTime = _portal.Style.DiveDuration;
                IsActive = false;
                _onItemSelected?.Invoke(_selectedIndex);
            }

            if (_transitionTime >= _portal.Style.EndAt) Close();
        }

        private void Render()
        {
            var opacity = _portal.Render(_slots, _offerCount, _selectedIndex, _animationTime, _transitionTime);
            _itemNameText.alpha = opacity;
            _itemDescriptionText.alpha = opacity;
        }

        private void OnDisable()
        {
            if (_holdingPause) Close();
        }

        private void Close()
        {
            IsActive = false;
            _onItemSelected = null;
            if (_holdingPause)
            {
                _holdingPause = false;
                if (TimeManager.Instance) TimeManager.Instance.SetItemSelectionPaused(false);
                if (_inputHandler) _inputHandler.SetInputEnabled(InputLayer.ItemSelection, true);
            }
            if (_portal) _portal.Close();
        }
    }
}
