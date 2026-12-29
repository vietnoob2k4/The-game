using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Travelling apothecary merchant NPC inside Fantasia Capital City (FantasiaCityRoot).
/// Walks gently along a short patrol route, faces the player when approached, and opens
/// a responsive modal shop selling HP/Stamina potions for Fantasia Gold (G) with direct
/// Genshin-style quick-use slot ([Z]) assignment.
/// </summary>
[DisallowMultipleComponent]
public class PotionMerchantNPC25D : MonoBehaviour
{
    [Serializable]
    public class PotionOffer
    {
        public string id;
        public string displayName;
        public string description;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public int priceGold;
        public Texture2D icon;
    }

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    [Header("Identity & Interaction")]
    [SerializeField] private string npcDisplayName = "Thương nhân Thuốc";
    [SerializeField] private string promptLabel = "Thương nhân Thuốc";
    [SerializeField, Min(0.4f)] private float interactRadius = 1.45f;
    [SerializeField] private float sortScale = 100f;

    [Header("Patrol & Animation")]
    [SerializeField, Min(0f)] private float moveSpeed = 0.55f;
    [SerializeField, Min(0f)] private float patrolRadius = 0.55f;
    [SerializeField, Min(1f)] private float fps = 8f;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Dialogue")]
    [SerializeField] private string[] dialogueLines =
    {
        "Chào lữ khách! Ta mang theo đủ loại bình máu từ núi tuyết tới kinh thành đây.",
        "Mua xong bấm [Gán Z] là dùng nhanh ngay giữa trận — không cần mở túi đồ!"
    };

    [Header("Potion Catalog (Fantasia Gold)")]
    [SerializeField] private PotionOffer[] catalog;

    private Vector3 _originLocal;
    private Vector2 _patrolTarget;
    private float _pauseTimer = 2.0f;
    private float _animTime;
    private int _facing = 1; // 0=SW, 1=SE, 2=NE, 3=NW
    private bool _isOpen;
    private string _feedbackMsg;
    private float _feedbackTimer;
    private Vector2 _scroll;

    private Texture2D _backdropTex;
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _cardBg;
    private Texture2D _iconBg;
    private Texture2D _borderCol;
    private Texture2D _goldBorder;
    private Texture2D _cyanBorder;
    private Texture2D _barTrack;
    private Texture2D _hpFill;
    private Texture2D _stamFill;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _btnGoldBg;
    private Texture2D _btnGoldHoverBg;
    private Texture2D _btnCyanBg;
    private Texture2D _btnCyanHoverBg;

    private GUIStyle _headerTitleStyle;
    private GUIStyle _sectionStyle;
    private GUIStyle _itemTitleStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _priceStyle;
    private GUIStyle _barLabelStyle;
    private GUIStyle _qtyBadgeStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnGoldStyle;
    private GUIStyle _btnCyanStyle;
    private GUIStyle _feedbackStyle;

    public bool IsShopOpen => _isOpen;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        EnsureDefaultCatalog();
        _originLocal = transform.localPosition;
        _patrolTarget = new Vector2(_originLocal.x, _originLocal.y);
        UpdateDepthSort();
        ApplyIdleSprite(_facing);

