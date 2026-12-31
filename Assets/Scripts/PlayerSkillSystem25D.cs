using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Full RPG active Skill System auto-attached to the player by PlayerInventoryStatus25D:
/// - 6 active skills castable with keys [1]..[6] or clickable bottom-center skill bar.
/// - Skill Points (SP) earned on level-up; unlock or upgrade skills up to Lv.5 (or unlock with G).
/// - Procedural expanding ring / flame / aura VFX rendered cleanly inside the active map plane.
/// - Hits WolfEnemy25D, ArenaGladiatorDuelist25D, ArenaLeaderRebeccaNPC25D, and CompanionNPC25D duels.
/// </summary>
[DisallowMultipleComponent]
public class PlayerSkillSystem25D : MonoBehaviour
{
    public const int MaxSkillLevel = 5;
    public const int SkillPointsPerLevel = 2;

    [Serializable]
    public class SkillStateRecord
    {
        public string id;
        public int level;
    }

    [Serializable]
    public class SkillSaveData
    {
        public int skillPoints;
        public bool hasVisitedFantasia;
        public List<SkillStateRecord> skills = new List<SkillStateRecord>();
    }

    public struct SkillDef
    {
        public string id;
        public string name;
        public string shortDesc;
        public string iconResourcePath;
        public int hotkeyNum;       // 1..6
        public int mpCost;
        public float cooldown;
        public bool starterUnlocked;
        public int unlockLevel;
        public int unlockGoldCost;
        public Color accentColor;
    }

    public static readonly SkillDef[] SkillDefs =
    {
        new SkillDef
        {
            id = "whirlwind", name = "Trảm Phong",
            shortDesc = "Xoay kiếm 360° chém mọi kẻ địch xung quanh (bán kính 2.6m), đẩy lùi.",
            iconResourcePath = "Skills/skill_whirlwind_Icon",
            hotkeyNum = 1, mpCost = 14, cooldown = 4.5f,
            starterUnlocked = true, unlockLevel = 1, unlockGoldCost = 0,
            accentColor = new Color(0.38f, 0.90f, 1f, 1f)
        },
        new SkillDef
        {
            id = "aegis_guard", name = "Khiên Thánh",
            shortDesc = "Dựng khiên vàng 5s: giảm sát thương nhận vào & tăng mạnh tỷ lệ Đỡ đòn.",
            iconResourcePath = "Skills/skill_aegis_Icon",
            hotkeyNum = 2, mpCost = 16, cooldown = 9.0f,
            starterUnlocked = true, unlockLevel = 1, unlockGoldCost = 0,
            accentColor = new Color(1f, 0.84f, 0.34f, 1f)
        },
        new SkillDef
        {
            id = "dash_strike", name = "Lướt Chém",
            shortDesc = "Lướt nhanh theo hướng mặt (miễn sát thương thoáng chốc), chém kẻ địch trên đường.",
            iconResourcePath = "Skills/skill_dash_Icon",
            hotkeyNum = 3, mpCost = 12, cooldown = 5.0f,
            starterUnlocked = true, unlockLevel = 1, unlockGoldCost = 0,
            accentColor = new Color(0.45f, 0.96f, 0.84f, 1f)
        },
        new SkillDef
        {
            id = "war_cry", name = "Chiến Hống",
            shortDesc = "Gầm vang tăng ATK và tốc chạy trong 8s.",
            iconResourcePath = "Skills/skill_warcry_Icon",
            hotkeyNum = 4, mpCost = 18, cooldown = 14.0f,
            starterUnlocked = false, unlockLevel = 2, unlockGoldCost = 120,
            accentColor = new Color(1f, 0.56f, 0.34f, 1f)
        },
        new SkillDef
        {
            id = "vital_surge", name = "Hồi Xuân Quyết",
            shortDesc = "Hồi phục HP & Thể lực tức thì bằng luồng linh khí xanh.",
            iconResourcePath = "Skills/skill_heal_Icon",
            hotkeyNum = 5, mpCost = 22, cooldown = 16.0f,
            starterUnlocked = false, unlockLevel = 3, unlockGoldCost = 180,
            accentColor = new Color(0.48f, 0.96f, 0.62f, 1f)
        },
        new SkillDef
        {
            id = "dragon_cleave", name = "Hỏa Long Trảm",
            shortDesc = "Tuyệt kỹ chém sóng lửa rồng rộng 3.4m, gây sát thương cực lớn.",
            iconResourcePath = "Skills/skill_dragon_cleave_Icon",
            hotkeyNum = 6, mpCost = 32, cooldown = 18.0f,
            starterUnlocked = false, unlockLevel = 5, unlockGoldCost = 350,
            accentColor = new Color(1f, 0.42f, 0.24f, 1f)
        }
    };

    private PlayerInventoryStatus25D _inventory;
    private PlayerSpriteAnimator25D _animator;
    private PlayerMover25D _mover;
    private GameHUD25D _hud;
    private ZoneTransitionManager25D _zoneManager;
    private GameSaveSystem25D _saveSystem;
    private bool _subscribedZone;
    private bool _hasVisitedFantasia;

    private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();
    private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();
    private readonly Dictionary<string, Texture2D> _icons = new Dictionary<string, Texture2D>();

    private int _skillPoints = 1;
    private float _aegisTimer;
    private int _aegisLevel = 1;
    private float _warCryTimer;
    private int _warCryLevel = 1;
    private float _invulnTimer;

    private Rect _skillBarBounds;
    private float _lastGuiScale = 1f;
    private readonly List<int> _visibleSkillIndices = new List<int>(6);
    private Texture2D _barBg;
    private Texture2D _slotBg;
    private Texture2D _borderCol;
    private Texture2D _goldBorder;
    private Texture2D _cyanBorder;
    private Texture2D _cdOverlay;
    private Texture2D _keyBg;
    private GUIStyle _keyStyle;
    private GUIStyle _cdStyle;
    private GUIStyle _lvStyle;
    private GUIStyle _tipStyle;

    // Rich procedural VFX sprites (ring, crescent slash, star spark, magic rune, light pillar)
    private Texture2D _ringTex, _slashTex, _sparkTex, _runeTex, _pillarTex;
    private Sprite _ringSprite, _slashSprite, _sparkSprite, _runeSprite, _pillarSprite;
    private SpriteRenderer _activeAuraSr;
    private SpriteRenderer _activeGroundRuneSr;
    private float _auraEmberTimer;

