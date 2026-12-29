using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A friended NPC invited to wander peacefully inside the Garden Sanctuary ("Vườn Cây").
/// Uses the original NPC's real idle/walk sprites copied via FriendshipSystem25D.
/// Supports chatting (+affection), gifting harvested garden crops/fruits, or sending home.
/// </summary>
[DisallowMultipleComponent]
public class GardenVisitorNPC25D : MonoBehaviour
{
    private static readonly string[] ChatLines =
    {
        "Khu vườn này yên bình thật đấy! Cảm ơn bạn đã mời mình đến chơi nhé.",
        "Hôm nay hoa nở đẹp quá, ngắm thôi đã thấy nhẹ hết cả người!",
        "Bạn có trồng thêm dâu tây hay thảo dược pha lê không? Mình thích ở đây lắm!",
        "Ở bên ngoài náo nhiệt thật, thỉnh thoảng ghé vườn uống trà thư giãn thế này thật tuyệt.",
        "Gió thổi qua mặt hồ sen mát rượi luôn!"
    };

    private string _npcId;
    private string _displayName;
    private FantasiaGardenMap25D _gardenMap;
    private Transform _playerTransform;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;
    private SpriteRenderer _sr;

    private Sprite _idleSE, _idleSW, _idleNE, _idleNW;
    private Sprite[] _walkSE, _walkSW, _walkNE, _walkNW;

    private Vector2 _targetLocal;
    private float _pauseTimer;
    private float _animTime;
    private int _facing = 1; // 0=SW, 1=SE, 2=NE, 3=NW
    private float _moveSpeed = 0.72f;
    private int _lineIdx;
    private float _baseScale = 0.68f;
    private float _sortScale = 100f;

    public string NpcId => _npcId;

    public void Initialize(
        string npcId,
        string displayName,
        FantasiaGardenMap25D gardenMap,
        Transform playerTransform,
        PlayerInventoryStatus25D inventory,
        GameHUD25D hud,
        Sprite iSE, Sprite iSW, Sprite iNE, Sprite iNW,
        Sprite[] wSE, Sprite[] wSW, Sprite[] wNE, Sprite[] wNW,
        float scale = 0.68f)
    {
        _npcId = npcId;
        _displayName = displayName;
        _gardenMap = gardenMap;
        _playerTransform = playerTransform;
        _inventory = inventory;
        _hud = hud;
        _idleSE = iSE; _idleSW = iSW; _idleNE = iNE; _idleNW = iNW;
        _walkSE = wSE; _walkSW = wSW; _walkNE = wNE; _walkNW = wNW;
        _baseScale = scale;

        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
        transform.localScale = Vector3.one * _baseScale;
        Material mat = null;
        if (gardenMap != null && gardenMap.SpriteMaterial != null) mat = gardenMap.SpriteMaterial;
        if (mat != null) _sr.sharedMaterial = mat;

        _targetLocal = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _pauseTimer = UnityEngine.Random.Range(0.8f, 2.5f);
        _lineIdx = UnityEngine.Random.Range(0, ChatLines.Length);
        ApplyIdleSprite();
        UpdateDepthSort();
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy) return;
        UpdateDepthSort();

