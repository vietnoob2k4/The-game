using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moored tropical sailboat on FantasiaBeachMap25D ("Bãi Biển Thiên Đường").
/// Players can board from the wooden piers or shoreline, sail across the open turquoise &amp;
/// sapphire ocean in 4 isometric directions (WASD / Arrows / Mobile Joystick), and disembark
/// back onto any pier or sandy beach edge. Visual bobbing &amp; animated foam wakes live on
/// child renderers so collision coordinates stay rock-solid.
/// </summary>
[DisallowMultipleComponent]
public class SailboatRide25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FantasiaBeachMap25D beachMap;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private Material spriteMaterial;

    [Header("Tuning")]
    [SerializeField, Min(0.6f)] private float interactRadius = 2.25f;
    [SerializeField, Min(1f)] private float sailSpeed = 4.6f;
    [SerializeField] private float visualScale = 0.88f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private PlayerSpriteAnimator25D.FacingDirection facing = PlayerSpriteAnimator25D.FacingDirection.SW;

    private Transform _visualTransform;
    private SpriteRenderer _boatSr;
    private SpriteRenderer _wakeSr;
    private Sprite _spSE, _spSW, _spNE, _spNW, _spWake;
    private readonly List<Texture2D> _loadedTextures = new List<Texture2D>();
    private readonly List<Sprite> _createdSprites = new List<Sprite>();

    private bool _isSailing;
    private float _wavePhase;
    private float _wakeSpawnTimer;
    private Vector3 _lastBoatPos;

    private class WakeRipple
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float age;
        public float life;
        public float startScale;
        public float endScale;
    }
    private readonly List<WakeRipple> _ripples = new List<WakeRipple>();

    public bool IsSailing => _isSailing;

    public void Initialize(FantasiaBeachMap25D map, Material mat, PlayerSpriteAnimator25D.FacingDirection startFacing = PlayerSpriteAnimator25D.FacingDirection.SW)
    {
        beachMap = map;
        spriteMaterial = mat;
        facing = startFacing;
        ResolveRefs();
        EnsureVisuals();
        ApplyBoatSprite();
        UpdateDepthSort();
    }

    private void Awake()
    {
        _wavePhase = Random.Range(0f, Mathf.PI * 2f);
        ResolveRefs();
        LoadSprites();
        EnsureVisuals();
        ApplyBoatSprite();
        UpdateDepthSort();
        _lastBoatPos = transform.localPosition;
    }

    private void OnDisable()
    {
        // Safety: if player teleports or leaves Beach while aboard, restore visibility & walk mode
        if (_isSailing)
        {
            ForceRestorePlayerOnLeave();
        }
        ClearRipples();
    }

    private void OnDestroy()
    {
        if (_isSailing)
        {
            ForceRestorePlayerOnLeave();
        }
        ClearRipples();
        for (int i = 0; i < _createdSprites.Count; i++)
        {
            if (_createdSprites[i] != null) Destroy(_createdSprites[i]);
        }
        _createdSprites.Clear();
    }

    private void ForceRestorePlayerOnLeave()
    {
        _isSailing = false;
        if (playerRenderer != null) playerRenderer.enabled = true;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(false);
        if (playerMover != null) playerMover.SetSailingMode(false, 2.6f, null);
    }

    private void ResolveRefs()
    {
        if (beachMap == null) beachMap = GetComponentInParent<FantasiaBeachMap25D>();
        if (playerMover == null) playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (playerTransform == null && playerMover != null) playerTransform = playerMover.transform;
        if (playerRenderer == null && playerTransform != null) playerRenderer = playerTransform.GetComponentInChildren<SpriteRenderer>();
        if (playerAnimator == null && playerMover != null) playerAnimator = playerMover.GetComponent<PlayerSpriteAnimator25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void LoadSprites()
    {
        if (_spSE != null) return;
        _spSE = LoadResSprite("FantasiaBeach/sailboat_se", 100f, new Vector2(0.5f, 0.24f));
        _spSW = LoadResSprite("FantasiaBeach/sailboat_sw", 100f, new Vector2(0.5f, 0.24f));
        _spNE = LoadResSprite("FantasiaBeach/sailboat_ne", 100f, new Vector2(0.5f, 0.24f));
        _spNW = LoadResSprite("FantasiaBeach/sailboat_nw", 100f, new Vector2(0.5f, 0.24f));
        _spWake = LoadResSprite("FantasiaBeach/sailboat_wake", 100f, new Vector2(0.5f, 0.5f));
    }

    private Sprite LoadResSprite(string path, float ppu, Vector2 pivot)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        _loadedTextures.Add(tex);
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
        _createdSprites.Add(sp);
        return sp;
    }

    private void EnsureVisuals()
    {
        LoadSprites();
        if (_visualTransform == null)
        {
            Transform existing = transform.Find("BoatVisual");
            if (existing != null)
            {
                _visualTransform = existing;
                _boatSr = existing.GetComponent<SpriteRenderer>();
            }
            else
            {
                GameObject go = new GameObject("BoatVisual");
                go.transform.SetParent(transform, false);
                _visualTransform = go.transform;
                _boatSr = go.AddComponent<SpriteRenderer>();
            }
        }
        if (_boatSr != null)
        {
            _boatSr.transform.localScale = Vector3.one * visualScale;
            if (spriteMaterial != null) _boatSr.sharedMaterial = spriteMaterial;
        }

        if (_wakeSr == null)
        {
            Transform existingW = transform.Find("BoatWaterRing");
            if (existingW != null) _wakeSr = existingW.GetComponent<SpriteRenderer>();
            else
            {
                GameObject wg = new GameObject("BoatWaterRing");
                wg.transform.SetParent(transform, false);
                _wakeSr = wg.AddComponent<SpriteRenderer>();
            }
        }
        if (_wakeSr != null)
        {
            _wakeSr.sprite = _spWake;
            if (spriteMaterial != null) _wakeSr.sharedMaterial = spriteMaterial;
            _wakeSr.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            _wakeSr.transform.localScale = Vector3.one * (visualScale * 0.88f);
        }
    }

    private bool IsSameZoneAsPlayer()
    {
        if (playerTransform == null) return false;
        return playerTransform.parent == transform.parent || playerTransform.root == transform.root;
    }

    private void Update()
    {
        ResolveRefs();
        UpdateRipples(Time.deltaTime);

        if (!gameObject.activeInHierarchy || beachMap == null || playerTransform == null)
        {
            return;
        }

        _wavePhase += Time.deltaTime;
        bool moving = false;

        if (_isSailing)
        {
            if (!IsSameZoneAsPlayer())
            {
                ForceRestorePlayerOnLeave();
                return;
            }

            Vector2 prevPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
            transform.localPosition = playerTransform.localPosition;
            Vector2 curPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
            moving = (curPos - prevPos).sqrMagnitude > 0.00001f;

            UpdateSailingFacing();
            ApplyBoatSprite();

            if (moving)
            {
                _wakeSpawnTimer -= Time.deltaTime;
                if (_wakeSpawnTimer <= 0f)
                {
                    _wakeSpawnTimer = 0.22f;
                    Vector2 sternOffset = GetSternOffset();
                    SpawnWakeRipple(curPos + sternOffset);
                }
            }

            if (hud == null || !hud.IsAnyPanelOpen)
            {
                bool canDock = TryFindDisembarkSpot(out _);
                string label = canDock ? "Xuống thuyền buồm (Cập bến)" : "Lái lại gần bờ / cầu để cập bến";
                InteractionMenu25D.EnsureInstance(hud).Register(this, label, TryDismount);
            }
        }
        else
        {
            if (IsSameZoneAsPlayer() && (hud == null || !hud.IsAnyPanelOpen))
            {
                float dist = Vector2.Distance(
                    new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
                    new Vector2(transform.localPosition.x, transform.localPosition.y));
                if (dist <= interactRadius)
                {
                    InteractionMenu25D.EnsureInstance(hud).Register(this, "Lên thuyền buồm", TryMount);
                }
            }
        }

        AnimateHullWave(moving);
        UpdateDepthSort();
        _lastBoatPos = transform.localPosition;
    }

    private void AnimateHullWave(bool moving)
    {
        if (_visualTransform != null)
        {
            float bobAmp = moving ? 0.04f : 0.05f;
            float bobSpeed = moving ? 3.8f : 2.1f;
            float tiltAmp = moving ? 3.2f : 2.1f;
            _visualTransform.localPosition = new Vector3(0f, Mathf.Sin(_wavePhase * bobSpeed) * bobAmp, 0f);
            _visualTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_wavePhase * (bobSpeed * 0.75f)) * tiltAmp);
        }
        if (_wakeSr != null)
        {
            float pulse = 0.90f + Mathf.Sin(_wavePhase * 2.6f) * 0.08f;
            _wakeSr.transform.localScale = new Vector3(visualScale * pulse, visualScale * pulse * 0.92f, 1f);
            _wakeSr.color = new Color(1f, 1f, 1f, moving ? 0.85f : 0.50f);
        }
    }

    private Vector2 GetSternOffset()
    {
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SE: return new Vector2(-0.34f, 0.16f);
            case PlayerSpriteAnimator25D.FacingDirection.SW: return new Vector2( 0.34f, 0.16f);
            case PlayerSpriteAnimator25D.FacingDirection.NE: return new Vector2(-0.34f, -0.14f);
            default:                                          return new Vector2( 0.34f, -0.14f);
        }
    }

    private void TryMount()
    {
        if (_isSailing || beachMap == null || playerTransform == null || playerMover == null) return;
        if (playerMover.IsRiding)
        {
            if (hud != null) hud.ShowToast("Hãy xuống phương tiện hiện tại trước!");
            return;
        }

        _isSailing = true;
        if (TargetLockSystem25D.Instance != null) TargetLockSystem25D.Instance.ClearLock(false);
        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(true);

        // Snap player cleanly to boat water coordinate (already guaranteed sailable)
        playerTransform.localPosition = transform.localPosition;
        playerMover.SetSailingMode(true, sailSpeed, beachMap);
        ApplyBoatSprite();
        UpdateDepthSort();
        GameAudioManager25D.PlayVehicleMount();

        if (hud != null) hud.ShowToast("Đang giương buồm ra khơi! Lái lại gần cầu gỗ / bờ cát để cập bến.", 3.0f);
    }

    private void TryDismount()
    {
        if (!_isSailing || beachMap == null || playerTransform == null || playerMover == null) return;
        if (!TryFindDisembarkSpot(out Vector2 exitPos))
        {
            if (hud != null) hud.ShowToast("Hãy lái thuyền lại gần cầu gỗ hoặc bờ cát để cập bến!", 2.4f);
            return;
        }

        _isSailing = false;
        playerTransform.localPosition = new Vector3(exitPos.x, exitPos.y, 0f);
        if (playerRenderer != null) playerRenderer.enabled = true;
        if (playerAnimator != null)
        {
            playerAnimator.SetWeaponVisualHidden(false);
            playerAnimator.SetFacing(facing);
        }
        playerMover.SetSailingMode(false, 2.6f, null);
        playerMover.UpdatePlaneDepthSort();
        GameAudioManager25D.PlayVehicleMount();

        ApplyBoatSprite();
        UpdateDepthSort();
        if (hud != null) hud.ShowToast("Đã cập bến an toàn!", 2.0f);
    }

    private bool TryFindDisembarkSpot(out Vector2 exitPos)
    {
        Vector2 boatPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        float[] radii = { 0.85f, 1.35f, 1.85f, 2.35f, 2.85f };
        for (int r = 0; r < radii.Length; r++)
        {
            float rad = radii[r];
            for (int i = 0; i < 12; i++)
            {
                float ang = i * (Mathf.PI * 2f / 12f);
                Vector2 cand = boatPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.65f);
                if (beachMap.IsWalkableLocal(cand))
                {
                    exitPos = cand;
                    return true;
                }
            }
        }
        exitPos = boatPos;
        return false;
    }

    private void UpdateSailingFacing()
    {
        float x = 0f, y = 0f;
        Vector2 touchMove = MobileControls25D.MoveInput;
        if (touchMove.sqrMagnitude > 0.01f)
        {
            x = touchMove.x;
            y = touchMove.y;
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

    private void ApplyBoatSprite()
    {
        if (_boatSr == null) return;
        Sprite s = facing switch
        {
            PlayerSpriteAnimator25D.FacingDirection.SE => _spSE,
            PlayerSpriteAnimator25D.FacingDirection.SW => _spSW,
            PlayerSpriteAnimator25D.FacingDirection.NE => _spNE,
            _ => _spNW
        };
        if (s != null && _boatSr.sprite != s)
        {
            _boatSr.sprite = s;
        }
    }

    private void UpdateDepthSort()
    {
        int order = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        if (_boatSr != null) _boatSr.sortingOrder = order;
        if (_wakeSr != null) _wakeSr.sortingOrder = order - 2;
    }

    private void SpawnWakeRipple(Vector2 localPos)
    {
        if (_spWake == null || transform.parent == null) return;
        GameObject go = new GameObject("SailboatWakeRipple");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _spWake;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(localPos.y * sortScale) - 4;
        sr.color = new Color(1f, 1f, 1f, 0.55f);
        _ripples.Add(new WakeRipple
        {
            go = go,
            sr = sr,
            age = 0f,
            life = 0.85f,
            startScale = visualScale * 0.34f,
            endScale = visualScale * 1.15f
        });
    }

    private void UpdateRipples(float dt)
    {
        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            WakeRipple r = _ripples[i];
            r.age += dt;
            if (r.go == null || r.age >= r.life)
            {
                if (r.go != null) Destroy(r.go);
                _ripples.RemoveAt(i);
                continue;
            }
            float t = Mathf.Clamp01(r.age / r.life);
            float sc = Mathf.Lerp(r.startScale, r.endScale, t);
            r.go.transform.localScale = new Vector3(sc, sc * 0.86f, 1f);
            r.sr.color = new Color(1f, 1f, 1f, (1f - t) * 0.55f);
        }
    }

    private void ClearRipples()
    {
        for (int i = 0; i < _ripples.Count; i++)
        {
            if (_ripples[i].go != null) Destroy(_ripples[i].go);
        }
        _ripples.Clear();
    }
}
