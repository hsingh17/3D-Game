using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
public class InventoryUiManager : MonoBehaviour
{
    private static readonly string inventoryHotbarSlotsContainerClassName =
        "inventory-hotbar-slots-container";
    private static readonly string inventoryHotbarSlotClassName = "inventory-hotbar-slot";
    private static readonly string inventoryHotbarUnselectedSlotClassName = "unselected";
    private static readonly string inventoryHotbarSelectedSlotClassName = "selected";
    private static readonly string inventoryHotbarSlotNumberClassName =
        "inventory-hotbar-slot-number";
    private static readonly string inventoryHotbarSlotSpriteClassName =
        "inventory-hotbar-slot-sprite";
    private static readonly string inventoryHotbarCurrentItemClassName =
        "inventory-hotbar-current-item-name";
    private static readonly string inventoryContainerClassName = "inventory-container";
    private static readonly string inventoryExtendedContainerClassName =
        "inventory-extended-container";
    private static readonly string inventoryExtendedRowClassName = "inventory-extended-row";
    private static readonly string inventoryOpenClassName = "open";
    private static readonly string inventoryClosedClassName = "closed";

    [SerializeField]
    private float showItemNameDurationSec = 1f;

    [SerializeField]
    private int maxInventoryRowSlots;

    private int maxHotbarSlots;
    private int maxItems;
    private int curSelectedHotbarSlot = 0;
    private List<VisualElement> hotbarSlots;
    private Label hotbarCurrentItemLabel;
    private VisualElement inventoryExtendedContainer;
    private VisualElement inventoryContainer;
    private Coroutine curLabelCoroutine;

    private void OnEnable()
    {
        GetComponent<PanelRenderer>().RegisterUIReloadCallback(OnUIReload);
        Inventory.OnStart += SetInventorySize;
        Inventory.OnAddItem += AddItemSpriteToHotbar;
        Inventory.OnRemoveItem += RemoveItemSpriteToHotbar;
        Inventory.OnGetItem += OnSwapItem;
        InputReader.OnToggleInventoryEvent += ToggleExtendedInventory;
    }

    private void OnDisable()
    {
        GetComponent<PanelRenderer>().UnregisterUIReloadCallback(OnUIReload);
        Inventory.OnStart -= SetInventorySize;
        Inventory.OnAddItem -= AddItemSpriteToHotbar;
        Inventory.OnRemoveItem -= RemoveItemSpriteToHotbar;
        Inventory.OnGetItem -= OnSwapItem;
        InputReader.OnToggleInventoryEvent -= ToggleExtendedInventory;
    }

    private void OnUIReload(PanelRenderer pr, VisualElement root)
    {
        DrawHotbarSlots(root);
        OnSwapItem(null, curSelectedHotbarSlot);
        SetVisualElements(root);
        AddExtendedInventorySlots();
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

    private void SetVisualElements(VisualElement root)
    {
        hotbarCurrentItemLabel = root.Q<Label>(className: inventoryHotbarCurrentItemClassName);
        inventoryExtendedContainer = root.Q<VisualElement>(
            className: inventoryExtendedContainerClassName
        );
        inventoryContainer = root.Q<VisualElement>(className: inventoryContainerClassName);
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

    private void ToggleExtendedInventory(bool openedInventory)
    {
        // TODO:
        // - Dynamically render rows inside extended inventory container
        // - Show the items in inventory, probably need to have ref to inventoryuimanager in inventory -> then can drop callbacks
        // - Add abililty to organize items in inventory by clicking and dragging
        // - Add ability to throw out items from inventory by clicking outside inventory
        inventoryExtendedContainer.visible = openedInventory;

        if (openedInventory)
        {
            OpenInventory();
        }
        else
        {
            CloseInventory();
        }
    }

    private void OpenInventory()
    {
        inventoryContainer.RemoveFromClassList("closed");
        inventoryContainer.AddToClassList("open");
        CursorUtility.ShowCursor();
        // TODO: Add sprites to the extended inventory slots
    }

    private void CloseInventory()
    {
        inventoryContainer.RemoveFromClassList("open");
        inventoryContainer.AddToClassList("closed");
        CursorUtility.HideCursor();
    }

    private void AddExtendedInventorySlots()
    {
        for (
            int i = 0;
            i < Math.Ceiling((decimal)maxItems - maxHotbarSlots / maxInventoryRowSlots);
            i++
        )
        {
            VisualElement row = new();
            row.AddToClassList(inventoryExtendedRowClassName);
            inventoryExtendedContainer.Add(row);
        }

        int N = maxItems - maxHotbarSlots;
        foreach (VisualElement row in inventoryExtendedContainer.Children())
        {
            int i = 0;
            for (; i < Math.Min(N, maxInventoryRowSlots); i++)
            {
                VisualElement slot = new();
                slot.AddToClassList(inventoryHotbarSlotClassName);
                row.Add(slot);
            }

            N -= i;
        }
    }
}
