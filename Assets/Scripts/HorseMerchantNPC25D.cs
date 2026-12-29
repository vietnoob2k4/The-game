using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Stable Master ("Thương nhân Ngựa") stationed on the west cobblestone crossroad of
/// Fantasia Capital City right next to the rideable brown horse (HorseRide25D).
/// Opens a clean modal to buy the horse permanently, train its speed, summon it nearby,
/// or start a free test ride.
/// </summary>
[DisallowMultipleComponent]
public class HorseMerchantNPC25D : MonoBehaviour
{
    [SerializeField] private string npcDisplayName = "Thương nhân Ngựa";
    [SerializeField] private string promptLabel = "Thương nhân Ngựa";
    [SerializeField] private HorseRide25D linkedHorse;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private Material spriteMaterial;
    [SerializeField, Min(0.6f)] private float interactRadius = 1.55f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private float npcScale = 0.52f;

    private SpriteRenderer _sr;
    private Sprite[][] _walkFrames; // 0=SW, 1=SE, 2=NE, 3=NW
    private readonly List<Sprite> _createdSprites = new List<Sprite>();
    private int _facing = 1; // default SE looking toward approaching player
    private bool _isOpen;
    private string _feedback;
    private float _feedbackTimer;

    private Texture2D _backdropTex, _panelBg, _headerBg, _cardBg, _borderCol, _goldBorder;
    private Texture2D _btnBg, _btnHoverBg, _btnGoldBg, _btnGoldHoverBg;
    private GUIStyle _titleSt, _subSt, _nameSt, _textSt, _btnSt, _btnGoldSt, _fbSt;

    public void Initialize(HorseRide25D horse, Material mat)
    {
        linkedHorse = horse;
        spriteMaterial = mat;
        ResolveRefs();
        EnsureSprites();
        EnsureRenderer();
        ApplyIdleSprite();
        UpdateDepthSort();
    }

