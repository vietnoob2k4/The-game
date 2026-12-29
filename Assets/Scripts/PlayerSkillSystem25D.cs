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
    private Texture2D _barBg;
    private Texture2D _slotBg;
    private Texture2D _borderCol;
    private Texture2D _goldBorder;
    private Texture2D _cyanBorder;
    private Texture2D _cdOverlay;
    private Texture2D _lockedOverlay;
    private Texture2D _keyBg;
    private GUIStyle _keyStyle;
    private GUIStyle _cdStyle;
    private GUIStyle _lvStyle;
    private GUIStyle _tipStyle;

    // Lightweight expanding ring VFX sprites
    private Sprite _ringSprite;
    private Texture2D _ringTex;
    private SpriteRenderer _activeAuraSr;

    private class BurstFx
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float age;
        public float life;
        public float startScale;
        public float endScale;
        public Color color;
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
        _lockedOverlay = MakeTex(new Color(0.02f, 0.02f, 0.04f, 0.62f));
        _keyBg = MakeTex(new Color(0.08f, 0.10f, 0.16f, 0.94f));

        _ringTex = BuildRingTexture(96);
        _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 64f);
        EnsureAuraRenderer();
    }

    private void OnDestroy()
    {
        if (_inventory != null) _inventory.OnLevelUp -= HandleLevelUp;
        if (_subscribedZone && _zoneManager != null) _zoneManager.OnZoneEntered -= HandleZoneEntered;
        _subscribedZone = false;
        DestroyTex(_barBg); DestroyTex(_slotBg); DestroyTex(_borderCol);
        DestroyTex(_goldBorder); DestroyTex(_cyanBorder); DestroyTex(_cdOverlay);
        DestroyTex(_lockedOverlay); DestroyTex(_keyBg);
        if (_ringSprite != null) Destroy(_ringSprite);
        if (_ringTex != null) Destroy(_ringTex);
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

    public bool CastSkillByIndex(int idx)
    {
        if (idx < 0 || idx >= SkillDefs.Length) return false;
        EnsureExternalReferences();
        if (!HasVisitedFantasia)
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
        int lv = GetSkillLevel(d.id);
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
                int hits = DealAreaDamage(playerPos, 2.6f, Mathf.RoundToInt(atk * mult), d.name, 0.45f, out bool anyCrit);
                SpawnRingBurst(playerPos, 0.55f, 2.85f, 0.36f, d.accentColor);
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
                SpawnRingBurst(playerPos, 0.40f, 1.85f, 0.40f, d.accentColor);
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
                // Clamp gracefully via transform delta by checking PlayerMover map clamp indirectly (keep inside small step)
                Vector2 mid = playerPos + dir * (dashDist * 0.52f);
                float mult = 1.60f + (lv - 1) * 0.20f;
                _invulnTimer = Mathf.Max(_invulnTimer, 0.45f);
                SpawnRingBurst(playerPos, 0.35f, 1.25f, 0.28f, d.accentColor);
                transform.localPosition = new Vector3(dest.x, dest.y, 0f);
                if (_mover != null) _mover.UpdatePlaneDepthSort();
                int hits = DealAreaDamage(mid, 1.85f, Mathf.RoundToInt(atk * mult), d.name, 0.38f, out bool anyCrit);
                SpawnRingBurst(dest, 0.45f, 1.75f, 0.32f, d.accentColor);
                if (_animator != null) _animator.PlayMelee();
                if (_hud != null) _hud.ShowToast(hits > 0 ? $"{d.name}! Trúng {hits} mục tiêu{(anyCrit ? " (Chí mạng!)" : "")}" : $"{d.name}!");
                break;
            }
            case "war_cry":
            {
                _warCryLevel = lv;
                _warCryTimer = 8.0f + (lv - 1) * 1.0f;
                SpawnRingBurst(playerPos, 0.45f, 2.35f, 0.44f, d.accentColor);
                if (_hud != null) _hud.ShowToast($"{d.name}! +{35 + (lv - 1) * 8}% ATK & tăng tốc trong {_warCryTimer:F0}s!");
                break;
            }
            case "vital_surge":
            {
                int healAmt = Mathf.RoundToInt(_inventory.MaxHp * (0.35f + (lv - 1) * 0.07f));
                int stamAmt = 25 + (lv - 1) * 5;
                _inventory.RestoreVitals(healAmt, stamAmt, 0);
                SpawnRingBurst(playerPos, 0.35f, 1.90f, 0.48f, d.accentColor);
                if (_hud != null) _hud.ShowToast($"{d.name}! +{healAmt} HP  •  +{stamAmt} TL!");
                break;
            }
            case "dragon_cleave":
            {
                float mult = 3.00f + (lv - 1) * 0.40f;
                int hits = DealAreaDamage(playerPos, 3.4f, Mathf.RoundToInt(atk * mult), d.name, 0.65f, out bool anyCrit);
                SpawnRingBurst(playerPos, 0.70f, 3.75f, 0.46f, new Color(1f, 0.35f, 0.14f, 1f));
                SpawnRingBurst(playerPos, 0.35f, 2.30f, 0.32f, new Color(1f, 0.88f, 0.30f, 1f));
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

    private int DealAreaDamage(Vector2 centerLocal, float radius, int baseSkillDmg, string skillLabel, float knockDist, out bool anyCrit)
    {
        anyCrit = false;
        int hits = 0;
        Transform myParent = transform.parent;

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
                if (l.TakeSkillDamage(dmg, diff.normalized * knockDist, skillLabel)) hits++;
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
                if (c.TakeSkillDamage(dmg, diff.normalized * knockDist, skillLabel)) hits++;
            }
        }

        return hits;
    }

    private void EnsureAuraRenderer()
    {
        if (_activeAuraSr != null) return;
        GameObject go = new GameObject("SkillAuraVFX");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        _activeAuraSr = go.AddComponent<SpriteRenderer>();
        _activeAuraSr.sprite = _ringSprite;
        _activeAuraSr.enabled = false;
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        if (psr != null && psr.sharedMaterial != null)
            _activeAuraSr.sharedMaterial = psr.sharedMaterial;
    }

    private void UpdateAuraVisual()
    {
        if (_activeAuraSr == null) return;
        bool show = _aegisTimer > 0f || _warCryTimer > 0f;
        _activeAuraSr.enabled = show;
        if (!show) return;
        float pulse = 1.0f + 0.08f * Mathf.Sin(Time.time * 7f);
        Color c = _aegisTimer > 0f
            ? new Color(1f, 0.86f, 0.32f, 0.58f)
            : new Color(1f, 0.42f, 0.24f, 0.52f);
        _activeAuraSr.color = c;
        _activeAuraSr.transform.localScale = Vector3.one * (1.28f * pulse);
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        _activeAuraSr.sortingOrder = (psr != null ? psr.sortingOrder : 0) + 1;
    }

    private void SpawnRingBurst(Vector2 localPos, float startScale, float endScale, float life, Color color)
    {
        if (transform.parent == null || _ringSprite == null) return;
        GameObject go = new GameObject("SkillBurstVFX");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y + 0.22f, 0f);
        go.transform.localScale = Vector3.one * startScale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _ringSprite;
        sr.color = color;
        SpriteRenderer psr = GetComponentInChildren<SpriteRenderer>();
        if (psr != null && psr.sharedMaterial != null) sr.sharedMaterial = psr.sharedMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(localPos.y * 100f) + 60;
        _bursts.Add(new BurstFx { go = go, sr = sr, age = 0f, life = life, startScale = startScale, endScale = endScale, color = color });
    }

    private void UpdateBurstFx()
    {
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            BurstFx fx = _bursts[i];
            fx.age += Time.deltaTime;
            if (fx.go == null || fx.age >= fx.life)
            {
                if (fx.go != null) Destroy(fx.go);
                _bursts.RemoveAt(i);
                continue;
            }
            float t = fx.age / fx.life;
            float ease = 1f - (1f - t) * (1f - t);
            fx.go.transform.localScale = Vector3.one * Mathf.Lerp(fx.startScale, fx.endScale, ease);
            fx.sr.color = new Color(fx.color.r, fx.color.g, fx.color.b, fx.color.a * (1f - t));
        }
    }

    private void OnGUI()
    {
        if (_inventory == null || GameTitleMenu25D.IsOverlayOpen) return;
        if (_hud != null && (_hud.IsAnyPanelOpen || _hud.IsHiddenForTitle)) return;
        if (!HasVisitedFantasia || MobileControls25D.IsVisible) { _skillBarBounds = Rect.zero; return; }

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

        int n = SkillDefs.Length;
        float gap = safe.width < 600f ? 4f : 6f;
        float leftOccupied = GameHUD25D.LastQuickSlotRightX > 0f ? (GameHUD25D.LastQuickSlotRightX - safe.x + 10f) : 84f;
        float rightOccupied = safe.width >= 820f ? 296f : 14f;
        float maxBarW = Mathf.Max(216f, safe.width - (safe.width >= 640f ? Mathf.Max(leftOccupied, rightOccupied) * 2f : 24f));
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

        int hovered = -1;
        for (int i = 0; i < n; i++)
        {
            SkillDef d = SkillDefs[i];
            int lv = GetSkillLevel(d.id);
            float cd = GetCooldownRemaining(d.id);
            bool unlocked = lv > 0;
            bool enoughMp = _inventory.Mp >= d.mpCost;

            Rect sr = new Rect(bar.x + 6f + i * (slotSz + gap), bar.y + 6f, slotSz, slotSz);
            bool hover = Event.current != null && sr.Contains(Event.current.mousePosition);
            if (hover) hovered = i;

            Texture2D bdr = !unlocked ? _borderCol : (hover ? _cyanBorder : (cd <= 0f && enoughMp ? _goldBorder : _borderCol));
            DrawBordered(sr, _slotBg, bdr, hover ? 2f : 1.2f);

            Texture2D icon = GetIcon(d.id);
            if (icon != null)
            {
                Color pc = GUI.color;
                GUI.color = unlocked ? (enoughMp ? Color.white : new Color(0.62f, 0.68f, 0.85f, 0.8f)) : new Color(0.45f, 0.45f, 0.50f, 0.65f);
                GUI.DrawTexture(new Rect(sr.x + 3f, sr.y + 3f, sr.width - 6f, sr.height - 6f), icon, ScaleMode.ScaleToFit, true);
                GUI.color = pc;
            }

            if (!unlocked)
            {
                GUI.DrawTexture(new Rect(sr.x + 2f, sr.y + 2f, sr.width - 4f, sr.height - 4f), _lockedOverlay);
                GUI.Label(sr, "🔒", _cdStyle);
            }
            else if (cd > 0f)
            {
                float ratio = Mathf.Clamp01(cd / Mathf.Max(0.1f, d.cooldown));
                float ch = (sr.height - 4f) * ratio;
                GUI.DrawTexture(new Rect(sr.x + 2f, sr.yMax - 2f - ch, sr.width - 4f, ch), _cdOverlay);
                GUI.Label(sr, $"{cd:F1}", _cdStyle);
            }

            Rect kp = new Rect(sr.x + 2f, sr.y + 2f, 14f, 14f);
            GUI.DrawTexture(kp, _keyBg);
            GUI.Label(kp, d.hotkeyNum.ToString(), _keyStyle);

            if (unlocked)
            {
                GUI.Label(new Rect(sr.x, sr.yMax - 14f, sr.width - 3f, 13f), $"L{lv}", _lvStyle);
            }

            if (GUI.Button(sr, GUIContent.none, GUIStyle.none))
            {
                CastSkillByIndex(i);
            }
        }

        if (hovered >= 0)
        {
            SkillDef hd = SkillDefs[hovered];
            int hlv = GetSkillLevel(hd.id);
            string tip = hlv > 0
                ? $"[{hd.hotkeyNum}] {hd.name} Lv.{hlv}  •  {hd.mpCost} MP  •  {hd.cooldown:F1}s  —  {GetScaledEffectLabel(hd, hlv)}"
                : $"[{hd.hotkeyNum}] {hd.name} (Khóa — mở bằng 1 SP hoặc {hd.unlockGoldCost} G trong [I])";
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

    private static Texture2D BuildRingTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float outer = Mathf.Clamp01((0.94f - d) / 0.14f);
                float inner = Mathf.Clamp01((d - 0.62f) / 0.16f);
                float glow = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / 0.22f);
                float a = Mathf.Clamp01(outer * inner * 1.1f + glow * 0.25f);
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
