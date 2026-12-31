using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Rideable brown saddle horse stationed beside the Horse Merchant in Fantasia Capital City.
/// Mirrors MotorcycleRide25D's mount/dismount/4-dir UX, animating Walk vs Gallop sheets and
/// seating the player's CURRENT equipped outfit right on top of the saddle while riding.
/// Ownership &amp; training upgrade level persist in PlayerPrefs.
/// </summary>
[DisallowMultipleComponent]
public class HorseRide25D : MonoBehaviour
{
    private const string PrefOwned = "Fantasia_HorseOwned";
    private const string PrefUpgrade = "Fantasia_HorseUpgrade";
    public const int MaxUpgradeLevel = 2;
    private static readonly int[] UpgradeCosts = { 180, 320 };
    public const int PurchaseCostGold = 150;

    [Header("References")]
    [SerializeField] private FantasiaCityMap25D cityMap;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private Material spriteMaterial;

    [Header("Tuning")]
    [SerializeField, Min(0.5f)] private float interactRadius = 1.65f;
    [SerializeField] private float horseScale = 0.72f;
    [SerializeField] private float riderScale = 0.34f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private float walkFps = 9f;
    [SerializeField] private float gallopFps = 13f;
    [SerializeField] private PlayerSpriteAnimator25D.FacingDirection facing = PlayerSpriteAnimator25D.FacingDirection.SW;

    private SpriteRenderer _horseSr;
    private SpriteRenderer _riderSr;
    private Sprite[][] _walkFrames;   // 0=SW, 1=SE, 2=NE, 3=NW
    private Sprite[][] _gallopFrames; // 0=SW, 1=SE, 2=NE, 3=NW
    private Sprite[] _riderSprites;   // 0=SW, 1=SE, 2=NE, 3=NW (seated riding pose)
    private readonly List<Sprite> _createdSprites = new List<Sprite>();

    private bool _isRiding;
    private float _animTime;
    private bool _owned;
    private int _upgradeLevel;
    private bool _isTrialRide;

    public bool IsRiding => _isRiding;
    public bool IsOwned => _owned;
    public int UpgradeLevel => _upgradeLevel;
    public float RideSpeed => 5.4f + _upgradeLevel * 0.8f;
    public int NextUpgradeCost => _upgradeLevel < MaxUpgradeLevel ? UpgradeCosts[_upgradeLevel] : 0;

    public Sprite GetPreviewSprite()
    {
        EnsureSprites();
        if (_walkFrames != null && _walkFrames[1] != null && _walkFrames[1].Length > 0)
            return _walkFrames[1][0];
        return null;
    }

    public void Initialize(FantasiaCityMap25D map, Material mat, PlayerSpriteAnimator25D.FacingDirection startFacing = PlayerSpriteAnimator25D.FacingDirection.SW)
    {
        cityMap = map;
        spriteMaterial = mat;
        facing = startFacing;
        LoadOwnership();
        ResolveRefs();
        EnsureSprites();
        EnsureRenderers();
        ApplyHorseAndRiderVisual(false);
        UpdateDepthSort();
    }

    public bool TryBuyHorse(PlayerInventoryStatus25D inv, out string message)
    {
        if (_owned)
        {
            message = "Bạn đã sở hữu Chiến Mã Nâu rồi!";
            return false;
        }
        if (inv == null || !inv.SpendGold(PurchaseCostGold))
        {
            message = $"Bạn cần {PurchaseCostGold:N0} G (Vàng Fantasia) để mua Chiến Mã Nâu!";
            return false;
        }
        _owned = true;
        _isTrialRide = false;
        PlayerPrefs.SetInt(PrefOwned, 1);
        PlayerPrefs.Save();
        message = "Chúc mừng! Bạn đã sở hữu Chiến Mã Nâu — lên ngựa phi nước đại khắp Kinh thành!";
        return true;
    }

    public bool TryUpgradeTraining(PlayerInventoryStatus25D inv, out string message)
    {
        if (!_owned)
        {
            message = "Hãy mua Chiến Mã Nâu trước khi huấn luyện tăng tốc!";
            return false;
        }
        if (_upgradeLevel >= MaxUpgradeLevel)
        {
            message = "Chiến Mã Nâu đã huấn luyện tối đa (Cấp 2)!";
            return false;
        }
        int cost = UpgradeCosts[_upgradeLevel];
        if (inv == null || !inv.SpendGold(cost))
        {
            message = $"Cần {cost:N0} G để huấn luyện Chiến Mã lên Cấp {_upgradeLevel + 1}!";
            return false;
        }
        _upgradeLevel++;
        PlayerPrefs.SetInt(PrefUpgrade, _upgradeLevel);
        PlayerPrefs.Save();
        if (_isRiding && playerMover != null) playerMover.SetRidingMode(true, RideSpeed);
        message = $"Huấn luyện thành công Cấp {_upgradeLevel}! Tốc độ phi: {RideSpeed:0.0}";
        return true;
    }

