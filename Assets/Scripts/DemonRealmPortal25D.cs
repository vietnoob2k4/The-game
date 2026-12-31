using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Interactive Rift Portal linking the north corner of Fantasia Forest and the Demon Realm ("Quỷ Giới").
/// Stepping into range automatically prompts once (or pressing [E] anytime) via NPCDrawer25D asking
/// the player whether they want to cross into the Demon Realm (or return to Fantasia Forest).
/// </summary>
[DisallowMultipleComponent]
public class DemonRealmPortal25D : MonoBehaviour
{
    public enum PortalDirection
    {
        EnterDemonRealm,
        ReturnToFantasiaForest
    }

    [SerializeField] private PortalDirection direction = PortalDirection.EnterDemonRealm;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private Sprite portraitSprite;
    [SerializeField, Min(0.6f)] private float interactRadius = 1.9f;
    [SerializeField, Min(0.4f)] private float autoPromptRadius = 1.15f;
    [SerializeField] private string promptLabel = "[E] Cổng Quỷ Giới";

    private bool _autoPromptedWhileInside;

    private void Awake()
    {
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (playerTransform == null)
        {
            PlayerMover25D p = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (p != null) playerTransform = p.transform;
        }
    }

    private void OnDisable()
    {
        _autoPromptedWhileInside = false;
        if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
        {
            _autoPromptedWhileInside = false;
            return;
        }
        if (zoneManager != null && zoneManager.IsTransitioning) return;

        float dist = Vector2.Distance(
            new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
            new Vector2(transform.localPosition.x, transform.localPosition.y)
        );

        if (dist > interactRadius * 1.15f)
        {
            _autoPromptedWhileInside = false;
            if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOwner(this))
                NPCDrawer25D.Instance.Close(this);
            return;
        }

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);
        if (drawerOpen) return;

        bool lockedDemon = direction == PortalDirection.EnterDemonRealm &&
                           ZoneTransitionManager25D.IsZoneLocked(ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, out _, out _);
        bool canOpen = hud == null || !hud.IsAnyPanelOpen;
        if (!lockedDemon && canOpen && dist <= autoPromptRadius && !_autoPromptedWhileInside)
        {
            _autoPromptedWhileInside = true;
            OpenPrompt(drawer);
            return;
        }

        if (canOpen && dist <= interactRadius)
        {
            string activeLabel = lockedDemon ? "🔒 Cổng Quỷ Giới (Bật Allow Contents)" : promptLabel;
            InteractionMenu25D.EnsureInstance(hud).Register(this, activeLabel, () => OpenPrompt(drawer));
        }
    }

    private void OpenPrompt(NPCDrawer25D drawer)
    {
        if (direction == PortalDirection.EnterDemonRealm)
        {
            if (ZoneTransitionManager25D.IsZoneLocked(ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, out _, out string lockToast))
            {
                var lockedActions = new List<NPCDrawer25D.DrawerAction>
                {
                    new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this), primary: true)
                };
                drawer.Open(
                    this,
                    "Cổng Quỷ Giới (Đang khóa)",
                    lockToast,
                    null,
                    lockedActions
                );
                return;
            }
            var actions = new List<NPCDrawer25D.DrawerAction>
            {
                new NPCDrawer25D.DrawerAction("Tiến vào Quỷ Giới", () =>
                {
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.GoToDemonRealm();
                }, primary: true),
                new NPCDrawer25D.DrawerAction("Chưa, quay lại", () => drawer.Close(this))
            };
            drawer.Open(
                this,
                "Cổng Quỷ Giới",
                "Khí tức hắc ám tỏa ra từ vết nứt phía bắc khu rừng... Bạn có muốn bước qua cổng để đến Quỷ Giới không?",
                null,
                actions
            );
        }
        else
        {
            var actions = new List<NPCDrawer25D.DrawerAction>
            {
                new NPCDrawer25D.DrawerAction("Quay về Fantasia", () =>
                {
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.ReturnFromDemonRealmToForest();
                }, primary: true),
                new NPCDrawer25D.DrawerAction("Ở lại Quỷ Giới", () => drawer.Close(this))
            };
            drawer.Open(
                this,
                "Cổng về Rừng Fantasia",
                "Bạn có muốn rời khỏi Quỷ Giới và quay trở về góc bắc Khu rừng Fantasia không?",
                null,
                actions
            );
        }
    }
}
