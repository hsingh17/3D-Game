using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
public class InventoryUiManager : MonoBehaviour
{
    private static readonly string inventoryHotbarSlotsContainerClassName =
        "inventory-hotbar-slots-container";
    private static readonly string inventoryHotbarSlotClassName = "inventory-hotbar-slot";
    private static readonly string inventoryHotbarUnselectedSlotClassName =
        "inventory-hotbar-slot-unselected";
    private static readonly string inventoryHotbarSelectedSlotClassName =
        "inventory-hotbar-slot-selected";
    private static readonly string inventoryHotbarSlotNumberClassName =
        "inventory-hotbar-slot-number";

    private static readonly string inventoryHotbarSlotSpriteClassName =
        "inventory-hotbar-slot-sprite";

    private static readonly string inventoryHotbarCurrentItemClassName =
        "inventory-hotbar-current-item-name";

    [SerializeField]
    private float showItemNameDurationSec = 1f;
    private int maxHotbarSlots;
    private int maxItems;
    private int curSelectedHotbarSlot = 0;
    private List<VisualElement> hotbarSlots;
    private Label hotbarCurrentItemLabel;
    private Coroutine curLabelCoroutine;

    private void OnEnable()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUIReload);
        Inventory.OnStart += SetInventorySize;
        Inventory.OnAddItem += AddItemSpriteToHotbar;
        Inventory.OnRemoveItem += RemoveItemSpriteToHotbar;
        Inventory.OnGetItem += OnSwapItem;
    }

    private void OnDisable()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUIReload);
        Inventory.OnStart -= SetInventorySize;
        Inventory.OnAddItem -= AddItemSpriteToHotbar;
        Inventory.OnRemoveItem -= RemoveItemSpriteToHotbar;
        Inventory.OnGetItem -= OnSwapItem;
    }

    private void OnUIReload(PanelRenderer pr, VisualElement root)
    {
        DrawHotbarSlots(root);
        OnSwapItem(null, curSelectedHotbarSlot);
        SetHotbarCurrentItemLabel(root);
    }

    private void DrawHotbarSlots(VisualElement root)
    {
        VisualElement hotbarContainer = root.Q<VisualElement>(
            inventoryHotbarSlotsContainerClassName
        );
        hotbarSlots = new();

        for (int i = 0; i < maxHotbarSlots; i++)
        {
            int slotNumber = (i + 1) % maxHotbarSlots;
            VisualElement inventoryHotbarSlot = new();
            inventoryHotbarSlot.AddToClassList(inventoryHotbarSlotClassName);
            inventoryHotbarSlot.AddToClassList(inventoryHotbarUnselectedSlotClassName);
            inventoryHotbarSlot.name = $"inventory-hotbar-slot-{slotNumber}";

            Label slotLabel = new(slotNumber.ToString());
            slotLabel.AddToClassList(inventoryHotbarSlotNumberClassName);
            inventoryHotbarSlot.Add(slotLabel);

            hotbarContainer.Add(inventoryHotbarSlot);
            hotbarSlots.Add(inventoryHotbarSlot);
        }
    }

    private void SetHotbarCurrentItemLabel(VisualElement root)
    {
        hotbarCurrentItemLabel = root.Q<Label>(className: inventoryHotbarCurrentItemClassName);
    }

    private void SetInventorySize(int maxItems, int maxHotbarSlots)
    {
        this.maxItems = maxItems;
        this.maxHotbarSlots = maxHotbarSlots;
    }

    private void AddItemSpriteToHotbar(ItemInstance item, int idx)
    {
        if (idx < 0 || idx >= hotbarSlots.Count)
        {
            return;
        }

        VisualElement slot = hotbarSlots[idx];
        Image image = new() { sprite = item.ItemData.ItemSprite };
        slot.Add(image);
        image.SendToBack();
        image.AddToClassList(inventoryHotbarSlotSpriteClassName);

        if (curSelectedHotbarSlot == idx && item != null)
        {
            ShowItemName(item);
        }
    }

    private void RemoveItemSpriteToHotbar(int idx)
    {
        if (idx >= 0 && idx < hotbarSlots.Count)
        {
            VisualElement slot = hotbarSlots[idx];
            Image image = slot.Q<Image>();
            slot.Remove(image);
        }
    }

    private void OnSwapItem(InteractableItem item, int idx)
    {
        HighlightInventorySlot(idx);
        ShowItemName(item != null ? item.ItemInstance : null);
    }

    private void HighlightInventorySlot(int idx)
    {
        if (idx < 0 || idx >= maxHotbarSlots)
        {
            return;
        }

        // Remove styling on the previously selected hotbar slot
        if (curSelectedHotbarSlot >= 0 && curSelectedHotbarSlot < maxHotbarSlots)
        {
            hotbarSlots[curSelectedHotbarSlot]
                .RemoveFromClassList(inventoryHotbarSelectedSlotClassName);
            hotbarSlots[curSelectedHotbarSlot]
                .AddToClassList(inventoryHotbarUnselectedSlotClassName);
        }

        hotbarSlots[idx].RemoveFromClassList(inventoryHotbarUnselectedSlotClassName);
        hotbarSlots[idx].AddToClassList(inventoryHotbarSelectedSlotClassName);
        curSelectedHotbarSlot = idx;
    }

    private void ShowItemName(ItemInstance item)
    {
        if (hotbarCurrentItemLabel == null)
        {
            return;
        }

        if (item == null)
        {
            hotbarCurrentItemLabel.visible = false;
        }
        else
        {
            hotbarCurrentItemLabel.name = item.ItemData.Name;
            hotbarCurrentItemLabel.text = item.ItemData.Name;
            hotbarCurrentItemLabel.visible = true;
        }

        // Stop any existing coroutine, because item was switched before the last one finished
        if (curLabelCoroutine != null)
        {
            StopCoroutine(curLabelCoroutine);
        }

        // If the label is visible, start coroutine to hide the item name
        if (hotbarCurrentItemLabel.visible)
        {
            curLabelCoroutine = StartCoroutine(HideItemName());
        }
    }

    private IEnumerator HideItemName()
    {
        yield return new WaitForSeconds(showItemNameDurationSec);
        hotbarCurrentItemLabel.visible = false;
        curLabelCoroutine = null;
    }
}
