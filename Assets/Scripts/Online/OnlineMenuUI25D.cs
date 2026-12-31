using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Clean obsidian-and-gold IMGUI screens for Online Play:
///   - Main Menu Online modal: Host Room, Join Room, Free Loadout (Weapon + max 4 Skills + 1 Normal Attack)
///   - In-Match Loadout modal ([L]): swap weapon & 4 skills freely during PvP / Co-op
/// </summary>
public static class OnlineMenuUI25D
{
    private static int _tab; // 0 = Mở phòng, 1 = Vào phòng, 2 = Vũ khí & Skill
    private static string _playerName = "";
    private static string _roomName = "Đấu Trường Fantasia";
    private static string _joinIp = "127.0.0.1";
    private static string _portText = "7777";
    private static OnlineSessionManager25D.OnlineMode _selectedMode = OnlineSessionManager25D.OnlineMode.CoOp;
    private static OnlineSessionManager25D.PvpSubMode _selectedPvpSubMode = OnlineSessionManager25D.PvpSubMode.Duel1v1;
    private static GameSaveSystem25D.GameDifficulty _selectedDiff = GameSaveSystem25D.GameDifficulty.Easy;
    private static string _errorText = "";
    private static bool _initialized;

    private static Texture2D _texPanel, _texCard, _texCardSel, _texGold, _texCyan, _texRed, _texSlate, _texBtn, _texPrimary;
    private static GUIStyle _titleSt, _labelSt, _mutedSt, _btnSt, _primarySt, _inputSt, _cardTitleSt, _smallSt;
    private static readonly Dictionary<string, Texture2D> _iconCache = new Dictionary<string, Texture2D>();

