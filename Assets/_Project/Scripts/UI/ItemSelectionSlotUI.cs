using System;
using Scripts.Items.PlayerItemManager;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemSelectionSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
{
    [SerializeField] private Sprite _glass;
    [SerializeField] private Sprite _paper;
    [SerializeField] private Image icon;

    private Action<ItemSelectionSlotUI> _select;
    private Action<ItemSelectionSlotUI> _hover;
    public PlayerItemSO PlayerItemSO { get; private set; }
    internal Sprite Glass => _glass;
    internal Sprite Paper => _paper;

    public void Setup(PlayerItemSO item, Action<ItemSelectionSlotUI> select, Action<ItemSelectionSlotUI> hover)
    {
        // The portal draws the artwork. Only the stationary hit area receives input.
        var target = GetComponent<Image>();
        target.sprite = null;
        target.color = Color.clear;
        target.type = Image.Type.Simple;
        icon.enabled = false;
        PlayerItemSO = item;
        _select = select;
        _hover = hover;
    }

    internal void PositionHitArea(float home)
    {
        var hit = (RectTransform)transform;
        hit.anchorMin = hit.anchorMax = hit.pivot = Vector2.one * .5f;
        hit.sizeDelta = new Vector2(218, 316);
        hit.anchoredPosition = new Vector2(home - 480, -14);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) _select?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData e) => _hover?.Invoke(this);
}