    public void SummonNear(Vector2 targetLocalPos)
    {
        if (_isRiding) return;
        Vector2[] offsets = { new Vector2(0.85f, -0.25f), new Vector2(-0.85f, -0.25f), new Vector2(0f, -0.65f) };
        Vector2 pick = targetLocalPos;
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 cand = targetLocalPos + offsets[i];
            if (cityMap == null || cityMap.IsWalkableLocal(cand)) { pick = cand; break; }
        }
        transform.localPosition = new Vector3(pick.x, pick.y, 0f);
        UpdateDepthSort();
        if (hud != null) hud.ShowToast("Chiến Mã Nâu đã tới bên cạnh bạn!");
    }

    public void StartMountFromMerchant()
    {
        if (_isRiding) return;
        Mount(trial: !_owned);
    }

    private void Awake()
    {
        LoadOwnership();
        ResolveRefs();
        EnsureSprites();
        EnsureRenderers();
        ApplyHorseAndRiderVisual(false);
        UpdateDepthSort();
    }

    private void OnDisable()
    {
        if (_isRiding)
        {
            ForceRestorePlayerOnLeave();
        }
    }

    private void OnDestroy()
    {
        if (_isRiding)
        {
            ForceRestorePlayerOnLeave();
        }
        for (int i = 0; i < _createdSprites.Count; i++)
        {
            if (_createdSprites[i] != null) Destroy(_createdSprites[i]);
        }
        _createdSprites.Clear();
    }

    private void ForceRestorePlayerOnLeave()
    {
        _isRiding = false;
        _isTrialRide = false;
        if (_riderSr != null) _riderSr.enabled = false;
        if (playerRenderer != null) playerRenderer.enabled = true;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(false);
        if (playerMover != null) playerMover.SetRidingMode(false, 2.6f);
    }

    private void LoadOwnership()
    {
        _owned = PlayerPrefs.GetInt(PrefOwned, 0) == 1;
        _upgradeLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefUpgrade, 0), 0, MaxUpgradeLevel);
    }

    private void ResolveRefs()
    {
        if (cityMap == null) cityMap = GetComponentInParent<FantasiaCityMap25D>();
        if (playerMover == null) playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (playerTransform == null && playerMover != null) playerTransform = playerMover.transform;
        if (playerRenderer == null && playerTransform != null) playerRenderer = playerTransform.GetComponentInChildren<SpriteRenderer>();
        if (playerAnimator == null && playerMover != null) playerAnimator = playerMover.GetComponent<PlayerSpriteAnimator25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void EnsureSprites()
    {
        if (_walkFrames == null)
        {
            _walkFrames = LoadSheet8x4("FantasiaCity/Horse_WalkSheet");
            _gallopFrames = LoadSheet8x4("FantasiaCity/Horse_GallopSheet");
        }
        if (_riderSprites == null)
        {
            string[] names = { "Vehicles/Rider_SW", "Vehicles/Rider_SE", "Vehicles/Rider_NE", "Vehicles/Rider_NW" };
            _riderSprites = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                Texture2D tex = Resources.Load<Texture2D>(names[i]);
                if (tex == null) continue;
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.14f), 100f);
                _createdSprites.Add(sp);
                _riderSprites[i] = sp;
            }
        }
    }

    private Sprite[][] LoadSheet8x4(string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            // Texture row 0 is top (Unity rect y counts from bottom)
            int ry = tex.height - (r + 1) * ch;
            rows[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                Sprite sp = Sprite.Create(tex, new Rect(c * cw, ry, cw, ch), new Vector2(0.5f, 14f / 189f), 100f);
                _createdSprites.Add(sp);
                rows[r][c] = sp;
            }
        }
        return rows;
    }

    private void EnsureRenderers()
    {
        if (_horseSr == null)
        {
            _horseSr = GetComponent<SpriteRenderer>();
            if (_horseSr == null) _horseSr = gameObject.AddComponent<SpriteRenderer>();
        }
        if (spriteMaterial != null) _horseSr.sharedMaterial = spriteMaterial;
        transform.localScale = Vector3.one * horseScale;

        if (_riderSr == null)
        {
            Transform existing = transform.Find("RiderOverlay");
            if (existing != null) _riderSr = existing.GetComponent<SpriteRenderer>();
            else
            {
                GameObject rGo = new GameObject("RiderOverlay");
                rGo.transform.SetParent(transform, false);
                _riderSr = rGo.AddComponent<SpriteRenderer>();
            }
        }
        if (spriteMaterial != null) _riderSr.sharedMaterial = spriteMaterial;
        _riderSr.enabled = _isRiding;
    }

    private bool IsSameZoneAsPlayer()
    {
        if (playerTransform == null) return false;
        return playerTransform.parent == transform.parent || playerTransform.root == transform.root;
    }

    private void Update()
    {
        ResolveRefs();
        if (!gameObject.activeInHierarchy || playerTransform == null) return;

        if (_isRiding)
        {
            if (!IsSameZoneAsPlayer())
            {
                ForceRestorePlayerOnLeave();
                return;
            }

            Vector2 prev = new Vector2(transform.localPosition.x, transform.localPosition.y);
            transform.localPosition = playerTransform.localPosition;
            Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
            bool moving = (cur - prev).sqrMagnitude > 0.00001f;

            UpdateRidingFacing();
            if (moving) _animTime += Time.deltaTime;
            else _animTime = 0f;

            ApplyHorseAndRiderVisual(moving);
            UpdateDepthSort();

            if (hud == null || !hud.IsAnyPanelOpen)
            {
                string label = _isTrialRide ? "Xuống ngựa (Cưỡi thử)" : "Xuống ngựa";
                InteractionMenu25D.EnsureInstance(hud).Register(this, label, Dismount);
            }
            return;
        }

        if (IsSameZoneAsPlayer() && (hud == null || !hud.IsAnyPanelOpen))
        {
            float dist = Vector2.Distance(
                new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
                new Vector2(transform.localPosition.x, transform.localPosition.y));
            if (dist <= interactRadius)
            {
                string label = _owned ? "Lên ngựa" : "Cưỡi thử chiến mã";
                InteractionMenu25D.EnsureInstance(hud).Register(this, label, () => Mount(!_owned));
            }
        }
        UpdateDepthSort();
    }

    private void Mount(bool trial)
    {
        if (_isRiding || playerTransform == null || playerMover == null) return;
        if (playerMover.IsRiding)
        {
            if (hud != null) hud.ShowToast("Hãy xuống phương tiện hiện tại trước!");
            return;
        }
        _isRiding = true;
        _isTrialRide = trial;
        _animTime = 0f;
        if (TargetLockSystem25D.Instance != null) TargetLockSystem25D.Instance.ClearLock(false);
        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(true);
        playerTransform.localPosition = transform.localPosition;
        playerMover.SetRidingMode(true, RideSpeed);

        ApplyHorseAndRiderVisual(false);
        UpdateDepthSort();
        GameAudioManager25D.PlayVehicleMount();
        if (hud != null)
        {
            hud.ShowToast(trial
                ? "Đang cưỡi thử Chiến Mã Nâu — nói chuyện Thương nhân Ngựa để mua đứt (150 G)!"
                : "Đang cưỡi Chiến Mã Nâu — nhấn [E] để xuống ngựa!", 2.8f);
        }
    }

    private void Dismount()
    {
        if (!_isRiding || playerTransform == null || playerMover == null) return;
        _isRiding = false;
        _isTrialRide = false;
        GameAudioManager25D.PlayVehicleMount();

        Vector2[] offsets =
        {
            new Vector2(0.0f, -0.45f),
            new Vector2(-0.62f, -0.20f),
            new Vector2(0.62f, -0.20f),
            new Vector2(0.0f, 0.45f),
        };
        Vector2 hp = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 exitPos = hp;
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 cand = hp + offsets[i];
            if (cityMap == null || cityMap.IsWalkableLocal(cand)) { exitPos = cand; break; }
        }

        playerTransform.localPosition = new Vector3(exitPos.x, exitPos.y, 0f);
        if (_riderSr != null) _riderSr.enabled = false;
        if (playerRenderer != null) playerRenderer.enabled = true;
        if (playerAnimator != null)
        {
            playerAnimator.SetWeaponVisualHidden(false);
            playerAnimator.SetFacing(facing);
        }
        playerMover.SetRidingMode(false, 2.6f);
        playerMover.UpdatePlaneDepthSort();

        ApplyHorseAndRiderVisual(false);
        UpdateDepthSort();
        if (hud != null) hud.ShowToast("Đã xuống ngựa");
    }

    private void UpdateRidingFacing()
    {
        float x = 0f, y = 0f;
        Vector2 touchMove = MobileControls25D.MoveInput;
        if (touchMove.sqrMagnitude > 0.01f)
        {
            x = touchMove.x; y = touchMove.y;
        }
        else
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
        }
        if (Mathf.Abs(x) < 0.01f && Mathf.Abs(y) < 0.01f) return;

        bool right = facing == PlayerSpriteAnimator25D.FacingDirection.SE || facing == PlayerSpriteAnimator25D.FacingDirection.NE;
        bool back = facing == PlayerSpriteAnimator25D.FacingDirection.NE || facing == PlayerSpriteAnimator25D.FacingDirection.NW;
        if (Mathf.Abs(x) > 0.01f) right = x > 0f;
        if (Mathf.Abs(y) > 0.01f) back = y > 0f;
        facing = back
            ? (right ? PlayerSpriteAnimator25D.FacingDirection.NE : PlayerSpriteAnimator25D.FacingDirection.NW)
            : (right ? PlayerSpriteAnimator25D.FacingDirection.SE : PlayerSpriteAnimator25D.FacingDirection.SW);
    }

    private int FacingToRow()
    {
        // Sheet row order: 0=SW, 1=SE, 2=NE, 3=NW
        return facing switch
        {
            PlayerSpriteAnimator25D.FacingDirection.SW => 0,
            PlayerSpriteAnimator25D.FacingDirection.SE => 1,
            PlayerSpriteAnimator25D.FacingDirection.NE => 2,
            _ => 3
        };
    }

    private void ApplyHorseAndRiderVisual(bool moving)
    {
        if (_horseSr == null) return;
        Sprite[][] sheet = moving ? _gallopFrames : _walkFrames;
        if (sheet == null) sheet = _walkFrames;
        int row = FacingToRow();
        if (sheet != null && sheet[row] != null && sheet[row].Length > 0)
        {
            int idx = moving ? Mathf.FloorToInt(_animTime * gallopFps) % sheet[row].Length : 0;
            Sprite sp = sheet[row][idx];
            if (sp != null && _horseSr.sprite != sp) _horseSr.sprite = sp;
        }

        if (_riderSr == null) return;
        if (!_isRiding)
        {
            _riderSr.enabled = false;
            return;
        }

        // Use the dedicated seated riding sprite (Rider_SW/SE/NE/NW) instead of the standing walk frame.
        Sprite riderSp = (_riderSprites != null && row >= 0 && row < _riderSprites.Length) ? _riderSprites[row] : null;
        if (riderSp == null && playerAnimator != null)
        {
            riderSp = playerAnimator.GetOutfitPreviewSprite(playerAnimator.CurrentOutfitId, facing, 0);
        }
        if (riderSp == null && playerRenderer != null) riderSp = playerRenderer.sprite;
        if (riderSp == null)
        {
            _riderSr.enabled = false;
            return;
        }

        _riderSr.sprite = riderSp;
        _riderSr.enabled = true;
        float bob = moving ? Mathf.Abs(Mathf.Sin(_animTime * gallopFps * 0.78f)) * 0.055f : 0f;
        // Saddle local offset (inside horse transform space scaled by horseScale=0.72)
        Vector2 saddleOffset = facing switch
        {
            PlayerSpriteAnimator25D.FacingDirection.SW => new Vector2( 0.04f, 0.64f + bob),
            PlayerSpriteAnimator25D.FacingDirection.SE => new Vector2(-0.04f, 0.64f + bob),
            PlayerSpriteAnimator25D.FacingDirection.NE => new Vector2(-0.02f, 0.68f + bob),
            _                                          => new Vector2( 0.02f, 0.68f + bob)
        };
        float relScale = riderScale / Mathf.Max(0.1f, horseScale);
        _riderSr.transform.localPosition = new Vector3(saddleOffset.x, saddleOffset.y, 0f);
        _riderSr.transform.localScale = Vector3.one * relScale;
    }

    private void UpdateDepthSort()
    {
        int baseOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        if (_horseSr != null) _horseSr.sortingOrder = baseOrder;
        if (_riderSr != null) _riderSr.sortingOrder = baseOrder + 1;
    }
}
