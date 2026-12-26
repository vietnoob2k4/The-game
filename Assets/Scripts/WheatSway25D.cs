using UnityEngine;

/// <summary>
/// Animates golden wheat plots with:
/// 1. Gentle continuous wind ripple across the field (frame cycle + micro breeze tilt).
/// 2. Tactile parting/swaying spring physics whenever the player walks past or through the wheat
///    (stalks bend outward, squash slightly, ruffle frames faster, and kick up tiny golden chaff specks!).
/// </summary>
[DisallowMultipleComponent]
public class WheatSway25D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] swayFrames;
    [SerializeField, Min(0.2f)] private float fps = 2.6f;

    [Header("Interactive Rustle When Walking Through")]
    [SerializeField] private float brushRadius = 1.28f;
    [SerializeField] private float maxTiltDegrees = 15f;
    [SerializeField] private float maxPushOffset = 0.11f;
    [SerializeField] private float springStiffness = 38f;
    [SerializeField] private float springDamping = 6.2f;

    private static Transform _cachedPlayer;
    private static Sprite _chaffSprite;
    private static Vector2 _prevPlayerLocal;
    private static int _lastPlayerTrackFrame = -1;
    private static float _playerSpeed;

    private float _phaseOffset;
    private float _frameTime;
    private Vector3 _baseLocalPos;
    private Vector3 _baseLocalScale;
    private Color _baseColor = Color.white;
    private bool _capturedBase;

    // Damped spring state for parting sway
    private float _bend;
    private float _bendVel;
    private float _pushX;
    private float _pushY;
    private float _chaffCooldown;
    private float _energy;

    public void Setup(SpriteRenderer sr, Sprite[] frames, float phase)
    {
        spriteRenderer = sr;
        swayFrames = frames;
        _phaseOffset = phase;
        CaptureBase();
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        CaptureBase();
        if (Mathf.Approximately(_phaseOffset, 0f))
        {
            _phaseOffset = _baseLocalPos.x * 0.65f + _baseLocalPos.y * 0.45f;
        }
    }

    private void CaptureBase()
    {
        if (_capturedBase) return;
        _baseLocalPos = transform.localPosition;
        _baseLocalScale = transform.localScale;
        if (spriteRenderer != null) _baseColor = spriteRenderer.color;
        _capturedBase = true;
    }

    private static void EnsureSharedTracking()
    {
        if (_cachedPlayer == null)
        {
            PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>();
            if (mover != null) _cachedPlayer = mover.transform;
        }
        if (_cachedPlayer != null && Time.frameCount != _lastPlayerTrackFrame)
        {
            Vector2 now = new Vector2(_cachedPlayer.localPosition.x, _cachedPlayer.localPosition.y);
            if (_lastPlayerTrackFrame >= 0 && Time.deltaTime > 0.0001f)
            {
                _playerSpeed = Mathf.Clamp((now - _prevPlayerLocal).magnitude / Time.deltaTime, 0f, 5f);
            }
            else
            {
                _playerSpeed = 0f;
            }
            _prevPlayerLocal = now;
            _lastPlayerTrackFrame = Time.frameCount;
        }
    }

    private void Update()
    {
        if (!_capturedBase) CaptureBase();
        EnsureSharedTracking();

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // 1. Check proximity to player walking inside the same parent map
        float targetBend = 0f;
        float targetPushX = 0f;
        float targetPushY = 0f;
        float brushFactor = 0f;

        Transform myMapRoot = transform.parent != null ? transform.parent.parent : null;
        Transform mapParent = myMapRoot != null ? myMapRoot.parent : null;
        if (_cachedPlayer != null && mapParent != null && _cachedPlayer.parent == mapParent && _cachedPlayer.gameObject.activeInHierarchy)
        {
            Vector2 pPos = new Vector2(_cachedPlayer.localPosition.x, _cachedPlayer.localPosition.y);
            Vector2 delta = new Vector2(_baseLocalPos.x, _baseLocalPos.y) - pPos;
            float dist = delta.magnitude;
            if (dist < brushRadius)
            {
                float norm = 1f - (dist / brushRadius);
                float moveBoost = 0.55f + Mathf.Clamp01(_playerSpeed * 0.45f) * 0.85f;
                brushFactor = Mathf.Clamp01(norm * moveBoost);
                Vector2 dir = dist > 0.02f ? delta / dist : Vector2.right;
                // Tilt away horizontally (rotate negative Z leans right, positive Z leans left)
                targetBend = -Mathf.Clamp(dir.x * 1.15f + 0.15f * Mathf.Sign(dir.x == 0f ? 1f : dir.x), -1f, 1f) * maxTiltDegrees * brushFactor;
                targetPushX = dir.x * maxPushOffset * brushFactor;
                targetPushY = dir.y * maxPushOffset * 0.42f * brushFactor;

                // Spawn delicate golden chaff/pollen specks when walking briskly through stalks
                _chaffCooldown -= dt;
                if (_playerSpeed > 0.35f && norm > 0.32f && _chaffCooldown <= 0f)
                {
                    _chaffCooldown = 0.30f;
                    SpawnChaffBurst(pPos + delta * 0.35f);
                }
            }
        }

        // 2. Smooth ambient wind wave + damped spring recovery
        float breeze = Mathf.Sin(Time.time * 1.75f + _phaseOffset) * 2.1f;
        float desiredAngle = breeze + targetBend;
        float force = (desiredAngle - _bend) * springStiffness;
        _bendVel += force * dt;
        _bendVel *= Mathf.Exp(-springDamping * dt);
        _bend += _bendVel * dt;

        _pushX = Mathf.Lerp(_pushX, targetPushX, Mathf.Clamp01(dt * 12f));
        _pushY = Mathf.Lerp(_pushY, targetPushY, Mathf.Clamp01(dt * 12f));
        _energy = Mathf.Lerp(_energy, brushFactor, Mathf.Clamp01(dt * 10f));

        // 3. Apply transform (grounded tilt + parting shift + subtle squash!)
        transform.localPosition = new Vector3(_baseLocalPos.x + _pushX, _baseLocalPos.y + _pushY, _baseLocalPos.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, _bend);
        float squash = 1f - 0.12f * _energy;
        float widen = 1f + 0.06f * _energy;
        transform.localScale = new Vector3(_baseLocalScale.x * widen, _baseLocalScale.y * squash, _baseLocalScale.z);

        // 4. Advance sprite-frame ruffle faster when disturbed!
        if (spriteRenderer != null)
        {
            if (_energy > 0.02f)
            {
                Color hi = new Color(
                    Mathf.Min(1f, _baseColor.r + 0.08f * _energy),
                    Mathf.Min(1f, _baseColor.g + 0.06f * _energy),
                    _baseColor.b,
                    _baseColor.a
                );
                spriteRenderer.color = hi;
            }
            else if (spriteRenderer.color != _baseColor)
            {
                spriteRenderer.color = _baseColor;
            }

            if (swayFrames != null && swayFrames.Length >= 2)
            {
                _frameTime += dt * (fps * (1f + _energy * 3.8f));
                int idx = Mathf.FloorToInt(_frameTime + _phaseOffset) % swayFrames.Length;
                if (idx < 0) idx += swayFrames.Length;
                Sprite s = swayFrames[idx];
                if (s != null && spriteRenderer.sprite != s)
                {
                    spriteRenderer.sprite = s;
                }
            }
        }
    }

    private void SpawnChaffBurst(Vector2 localPos)
    {
        if (transform.parent == null) return;
        EnsureChaffSprite();
        int count = Random.Range(2, 4);
        for (int i = 0; i < count; i++)
        {
            GameObject speck = new GameObject("WheatChaff");
            speck.transform.SetParent(transform.parent, false);
            speck.transform.localPosition = new Vector3(
                localPos.x + Random.Range(-0.22f, 0.22f),
                localPos.y + Random.Range(0.08f, 0.34f),
                0f
            );
            speck.transform.localScale = Vector3.one * Random.Range(0.8f, 1.35f);
            SpriteRenderer sr = speck.AddComponent<SpriteRenderer>();
            sr.sprite = _chaffSprite;
            if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            {
                sr.sharedMaterial = spriteRenderer.sharedMaterial;
            }
            sr.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 0) + 120;
            WheatChaffParticle p = speck.AddComponent<WheatChaffParticle>();
            p.Launch(new Vector2(Random.Range(-0.55f, 0.55f), Random.Range(0.45f, 0.95f)));
        }
    }

    private static void EnsureChaffSprite()
    {
        if (_chaffSprite != null) return;
        Texture2D tex = new Texture2D(4, 2, TextureFormat.RGBA32, false);
        Color gold = new Color(0.98f, 0.86f, 0.42f, 0.95f);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, gold);
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        _chaffSprite = Sprite.Create(tex, new Rect(0, 0, 4, 2), new Vector2(0.5f, 0.5f), 100f);
    }

    private class WheatChaffParticle : MonoBehaviour
    {
        private Vector2 _vel;
        private float _life = 0.55f;
        private float _age;
        private SpriteRenderer _sr;

        public void Launch(Vector2 vel)
        {
            _vel = vel;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _life)
            {
                Destroy(gameObject);
                return;
            }
            _vel.y -= 1.05f * dt;
            _vel.x *= Mathf.Exp(-1.8f * dt);
            Vector3 p = transform.localPosition;
            transform.localPosition = new Vector3(p.x + _vel.x * dt, p.y + _vel.y * dt, p.z);
            transform.Rotate(0f, 0f, 220f * dt);
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.Clamp01(1f - (_age / _life)) * 0.95f;
                _sr.color = c;
            }
        }
    }
}