    private static void EnsureInit()
    {
        if (!_initialized)
        {
            _initialized = true;
            _playerName = GameSaveSystem25D.HasCustomPlayerName ? GameSaveSystem25D.PlayerName : "";
            _selectedDiff = GameSaveSystem25D.CurrentDifficulty;
        }
        if (_texPanel != null) return;
        _texPanel = MakeTex(new Color(0.055f, 0.072f, 0.130f, 0.96f));
        _texCard = MakeTex(new Color(0.095f, 0.125f, 0.210f, 0.96f));
        _texCardSel = MakeTex(new Color(0.145f, 0.205f, 0.330f, 0.98f));
        _texGold = MakeTex(new Color(0.88f, 0.72f, 0.34f, 0.96f));
        _texCyan = MakeTex(new Color(0.32f, 0.84f, 0.98f, 0.96f));
        _texRed = MakeTex(new Color(0.92f, 0.32f, 0.32f, 0.96f));
        _texSlate = MakeTex(new Color(0.30f, 0.36f, 0.48f, 0.85f));
        _texBtn = MakeTex(new Color(0.16f, 0.21f, 0.32f, 0.96f));
        _texPrimary = MakeTex(new Color(0.16f, 0.50f, 0.34f, 0.98f));

        _titleSt = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(1f, 0.88f, 0.46f) } };
        _labelSt = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 0.95f, 0.99f) } };
        _cardTitleSt = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
        _mutedSt = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.74f, 0.81f, 0.92f) } };
        _smallSt = new GUIStyle(GUI.skin.label) { fontSize = 10, wordWrap = true, normal = { textColor = new Color(0.82f, 0.88f, 0.96f) } };
        _btnSt = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _texBtn } };
        _primarySt = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _texPrimary } };
        _inputSt = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(8, 8, 5, 5),
            normal = { textColor = new Color(1f, 0.94f, 0.72f), background = _texCard },
            focused = { textColor = Color.white, background = _texCardSel }
        };
    }

    public static void DrawFromTitleMenu(float vw, float vh, System.Action onClose, System.Action onEnteredMatch)
    {
        EnsureInit();
        OnlineSessionManager25D mgr = OnlineSessionManager25D.EnsureInstance();

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 760f, 540f, safe.width < 680f ? 8f : 18f);
        DrawBox(panel, _texPanel, _texGold, 2f);

        float pad = 20f;
        float cw = panel.width - pad * 2f;
        GUI.Label(new Rect(panel.x + pad, panel.y + 14f, cw - 92f, 30f), "✦ CHƠI ONLINE  (LAN / DIRECT IP)", _titleSt);
        if (GUI.Button(new Rect(panel.xMax - pad - 82f, panel.y + 15f, 82f, 28f), "Quay lại", _btnSt))
        {
            onClose?.Invoke();
            return;
        }
        GUI.DrawTexture(new Rect(panel.x + pad, panel.y + 50f, cw, 1.5f), _texGold);

        // Tabs
        string[] tabs = { "Mở phòng (Host)", "Vào phòng (Join)", $"Vũ khí & Skill ({mgr.SelectedSkillIds.Count}/4 + 1)" };
        float tGap = 8f;
        float tw = (cw - tGap * 2f) / 3f;
        float ty = panel.y + 60f;
        for (int i = 0; i < 3; i++)
        {
            bool sel = _tab == i;
            Rect tabRect = new Rect(panel.x + pad + i * (tw + tGap), ty, tw, 32f);
            DrawBox(tabRect, sel ? _texCardSel : _texCard, sel ? _texCyan : _texSlate, sel ? 1.8f : 1f);
            if (GUI.Button(tabRect, GUIContent.none, GUIStyle.none))
            {
                _tab = i;
                _errorText = "";
                GameAudioManager25D.PlayUiClick();
            }
            GUIStyle lbl = new GUIStyle(_cardTitleSt) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(tabRect, tabs[i], lbl);
        }

        Rect body = new Rect(panel.x + pad, ty + 42f, cw, panel.yMax - 18f - (ty + 42f));
        if (_tab == 0) DrawHostTab(body, mgr, onEnteredMatch);
        else if (_tab == 1) DrawJoinTab(body, mgr, onEnteredMatch);
        else DrawLoadoutContent(body, mgr);
    }

    public static void DrawInMatchLoadoutModal(float vw, float vh, OnlineSessionManager25D mgr, System.Action onClose)
    {
        EnsureInit();
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 740f, 490f, safe.width < 680f ? 8f : 18f);
        DrawBox(panel, _texPanel, _texGold, 2f);

        float pad = 20f;
        float cw = panel.width - pad * 2f;
        GUI.Label(new Rect(panel.x + pad, panel.y + 12f, cw - 90f, 28f), "⚔ TRANG BỊ & KỸ NĂNG ONLINE  (4 Skill + 1 Đánh thường)", _titleSt);
        if (GUI.Button(new Rect(panel.xMax - pad - 80f, panel.y + 13f, 80f, 28f), "Đóng [L]", _btnSt))
        {
            onClose?.Invoke();
            return;
        }
        GUI.DrawTexture(new Rect(panel.x + pad, panel.y + 46f, cw, 1.5f), _texGold);
        DrawLoadoutContent(new Rect(panel.x + pad, panel.y + 56f, cw, panel.height - 72f), mgr);
    }

    private static void DrawHostTab(Rect body, OnlineSessionManager25D mgr, System.Action onEnteredMatch)
    {
        float y = body.y + 4f;
        float colW = (body.width - 14f) * 0.5f;

        GUI.Label(new Rect(body.x, y, colW, 20f), "Tên hiển thị", _labelSt);
        GUI.Label(new Rect(body.x + colW + 14f, y, colW, 20f), "Tên phòng", _labelSt);
        y += 23f;
        _playerName = GUI.TextField(new Rect(body.x, y, colW, 32f), _playerName, GameSaveSystem25D.MaxPlayerNameLength, _inputSt);
        _roomName = GUI.TextField(new Rect(body.x + colW + 14f, y, colW, 32f), _roomName, 28, _inputSt);
        y += 42f;

        // Port & LAN IP
        string lanIp = OnlineSessionManager25D.GetLocalLanIPv4();
        GUI.Label(new Rect(body.x, y, colW, 20f), $"Cổng mạng (mặc định {OnlineSessionManager25D.DefaultPort})", _labelSt);
        GUI.Label(new Rect(body.x + colW + 14f, y, colW, 20f), "IP phòng của bạn (gửi cho bạn bè)", _labelSt);
        y += 23f;
        _portText = GUI.TextField(new Rect(body.x, y, 120f, 32f), _portText, 5, _inputSt);
        Rect ipBox = new Rect(body.x + colW + 14f, y, colW - 84f, 32f);
        DrawBox(ipBox, _texCard, _texCyan, 1.2f);
        GUI.Label(new Rect(ipBox.x + 8f, ipBox.y, ipBox.width - 12f, ipBox.height), $"{lanIp}:{ParsePort()}", _cardTitleSt);
        if (GUI.Button(new Rect(ipBox.xMax + 6f, y, 78f, 32f), "Copy IP", _btnSt))
        {
            GUIUtility.systemCopyBuffer = $"{lanIp}:{ParsePort()}";
            _errorText = $"Đã sao chép địa chỉ {lanIp}:{ParsePort()}!";
        }
        y += 44f;

        // Mode picker
        GUI.Label(new Rect(body.x, y, body.width, 20f), "Chọn chế độ Online", _labelSt);
        y += 23f;
        for (int mi = 0; mi < 2; mi++)
        {
            var m = (OnlineSessionManager25D.OnlineMode)mi;
            bool sel = _selectedMode == m;
            Rect r = new Rect(body.x + mi * (colW + 14f), y, colW, 66f);
            DrawBox(r, sel ? _texCardSel : _texCard, sel ? (mi == 0 ? _texCyan : _texRed) : _texSlate, sel ? 2f : 1f);
            GUI.Label(new Rect(r.x + 12f, r.y + 6f, r.width - 24f, 20f),
                mi == 0 ? (sel ? "● Co-op (Đánh Boss & Quái)" : "○ Co-op (Đánh Boss & Quái)") : (sel ? "● PvP (Đấu trường)" : "○ PvP (Đấu trường)"), _cardTitleSt);
            GUI.Label(new Rect(r.x + 12f, r.y + 26f, r.width - 24f, 36f),
                mi == 0 ? "Cùng nhau diệt đợt quái & Boss tăng dần độ khó." : "3 thể thức: 1v1, Team v Team, Battle Royale.", _mutedSt);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { _selectedMode = m; GameAudioManager25D.PlayUiClick(); }
        }
        y += 76f;

        if (_selectedMode == OnlineSessionManager25D.OnlineMode.CoOp)
        {
            // Difficulty picker
            GUI.Label(new Rect(body.x, y, body.width, 20f), "Độ khó quái & Boss (Co-op)", _labelSt);
            y += 24f;
            float dGap = 8f;
            float dW = (body.width - dGap * 3f) / 4f;
            for (int di = 0; di < 4; di++)
            {
                var d = (GameSaveSystem25D.GameDifficulty)di;
                bool sel = _selectedDiff == d;
                Rect dr = new Rect(body.x + di * (dW + dGap), y, dW, 34f);
                DrawBox(dr, sel ? _texCardSel : _texCard, sel ? _texGold : _texSlate, sel ? 1.8f : 1f);
                if (GUI.Button(dr, GUIContent.none, GUIStyle.none)) { _selectedDiff = d; GameAudioManager25D.PlayUiClick(); }
                GUIStyle dl = new GUIStyle(_cardTitleSt) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(dr, GameSaveSystem25D.GetDifficultyLabel(d), dl);
            }
            y += 44f;
        }
        else
        {
            // PvP Sub-Mode picker: 1v1 / Team v Team / Battle Royale
            GUI.Label(new Rect(body.x, y, body.width, 20f), "Chọn thể thức PvP", _labelSt);
            y += 24f;
            float pGap = 10f;
            float pW = (body.width - pGap * 2f) / 3f;
            string[] pTitles = { "⚔ 1v1", "🛡 Team v Team", "👑 Battle Royale" };
            string[] pDescs = { "Đấu tay đôi • Thắng 3 hiệp", "Đội Đỏ vs Xanh • 10 điểm", "Sinh tồn • Vòng bo thu hẹp" };
            for (int pi = 0; pi < 3; pi++)
            {
                var sm = (OnlineSessionManager25D.PvpSubMode)pi;
                bool sel = _selectedPvpSubMode == sm;
                Rect pr = new Rect(body.x + pi * (pW + pGap), y, pW, 48f);
                DrawBox(pr, sel ? _texCardSel : _texCard, sel ? _texRed : _texSlate, sel ? 2f : 1f);
                if (GUI.Button(pr, GUIContent.none, GUIStyle.none)) { _selectedPvpSubMode = sm; GameAudioManager25D.PlayUiClick(); }
                GUIStyle pt = new GUIStyle(_cardTitleSt) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
                GUIStyle pd = new GUIStyle(_smallSt) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(pr.x + 4f, pr.y + 6f, pr.width - 8f, 18f), pTitles[pi], pt);
                GUI.Label(new Rect(pr.x + 4f, pr.y + 24f, pr.width - 8f, 18f), pDescs[pi], pd);
            }
            y += 56f;
        }

        string modeInfo = _selectedMode == OnlineSessionManager25D.OnlineMode.CoOp
            ? $"Co-op ({GameSaveSystem25D.GetDifficultyLabel(_selectedDiff)})"
            : $"PvP • {OnlineSessionManager25D.GetPvpSubModeLabel(_selectedPvpSubMode)}";
        string summary = $"{modeInfo}  •  {OnlineSessionManager25D.GetWeaponOption(mgr.SelectedWeaponId).displayName}  •  {mgr.SelectedSkillIds.Count}/4 skill + 1 Đánh thường";
        GUI.Label(new Rect(body.x, y, body.width, 20f), summary, _mutedSt);
        if (!string.IsNullOrEmpty(_errorText))
            GUI.Label(new Rect(body.x, y + 20f, body.width, 20f), _errorText, _labelSt);

        float bw = 220f;
        if (GUI.Button(new Rect(body.xMax - bw, body.yMax - 42f, bw, 38f), "✦ Tạo phòng chờ", _primarySt))
        {
            if (mgr.HostRoom(_roomName, _selectedMode, _selectedPvpSubMode, _selectedDiff, ParsePort(), _playerName, out string err))
            {
                _errorText = "";
                onEnteredMatch?.Invoke();
            }
            else _errorText = err;
        }
    }

    private static void DrawJoinTab(Rect body, OnlineSessionManager25D mgr, System.Action onEnteredMatch)
    {
        float y = body.y + 10f;
        GUI.Label(new Rect(body.x, y, body.width, 20f), "Tên hiển thị", _labelSt);
        y += 24f;
        _playerName = GUI.TextField(new Rect(body.x, y, body.width * 0.58f, 34f), _playerName, GameSaveSystem25D.MaxPlayerNameLength, _inputSt);
        y += 48f;

        GUI.Label(new Rect(body.x, y, body.width * 0.65f, 20f), "Địa chỉ IP chủ phòng (vd: 127.0.0.1 hoặc 192.168.1.10)", _labelSt);
        GUI.Label(new Rect(body.x + body.width * 0.68f, y, body.width * 0.30f, 20f), "Cổng", _labelSt);
        y += 24f;
        _joinIp = GUI.TextField(new Rect(body.x, y, body.width * 0.65f, 34f), _joinIp, 48, _inputSt);
        _portText = GUI.TextField(new Rect(body.x + body.width * 0.68f, y, body.width * 0.30f, 34f), _portText, 5, _inputSt);
        y += 50f;

        GUI.Label(new Rect(body.x, y, body.width, 40f),
            "Gợi ý: Nếu chơi thử 2 cửa sổ trên cùng một máy, để nguyên IP 127.0.0.1.\nNếu chơi cùng bạn bè qua Wi-Fi/LAN, nhập IP hiển thị ở tab \"Mở phòng (Host)\" của máy chủ.", _mutedSt);
        y += 48f;

        string summary = $"Loadout: {OnlineSessionManager25D.GetWeaponOption(mgr.SelectedWeaponId).displayName}  •  {mgr.SelectedSkillIds.Count}/4 skill + 1 Đánh thường";
        GUI.Label(new Rect(body.x, y, body.width, 22f), summary, _mutedSt);
        y += 28f;

        string status = mgr.IsConnecting ? mgr.StatusMessage : (!string.IsNullOrEmpty(_errorText) ? _errorText : mgr.StatusMessage);
        if (!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(body.x, y, body.width, 32f), status, _labelSt);

        bool prevEn = GUI.enabled;
        GUI.enabled = !mgr.IsConnecting;
        float bw = 230f;
        if (GUI.Button(new Rect(body.xMax - bw, body.yMax - 42f, bw, 38f), mgr.IsConnecting ? "Đang kết nối..." : "✦ Vào phòng chờ", _primarySt))
        {
            _errorText = "";
            string targetIp = _joinIp;
            int targetPort = ParsePort();
            // Support pasted "IP:PORT" directly!
            int colon = targetIp.IndexOf(':');
            if (colon > 0)
            {
                if (int.TryParse(targetIp.Substring(colon + 1).Trim(), out int parsedP)) targetPort = parsedP;
                targetIp = targetIp.Substring(0, colon).Trim();
                _joinIp = targetIp;
                _portText = targetPort.ToString();
            }
            mgr.JoinRoom(targetIp, targetPort, _playerName, (ok, msg) =>
            {
                if (ok) onEnteredMatch?.Invoke();
                else _errorText = msg;
            });
        }
        GUI.enabled = prevEn;
    }

    private static void DrawLoadoutContent(Rect body, OnlineSessionManager25D mgr)
    {
        float y = body.y;
        GUI.Label(new Rect(body.x, y, body.width, 20f), "1. Chọn vũ khí tự do (dùng miễn phí trong chế độ Online)", _labelSt);
        y += 24f;

        float wGap = 8f;
        float wCardW = (body.width - wGap * 3f) / 4f;
        float wCardH = 78f;
        for (int i = 0; i < OnlineSessionManager25D.AvailableWeapons.Length; i++)
        {
            var wp = OnlineSessionManager25D.AvailableWeapons[i];
            bool sel = mgr.SelectedWeaponId == wp.id;
            Rect r = new Rect(body.x + i * (wCardW + wGap), y, wCardW, wCardH);
            DrawBox(r, sel ? _texCardSel : _texCard, sel ? _texGold : _texSlate, sel ? 2f : 1f);
            Texture2D icon = LoadIcon(wp.iconPath) ?? PlayerInventoryStatus25D.ResolveItemIconFallback(wp.id);
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 8f, r.y + 10f, 38f, 38f), icon, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(r.x + 50f, r.y + 8f, r.width - 56f, 20f), wp.displayName, _smallSt);
            GUI.Label(new Rect(r.x + 50f, r.y + 28f, r.width - 56f, 18f), $"+{wp.attackBonus} ATK", _mutedSt);
            GUI.Label(new Rect(r.x + 8f, r.yMax - 22f, r.width - 16f, 18f), sel ? "● Đang trang bị" : $"Tầm {wp.range:F2}m • +{wp.critBonus}% Crit", _smallSt);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                mgr.SetSelectedWeapon(wp.id);
                GameAudioManager25D.PlayUiClick();
            }
        }
        y += wCardH + 14f;

        GUI.Label(new Rect(body.x, y, body.width, 20f), $"2. Chọn kỹ năng mang theo (tối đa {OnlineSessionManager25D.MaxSelectedSkills} skill + 1 Đánh thường) — Đã chọn: {mgr.SelectedSkillIds.Count}/{OnlineSessionManager25D.MaxSelectedSkills}", _labelSt);
        y += 24f;

        float sGap = 8f;
        int cols = 3;
        float sCardW = (body.width - sGap * (cols - 1)) / cols;
        float sCardH = 74f;
        for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length; i++)
        {
            var sd = PlayerSkillSystem25D.SkillDefs[i];
            int slot = mgr.GetOnlineSkillSlot(sd.id);
            bool sel = slot >= 0;
            int col = i % cols, row = i / cols;
            Rect r = new Rect(body.x + col * (sCardW + sGap), y + row * (sCardH + sGap), sCardW, sCardH);
            DrawBox(r, sel ? _texCardSel : _texCard, sel ? _texCyan : _texSlate, sel ? 2f : 1f);
            Texture2D icon = LoadIcon(sd.iconResourcePath);
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 8f, r.y + 8f, 36f, 36f), icon, ScaleMode.ScaleToFit, true);
            string slotTag = sel ? $"[{slot + 1}] " : "";
            GUI.Label(new Rect(r.x + 48f, r.y + 6f, r.width - 54f, 18f), $"{slotTag}{sd.name}", _cardTitleSt);
            GUI.Label(new Rect(r.x + 48f, r.y + 24f, r.width - 54f, 16f), $"{sd.mpCost} MP  •  {sd.cooldown:F1}s", _smallSt);
            GUI.Label(new Rect(r.x + 8f, r.y + 44f, r.width - 16f, 26f), sd.shortDesc, _smallSt);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                mgr.ToggleSelectedSkill(sd.id);
                GameAudioManager25D.PlayUiClick();
            }
        }
        y += 2 * (sCardH + sGap) + 8f;

        // Fixed preview strip: 4 skill slots + 1 normal attack
        Rect strip = new Rect(body.x, Mathf.Min(y, body.yMax - 48f), body.width, 44f);
        DrawBox(strip, _texCard, _texGold, 1.2f);
        string normalName = OnlineSessionManager25D.GetWeaponOption(mgr.SelectedWeaponId).displayName;
        string s0 = mgr.SelectedSkillIds.Count > 0 ? FindSkillName(mgr.SelectedSkillIds[0]) : "—";
        string s1 = mgr.SelectedSkillIds.Count > 1 ? FindSkillName(mgr.SelectedSkillIds[1]) : "—";
        string s2 = mgr.SelectedSkillIds.Count > 2 ? FindSkillName(mgr.SelectedSkillIds[2]) : "—";
        string s3 = mgr.SelectedSkillIds.Count > 3 ? FindSkillName(mgr.SelectedSkillIds[3]) : "—";
        GUIStyle stripSt = new GUIStyle(_cardTitleSt) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
        GUI.Label(strip, $"[J/Space] {normalName}    |    [1] {s0}    [2] {s1}    [3] {s2}    [4] {s3}", stripSt);
    }

    private static string FindSkillName(string id)
    {
        for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length; i++)
            if (PlayerSkillSystem25D.SkillDefs[i].id == id) return PlayerSkillSystem25D.SkillDefs[i].name;
        return id;
    }

    private static int ParsePort()
    {
        return int.TryParse(_portText, out int p) ? Mathf.Clamp(p, 1024, 65535) : OnlineSessionManager25D.DefaultPort;
    }

    private static Texture2D LoadIcon(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (_iconCache.TryGetValue(path, out Texture2D t)) return t;
        t = Resources.Load<Texture2D>(path);
        _iconCache[path] = t;
        return t;
    }

    private static void DrawBox(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}
