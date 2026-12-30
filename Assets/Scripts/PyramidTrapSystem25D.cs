using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Interactive 16-bit Pixel Art trap controller shared by both:
///   - Bên trong Kim Tự Tháp Sa Mạc (FantasiaPyramidInteriorMap25D)
///   - Bên trong Kim Tự Tháp Amazon (FantasiaAmazonPyramidMap25D)
/// Supports 3 classic temple trap archetypes with crisp visual telegraphs:
///   1. Spike          — cycles Idle -> Warning (glowing red holes) -> Active (steel spikes!)
///   2. FireJet        — cycles Idle -> Warning (ember glow) -> Active (roaring flame column!)
///   3. PressurePlate  — triggers instantly when stepped on (flashing skull + trap damage + cooldown)
/// Auto-loads all sprites from Resources/PyramidTraps/.
/// </summary>
[DisallowMultipleComponent]
public class PyramidTrapSystem25D : MonoBehaviour
{
    public enum TrapType
    {
        Spike = 0,
        FireJet = 1,
        PressurePlate = 2
    }

    private enum TrapPhase
    {
        Idle,
        Warn,
        Active
    }

    [System.Serializable]
    public struct TrapDef
    {
        public TrapType type;
        public Vector2 localPos;
        public float phaseOffset;
        public int damage;
        public float hitRadius;
        public string trapName;
    }

    private class LiveTrap
    {
        public TrapDef def;
        public SpriteRenderer sr;
        public float timer;
        public TrapPhase phase;
        public float plateCooldown;
    }

    private const string ResourcePrefix = "PyramidTraps/";
    private const string TrapContainerName = "PyramidTraps";

    private Sprite _spikeIdle, _spikeWarn, _spikeActive;
    private Sprite _fireIdle, _fireWarn, _fireActive;
    private Sprite _plateIdle, _platePressed;

    private readonly List<LiveTrap> _traps = new List<LiveTrap>();
    private PlayerMover25D _player;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;
    private float _hitInvulnTimer;

    private void EnsureSprites()
    {
        if (_spikeIdle == null) _spikeIdle = Resources.Load<Sprite>(ResourcePrefix + "trap_spikes_idle");
        if (_spikeWarn == null) _spikeWarn = Resources.Load<Sprite>(ResourcePrefix + "trap_spikes_warn");
        if (_spikeActive == null) _spikeActive = Resources.Load<Sprite>(ResourcePrefix + "trap_spikes_active");
        if (_fireIdle == null) _fireIdle = Resources.Load<Sprite>(ResourcePrefix + "trap_fire_idle");
        if (_fireWarn == null) _fireWarn = Resources.Load<Sprite>(ResourcePrefix + "trap_fire_warn");
        if (_fireActive == null) _fireActive = Resources.Load<Sprite>(ResourcePrefix + "trap_fire_active");
        if (_plateIdle == null) _plateIdle = Resources.Load<Sprite>(ResourcePrefix + "trap_plate_idle");
        if (_platePressed == null) _platePressed = Resources.Load<Sprite>(ResourcePrefix + "trap_plate_pressed");
    }