    private void Awake()
    {
        ResolveRefs();
        EnsureSprites();
        EnsureRenderer();
        ApplyIdleSprite();
        UpdateDepthSort();

        _backdropTex = MakeTex(new Color(0.02f, 0.03f, 0.06f, 0.65f));
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.16f, 0.97f));
        _headerBg = MakeTex(new Color(0.13f, 0.16f, 0.23f, 1f));
        _cardBg = MakeTex(new Color(0.13f, 0.16f, 0.22f, 0.98f));
        _borderCol = MakeTex(new Color(0.30f, 0.35f, 0.44f, 1f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.38f, 0.52f, 1f));
        _btnGoldBg = MakeTex(new Color(0.85f, 0.64f, 0.22f, 1f));
        _btnGoldHoverBg = MakeTex(new Color(0.96f, 0.77f, 0.34f, 1f));
    }

    private void OnDestroy()
    {
        if (_isOpen && hud != null) hud.SetExternalPanelOpen(false);
        for (int i = 0; i < _createdSprites.Count; i++)
            if (_createdSprites[i] != null) Destroy(_createdSprites[i]);
        _createdSprites.Clear();
        DestroyTex(_backdropTex); DestroyTex(_panelBg); DestroyTex(_headerBg);
        DestroyTex(_cardBg); DestroyTex(_borderCol); DestroyTex(_goldBorder);
        DestroyTex(_btnBg); DestroyTex(_btnHoverBg); DestroyTex(_btnGoldBg); DestroyTex(_btnGoldHoverBg);
    }

    private void ResolveRefs()
    {
        if (playerTransform == null)
        {
            PlayerMover25D m = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (m != null) playerTransform = m.transform;
        }
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void EnsureSprites()
    {
        if (_walkFrames != null) return;
        Texture2D tex = Resources.Load<Texture2D>("FantasiaCity/HorseMerchant_WalkSheet");
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        _walkFrames = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            int ry = tex.height - (r + 1) * ch;
            _walkFrames[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                Sprite sp = Sprite.Create(tex, new Rect(c * cw, ry, cw, ch), new Vector2(0.5f, 14f / 189f), 100f);
                _createdSprites.Add(sp);
                _walkFrames[r][c] = sp;
            }
        }
    }

    private void EnsureRenderer()
    {
        if (_sr == null)
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
        }
        if (spriteMaterial != null) _sr.sharedMaterial = spriteMaterial;
        transform.localScale = Vector3.one * npcScale;
    }

    private bool IsSameZoneAsPlayer()
    {
        if (playerTransform == null) return false;
        return playerTransform.parent == transform.parent || playerTransform.root == transform.root;
    }

    private void Update()
    {
        ResolveRefs();
        UpdateDepthSort();
        if (_feedbackTimer > 0f) _feedbackTimer -= Time.deltaTime;

        if (_isOpen)
        {
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                !gameObject.activeInHierarchy || !IsSameZoneAsPlayer())
            {
                CloseModal();
            }
            return;
        }

        if (!gameObject.activeInHierarchy || !IsSameZoneAsPlayer()) return;

        Vector2 diff = new Vector2(
            playerTransform.localPosition.x - transform.localPosition.x,
            playerTransform.localPosition.y - transform.localPosition.y);
        float dist = diff.magnitude;

        if (dist <= interactRadius * 1.45f)
        {
            FaceDirection(diff);
            ApplyIdleSprite();
        }
        if (dist <= interactRadius && (hud == null || !hud.IsAnyPanelOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, OpenModal);
        }
    }

    private void FaceDirection(Vector2 diff)
    {
        if (diff.sqrMagnitude < 0.0001f) return;
        if (diff.y >= 0f) _facing = diff.x >= 0f ? 2 : 3;
        else _facing = diff.x >= 0f ? 1 : 0;
    }

    private void ApplyIdleSprite()
    {
        if (_sr == null || _walkFrames == null) return;
        Sprite s = _walkFrames[Mathf.Clamp(_facing, 0, 3)][0];
        if (s != null && _sr.sprite != s) _sr.sprite = s;
    }

    public void OpenModal()
    {
        ResolveRefs();
        _isOpen = true;
        _feedback = "Chào bạn! Con Chiến Mã Nâu đứng ngay bên cạnh rất ngoan, cưỡi thử miễn phí hoặc mua đứt để phi nhanh khắp Kinh thành!";
        _feedbackTimer = 8f;
        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void CloseModal()
    {
        if (!_isOpen) return;
        _isOpen = false;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private void InitStyles()
    {
        if (_titleSt != null) return;
        _titleSt = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.44f) } };
        _subSt = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.74f, 0.78f, 0.86f) } };
        _nameSt = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.56f) } };
        _textSt = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.90f, 0.93f, 0.98f) } };
        _fbSt = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(1f, 0.92f, 0.62f) } };
        _btnSt = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _btnGoldSt = new GUIStyle(_btnSt)
        {
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f), background = _btnGoldBg },
            hover = { textColor = Color.black, background = _btnGoldHoverBg },
            active = { textColor = Color.black, background = _btnGoldHoverBg }
        };
    }

    private void OnGUI()
    {
        if (!_isOpen || linkedHorse == null) return;
        InitStyles();

        int prevDepth = GUI.depth;
        GUI.depth = -320;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        GUI.DrawTexture(new Rect(0, 0, vw, vh), _backdropTex);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        bool stackHorse = safe.width < 520f;
        Rect panel = ResponsiveGUI25D.FitModal(safe, 640f, stackHorse ? 470f : 390f, 12f);
        float pw = panel.width;
        float ph = panel.height;
        DrawBox(panel, _panelBg, _goldBorder, 2f);

        Rect hdr = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, 58f);
        GUI.DrawTexture(hdr, _headerBg);
        GUI.Label(new Rect(panel.x + 18f, panel.y + 8f, pw - 130f, 26f), "CHUỒNG NGỰA KINH THÀNH — " + npcDisplayName.ToUpper(), _titleSt);
        int gold = inventory != null ? inventory.FantasiaGold : 0;
        GUI.Label(new Rect(panel.x + 18f, panel.y + 34f, pw - 130f, 20f), $"Vàng Fantasia: {gold:N0} G", _subSt);

        if (GUI.Button(new Rect(panel.xMax - 110f, panel.y + 15f, 92f, 28f), "Đóng (ESC)", _btnSt))
        {
            CloseModal();
            ResponsiveGUI25D.End(prevMatrix);
            GUI.depth = prevDepth;
            return;
        }

        // Main card with horse preview & actions (stacks vertically on narrow screens!)
        Rect card = new Rect(panel.x + 16f, panel.y + 70f, pw - 32f, ph - 134f);
        DrawBox(card, _cardBg, _borderCol, 1.4f);

        bool innerStack = card.width < 460f;
        float pSz = innerStack ? 104f : Mathf.Min(152f, card.height - 28f);
        Rect pBox = innerStack
            ? new Rect(card.x + (card.width - pSz) * 0.5f, card.y + 10f, pSz, pSz)
            : new Rect(card.x + 14f, card.y + 14f, pSz, pSz);
        DrawBox(pBox, _headerBg, _goldBorder, 1.4f);
        Sprite horseSp = linkedHorse.GetPreviewSprite();
        if (horseSp != null)
        {
            Rect r = horseSp.rect;
            Rect uv = new Rect(r.x / horseSp.texture.width, r.y / horseSp.texture.height, r.width / horseSp.texture.width, r.height / horseSp.texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(pBox.x + 8f, pBox.y + 8f, pBox.width - 16f, pBox.height - 16f), horseSp.texture, uv);
        }

        float tx = innerStack ? (card.x + 14f) : (pBox.xMax + 16f);
        float tw = card.xMax - tx - 14f;
        float ty = innerStack ? (pBox.yMax + 8f) : (card.y + 14f);
        GUI.Label(new Rect(tx, ty, tw, 24f), "Chiến Mã Nâu Hoàng Gia", _nameSt);
        string status = linkedHorse.IsOwned ? $"Đã sở hữu  •  Huấn luyện Cấp {linkedHorse.UpgradeLevel}/{HorseRide25D.MaxUpgradeLevel}" : "Chưa sở hữu (Có thể cưỡi thử!)";
        GUI.Label(new Rect(tx, ty + 24f, tw, 22f), status, _subSt);
        GUI.Label(new Rect(tx, ty + 46f, tw, 44f),
            $"Tốc độ di chuyển: {linkedHorse.RideSpeed:0.0} (so với đi bộ 2.6)\nKhi cưỡi sẽ hiển thị đúng trang phục bạn đang mặc trên yên ngựa.", _textSt);

        float by = card.yMax - 50f;
        float bw = (tw - 8f) * 0.5f;
        if (!linkedHorse.IsOwned)
        {
            if (GUI.Button(new Rect(tx, by, bw, 40f), $"Mua ({HorseRide25D.PurchaseCostGold:N0} G)", _btnGoldSt))
            {
                if (linkedHorse.TryBuyHorse(inventory, out string msg) && hud != null) hud.ShowToast(msg);
                _feedback = msg; _feedbackTimer = 4f;
            }
            if (GUI.Button(new Rect(tx + bw + 8f, by, bw, 40f), "Cưỡi thử", _btnSt))
            {
                CloseModal();
                linkedHorse.StartMountFromMerchant();
                ResponsiveGUI25D.End(prevMatrix);
                GUI.depth = prevDepth;
                return;
            }
        }
        else
        {
            bool canUp = linkedHorse.UpgradeLevel < HorseRide25D.MaxUpgradeLevel;
            string upLbl = canUp ? $"Huấn luyện ({linkedHorse.NextUpgradeCost:N0} G)" : "Đã tối đa";
            bool prevEn = GUI.enabled;
            GUI.enabled = canUp;
            if (GUI.Button(new Rect(tx, by, bw, 40f), upLbl, _btnGoldSt))
            {
                if (linkedHorse.TryUpgradeTraining(inventory, out string msg) && hud != null) hud.ShowToast(msg);
                _feedback = msg; _feedbackTimer = 4f;
            }
            GUI.enabled = prevEn;

            if (GUI.Button(new Rect(tx + bw + 8f, by, bw, 40f), "Gọi ngựa tới đây", _btnSt))
            {
                Vector2 target = playerTransform != null ? new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y) : new Vector2(transform.localPosition.x, transform.localPosition.y);
                linkedHorse.SummonNear(target);
                _feedback = "Đã gọi Chiến Mã Nâu tới ngay bên cạnh bạn!";
                _feedbackTimer = 3f;
            }
        }

        // Bottom dialogue bar
        Rect ftr = new Rect(panel.x + 18f, panel.yMax - 56f, pw - 36f, 40f);
        DrawBox(ftr, _headerBg, _borderCol, 1.2f);
        GUI.Label(new Rect(ftr.x + 12f, ftr.y + 4f, ftr.width - 24f, ftr.height - 8f), _feedback ?? "", _fbSt);

        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            CloseModal();
            ev.Use();
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawBox(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private void UpdateDepthSort()
    {
        if (_sr != null) _sr.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c); t.Apply(); return t;
    }
    private static void DestroyTex(Texture2D t) { if (t != null) Destroy(t); }
}