        _backdropTex = MakeTex(new Color(0.02f, 0.03f, 0.06f, 0.65f));
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.16f, 0.97f));
        _headerBg = MakeTex(new Color(0.13f, 0.16f, 0.23f, 1f));
        _cardBg = MakeTex(new Color(0.13f, 0.16f, 0.22f, 0.98f));
        _iconBg = MakeTex(new Color(0.08f, 0.10f, 0.14f, 1f));
        _borderCol = MakeTex(new Color(0.30f, 0.35f, 0.44f, 1f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _cyanBorder = MakeTex(new Color(0.38f, 0.84f, 0.96f, 1f));
        _barTrack = MakeTex(new Color(0.06f, 0.07f, 0.10f, 1f));
        _hpFill = MakeTex(new Color(0.88f, 0.29f, 0.29f, 1f));
        _stamFill = MakeTex(new Color(0.28f, 0.72f, 0.42f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.38f, 0.52f, 1f));
        _btnGoldBg = MakeTex(new Color(0.85f, 0.64f, 0.22f, 1f));
        _btnGoldHoverBg = MakeTex(new Color(0.96f, 0.77f, 0.34f, 1f));
        _btnCyanBg = MakeTex(new Color(0.16f, 0.48f, 0.60f, 1f));
        _btnCyanHoverBg = MakeTex(new Color(0.22f, 0.60f, 0.74f, 1f));
    }

    private void OnDestroy()
    {
        if (_isOpen && hud != null) hud.SetExternalPanelOpen(false);
        DestroyTex(_backdropTex);
        DestroyTex(_panelBg);
        DestroyTex(_headerBg);
        DestroyTex(_cardBg);
        DestroyTex(_iconBg);
        DestroyTex(_borderCol);
        DestroyTex(_goldBorder);
        DestroyTex(_cyanBorder);
        DestroyTex(_barTrack);
        DestroyTex(_hpFill);
        DestroyTex(_stamFill);
        DestroyTex(_btnBg);
        DestroyTex(_btnHoverBg);
        DestroyTex(_btnGoldBg);
        DestroyTex(_btnGoldHoverBg);
        DestroyTex(_btnCyanBg);
        DestroyTex(_btnCyanHoverBg);
    }

    private void EnsureDefaultCatalog()
    {
        if (catalog == null || catalog.Length == 0)
        {
            catalog = new[]
            {
                new PotionOffer
                {
                    id = "hp_potion_small",
                    displayName = "Bình Máu Nhỏ",
                    description = "Hồi phục 40 HP ngay lập tức. Gọn nhẹ cho những chuyến đi đầu.",
                    healHp = 40,
                    priceGold = 25
                },
                new PotionOffer
                {
                    id = "hp_potion_medium",
                    displayName = "Bình Máu Trung",
                    description = "Hồi phục 90 HP. Tinh chất thảo dược cô đặc của kinh thành.",
                    healHp = 90,
                    priceGold = 55
                },
                new PotionOffer
                {
                    id = "hp_potion_large",
                    displayName = "Bình Máu Đại",
                    description = "Hồi phục 180 HP. Thần dược đỏ quý hiếm cứu nguy trước Boss.",
                    healHp = 180,
                    priceGold = 110
                },
                new PotionOffer
                {
                    id = "stamina_potion",
                    displayName = "Bình Thể Lực",
                    description = "Hồi phục 60 Thể lực (TL). Tiếp sức liên tục khi chiến đấu dài.",
                    restoreStamina = 60,
                    priceGold = 35
                }
            };
        }

        for (int i = 0; i < catalog.Length; i++)
        {
            if (catalog[i] != null && catalog[i].icon == null)
            {
                catalog[i].icon = PlayerInventoryStatus25D.ResolveItemIconFallback(catalog[i].id);
            }
        }
    }

    private bool IsSameZoneAsPlayer()
    {
        if (playerTransform == null) return false;
        return playerTransform.parent == transform.parent || playerTransform.root == transform.root;
    }

    private void Update()
    {
        UpdateDepthSort();
        if (_feedbackTimer > 0f) _feedbackTimer -= Time.deltaTime;

        if (_isOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseModal();
            }
            if (!gameObject.activeInHierarchy || !IsSameZoneAsPlayer())
            {
                CloseModal();
            }
            else
            {
                Vector2 diff = new Vector2(
                    playerTransform.localPosition.x - transform.localPosition.x,
                    playerTransform.localPosition.y - transform.localPosition.y);
                FaceDirection(diff);
                ApplyIdleSprite(_facing);
            }
            return;
        }

        if (!gameObject.activeInHierarchy || !IsSameZoneAsPlayer())
        {
            return;
        }

        Vector2 toPlayer = new Vector2(
            playerTransform.localPosition.x - transform.localPosition.x,
            playerTransform.localPosition.y - transform.localPosition.y);
        float dist = toPlayer.magnitude;

        if (dist <= interactRadius)
        {
            FaceDirection(toPlayer);
            ApplyIdleSprite(_facing);
            if (hud == null || !hud.IsAnyPanelOpen)
            {
                InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, OpenModal);
            }
        }
        else if (dist <= interactRadius * 1.45f)
        {
            FaceDirection(toPlayer);
            ApplyIdleSprite(_facing);
        }
        else
        {
            StepPatrol(Time.deltaTime);
        }
    }

    private void StepPatrol(float dt)
    {
        if (patrolRadius <= 0.02f || moveSpeed <= 0.01f)
        {
            ApplyIdleSprite(_facing);
            return;
        }

        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 delta = _patrolTarget - cur;
        if (_pauseTimer > 0f)
        {
            _pauseTimer -= dt;
            ApplyIdleSprite(_facing);
            if (_pauseTimer <= 0f)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float r = UnityEngine.Random.Range(patrolRadius * 0.45f, patrolRadius);
                _patrolTarget = new Vector2(
                    _originLocal.x + Mathf.Cos(ang) * r,
                    _originLocal.y + Mathf.Sin(ang) * r * 0.52f);
            }
            return;
        }

        if (delta.magnitude < 0.05f)
        {
            _pauseTimer = UnityEngine.Random.Range(2.2f, 4.0f);
            ApplyIdleSprite(_facing);
            return;
        }

        Vector2 dir = delta.normalized;
        float step = Mathf.Min(delta.magnitude, moveSpeed * dt);
        transform.localPosition = new Vector3(cur.x + dir.x * step, cur.y + dir.y * step, 0f);
        FaceDirection(dir);
        _animTime += dt;
        Sprite[] frames = GetWalkFrames(_facing);
        if (frames != null && frames.Length > 0 && spriteRenderer != null)
        {
            int idx = Mathf.FloorToInt(_animTime * fps) % frames.Length;
            spriteRenderer.sprite = frames[idx];
        }
        else
        {
            ApplyIdleSprite(_facing);
        }
    }

    private void FaceDirection(Vector2 diff)
    {
        if (diff.sqrMagnitude < 0.0001f) return;
        if (diff.y >= 0f) _facing = diff.x >= 0f ? 2 : 3;
        else _facing = diff.x >= 0f ? 1 : 0;
    }

    private void ApplyIdleSprite(int dir)
    {
        if (spriteRenderer == null) return;
        Sprite s = dir switch
        {
            0 => idleSW,
            1 => idleSE,
            2 => idleNE,
            3 => idleNW,
            _ => idleSE
        };
        if (s == null) s = idleSW != null ? idleSW : idleSE;
        if (s != null && spriteRenderer.sprite != s) spriteRenderer.sprite = s;
    }

    private Sprite[] GetWalkFrames(int dir) => dir switch
    {
        0 => walkSW,
        1 => walkSE,
        2 => walkNE,
        3 => walkNW,
        _ => walkSE
    };

    public void OpenModal()
    {
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        EnsureDefaultCatalog();
        _isOpen = true;
        _feedbackMsg = dialogueLines != null && dialogueLines.Length > 0 ? dialogueLines[0] : "";
        _feedbackTimer = 8f;
        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void CloseModal()
    {
        if (!_isOpen) return;
        _isOpen = false;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private void SetFeedback(string msg)
    {
        _feedbackMsg = msg;
        _feedbackTimer = 4.2f;
    }

    private void TryBuy(PotionOffer offer)
    {
        if (inventory == null || offer == null) return;
        if (inventory.FantasiaGold < offer.priceGold)
        {
            SetFeedback($"Không đủ Vàng Fantasia! Cần {offer.priceGold:N0} G (hiện có {inventory.FantasiaGold:N0} G).");
            return;
        }

        bool exists = inventory.FindItem(offer.id) != null;
        if (!exists && inventory.Items.Count >= inventory.MaxSlots)
        {
            SetFeedback($"Túi đồ đã đầy ({inventory.Items.Count}/{inventory.MaxSlots} ô)! Hãy dùng bớt vật phẩm trước.");
            return;
        }

        if (!inventory.SpendGold(offer.priceGold)) return;

        bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
        {
            id = offer.id,
            displayName = offer.displayName,
            description = offer.description,
            category = PlayerInventoryStatus25D.ItemCategory.Consumable,
            quantity = 1,
            healHp = offer.healHp,
            restoreStamina = offer.restoreStamina,
            restoreHunger = offer.restoreHunger,
            icon = offer.icon != null ? offer.icon : PlayerInventoryStatus25D.ResolveItemIconFallback(offer.id)
        });

        if (!added)
        {
            inventory.AddGold(offer.priceGold);
            SetFeedback("Không thể thêm vào túi đồ!");
            return;
        }

        string autoNote = "";
        if (!inventory.HasQuickUseItem && offer.healHp > 0 && inventory.SetQuickUseItem(offer.id))
        {
            autoNote = " • Đã tự gán vào [Z]";
        }

        int owned = inventory.FindItem(offer.id)?.quantity ?? 1;
        string msg = $"Đã mua {offer.displayName} (-{offer.priceGold:N0} G) • Đang có x{owned}{autoNote}";
        SetFeedback(msg);
        if (hud != null) hud.ShowToast(msg, 2.4f);
    }

    private void TryAssignQuickUse(PotionOffer offer)
    {
        if (inventory == null || offer == null) return;
        if (inventory.QuickUseItemId == offer.id)
        {
            inventory.SetQuickUseItem("");
            SetFeedback($"Đã bỏ gán {offer.displayName} khỏi phím [Z].");
            if (hud != null) hud.ShowToast("Đã bỏ gán ô dùng nhanh [Z].");
            return;
        }
        if (inventory.FindItem(offer.id) == null)
        {
            SetFeedback($"Bạn chưa có {offer.displayName} trong túi — hãy mua trước rồi gán [Z]!");
            return;
        }
        if (inventory.SetQuickUseItem(offer.id))
        {
            string msg = $"Đã gán nhanh [Z]: {offer.displayName} — bấm [Z] để dùng mọi lúc!";
            SetFeedback(msg);
            if (hud != null) hud.ShowToast($"Đã gán [Z]: {offer.displayName}");
        }
    }

    private void InitStyles()
    {
        if (_headerTitleStyle != null) return;
        _headerTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.98f, 0.84f, 0.44f) }
        };
        _sectionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.46f, 0.90f, 1f) }
        };
        _itemTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = new Color(0.98f, 0.86f, 0.48f) }
        };
        _textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            alignment = TextAnchor.UpperCenter,
            normal = { textColor = new Color(0.90f, 0.93f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            normal = { textColor = new Color(0.70f, 0.75f, 0.84f) }
        };
        _priceStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.84f, 0.34f) }
        };
        _barLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        _qtyBadgeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.92f, 0.96f, 1f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _btnGoldStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f), background = _btnGoldBg },
            hover = { textColor = Color.black, background = _btnGoldHoverBg },
            active = { textColor = Color.black, background = _btnGoldHoverBg }
        };
        _btnCyanStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(0.94f, 0.99f, 1f), background = _btnCyanBg },
            hover = { textColor = Color.white, background = _btnCyanHoverBg },
            active = { textColor = Color.white, background = _btnCyanHoverBg }
        };
        _feedbackStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            normal = { textColor = new Color(1f, 0.92f, 0.62f) }
        };
    }

    private void OnGUI()
    {
        if (!_isOpen || inventory == null) return;
        InitStyles();

        int prevDepth = GUI.depth;
        GUI.depth = -320;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _backdropTex);

        float pw = Mathf.Clamp(vw - 32f, 320f, 980f);
        float ph = Mathf.Clamp(vh - 36f, 360f, 560f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBorderedPanel(panel, _panelBg, _goldBorder, 2f);

        // Header
        float headerH = 60f;
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, headerH);
        GUI.DrawTexture(header, _headerBg);
        GUI.DrawTexture(new Rect(header.x, header.yMax - 1f, header.width, 1f), _borderCol);

        GUI.Label(new Rect(panel.x + 20f, panel.y + 8f, panel.width - 140f, 26f),
            "TIỆM THUỐC DÃ NGOẠI  —  " + npcDisplayName.ToUpper(), _headerTitleStyle);
        string sub = $"Vàng Fantasia: {inventory.FantasiaGold:N0} G   •   Túi đồ: {inventory.Items.Count}/{inventory.MaxSlots} ô   •   Phím nhanh [Z]: {(inventory.HasQuickUseItem ? inventory.QuickUseDisplayName : "Chưa gán")}";
        GUI.Label(new Rect(panel.x + 20f, panel.y + 34f, panel.width - 140f, 20f), sub, _mutedStyle);

        if (GUI.Button(new Rect(panel.xMax - 114f, panel.y + 16f, 96f, 28f), "Đóng (ESC)", _btnStyle))
        {
            CloseModal();
            ResponsiveGUI25D.End(prevMatrix);
            GUI.depth = prevDepth;
            return;
        }

        // Live HP & Stamina bar strip
        float pad = 16f;
        float barRowY = panel.y + headerH + 12f;
        float barGap = 12f;
        float barW = (panel.width - pad * 2f - barGap) * 0.5f;
        DrawBar(new Rect(panel.x + pad, barRowY, barW, 20f), inventory.Hp, inventory.MaxHp, _hpFill,
            $"HP: {inventory.Hp} / {inventory.MaxHp}");
        DrawBar(new Rect(panel.x + pad + barW + barGap, barRowY, barW, 20f), inventory.Stamina, inventory.MaxStamina, _stamFill,
            $"Thể lực (TL): {inventory.Stamina} / {inventory.MaxStamina}");

        // Responsive potion card grid (4 / 2 / 1 columns)
        float footerH = 42f;
        float gridTop = barRowY + 32f;
        float gridH = panel.yMax - pad - footerH - 10f - gridTop;
        float gridW = panel.width - pad * 2f;

        int cols = gridW >= 800f ? 4 : (gridW >= 460f ? 2 : 1);
        int count = catalog != null ? catalog.Length : 0;
        int rows = Mathf.CeilToInt(count / (float)cols);
        float gap = 12f;
        float innerW = gridW - 18f;
        float cardW = cols == 1 ? gridW - 18f : (gridW - gap * (cols - 1)) / cols;
        float cardH = 290f;
        float contentH = rows * cardH + Mathf.Max(0, rows - 1) * gap;
        bool needsScroll = contentH > gridH;
        if (needsScroll) cardW = (innerW - gap * (cols - 1)) / cols;

        Rect viewRect = new Rect(panel.x + pad, gridTop, gridW, gridH);
        Rect contentRect = new Rect(0f, 0f, needsScroll ? innerW : gridW, Mathf.Max(gridH, contentH));
        _scroll = GUI.BeginScrollView(viewRect, _scroll, contentRect);

        for (int i = 0; i < count; i++)
        {
            PotionOffer offer = catalog[i];
            if (offer == null) continue;
            int r = i / cols;
            int c = i % cols;
            float cx = c * (cardW + gap);
            float cy = r * (cardH + gap);
            DrawOfferCard(new Rect(cx, cy, cardW, cardH), offer);
        }
        GUI.EndScrollView();

        // Bottom dialogue / feedback bar
        Rect footer = new Rect(panel.x + pad, panel.yMax - pad - footerH, panel.width - pad * 2f, footerH);
        DrawBorderedPanel(footer, _headerBg, _borderCol, 1.2f);
        string msg = (_feedbackTimer > 0f && !string.IsNullOrEmpty(_feedbackMsg))
            ? _feedbackMsg
            : (dialogueLines != null && dialogueLines.Length > 1 ? dialogueLines[1] : "Mẹo: Bấm [Z] ngoài bản đồ để uống nhanh bình đã gán.");
        GUI.Label(new Rect(footer.x + 12f, footer.y + 4f, footer.width - 24f, footer.height - 8f), msg, _feedbackStyle);

        // Click outside to close
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            CloseModal();
            ev.Use();
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawOfferCard(Rect card, PotionOffer offer)
    {
        var ownedItem = inventory.FindItem(offer.id);
        int owned = ownedItem != null ? ownedItem.quantity : 0;
        bool isQuick = inventory.QuickUseItemId == offer.id;
        bool canAfford = inventory.FantasiaGold >= offer.priceGold;

        DrawBorderedPanel(card, _cardBg, isQuick ? _cyanBorder : _borderCol, isQuick ? 2f : 1.4f);

        // Quick-use badge ribbon if assigned
        if (isQuick)
        {
            Rect ribbon = new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 20f);
            GUI.DrawTexture(ribbon, _btnCyanBg);
            GUI.Label(ribbon, "ĐANG GÁN [Z]", _qtyBadgeStyle);
        }
        else
        {
            Rect ownR = new Rect(card.xMax - 84f, card.y + 8f, 76f, 20f);
            DrawBorderedPanel(ownR, _iconBg, _borderCol, 1f);
            GUI.Label(ownR, $"Có: x{owned}", _qtyBadgeStyle);
        }

        // Flask icon pedestal
        float iconBox = 76f;
        Rect iconRect = new Rect(card.x + (card.width - iconBox) * 0.5f, card.y + 34f, iconBox, iconBox);
        DrawBorderedPanel(iconRect, _iconBg, isQuick ? _cyanBorder : _goldBorder, 1.4f);
        Texture2D tex = offer.icon != null ? offer.icon : PlayerInventoryStatus25D.ResolveItemIconFallback(offer.id);
        if (tex != null)
        {
            GUI.DrawTexture(new Rect(iconRect.x + 10f, iconRect.y + 10f, iconBox - 20f, iconBox - 20f), tex, ScaleMode.ScaleToFit, true);
        }

        // Title + stat pill + description
        GUI.Label(new Rect(card.x + 8f, iconRect.yMax + 8f, card.width - 16f, 24f), offer.displayName, _itemTitleStyle);
        string statPill = offer.healHp > 0 ? $"+{offer.healHp} HP" : $"+{offer.restoreStamina} TL";
        if (isQuick) statPill += $"  •  Có: x{owned}";
        Color oldSec = _sectionStyle.alignment == TextAnchor.MiddleCenter ? Color.white : _sectionStyle.normal.textColor;
        _sectionStyle.alignment = TextAnchor.MiddleCenter;
        _sectionStyle.normal.textColor = offer.healHp > 0 ? new Color(1f, 0.54f, 0.54f) : new Color(0.52f, 0.94f, 0.64f);
        GUI.Label(new Rect(card.x + 8f, iconRect.yMax + 30f, card.width - 16f, 18f), statPill, _sectionStyle);
        _sectionStyle.alignment = TextAnchor.MiddleLeft;
        _sectionStyle.normal.textColor = oldSec;

        GUI.Label(new Rect(card.x + 10f, iconRect.yMax + 50f, card.width - 20f, 38f), offer.description, _textStyle);

        // Price label
        GUI.Label(new Rect(card.x + 8f, card.yMax - 88f, card.width - 16f, 20f), $"{offer.priceGold:N0} G", _priceStyle);

        // Action buttons: Mua + Gán [Z]
        float bGap = 8f;
        float bW = (card.width - 20f - bGap) * 0.5f;
        float bY = card.yMax - 58f;
        Rect buyRect = new Rect(card.x + 10f, bY, bW, 42f);
        Rect quickRect = new Rect(buyRect.xMax + bGap, bY, bW, 42f);

        bool prevEn = GUI.enabled;
        GUI.enabled = canAfford;
        if (GUI.Button(buyRect, canAfford ? "Mua x1" : "Thiếu G", _btnGoldStyle))
        {
            TryBuy(offer);
        }
        GUI.enabled = prevEn;

        string qLabel = isQuick ? "Bỏ gán\n[Z]" : (owned > 0 ? "Gán\n[Z]" : "Chưa có");
        GUIStyle qStyle = isQuick ? _btnCyanStyle : _btnStyle;
        if (GUI.Button(quickRect, qLabel, qStyle))
        {
            TryAssignQuickUse(offer);
        }
    }

    private void DrawBar(Rect rect, int value, int max, Texture2D fill, string label)
    {
        GUI.DrawTexture(rect, _barTrack);
        float pct = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
        if (pct > 0f)
        {
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * pct, rect.height - 2f), fill);
        }
        GUI.Label(rect, label, _barLabelStyle);
    }

    private void DrawBorderedPanel(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale) + 20;
        }
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