    public void SetupTraps(Transform mapParent, List<TrapDef> defs, Material spriteMaterial = null, float sortScale = 100f)
    {
        EnsureSprites();
        _traps.Clear();

        Transform old = mapParent.Find(TrapContainerName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        Transform root = new GameObject(TrapContainerName).transform;
        root.SetParent(mapParent, false);

        for (int i = 0; i < defs.Count; i++)
        {
            TrapDef def = defs[i];
            if (def.damage <= 0) def.damage = def.type == TrapType.FireJet ? 18 : 14;
            if (def.hitRadius <= 0f) def.hitRadius = 0.62f;

            GameObject go = new GameObject($"Trap_{def.type}_{i + 1}");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(def.localPos.x, def.localPos.y, 0f);
            go.transform.localScale = Vector3.one * 0.96f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = -16500 - Mathf.RoundToInt(def.localPos.y * sortScale * 0.1f);

            LiveTrap lt = new LiveTrap
            {
                def = def,
                sr = sr,
                timer = Mathf.Max(0f, def.phaseOffset),
                phase = TrapPhase.Idle,
                plateCooldown = 0f,
            };
            ApplySprite(lt);
            _traps.Add(lt);
        }
    }

    private void Update()
    {
        if (_traps.Count == 0) return;
        float dt = Time.deltaTime;
        if (_hitInvulnTimer > 0f) _hitInvulnTimer -= dt;

        // Only evaluate traps when the player is actually inside this pyramid root!
        if (_player == null) _player = FindAnyObjectByType<PlayerMover25D>();
        bool playerHere = _player != null && _player.transform.parent == transform;
        Vector2 pLocal = playerHere ? new Vector2(_player.transform.localPosition.x, _player.transform.localPosition.y) : Vector2.zero;

        for (int i = 0; i < _traps.Count; i++)
        {
            LiveTrap t = _traps[i];
            if (t.sr == null) continue;

            if (t.def.type == TrapType.PressurePlate)
            {
                if (t.plateCooldown > 0f)
                {
                    t.plateCooldown -= dt;
                    if (t.plateCooldown <= 0f)
                    {
                        t.phase = TrapPhase.Idle;
                        ApplySprite(t);
                    }
                }
                else if (playerHere && Vector2.Distance(pLocal, t.def.localPos) <= t.def.hitRadius)
                {
                    t.phase = TrapPhase.Active;
                    t.plateCooldown = 2.6f;
                    ApplySprite(t);
                    DamagePlayer(t.def.damage, string.IsNullOrEmpty(t.def.trapName) ? "Bẫy đá cổ đại" : t.def.trapName, true);
                }
                continue;
            }

            // Timed cyclic Spike & FireJet traps
            float idleDur = t.def.type == TrapType.FireJet ? 2.2f : 2.0f;
            float warnDur = t.def.type == TrapType.FireJet ? 0.80f : 0.72f;
            float activeDur = t.def.type == TrapType.FireJet ? 1.15f : 1.05f;
            float cycle = idleDur + warnDur + activeDur;

            t.timer = (t.timer + dt) % cycle;
            TrapPhase next;
            if (t.timer < idleDur) next = TrapPhase.Idle;
            else if (t.timer < idleDur + warnDur) next = TrapPhase.Warn;
            else next = TrapPhase.Active;

            if (next != t.phase)
            {
                t.phase = next;
                ApplySprite(t);
            }

            // Bring active spikes/flames slightly forward in sortingOrder so they visually erupt over floor tiles
            if (t.phase == TrapPhase.Active)
                t.sr.sortingOrder = -Mathf.RoundToInt(t.def.localPos.y * 100f) - 2;
            else
                t.sr.sortingOrder = -16500 - Mathf.RoundToInt(t.def.localPos.y * 10f);

            if (playerHere && t.phase == TrapPhase.Active && _hitInvulnTimer <= 0f)
            {
                if (Vector2.Distance(pLocal, t.def.localPos) <= t.def.hitRadius)
                {
                    string lbl = !string.IsNullOrEmpty(t.def.trapName)
                        ? t.def.trapName
                        : (t.def.type == TrapType.FireJet ? "Bẫy phun lửa" : "Bẫy gai sàn");
                    DamagePlayer(t.def.damage, lbl, false);
                }
            }
        }
    }

    private void ApplySprite(LiveTrap t)
    {
        switch (t.def.type)
        {
            case TrapType.Spike:
                t.sr.sprite = t.phase == TrapPhase.Active ? _spikeActive : (t.phase == TrapPhase.Warn ? _spikeWarn : _spikeIdle);
                break;
            case TrapType.FireJet:
                t.sr.sprite = t.phase == TrapPhase.Active ? _fireActive : (t.phase == TrapPhase.Warn ? _fireWarn : _fireIdle);
                break;
            case TrapType.PressurePlate:
                t.sr.sprite = t.phase == TrapPhase.Active ? _platePressed : _plateIdle;
                break;
        }
    }

    private void DamagePlayer(int rawDamage, string trapLabel, bool bypassInvuln)
    {
        if (!bypassInvuln && _hitInvulnTimer > 0f) return;
        _hitInvulnTimer = 1.05f;

        if (_inventory == null && _player != null)
            _inventory = _player.GetComponent<PlayerInventoryStatus25D>();
        if (_inventory == null)
            _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();

        int dealt = rawDamage;
        if (_inventory != null)
            dealt = _inventory.TakeDamage(rawDamage);

        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>();
        if (_hud != null)
            _hud.ShowToast($"⚠ Trúng {trapLabel}! -{dealt} HP", 1.8f);
    }
}
