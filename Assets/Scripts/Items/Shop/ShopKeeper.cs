using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopKeeper : MonoBehaviour
{
    public static ShopKeeper currentShopKeeper;
    public Animator anim;
    public CanvasGroup shopCanvasGroup;
    public ShopManager shopManager;

    [SerializeField] private List<ShopItems> shopItems;
    [SerializeField] private List<ShopItems> shopWealpons;
    [SerializeField] private List<ShopItems> shopArmour;
    [SerializeField] private Camera shopkeeperCam;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0, 0, -1);

    public static event Action<ShopManager, bool> OnShopStateChanged;
    private readonly HashSet<Collider2D> playersInRange = new();
    private bool isShopOpen;
    private int openedFrame;
    public bool IsShopOpen => isShopOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        currentShopKeeper = null;
        OnShopStateChanged = null;
    }

    private void Update()
    {
        if (isShopOpen)
        {
            if (shopCanvasGroup == null || shopManager == null || !GameplayModal.Owns(this) ||
                (Time.frameCount > openedFrame && Input.GetButtonDown("Cancel"))) CloseShop();
        }
        else if (playersInRange.Count > 0 && Input.GetButtonDown("Interact")) TryOpenShop();
    }

    private bool ResolveShopView()
    {
        // New scene copies are removed by GameManager; bind to the surviving UI.
        if (ShopManager.Instance != null) shopManager = ShopManager.Instance;
        if (shopManager == null) return false;
        shopCanvasGroup = shopManager.CanvasGroup;
        if (shopCanvasGroup == null) return false;
        if (shopkeeperCam == null || shopkeeperCam.gameObject.scene != shopManager.gameObject.scene)
        {
            Camera fallback = null;
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (camera.name != "ShopKeeperCamera") continue;
                fallback = camera;
                if (camera.gameObject.scene == shopManager.gameObject.scene) break;
            }
            shopkeeperCam = fallback;
        }
        return true;
    }

    public bool TryOpenShop()
    {
        if (!isActiveAndEnabled || playersInRange.Count == 0 || !GameplayModal.CanInteract ||
            (currentShopKeeper != null && currentShopKeeper != this) || !ResolveShopView()) return false;
        // Inventory stays visible and clickable for selling while gameplay pauses.
        if (!GameplayModal.TryOpen(this, CloseShop, blockInventoryInteraction: false)) return false;
        currentShopKeeper = this;
        isShopOpen = true;
        openedFrame = Time.frameCount;
        shopCanvasGroup.alpha = 1;
        shopCanvasGroup.interactable = true;
        shopCanvasGroup.blocksRaycasts = true;
        if (shopkeeperCam != null)
        {
            shopkeeperCam.transform.position = transform.position + cameraOffset;
            shopkeeperCam.gameObject.SetActive(true);
        }
        OnShopStateChanged?.Invoke(shopManager, true);
        OpenItemShop();
        return true;
    }

    public void CloseShop()
    {
        if (!isShopOpen && currentShopKeeper != this) return;
        isShopOpen = false;
        if (currentShopKeeper == this) currentShopKeeper = null;
        if (shopCanvasGroup != null)
        {
            shopCanvasGroup.alpha = 0;
            shopCanvasGroup.interactable = false;
            shopCanvasGroup.blocksRaycasts = false;
        }
        if (shopkeeperCam != null) shopkeeperCam.gameObject.SetActive(false);
        OnShopStateChanged?.Invoke(shopManager, false);
        GameplayModal.Release(this);
    }

    public void OpenItemShop()
    {
        if (isShopOpen && currentShopKeeper == this && shopManager != null) shopManager.PopulateShopItem(shopItems);
    }

    public void OpenWeapShop()
    {
        if (isShopOpen && currentShopKeeper == this && shopManager != null) shopManager.PopulateShopItem(shopWealpons);
    }

    public void OpenArmorShop()
    {
        if (isShopOpen && currentShopKeeper == this && shopManager != null) shopManager.PopulateShopItem(shopArmour);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player")) return;
        playersInRange.Add(other);
        if (anim != null && anim.isActiveAndEnabled) anim.SetBool("playerInRange", true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playersInRange.Remove(other) || playersInRange.Count > 0) return;
        if (anim != null && anim.isActiveAndEnabled) anim.SetBool("playerInRange", false);
        CloseShop();
    }

    private void OnDisable()
    {
        playersInRange.Clear();
        CloseShop();
    }
}