        if (_playerTransform == null)
        {
            PlayerMover25D m = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (m != null) _playerTransform = m.transform;
        }
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);

        bool sameParent = _playerTransform != null && _playerTransform.parent == transform.parent;
        float dist = 999f;
        Vector2 toPlayer = Vector2.zero;
        if (sameParent)
        {
            toPlayer = new Vector2(
                _playerTransform.localPosition.x - transform.localPosition.x,
                _playerTransform.localPosition.y - transform.localPosition.y);
            dist = toPlayer.magnitude;
        }

        NPCDrawer25D drawer = NPCDrawer25D.Instance;
        bool drawerOpen = drawer != null && drawer.IsOwner(this);

        if (sameParent && dist <= 1.35f)
        {
            FaceVector(toPlayer);
            ApplyIdleSprite();
            if (!drawerOpen && (_hud == null || !_hud.IsAnyPanelOpen))
            {
                InteractionMenu25D.EnsureInstance(_hud).Register(this, _displayName, OpenChatDrawer);
            }
            return;
        }

        if (drawerOpen)
        {
            drawer.Close(this);
        }

        // Gentle autonomous strolling across garden meadows & stone paths
        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 diff = _targetLocal - cur;
        if (diff.sqrMagnitude <= 0.04f)
        {
            _pauseTimer -= Time.deltaTime;
            ApplyIdleSprite();
            if (_pauseTimer <= 0f)
            {
                PickNewWanderPoint();
                _pauseTimer = UnityEngine.Random.Range(1.8f, 4.2f);
            }
            return;
        }

        Vector2 stepDir = diff.normalized;
        Vector2 next = cur + stepDir * (_moveSpeed * Time.deltaTime);
        if (_gardenMap != null && !_gardenMap.IsWalkableLocal(next))
        {
            PickNewWanderPoint();
            _pauseTimer = 1.2f;
            ApplyIdleSprite();
            return;
        }

        transform.localPosition = new Vector3(next.x, next.y, 0f);
        FaceVector(stepDir);
        _animTime += Time.deltaTime;
        ApplyWalkSprite();
    }

    private void PickNewWanderPoint()
    {
        if (_gardenMap == null) return;
        for (int i = 0; i < 16; i++)
        {
            float gx = UnityEngine.Random.Range(7.5f, 28.5f);
            float gy = UnityEngine.Random.Range(8.5f, 28.5f);
            Vector2 p = _gardenMap.GridToLocal(gx, gy);
            if (_gardenMap.IsWalkableLocal(p))
            {
                _targetLocal = p;
                return;
            }
        }
    }

    private void OpenChatDrawer()
    {
        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(_hud);
        Sprite portrait = _idleSE != null ? _idleSE : (_idleSW != null ? _idleSW : _sr.sprite);
        string line = ChatLines[_lineIdx % ChatLines.Length];
        _lineIdx++;

        var actions = new List<NPCDrawer25D.DrawerAction>();

        string giftId = FindBestGardenGiftId(out string giftName);
        if (!string.IsNullOrEmpty(giftId))
        {
            actions.Add(new NPCDrawer25D.DrawerAction($"Tặng {giftName} (+12 ♥)", () =>
            {
                if (_inventory != null && _inventory.ConsumeItemById(giftId))
                {
                    if (FriendshipSystem25D.Instance != null)
                        FriendshipSystem25D.Instance.AddAffection(_npcId, 12);
                    drawer.SetMessage($"Ôi {giftName} tươi quá! Cảm ơn bạn nhiều nha ♥ (Thân thiết +12)");
                    if (_hud != null) _hud.ShowToast($"Đã tặng {giftName} cho {_displayName} (+12 ♥)");
                }
            }, primary: true));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Trò chuyện (+3 ♥)", () =>
        {
            if (FriendshipSystem25D.Instance != null)
                FriendshipSystem25D.Instance.AddAffection(_npcId, 3);
            drawer.SetMessage(ChatLines[_lineIdx % ChatLines.Length]);
            _lineIdx++;
        }, primary: string.IsNullOrEmpty(giftId)));

        actions.Add(new NPCDrawer25D.DrawerAction("Đưa về bản đồ gốc", () =>
        {
            drawer.Close(this);
            if (FriendshipSystem25D.Instance != null)
                FriendshipSystem25D.Instance.SetInvitedToGarden(_npcId, false);
        }));

        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));
        drawer.Open(this, _displayName, line, portrait, actions);
    }

    private string FindBestGardenGiftId(out string giftName)
    {
        giftName = "";
        if (_inventory == null) return null;
        string[] ids = { "strawberry", "garden_apple", "red_berry", "carrot", "golden_wheat", "lotus_dew", "crystal_herb" };
        for (int i = 0; i < ids.Length; i++)
        {
            PlayerInventoryStatus25D.InventoryItem it = _inventory.FindItem(ids[i]);
            if (it != null && it.quantity > 0)
            {
                giftName = it.displayName;
                return it.id;
            }
        }
        return null;
    }

    private void FaceVector(Vector2 d)
    {
        if (d.sqrMagnitude < 0.0001f) return;
        if (d.y >= 0f) _facing = d.x >= 0f ? 2 : 3;
        else _facing = d.x >= 0f ? 1 : 0;
    }

    private void ApplyIdleSprite()
    {
        Sprite s = _facing == 0 ? (_idleSW ?? _idleSE)
                 : _facing == 1 ? (_idleSE ?? _idleSW)
                 : _facing == 2 ? (_idleNE ?? _idleSE ?? _idleSW)
                                : (_idleNW ?? _idleSW ?? _idleSE);
        if (s != null && _sr != null) _sr.sprite = s;
        if (_sr != null && (_idleSE == null && _idleSW != null && _facing == 1))
            _sr.flipX = true;
        else if (_sr != null && _idleSE != null && _idleSW != null)
            _sr.flipX = false;
    }

    private void ApplyWalkSprite()
    {
        Sprite[] arr = _facing == 0 ? _walkSW
                     : _facing == 1 ? _walkSE
                     : _facing == 2 ? _walkNE
                                    : _walkNW;
        if (arr != null && arr.Length > 0)
        {
            int idx = Mathf.FloorToInt(_animTime * 8f) % arr.Length;
            if (arr[idx] != null)
            {
                _sr.sprite = arr[idx];
                _sr.flipX = false;
                return;
            }
        }
        ApplyIdleSprite();
    }

    public void UpdateDepthSort()
    {
        if (_sr != null)
        {
            _sr.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * _sortScale);
        }
    }
}