    private class BurstFx
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float age;
        public float delay;
        public float life;
        public Vector2 basePos;
        public Vector2 velocity;
        public float drag;
        public float gravityY;
        public Vector2 startScale;
        public Vector2 endScale;
        public float startRot;
        public float rotSpeed;
        public Color colorStart;
        public Color colorEnd;
        public float fadeInFrac;
        public bool followPlayer;
        public Vector2 followOffset;
        public int sortOffset;
    }
    private readonly List<BurstFx> _bursts = new List<BurstFx>();

    public int SkillPoints => _skillPoints;
    public bool HasVisitedFantasia
    {
        get
        {
            if (_hasVisitedFantasia) return true;
            if (_zoneManager != null && _zoneManager.IsInFantasia)
            {
                _hasVisitedFantasia = true;
                return true;
            }
            if (_saveSystem != null && _saveSystem.HasVisitedFantasia)
            {
                _hasVisitedFantasia = true;
                return true;
            }
            return false;
        }
    }
    public bool IsAegisActive => _aegisTimer > 0f;
    public bool IsWarCryActive => _warCryTimer > 0f;
    public float AegisRemaining => Mathf.Max(0f, _aegisTimer);
    public float WarCryRemaining => Mathf.Max(0f, _warCryTimer);
    public float ActiveSpeedMultiplier => _warCryTimer > 0f ? 1.15f + (_warCryLevel - 1) * 0.03f : 1f;

    private void Awake()
    {
        _inventory = GetComponent<PlayerInventoryStatus25D>();
        _animator = GetComponent<PlayerSpriteAnimator25D>();
        _mover = GetComponent<PlayerMover25D>();
        _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        EnsureExternalReferences();

        InitDefaults();
        LoadIcons();

        if (_inventory != null)
        {
            _inventory.OnLevelUp += HandleLevelUp;
        }

        _barBg = MakeTex(new Color(0.06f, 0.08f, 0.13f, 0.88f));
        _slotBg = MakeTex(new Color(0.12f, 0.15f, 0.22f, 0.96f));
        _borderCol = MakeTex(new Color(0.30f, 0.35f, 0.45f, 1f));
        _goldBorder = MakeTex(new Color(0.95f, 0.76f, 0.34f, 1f));
        _cyanBorder = MakeTex(new Color(0.42f, 0.88f, 1f, 1f));
        _cdOverlay = MakeTex(new Color(0.02f, 0.03f, 0.07f, 0.72f));
        _keyBg = MakeTex(new Color(0.08f, 0.10f, 0.16f, 0.94f));

        BuildVfxSprites();
        EnsureAuraRenderer();
    }

    private void OnDestroy()
    {
        if (_inventory != null) _inventory.OnLevelUp -= HandleLevelUp;
        if (_subscribedZone && _zoneManager != null) _zoneManager.OnZoneEntered -= HandleZoneEntered;
        _subscribedZone = false;
        DestroyTex(_barBg); DestroyTex(_slotBg); DestroyTex(_borderCol);
        DestroyTex(_goldBorder); DestroyTex(_cyanBorder); DestroyTex(_cdOverlay);
        DestroyTex(_keyBg);
        DestroySpriteAndTex(ref _ringSprite, ref _ringTex);
        DestroySpriteAndTex(ref _slashSprite, ref _slashTex);
        DestroySpriteAndTex(ref _sparkSprite, ref _sparkTex);
        DestroySpriteAndTex(ref _runeSprite, ref _runeTex);
        DestroySpriteAndTex(ref _pillarSprite, ref _pillarTex);
        for (int i = 0; i < _bursts.Count; i++)
        {
            if (_bursts[i].go != null) Destroy(_bursts[i].go);
        }
        _bursts.Clear();
    }

    private void InitDefaults()
    {
        _levels.Clear();
        _cooldowns.Clear();
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            SkillDef d = SkillDefs[i];
            _levels[d.id] = d.starterUnlocked ? 1 : 0;
            _cooldowns[d.id] = 0f;
        }
        _skillPoints = 1;
    }

    private void LoadIcons()
    {
        _icons.Clear();
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            Texture2D tex = Resources.Load<Texture2D>(SkillDefs[i].iconResourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                _icons[SkillDefs[i].id] = tex;
            }
        }
    }

    public Texture2D GetIcon(string id)
    {
        _icons.TryGetValue(id, out Texture2D tex);
        return tex;
    }

    public int GetSkillLevel(string id)
    {
        return _levels.TryGetValue(id, out int lv) ? lv : 0;
    }

    public float GetCooldownRemaining(string id)
    {
        return _cooldowns.TryGetValue(id, out float cd) ? Mathf.Max(0f, cd) : 0f;
    }

    public string GetScaledEffectLabel(SkillDef d, int lv)
    {
        int effLv = Mathf.Max(1, lv);
        switch (d.id)
        {
            case "whirlwind": return $"{180 + (effLv - 1) * 25}% ATK (AoE)";
            case "aegis_guard": return $"-{Mathf.Min(80, 55 + (effLv - 1) * 6)}% sát thương, +{Mathf.Min(70, 50 + (effLv - 1) * 5)}% Đỡ";
            case "dash_strike": return $"{160 + (effLv - 1) * 20}% ATK (Lướt)";
            case "war_cry": return $"+{35 + (effLv - 1) * 8}% ATK, +{15 + (effLv - 1) * 3}% Tốc";
            case "vital_surge": return $"Hồi {35 + (effLv - 1) * 7}% HP & {25 + (effLv - 1) * 5} TL";
            case "dragon_cleave": return $"{300 + (effLv - 1) * 40}% ATK (Lửa)";
            default: return "";
        }
    }

    private void HandleLevelUp(int newLevel)
    {
        _skillPoints += SkillPointsPerLevel;
        string unlockNote = "";
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            SkillDef d = SkillDefs[i];
            if (!d.starterUnlocked && newLevel == d.unlockLevel && GetSkillLevel(d.id) == 0)
            {
                unlockNote = $" • Mở khóa [{d.name}]!";
                break;
            }
        }
        if (_hud != null)
        {
            _hud.ShowToast($"Lên Lv.{newLevel}! +{PlayerInventoryStatus25D.StatPointsPerLevel} Điểm cộng • +{SkillPointsPerLevel} SP{unlockNote}", 3.8f);
        }
    }

    public bool TryUnlockOrUpgrade(string skillId, bool useGoldIfLocked, out string feedback)
    {
        SkillDef def = default;
        bool found = false;
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            if (SkillDefs[i].id == skillId) { def = SkillDefs[i]; found = true; break; }
        }
        if (!found) { feedback = "Không tìm thấy kỹ năng."; return false; }

        int curLv = GetSkillLevel(skillId);
        if (curLv >= MaxSkillLevel)
        {
            feedback = $"{def.name} đã đạt cấp tối đa (Lv.{MaxSkillLevel})!";
            return false;
        }

        if (curLv == 0 && useGoldIfLocked && def.unlockGoldCost > 0)
        {
            if (_inventory == null || !_inventory.SpendGold(def.unlockGoldCost))
            {
                feedback = $"Không đủ {def.unlockGoldCost:N0} G để mở khóa {def.name}!";
                GameAudioManager25D.PlayUiError();
                return false;
            }
            _levels[skillId] = 1;
            feedback = $"Đã mở khóa [{def.hotkeyNum}] {def.name} (-{def.unlockGoldCost:N0} G)!";
            GameAudioManager25D.PlayQuestProgress();
            return true;
        }

        if (_skillPoints <= 0)
        {
            feedback = $"Không đủ Điểm Kỹ Năng (SP)! Lên cấp để nhận thêm +{SkillPointsPerLevel} SP.";
            GameAudioManager25D.PlayUiError();
            return false;
        }
        _skillPoints--;
        _levels[skillId] = curLv + 1;
        feedback = curLv == 0
            ? $"Đã mở khóa [{def.hotkeyNum}] {def.name} (Lv.1)!"
            : $"Đã nâng cấp [{def.hotkeyNum}] {def.name} lên Lv.{curLv + 1}!";
        GameAudioManager25D.PlayQuestProgress();
        return true;
    }

    public bool IsScreenPointOverSkillBar(Vector2 screenPos)
    {
        if (_lastGuiScale <= 0.001f || GameTitleMenu25D.IsOverlayOpen) return false;
        if (_hud != null && (_hud.IsAnyPanelOpen || _hud.IsHiddenForTitle)) return false;
        Vector2 vp = new Vector2(screenPos.x / _lastGuiScale, (Screen.height - screenPos.y) / _lastGuiScale);
        return _skillBarBounds.Contains(vp);
    }

    private void EnsureExternalReferences()
    {
        if (_zoneManager == null) _zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (_saveSystem == null) _saveSystem = FindAnyObjectByType<GameSaveSystem25D>(FindObjectsInactive.Include);
        if (!_subscribedZone && _zoneManager != null)
        {
            _zoneManager.OnZoneEntered += HandleZoneEntered;
            _subscribedZone = true;
        }
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        if (!ZoneTransitionManager25D.IsFantasiaZone(zone)) return;
        if (_hasVisitedFantasia) return;
        _hasVisitedFantasia = true;
        if (!GameTitleMenu25D.IsOverlayOpen && _hud != null && (_saveSystem == null || !_saveSystem.IsSuppressingAutoSave))
        {
            _hud.ShowToast("✨ Linh khí Fantasia đánh thức! Đã mở khóa kỹ năng [1]–[6]!", 4.0f);
        }
    }

    private void Update()
    {
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        EnsureExternalReferences();
        if (!_hasVisitedFantasia && _zoneManager != null && _zoneManager.IsInFantasia)
        {
            HandleZoneEntered(_zoneManager.CurrentZone);
        }

        // Tick cooldowns & buffs even while menu isn't blocking gameplay
        if (!GameTitleMenu25D.IsOverlayOpen)
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < SkillDefs.Length; i++)
            {
                string id = SkillDefs[i].id;
                if (_cooldowns.TryGetValue(id, out float c) && c > 0f)
                    _cooldowns[id] = Mathf.Max(0f, c - dt);
            }
            if (_aegisTimer > 0f) _aegisTimer = Mathf.Max(0f, _aegisTimer - dt);
            if (_warCryTimer > 0f) _warCryTimer = Mathf.Max(0f, _warCryTimer - dt);
            if (_invulnTimer > 0f) _invulnTimer = Mathf.Max(0f, _invulnTimer - dt);
        }

        SyncBuffsToInventory();
        UpdateAuraVisual();
        UpdateBurstFx();

        if (GameTitleMenu25D.IsOverlayOpen || (_hud != null && (_hud.IsAnyPanelOpen || _hud.IsHiddenForTitle)))
            return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (OnlineSessionManager25D.IsInActiveMatch && OnlineSessionManager25D.Instance != null)
        {
            var sel = OnlineSessionManager25D.Instance.SelectedSkillIds;
            if (kb.digit1Key.wasPressedThisFrame && sel.Count > 0) CastOnlineSkillById(sel[0]);
            else if (kb.digit2Key.wasPressedThisFrame && sel.Count > 1) CastOnlineSkillById(sel[1]);
            else if (kb.digit3Key.wasPressedThisFrame && sel.Count > 2) CastOnlineSkillById(sel[2]);
            else if (kb.digit4Key.wasPressedThisFrame && sel.Count > 3) CastOnlineSkillById(sel[3]);
            return;
        }

        if (kb.digit1Key.wasPressedThisFrame) CastSkillByIndex(0);
        else if (kb.digit2Key.wasPressedThisFrame) CastSkillByIndex(1);
        else if (kb.digit3Key.wasPressedThisFrame) CastSkillByIndex(2);
        else if (kb.digit4Key.wasPressedThisFrame) CastSkillByIndex(3);
        else if (kb.digit5Key.wasPressedThisFrame) CastSkillByIndex(4);
        else if (kb.digit6Key.wasPressedThisFrame) CastSkillByIndex(5);
    }

    private void SyncBuffsToInventory()
    {
        if (_inventory == null) return;
        float dmgRed = _aegisTimer > 0f ? Mathf.Min(0.80f, 0.55f + (_aegisLevel - 1) * 0.06f) : 0f;
        float blkAdd = _aegisTimer > 0f ? Mathf.Min(70f, 50f + (_aegisLevel - 1) * 5f) : 0f;
        float atkMult = _warCryTimer > 0f ? 1.35f + (_warCryLevel - 1) * 0.08f : 1f;
        _inventory.SetSkillBuffs(dmgRed, blkAdd, atkMult, _invulnTimer > 0f);
    }

    public bool CastOnlineSkillById(string skillId)
    {
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            if (SkillDefs[i].id == skillId) return CastSkillByIndex(i);
        }
        return false;
    }

    public bool CastSkillByIndex(int idx)
    {
        if (idx < 0 || idx >= SkillDefs.Length) return false;
        EnsureExternalReferences();
        bool isOnline = OnlineSessionManager25D.IsInActiveMatch;
        if (!isOnline && !HasVisitedFantasia)
        {
            if (_hud != null) _hud.ShowToast("Hãy đến vùng đất Fantasia ít nhất 1 lần để đánh thức kỹ năng!", 3.2f);
            return false;
        }
        SkillDef d = SkillDefs[idx];
        if (_inventory == null || _inventory.IsDead)
        {
            if (_hud != null) _hud.ShowToast("Không thể dùng kỹ năng lúc này.");
            return false;
        }
        int lv = isOnline ? MaxSkillLevel : GetSkillLevel(d.id);
        if (lv <= 0)
        {
            if (_hud != null) _hud.ShowToast($"[{d.name}] chưa mở khóa! Mở [I → Kỹ năng] để học.");
            return false;
        }
        float cd = GetCooldownRemaining(d.id);
        if (cd > 0f)
        {
            if (_hud != null) _hud.ShowToast($"[{d.name}] đang hồi chiêu ({cd:F1}s)!");
            GameAudioManager25D.PlayUiError();
            return false;
        }
        if (!_inventory.SpendMp(d.mpCost))
        {
            if (_hud != null) _hud.ShowToast($"Không đủ MP! Cần {d.mpCost} MP (hiện có {_inventory.Mp}/{_inventory.MaxMp}).");
            GameAudioManager25D.PlayUiError();
            return false;
        }

        _cooldowns[d.id] = d.cooldown;
        bool isOffensiveSkill = d.id == "whirlwind" || d.id == "dash_strike" || d.id == "dragon_cleave";
        if (TargetLockSystem25D.Instance != null)
        {
            TargetLockSystem25D.Instance.EnsureTargetForAttackOrSkill(startFocus: isOffensiveSkill, faceTarget: isOffensiveSkill);
        }
        ExecuteSkill(d, lv);
        return true;
    }

    private void ExecuteSkill(SkillDef d, int lv)
    {
        GameAudioManager25D.PlaySkill(d.id);
        Vector2 playerPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        int atk = _inventory.TotalAttack;

        switch (d.id)
        {
            case "whirlwind":
            {
                float mult = 1.80f + (lv - 1) * 0.25f;
                int hits = DealAreaDamage(playerPos, 2.6f, Mathf.RoundToInt(atk * mult), d.name, 0.45f, out bool anyCrit, d.accentColor);
                PlayWhirlwindVfx(playerPos);
                if (_animator != null) _animator.PlayMelee();
                if (_hud != null)
                {
                    _hud.ShowToast(hits > 0
                        ? $"{d.name}! Trúng {hits} mục tiêu{(anyCrit ? " (Chí mạng!)" : "")}"
                        : $"{d.name}!");
                }
                break;
            }
            case "aegis_guard":
            {
                _aegisLevel = lv;
                _aegisTimer = 5.0f + (lv - 1) * 0.6f;
                _invulnTimer = Mathf.Max(_invulnTimer, 0.35f);
                PlayAegisVfx(playerPos);
                if (_hud != null) _hud.ShowToast($"{d.name}! Khiên vàng hộ thể trong {_aegisTimer:F1}s!");
                break;
            }
            case "dash_strike":
            {
                Vector2 dir = GetFacingVector();
                float dashDist = 2.15f;
                if (TargetLockSystem25D.Instance != null &&
                    TargetLockSystem25D.Instance.TryGetLockedVector(out Vector2 toTarget, out float targetDist))
                {
                    dir = toTarget.normalized;
                    dashDist = Mathf.Clamp(targetDist - 0.55f, 0.45f, 2.15f);
                }
                Vector2 dest = playerPos + dir * dashDist;
                Vector2 mid = playerPos + dir * (dashDist * 0.52f);
                float mult = 1.60f + (lv - 1) * 0.20f;
                _invulnTimer = Mathf.Max(_invulnTimer, 0.45f);
                transform.localPosition = new Vector3(dest.x, dest.y, 0f);
                if (_mover != null) _mover.UpdatePlaneDepthSort();
                int hits = DealAreaDamage(mid, 1.85f, Mathf.RoundToInt(atk * mult), d.name, 0.38f, out bool anyCrit, d.accentColor);
                PlayDashStrikeVfx(playerPos, dest, dir);
                if (_animator != null) _animator.PlayMelee();
                if (_hud != null) _hud.ShowToast(hits > 0 ? $"{d.name}! Trúng {hits} mục tiêu{(anyCrit ? " (Chí mạng!)" : "")}" : $"{d.name}!");
                break;
            }
            case "war_cry":
            {
                _warCryLevel = lv;
                _warCryTimer = 8.0f + (lv - 1) * 1.0f;
                PlayWarCryVfx(playerPos);
                if (_hud != null) _hud.ShowToast($"{d.name}! +{35 + (lv - 1) * 8}% ATK & tăng tốc trong {_warCryTimer:F0}s!");
                break;
            }
            case "vital_surge":
            {
                int healAmt = Mathf.RoundToInt(_inventory.MaxHp * (0.35f + (lv - 1) * 0.07f));
                int stamAmt = 25 + (lv - 1) * 5;
                _inventory.RestoreVitals(healAmt, stamAmt, 0);
                PlayVitalSurgeVfx(playerPos);
                if (_hud != null) _hud.ShowToast($"{d.name}! +{healAmt} HP  •  +{stamAmt} TL!");
                break;
            }
            case "dragon_cleave":
            {
                float mult = 3.00f + (lv - 1) * 0.40f;
                int hits = DealAreaDamage(playerPos, 3.4f, Mathf.RoundToInt(atk * mult), d.name, 0.65f, out bool anyCrit, new Color(1f, 0.44f, 0.16f, 1f));
                PlayDragonCleaveVfx(playerPos);
                if (_animator != null) _animator.PlayMelee();
                if (_hud != null)
                {
                    _hud.ShowToast(hits > 0
                        ? $"🔥 {d.name}! Thiêu rụi {hits} mục tiêu{(anyCrit ? " (Chí mạng!)" : "")}!"
                        : $"🔥 {d.name}!");
                }
                break;
            }
        }
        SyncBuffsToInventory();
    }

    private Vector2 GetFacingVector()
    {
        if (_animator == null) return new Vector2(0.85f, -0.5f).normalized;
        switch (_animator.CurrentFacing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return new Vector2(-0.85f, -0.52f).normalized;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return new Vector2( 0.85f,  0.52f).normalized;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return new Vector2(-0.85f,  0.52f).normalized;
            default:                                          return new Vector2( 0.85f, -0.52f).normalized;
        }
    }

    private int DealAreaDamage(Vector2 centerLocal, float radius, int baseSkillDmg, string skillLabel, float knockDist, out bool anyCrit, Color hitTint)
    {
        anyCrit = false;
        int hits = 0;
        Transform myParent = transform.parent;

        if (OnlineSessionManager25D.IsInActiveMatch && OnlineSessionManager25D.Instance != null)
        {
            OnlineSessionManager25D.Instance.OnLocalSkillAreaHit(centerLocal, radius, baseSkillDmg, skillLabel, hitTint);
        }

        // 1. WolfEnemy25D (all Fantasia monsters including Wolves, Goblins, Orcs, Dragons, Bosses)
        WolfEnemy25D[] wolves = FindObjectsByType<WolfEnemy25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < wolves.Length; i++)
        {
            WolfEnemy25D w = wolves[i];
            if (w == null || !w.IsAlive || w.transform.parent != myParent) continue;
            Vector2 wPos = new Vector2(w.transform.localPosition.x, w.transform.localPosition.y);
            Vector2 diff = wPos - centerLocal;
            if (diff.magnitude <= radius)
            {
                int dmg = _inventory.RollAttackDamage(baseSkillDmg, out bool crit);
                if (crit) anyCrit = true;
                w.TakeExternalDamage(dmg, diff.sqrMagnitude > 0.0001f ? diff.normalized : Vector2.right, skillLabel, true);
                SpawnHitImpactVfx(wPos, hitTint, crit);
                hits++;
            }
        }

        // 2. Arena exhibition gladiators (including Tiger!)
        ArenaGladiatorDuelist25D[] gladiators = FindObjectsByType<ArenaGladiatorDuelist25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < gladiators.Length; i++)
        {
            ArenaGladiatorDuelist25D g = gladiators[i];
            if (g == null || g.transform.parent != myParent) continue;
            Vector2 gPos = new Vector2(g.transform.localPosition.x, g.transform.localPosition.y);
            Vector2 diff = gPos - centerLocal;
            if (diff.magnitude <= radius)
            {
                int dmg = _inventory.RollAttackDamage(baseSkillDmg, out bool crit);
                if (crit) anyCrit = true;
                g.TakeSkillDamage(dmg, diff.normalized * knockDist, skillLabel);
                SpawnHitImpactVfx(gPos, hitTint, crit);
                hits++;
            }
        }

        // 3. Rebecca self-duel
        ArenaLeaderRebeccaNPC25D[] leaders = FindObjectsByType<ArenaLeaderRebeccaNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < leaders.Length; i++)
        {
            ArenaLeaderRebeccaNPC25D l = leaders[i];
            if (l == null || l.transform.parent != myParent) continue;
            Vector2 lPos = new Vector2(l.transform.localPosition.x, l.transform.localPosition.y);
            Vector2 diff = lPos - centerLocal;
            if (diff.magnitude <= radius)
            {
                int dmg = _inventory.RollAttackDamage(baseSkillDmg, out bool crit);
                if (crit) anyCrit = true;
                if (l.TakeSkillDamage(dmg, diff.normalized * knockDist, skillLabel))
                {
                    SpawnHitImpactVfx(lPos, hitTint, crit);
                    hits++;
                }
            }
        }

        // 4. Companion duels
        CompanionNPC25D[] comps = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < comps.Length; i++)
        {
            CompanionNPC25D c = comps[i];
            if (c == null || !c.IsInDuel || c.transform.parent != myParent) continue;
            Vector2 cPos = new Vector2(c.transform.localPosition.x, c.transform.localPosition.y);
            Vector2 diff = cPos - centerLocal;
            if (diff.magnitude <= radius)
            {
                int dmg = _inventory.RollAttackDamage(baseSkillDmg, out bool crit);
                if (crit) anyCrit = true;
                if (c.TakeSkillDamage(dmg, diff.normalized * knockDist, skillLabel))
                {
                    SpawnHitImpactVfx(cPos, hitTint, crit);
                    hits++;
                }
            }
        }

        return hits;
    }

    private void EnsureAuraRenderer()
    {
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        Material mat = psr != null ? psr.sharedMaterial : null;

        if (_activeAuraSr == null)
        {
            GameObject go = new GameObject("SkillAuraVFX");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            _activeAuraSr = go.AddComponent<SpriteRenderer>();
            _activeAuraSr.sprite = _ringSprite;
            _activeAuraSr.enabled = false;
            if (mat != null) _activeAuraSr.sharedMaterial = mat;
        }
        if (_activeGroundRuneSr == null)
        {
            GameObject rgo = new GameObject("SkillGroundRuneVFX");
            rgo.transform.SetParent(transform, false);
            rgo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            _activeGroundRuneSr = rgo.AddComponent<SpriteRenderer>();
            _activeGroundRuneSr.sprite = _runeSprite;
            _activeGroundRuneSr.enabled = false;
            if (mat != null) _activeGroundRuneSr.sharedMaterial = mat;
        }
    }

    private void UpdateAuraVisual()
    {
        if (_activeAuraSr == null) return;
        bool hasAegis = _aegisTimer > 0f;
        bool hasCry = _warCryTimer > 0f;
        bool show = hasAegis || hasCry;
        _activeAuraSr.enabled = show;
        if (_activeGroundRuneSr != null) _activeGroundRuneSr.enabled = show;
        if (!show) return;

        float t = Time.time;
        float pulse = 1.0f + 0.07f * Mathf.Sin(t * 7.5f);
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        int baseOrder = psr != null ? psr.sortingOrder : 0;

        Color auraCol = hasAegis
            ? new Color(1f, 0.88f, 0.36f, 0.56f)
            : new Color(1f, 0.44f, 0.22f, 0.50f);
        _activeAuraSr.color = auraCol;
        _activeAuraSr.transform.localScale = new Vector3(1.18f * pulse, 1.32f * pulse, 1f);
        _activeAuraSr.transform.localRotation = Quaternion.Euler(0f, 0f, (hasAegis ? 22f : -36f) * t);
        _activeAuraSr.sortingOrder = baseOrder + 2;

        if (_activeGroundRuneSr != null)
        {
            Color runeCol = hasAegis && hasCry
                ? new Color(1f, 0.68f, 0.26f, 0.72f)
                : (hasAegis ? new Color(1f, 0.86f, 0.34f, 0.68f) : new Color(1f, 0.36f, 0.18f, 0.65f));
            _activeGroundRuneSr.color = runeCol;
            _activeGroundRuneSr.transform.localScale = new Vector3(1.55f * pulse, 0.84f * pulse, 1f);
            _activeGroundRuneSr.transform.localRotation = Quaternion.Euler(0f, 0f, (hasAegis ? -28f : 42f) * t);
            _activeGroundRuneSr.sortingOrder = baseOrder - 1;
        }

        // Periodic rising buff motes around player
        _auraEmberTimer -= Time.deltaTime;
        if (_auraEmberTimer <= 0f && transform.parent != null)
        {
            _auraEmberTimer = 0.22f;
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float rad = UnityEngine.Random.Range(0.28f, 0.62f);
            Vector2 pPos = new Vector2(transform.localPosition.x + Mathf.Cos(ang) * rad, transform.localPosition.y + Mathf.Sin(ang) * rad * 0.5f + 0.10f);
            Color c0 = hasAegis ? new Color(1f, 0.96f, 0.68f, 0.95f) : new Color(1f, 0.72f, 0.26f, 0.95f);
            Color c1 = hasAegis ? new Color(1f, 0.78f, 0.20f, 0f) : new Color(0.95f, 0.22f, 0.10f, 0f);
            SpawnFx(_sparkSprite, pPos, new Vector2(0.24f, 0.24f), new Vector2(0.06f, 0.06f), 0.52f, c0, c1,
                vel: new Vector2(Mathf.Cos(ang) * 0.25f, 1.05f), drag: 0.8f, gravityY: 0.2f,
                startRot: UnityEngine.Random.Range(0f, 360f), rotSpeed: 160f, sortOffset: 45);
        }
    }

    // ==================== SIGNATURE SKILL VFX CHOREOGRAPHY ====================

    private void PlayWhirlwindVfx(Vector2 pos)
    {
        Color cyan = new Color(0.36f, 0.92f, 1f, 0.95f);
        Color iceWhite = new Color(0.86f, 0.98f, 1f, 1f);
        Color deepAzure = new Color(0.16f, 0.62f, 1f, 0.85f);

        // Isometric ground vortex shockwaves
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.06f), new Vector2(0.65f, 0.36f), new Vector2(3.60f, 1.98f), 0.40f, cyan, new Color(0.20f, 0.70f, 1f, 0f), sortOffset: -8);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.08f), new Vector2(0.45f, 0.25f), new Vector2(2.75f, 1.52f), 0.30f, iceWhite, new Color(0.36f, 0.92f, 1f, 0f), delay: 0.06f, sortOffset: -6);

        // 3 high-speed spinning crescent sword-wind blades
        for (int i = 0; i < 3; i++)
        {
            float baseAng = i * 120f;
            Color sc = i == 0 ? iceWhite : (i == 1 ? cyan : deepAzure);
            SpawnFx(_slashSprite, pos + new Vector2(0f, 0.36f),
                new Vector2(1.05f, 0.66f), new Vector2(3.25f, 1.95f), 0.34f + i * 0.04f,
                sc, new Color(sc.r, sc.g, sc.b, 0f),
                startRot: baseAng, rotSpeed: 840f - i * 90f, delay: i * 0.03f, sortOffset: 65 + i);
        }

        // 14 spiraling wind sparks
        for (int i = 0; i < 14; i++)
        {
            float a = (i / 14f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.15f, 0.15f);
            float spd = UnityEngine.Random.Range(3.2f, 5.4f);
            Vector2 tangent = new Vector2(-Mathf.Sin(a), Mathf.Cos(a) * 0.55f);
            Vector2 radial = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.55f);
            Vector2 vel = (radial * 0.78f + tangent * 0.45f) * spd;
            float sz = UnityEngine.Random.Range(0.22f, 0.38f);
            SpawnFx(_sparkSprite, pos + new Vector2(0f, 0.30f) + radial * 0.35f,
                new Vector2(sz, sz), new Vector2(0.05f, 0.05f), UnityEngine.Random.Range(0.28f, 0.44f),
                iceWhite, new Color(0.24f, 0.84f, 1f, 0f),
                vel: vel, drag: 3.4f, startRot: a * Mathf.Rad2Deg, rotSpeed: 280f, sortOffset: 75);
        }
    }

    private void PlayAegisVfx(Vector2 pos)
    {
        Color goldBright = new Color(1f, 0.94f, 0.58f, 1f);
        Color goldRich = new Color(1f, 0.78f, 0.22f, 0.92f);

        // Sacred golden isometric magic rune blooming under feet
        SpawnFx(_runeSprite, pos + new Vector2(0f, 0.05f), new Vector2(0.70f, 0.38f), new Vector2(2.45f, 1.34f), 0.58f, goldBright, new Color(1f, 0.76f, 0.20f, 0f), rotSpeed: -55f, followPlayer: true, followOffset: new Vector2(0f, 0.05f), sortOffset: -6);
        // Divine golden light pillar
        SpawnFx(_pillarSprite, pos + new Vector2(0f, 0.85f), new Vector2(0.95f, 0.40f), new Vector2(1.45f, 2.55f), 0.48f, new Color(1f, 0.96f, 0.72f, 0.82f), new Color(1f, 0.80f, 0.24f, 0f), fadeInFrac: 0.14f, followPlayer: true, followOffset: new Vector2(0f, 0.85f), sortOffset: 62);
        // Protective barrier dome flash
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.42f), new Vector2(0.55f, 0.55f), new Vector2(2.10f, 2.10f), 0.38f, goldBright, new Color(1f, 0.82f, 0.25f, 0f), sortOffset: 68);

        // 12 rising golden shield motes
        for (int i = 0; i < 12; i++)
        {
            float a = (i / 12f) * Mathf.PI * 2f;
            Vector2 offset = new Vector2(Mathf.Cos(a) * 0.65f, Mathf.Sin(a) * 0.34f + 0.12f);
            float sz = UnityEngine.Random.Range(0.24f, 0.40f);
            SpawnFx(_sparkSprite, pos + offset, new Vector2(sz, sz), new Vector2(0.06f, 0.06f), UnityEngine.Random.Range(0.45f, 0.65f),
                goldBright, new Color(goldRich.r, goldRich.g, goldRich.b, 0f),
                vel: new Vector2(Mathf.Cos(a) * 0.55f, UnityEngine.Random.Range(1.4f, 2.2f)), drag: 1.4f,
                startRot: i * 30f, rotSpeed: 180f, delay: (i % 3) * 0.04f, sortOffset: 74);
        }
    }

    private void PlayDashStrikeVfx(Vector2 startPos, Vector2 endPos, Vector2 dir)
    {
        Color mint = new Color(0.42f, 1f, 0.84f, 0.96f);
        Color whiteMint = new Color(0.88f, 1f, 0.96f, 1f);
        float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Takeoff wind kick
        SpawnFx(_ringSprite, startPos + new Vector2(0f, 0.08f), new Vector2(0.45f, 0.26f), new Vector2(1.55f, 0.86f), 0.26f, mint, new Color(0.25f, 0.90f, 0.78f, 0f), sortOffset: -5);

        // 4 phantom speed-streak bursts along dash trajectory
        for (int i = 0; i < 4; i++)
        {
            float frac = (i + 1) / 4.5f;
            Vector2 p = Vector2.Lerp(startPos, endPos, frac) + new Vector2(0f, 0.34f);
            SpawnFx(_slashSprite, p, new Vector2(0.85f, 0.46f), new Vector2(1.85f, 0.92f), 0.26f,
                i % 2 == 0 ? whiteMint : mint, new Color(0.20f, 0.88f, 0.76f, 0f),
                vel: dir * 1.1f, drag: 4f, startRot: angleDeg - 28f + i * 16f, rotSpeed: 120f, delay: i * 0.025f, sortOffset: 62 + i);
        }

        // Arrival directional crescent slash + shockwave
        SpawnFx(_slashSprite, endPos + new Vector2(0f, 0.36f) + dir * 0.25f, new Vector2(1.10f, 0.72f), new Vector2(2.65f, 1.55f), 0.30f, whiteMint, new Color(0.32f, 0.98f, 0.82f, 0f), startRot: angleDeg - 35f, rotSpeed: 280f, sortOffset: 72);
        SpawnFx(_ringSprite, endPos + new Vector2(0f, 0.08f), new Vector2(0.55f, 0.30f), new Vector2(2.25f, 1.24f), 0.32f, mint, new Color(0.30f, 0.94f, 0.82f, 0f), sortOffset: -4);

        // 10 directional speed sparks
        for (int i = 0; i < 10; i++)
        {
            Vector2 p = Vector2.Lerp(startPos, endPos, UnityEngine.Random.Range(0.15f, 1.0f)) + new Vector2(0f, 0.32f);
            Vector2 perp = new Vector2(-dir.y, dir.x) * UnityEngine.Random.Range(-1.4f, 1.4f);
            float sz = UnityEngine.Random.Range(0.20f, 0.36f);
            SpawnFx(_sparkSprite, p, new Vector2(sz, sz), new Vector2(0.05f, 0.05f), UnityEngine.Random.Range(0.24f, 0.38f),
                whiteMint, new Color(0.28f, 0.96f, 0.82f, 0f),
                vel: dir * UnityEngine.Random.Range(1.8f, 3.8f) + perp, drag: 3.5f, sortOffset: 76);
        }
    }

    private void PlayWarCryVfx(Vector2 pos)
    {
        Color crimson = new Color(1f, 0.30f, 0.16f, 0.95f);
        Color orange = new Color(1f, 0.62f, 0.22f, 0.95f);
        Color gold = new Color(1f, 0.92f, 0.54f, 1f);

        // Staggered triple battle-roar shockwaves
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.12f), new Vector2(0.55f, 0.32f), new Vector2(3.15f, 1.74f), 0.38f, crimson, new Color(0.90f, 0.18f, 0.08f, 0f), sortOffset: -6);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.14f), new Vector2(0.45f, 0.26f), new Vector2(2.60f, 1.44f), 0.36f, orange, new Color(1f, 0.45f, 0.12f, 0f), delay: 0.08f, sortOffset: -5);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.16f), new Vector2(0.40f, 0.22f), new Vector2(2.05f, 1.14f), 0.34f, gold, new Color(1f, 0.72f, 0.20f, 0f), delay: 0.16f, sortOffset: -4);

        // War rune + fiery pillar
        SpawnFx(_runeSprite, pos + new Vector2(0f, 0.05f), new Vector2(0.75f, 0.42f), new Vector2(2.55f, 1.40f), 0.52f, orange, new Color(0.95f, 0.24f, 0.10f, 0f), rotSpeed: 70f, sortOffset: -7);
        SpawnFx(_pillarSprite, pos + new Vector2(0f, 0.90f), new Vector2(0.85f, 0.45f), new Vector2(1.55f, 2.75f), 0.44f, new Color(1f, 0.66f, 0.24f, 0.85f), new Color(0.95f, 0.20f, 0.08f, 0f), fadeInFrac: 0.12f, followPlayer: true, followOffset: new Vector2(0f, 0.90f), sortOffset: 64);

        // 16 bursting war embers
        for (int i = 0; i < 16; i++)
        {
            float a = (i / 16f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.12f, 0.12f);
            float spd = UnityEngine.Random.Range(2.2f, 4.4f);
            float sz = UnityEngine.Random.Range(0.24f, 0.42f);
            SpawnFx(_sparkSprite, pos + new Vector2(0f, 0.30f), new Vector2(sz, sz), new Vector2(0.06f, 0.06f), UnityEngine.Random.Range(0.36f, 0.58f),
                i % 2 == 0 ? gold : orange, new Color(0.95f, 0.18f, 0.06f, 0f),
                vel: new Vector2(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd * 0.52f + UnityEngine.Random.Range(0.8f, 1.8f)),
                drag: 2.6f, gravityY: 0.45f, startRot: i * 22f, rotSpeed: 200f, sortOffset: 75);
        }
    }

    private void PlayVitalSurgeVfx(Vector2 pos)
    {
        Color emerald = new Color(0.34f, 0.98f, 0.56f, 0.95f);
        Color softGold = new Color(0.90f, 1f, 0.66f, 1f);

        // Blooming emerald healing circle + rising spring-light sanctuary pillar
        SpawnFx(_runeSprite, pos + new Vector2(0f, 0.05f), new Vector2(0.60f, 0.34f), new Vector2(2.35f, 1.30f), 0.68f, emerald, new Color(0.20f, 0.85f, 0.48f, 0f), rotSpeed: -48f, followPlayer: true, followOffset: new Vector2(0f, 0.05f), sortOffset: -6);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.07f), new Vector2(0.45f, 0.25f), new Vector2(2.50f, 1.38f), 0.55f, softGold, new Color(0.32f, 0.96f, 0.58f, 0f), sortOffset: -5);
        SpawnFx(_pillarSprite, pos + new Vector2(0f, 0.92f), new Vector2(0.90f, 0.50f), new Vector2(1.40f, 2.85f), 0.62f, new Color(0.55f, 1f, 0.72f, 0.82f), new Color(0.25f, 0.90f, 0.52f, 0f), fadeInFrac: 0.16f, followPlayer: true, followOffset: new Vector2(0f, 0.92f), sortOffset: 62);

        // 16 gentle rising emerald & golden-mint healing motes
        for (int i = 0; i < 16; i++)
        {
            float a = (i / 16f) * Mathf.PI * 2f;
            float r = UnityEngine.Random.Range(0.28f, 0.88f);
            Vector2 offset = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.48f + 0.06f);
            float sz = UnityEngine.Random.Range(0.22f, 0.38f);
            SpawnFx(_sparkSprite, pos + offset, new Vector2(sz, sz), new Vector2(0.08f, 0.08f), UnityEngine.Random.Range(0.52f, 0.82f),
                i % 3 == 0 ? softGold : emerald, new Color(0.34f, 0.98f, 0.62f, 0f),
                vel: new Vector2(-Mathf.Sin(a) * 0.45f, UnityEngine.Random.Range(1.3f, 2.3f)),
                drag: 0.9f, startRot: i * 25f, rotSpeed: 140f, delay: (i % 4) * 0.05f, sortOffset: 76);
        }
    }

    private void PlayDragonCleaveVfx(Vector2 pos)
    {
        Color moltenWhite = new Color(1f, 0.96f, 0.74f, 1f);
        Color dragonGold = new Color(1f, 0.78f, 0.22f, 1f);
        Color dragonFlame = new Color(1f, 0.34f, 0.12f, 0.96f);
        Color deepCrimson = new Color(0.85f, 0.12f, 0.06f, 0.92f);

        // Massive isometric dragon sigil + 3 cascading magma shockwaves
        SpawnFx(_runeSprite, pos + new Vector2(0f, 0.05f), new Vector2(1.05f, 0.58f), new Vector2(4.40f, 2.42f), 0.64f, dragonGold, new Color(0.95f, 0.20f, 0.06f, 0f), rotSpeed: 85f, sortOffset: -9);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.08f), new Vector2(0.85f, 0.46f), new Vector2(4.80f, 2.64f), 0.52f, dragonFlame, new Color(0.75f, 0.08f, 0.04f, 0f), sortOffset: -7);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.10f), new Vector2(0.60f, 0.34f), new Vector2(3.60f, 1.98f), 0.40f, dragonGold, new Color(1f, 0.32f, 0.10f, 0f), delay: 0.05f, sortOffset: -6);
        SpawnFx(_ringSprite, pos + new Vector2(0f, 0.14f), new Vector2(0.35f, 0.20f), new Vector2(2.35f, 1.30f), 0.28f, moltenWhite, new Color(1f, 0.72f, 0.18f, 0f), sortOffset: -5);

        // 4 massive blazing dragon crescent waves
        for (int i = 0; i < 4; i++)
        {
            float baseAng = i * 90f + 22f;
            Color c0 = i % 2 == 0 ? moltenWhite : dragonGold;
            Color c1 = i % 2 == 0 ? new Color(1f, 0.32f, 0.10f, 0f) : new Color(0.80f, 0.10f, 0.05f, 0f);
            SpawnFx(_slashSprite, pos + new Vector2(0f, 0.40f),
                new Vector2(1.40f, 0.88f), new Vector2(4.45f, 2.68f), 0.44f,
                c0, c1, startRot: baseAng, rotSpeed: 640f - i * 60f, delay: i * 0.03f, sortOffset: 68 + i);
        }

        // 5 erupting flame pillars around the blast ring
        for (int i = 0; i < 5; i++)
        {
            float a = (i / 5f) * Mathf.PI * 2f + 0.3f;
            Vector2 p = pos + new Vector2(Mathf.Cos(a) * 1.45f, Mathf.Sin(a) * 0.78f + 0.78f);
            SpawnFx(_pillarSprite, p, new Vector2(0.62f, 0.35f), new Vector2(1.18f, 2.35f), 0.46f,
                dragonFlame, new Color(deepCrimson.r, deepCrimson.g, deepCrimson.b, 0f),
                fadeInFrac: 0.12f, delay: 0.05f + i * 0.03f, sortOffset: 64);
        }

        // 24 explosive dragon embers & sparks
        for (int i = 0; i < 24; i++)
        {
            float a = (i / 24f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.14f, 0.14f);
            float spd = UnityEngine.Random.Range(3.4f, 6.8f);
            float sz = UnityEngine.Random.Range(0.26f, 0.48f);
            SpawnFx(_sparkSprite, pos + new Vector2(0f, 0.34f), new Vector2(sz, sz), new Vector2(0.06f, 0.06f), UnityEngine.Random.Range(0.38f, 0.66f),
                i % 3 == 0 ? moltenWhite : (i % 3 == 1 ? dragonGold : dragonFlame),
                new Color(0.85f, 0.12f, 0.04f, 0f),
                vel: new Vector2(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd * 0.54f + UnityEngine.Random.Range(0.6f, 2.0f)),
                drag: 2.8f, gravityY: 0.35f, startRot: i * 18f, rotSpeed: 260f, sortOffset: 80);
        }
    }

    private void SpawnHitImpactVfx(Vector2 targetLocalPos, Color tint, bool isCrit)
    {
        if (transform.parent == null || _sparkSprite == null) return;
        Color flashCol = isCrit ? new Color(1f, 0.94f, 0.46f, 1f) : new Color(Mathf.Lerp(tint.r, 1f, 0.45f), Mathf.Lerp(tint.g, 1f, 0.45f), Mathf.Lerp(tint.b, 1f, 0.45f), 1f);
        float mult = isCrit ? 1.35f : 1.0f;

        // Crisp impact star flash
        SpawnFx(_sparkSprite, targetLocalPos + new Vector2(0f, 0.38f),
            new Vector2(0.35f * mult, 0.35f * mult), new Vector2(1.25f * mult, 1.25f * mult), 0.22f,
            flashCol, new Color(tint.r, tint.g, tint.b, 0f),
            startRot: UnityEngine.Random.Range(0f, 90f), rotSpeed: 180f, sortOffset: 85);

        // Mini shock ring on crit or impact
        SpawnFx(_ringSprite, targetLocalPos + new Vector2(0f, 0.36f),
            new Vector2(0.28f * mult, 0.28f * mult), new Vector2(1.10f * mult, 1.10f * mult), 0.24f,
            flashCol, new Color(tint.r, tint.g, tint.b, 0f), sortOffset: 84);

        // 4 hit sparks
        int count = isCrit ? 6 : 4;
        for (int i = 0; i < count; i++)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float spd = UnityEngine.Random.Range(2.0f, 3.8f) * mult;
            SpawnFx(_sparkSprite, targetLocalPos + new Vector2(0f, 0.36f),
                new Vector2(0.22f * mult, 0.22f * mult), new Vector2(0.05f, 0.05f), 0.28f,
                flashCol, new Color(tint.r, tint.g, tint.b, 0f),
                vel: new Vector2(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd * 0.7f + 0.5f), drag: 4.5f, sortOffset: 86);
        }
    }

    private void SpawnFx(
        Sprite sprite,
        Vector2 localPos,
        Vector2 startScale,
        Vector2 endScale,
        float life,
        Color colorStart,
        Color colorEnd,
        Vector2 vel = default,
        float drag = 0f,
        float gravityY = 0f,
        float startRot = 0f,
        float rotSpeed = 0f,
        float delay = 0f,
        float fadeInFrac = 0.08f,
        bool followPlayer = false,
        Vector2 followOffset = default,
        int sortOffset = 60)
    {
        if (transform.parent == null || sprite == null) return;
        GameObject go = new GameObject("SkillVFX");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = new Vector3(startScale.x, startScale.y, 1f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, startRot);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = delay > 0f ? new Color(colorStart.r, colorStart.g, colorStart.b, 0f) : colorStart;
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        if (psr != null && psr.sharedMaterial != null) sr.sharedMaterial = psr.sharedMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(localPos.y * 100f) + sortOffset;

        _bursts.Add(new BurstFx
        {
            go = go,
            sr = sr,
            age = -delay,
            delay = delay,
            life = Mathf.Max(0.05f, life),
            basePos = localPos,
            velocity = vel,
            drag = drag,
            gravityY = gravityY,
            startScale = startScale,
            endScale = endScale,
            startRot = startRot,
            rotSpeed = rotSpeed,
            colorStart = colorStart,
            colorEnd = colorEnd,
            fadeInFrac = Mathf.Clamp(fadeInFrac, 0f, 0.45f),
            followPlayer = followPlayer,
            followOffset = followOffset,
            sortOffset = sortOffset
        });
    }

    private void UpdateBurstFx()
    {
        float dt = Time.deltaTime;
        Vector2 pPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            BurstFx fx = _bursts[i];
            fx.age += dt;
            if (fx.go == null || fx.age >= fx.life)
            {
                if (fx.go != null) Destroy(fx.go);
                _bursts.RemoveAt(i);
                continue;
            }
            if (fx.age < 0f)
            {
                if (fx.sr.enabled) fx.sr.enabled = false;
                continue;
            }
            if (!fx.sr.enabled) fx.sr.enabled = true;

            float t = fx.age / fx.life;
            float easeOut = 1f - (1f - t) * (1f - t);

            if (fx.followPlayer)
            {
                fx.basePos = pPos + fx.followOffset;
            }
            else if (fx.velocity.sqrMagnitude > 0.0001f || Mathf.Abs(fx.gravityY) > 0.0001f)
            {
                fx.velocity.y += fx.gravityY * dt;
                if (fx.drag > 0f) fx.velocity *= Mathf.Max(0f, 1f - fx.drag * dt);
                fx.basePos += fx.velocity * dt;
            }

            fx.go.transform.localPosition = new Vector3(fx.basePos.x, fx.basePos.y, 0f);
            float sx = Mathf.Lerp(fx.startScale.x, fx.endScale.x, easeOut);
            float sy = Mathf.Lerp(fx.startScale.y, fx.endScale.y, easeOut);
            fx.go.transform.localScale = new Vector3(sx, sy, 1f);

            if (Mathf.Abs(fx.rotSpeed) > 0.01f)
            {
                fx.go.transform.localRotation = Quaternion.Euler(0f, 0f, fx.startRot + fx.rotSpeed * fx.age);
            }

            Color c = Color.Lerp(fx.colorStart, fx.colorEnd, t);
            if (fx.fadeInFrac > 0.001f && t < fx.fadeInFrac)
            {
                c.a *= Mathf.Clamp01(t / fx.fadeInFrac);
            }
            fx.sr.color = c;
            fx.sr.sortingOrder = -Mathf.RoundToInt(fx.basePos.y * 100f) + fx.sortOffset;
        }
    }

    private void OnGUI()
    {
        if (_inventory == null || GameTitleMenu25D.IsOverlayOpen) return;
        if (_hud != null && (_hud.IsAnyPanelOpen || _hud.IsHiddenForTitle)) return;
        bool isOnline = OnlineSessionManager25D.IsInActiveMatch && OnlineSessionManager25D.Instance != null;
        if (!isOnline && !HasVisitedFantasia) { _skillBarBounds = Rect.zero; return; }
        if (MobileControls25D.IsVisible) { _skillBarBounds = Rect.zero; return; }

        _visibleSkillIndices.Clear();
        if (isOnline)
        {
            var sel = OnlineSessionManager25D.Instance.SelectedSkillIds;
            for (int s = 0; s < sel.Count && s < OnlineSessionManager25D.MaxSelectedSkills; s++)
            {
                for (int i = 0; i < SkillDefs.Length; i++)
                {
                    if (SkillDefs[i].id == sel[s]) { _visibleSkillIndices.Add(i); break; }
                }
            }
        }
        else
        {
            for (int i = 0; i < SkillDefs.Length; i++)
            {
                if (GetSkillLevel(SkillDefs[i].id) > 0)
                    _visibleSkillIndices.Add(i);
            }
        }
        int n = _visibleSkillIndices.Count;
        if (n == 0) { _skillBarBounds = Rect.zero; return; }

        if (_keyStyle == null)
        {
            _keyStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.54f, 0.90f, 1f) } };
            _cdStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _lvStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1f, 0.88f, 0.44f) } };
            _tipStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(0.95f, 0.96f, 0.99f) } };
        }

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        float gap = safe.width < 600f ? 4f : 6f;
        float leftOccupied = GameHUD25D.LastQuickSlotRightX > 0f ? (GameHUD25D.LastQuickSlotRightX - safe.x + 10f) : 84f;
        float rightOccupied = safe.width >= 820f ? 296f : 14f;
        float maxBarW = Mathf.Max(140f, safe.width - (safe.width >= 640f ? Mathf.Max(leftOccupied, rightOccupied) * 2f : 24f));
        float slotSz = Mathf.Clamp(Mathf.Floor((maxBarW - 12f - (n - 1) * gap) / n), 34f, 48f);
        float barW = n * slotSz + (n - 1) * gap + 12f;
        float barH = slotSz + 12f;
        float legendReserve = GameHUD25D.LastLegendBottomReserve > 0f
            ? GameHUD25D.LastLegendBottomReserve
            : ((vh - safe.yMax) + ((_hud != null && _hud.ShowHotkeysHint) ? 44f : 12f));
        float barX = Mathf.Clamp(safe.x + (safe.width - barW) * 0.5f, safe.x + 8f, safe.xMax - barW - 8f);
        float barY = Mathf.Min(safe.yMax - barH - 8f, vh - barH - legendReserve);
        Rect bar = new Rect(barX, barY, barW, barH);
        _skillBarBounds = bar;

        DrawBordered(bar, _barBg, _goldBorder, 1.5f);

        int hoveredSkillIdx = -1;
        for (int slot = 0; slot < n; slot++)
        {
            int skillIdx = _visibleSkillIndices[slot];
            SkillDef d = SkillDefs[skillIdx];
            int lv = GetSkillLevel(d.id);
            float cd = GetCooldownRemaining(d.id);
            bool enoughMp = _inventory.Mp >= d.mpCost;
            bool activeBuff = (d.id == "aegis_guard" && _aegisTimer > 0f) ||
                              (d.id == "war_cry" && _warCryTimer > 0f);

            Rect sr = new Rect(bar.x + 6f + slot * (slotSz + gap), bar.y + 6f, slotSz, slotSz);
            bool hover = Event.current != null && sr.Contains(Event.current.mousePosition);
            if (hover) hoveredSkillIdx = skillIdx;

            Texture2D bdr = (hover || activeBuff) ? _cyanBorder : (cd <= 0f && enoughMp ? _goldBorder : _borderCol);
            DrawBordered(sr, _slotBg, bdr, (hover || activeBuff) ? 2f : 1.2f);

            Texture2D icon = GetIcon(d.id);
            if (icon != null)
            {
                Color pc = GUI.color;
                GUI.color = enoughMp ? Color.white : new Color(0.62f, 0.68f, 0.85f, 0.8f);
                GUI.DrawTexture(new Rect(sr.x + 3f, sr.y + 3f, sr.width - 6f, sr.height - 6f), icon, ScaleMode.ScaleToFit, true);
                GUI.color = pc;
            }

            if (cd > 0f)
            {
                float ratio = Mathf.Clamp01(cd / Mathf.Max(0.1f, d.cooldown));
                float ch = (sr.height - 4f) * ratio;
                GUI.DrawTexture(new Rect(sr.x + 2f, sr.yMax - 2f - ch, sr.width - 4f, ch), _cdOverlay);
                GUI.Label(sr, $"{cd:F1}", _cdStyle);
            }

            Rect kp = new Rect(sr.x + 2f, sr.y + 2f, 14f, 14f);
            GUI.DrawTexture(kp, _keyBg);
            GUI.Label(kp, isOnline ? (slot + 1).ToString() : d.hotkeyNum.ToString(), _keyStyle);
            GUI.Label(new Rect(sr.x, sr.yMax - 14f, sr.width - 3f, 13f), isOnline ? "MAX" : $"L{lv}", _lvStyle);

            if (GUI.Button(sr, GUIContent.none, GUIStyle.none))
            {
                CastSkillByIndex(skillIdx);
            }
        }

        if (hoveredSkillIdx >= 0)
        {
            SkillDef hd = SkillDefs[hoveredSkillIdx];
            int hlv = GetSkillLevel(hd.id);
            string tip = $"[{hd.hotkeyNum}] {hd.name} Lv.{hlv}  •  {hd.mpCost} MP  •  {hd.cooldown:F1}s  —  {GetScaledEffectLabel(hd, hlv)}";
            float tipW = Mathf.Min(440f, safe.width - 24f);
            float tipH = Mathf.Max(24f, _tipStyle.CalcHeight(new GUIContent(tip), tipW - 12f) + 8f);
            float tipX = Mathf.Clamp(bar.center.x - tipW * 0.5f, safe.x + 12f, safe.xMax - tipW - 12f);
            Rect tr = new Rect(tipX, bar.y - tipH - 6f, tipW, tipH);
            DrawBordered(tr, _barBg, _cyanBorder, 1f);
            GUI.Label(new Rect(tr.x + 6f, tr.y + 2f, tr.width - 12f, tr.height - 4f), tip, _tipStyle);
        }

        ResponsiveGUI25D.End(prev);
    }

    public SkillSaveData ExportSaveData()
    {
        SkillSaveData data = new SkillSaveData
        {
            skillPoints = _skillPoints,
            hasVisitedFantasia = HasVisitedFantasia
        };
        for (int i = 0; i < SkillDefs.Length; i++)
        {
            string id = SkillDefs[i].id;
            data.skills.Add(new SkillStateRecord { id = id, level = GetSkillLevel(id) });
        }
        return data;
    }

    public void ImportSaveData(SkillSaveData data)
    {
        EnsureExternalReferences();
        InitDefaults();
        bool visitedFromSaveSys = _saveSystem != null && _saveSystem.HasVisitedFantasia;
        if (data == null)
        {
            int lv = _inventory != null ? _inventory.Level : 1;
            _skillPoints = 1 + Mathf.Max(0, lv - 1) * SkillPointsPerLevel;
            _hasVisitedFantasia = visitedFromSaveSys;
            return;
        }
        _skillPoints = Mathf.Max(0, data.skillPoints);
        _hasVisitedFantasia = data.hasVisitedFantasia || visitedFromSaveSys;
        if (data.skills != null)
        {
            for (int i = 0; i < data.skills.Count; i++)
            {
                SkillStateRecord rec = data.skills[i];
                if (rec != null && !string.IsNullOrEmpty(rec.id))
                {
                    _levels[rec.id] = Mathf.Clamp(rec.level, 0, MaxSkillLevel);
                }
            }
        }
    }

    public void ResetForNewGame()
    {
        InitDefaults();
        _hasVisitedFantasia = false;
        _aegisTimer = 0f;
        _warCryTimer = 0f;
        _invulnTimer = 0f;
        SyncBuffsToInventory();
    }

    private void BuildVfxSprites()
    {
        _ringTex = BuildRingTexture(128);
        _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 84f);

        _slashTex = BuildSlashArcTexture(128);
        _slashSprite = Sprite.Create(_slashTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 84f);

        _sparkTex = BuildStarSparkTexture(64);
        _sparkSprite = Sprite.Create(_sparkTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);

        _runeTex = BuildMagicRuneTexture(128);
        _runeSprite = Sprite.Create(_runeTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 84f);

        _pillarTex = BuildLightPillarTexture(64, 128);
        _pillarSprite = Sprite.Create(_pillarTex, new Rect(0, 0, 64, 128), new Vector2(0.5f, 0.5f), 84f);
    }

    private static void DestroySpriteAndTex(ref Sprite sp, ref Texture2D tex)
    {
        if (sp != null) { Destroy(sp); sp = null; }
        if (tex != null) { Destroy(tex); tex = null; }
    }

    private static Texture2D BuildRingTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float ripple = 0.88f + 0.12f * Mathf.Sin(ang * 8f);
                float core = Mathf.Exp(-Mathf.Pow((d - 0.80f) / 0.055f, 2f));
                float outerBloom = Mathf.Exp(-Mathf.Pow((d - 0.78f) / 0.15f, 2f)) * 0.48f;
                float innerTrail = d < 0.80f ? Mathf.Pow(Mathf.Clamp01(d / 0.80f), 3.2f) * 0.24f : 0f;
                float a = Mathf.Clamp01((core * 1.15f + outerBloom + innerTrail) * ripple * Mathf.Clamp01((0.98f - d) / 0.06f));
                float lum = Mathf.Clamp01(0.78f + core * 0.22f);
                tex.SetPixel(x, y, new Color(lum, lum, lum, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildSlashArcTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx); // -PI..PI, arc centered at 0 rad (right)
                float arcSpan = 1.95f;
                float angNorm = Mathf.Abs(ang) / arcSpan;
                if (angNorm >= 1f || d > 0.98f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float taper = Mathf.Pow(Mathf.Cos(angNorm * Mathf.PI * 0.5f), 0.75f);
                float targetR = 0.76f + 0.08f * taper;
                float halfWidth = 0.03f + 0.14f * taper;
                float distToArc = Mathf.Abs(d - targetR);
                float core = Mathf.Exp(-Mathf.Pow(distToArc / Mathf.Max(0.02f, halfWidth * 0.42f), 2f));
                float trail = (d < targetR) ? Mathf.Exp(-Mathf.Pow((targetR - d) / Mathf.Max(0.04f, halfWidth * 1.45f), 2f)) * 0.55f : 0f;
                // Leading edge bias (brighter toward +ang tip for motion feel)
                float leadBoost = Mathf.Lerp(0.65f, 1.15f, Mathf.Clamp01((ang + arcSpan) / (arcSpan * 2f)));
                float a = Mathf.Clamp01((core + trail) * taper * leadBoost);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildStarSparkTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x - half) / half);
                float dy = Mathf.Abs((y - half) / half);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Exp(-d * d * 11f);
                float rayH = Mathf.Exp(-dy * 12f) * Mathf.Exp(-dx * 2.6f);
                float rayV = Mathf.Exp(-dx * 12f) * Mathf.Exp(-dy * 2.6f);
                float a = Mathf.Clamp01((core * 1.15f + (rayH + rayV) * 0.72f) * Mathf.Clamp01((0.98f - d) / 0.14f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildMagicRuneTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 0.98f) { tex.SetPixel(x, y, Color.clear); continue; }
                float ang = Mathf.Atan2(dy, dx);

                // Outer & inner concentric sacred rings
                float rOuter = Mathf.Exp(-Mathf.Pow((d - 0.88f) / 0.032f, 2f));
                float rInner = Mathf.Exp(-Mathf.Pow((d - 0.68f) / 0.028f, 2f)) * 0.85f;
                // Dashed rune ticks between rings
                float tickBand = (d > 0.72f && d < 0.84f) ? Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 12f)), 3f) * 0.72f : 0f;
                // Inscribed 6-point hexagram (2 overlapping triangles)
                float a1 = Mathf.Repeat(ang + Mathf.PI, Mathf.PI * 2f / 3f) - Mathf.PI / 3f;
                float tri1 = Mathf.Abs(d * Mathf.Cos(a1) - 0.36f);
                float a2 = Mathf.Repeat(ang + Mathf.PI + Mathf.PI / 3f, Mathf.PI * 2f / 3f) - Mathf.PI / 3f;
                float tri2 = Mathf.Abs(d * Mathf.Cos(a2) - 0.36f);
                float hex = (d < 0.72f)
                    ? (Mathf.Exp(-Mathf.Pow(tri1 / 0.028f, 2f)) + Mathf.Exp(-Mathf.Pow(tri2 / 0.028f, 2f))) * 0.78f
                    : 0f;
                float softFill = Mathf.Exp(-d * d * 2.4f) * 0.14f;

                float a = Mathf.Clamp01((rOuter + rInner + tickBand + hex + softFill) * Mathf.Clamp01((0.98f - d) / 0.05f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildLightPillarTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)(h - 1); // 0 bottom .. 1 top
            float vertFade = Mathf.Sin(ny * Mathf.PI) * Mathf.Pow(1f - ny * 0.55f, 0.7f);
            for (int x = 0; x < w; x++)
            {
                float nx = (x - (w - 1) * 0.5f) / ((w - 1) * 0.5f); // -1..1
                float core = Mathf.Exp(-nx * nx * 6.5f);
                float streak = Mathf.Exp(-Mathf.Pow(Mathf.Abs(nx) - 0.32f, 2f) * 32f) * 0.45f;
                float a = Mathf.Clamp01((core + streak) * vertFade);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
