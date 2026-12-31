using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared runtime spawner for procedural dungeon/adventure enemies backed by 8x4 Walk & Attack
/// sprite sheets in Assets/Resources/Enemies/. Mirrors FantasiaGrandPlainsMap25D.SpawnSlime
/// using WolfEnemy25D.ConfigureRuntime so enemies patrol, aggro, fight, drop gold/EXP,
/// depth-sort cleanly, and register automatically in GameArchiveUI25D.
/// </summary>
public static class DungeonEnemySpawner25D
{
    public struct SpawnDef
    {
        public string objectName;
        public string displayName;
        public string attackVerb;
        public string sheetKey;
        public bool isBoss;
        public Vector2 gridPos;
        public float scale;
        public int hp;
        public int damage;
        public int exp;
        public int gold;
        public float speed;
        public float patrolRad;
        public float aggroRad;
        public float leashRad;
        public float hitRad;
        public float hitCd;
        public float respawnMin;
        public float respawnMax;
    }

    private static readonly Dictionary<string, Sprite[][]> SheetCache = new Dictionary<string, Sprite[][]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        SheetCache.Clear();
    }

    private static Sprite[][] LoadAndSlice(string resourcePath)
    {
        if (SheetCache.TryGetValue(resourcePath, out Sprite[][] cached) && cached != null)
            return cached;

        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;

        int cw = tex.width / 8;
        int ch = tex.height / 4;
        // PNG rows: 0=SW (top), 1=SE, 2=NE, 3=NW (bottom)
        int[] rowY = { 3 * ch, 2 * ch, ch, 0 };
        bool isHd = tex.width >= 1200;
        Vector2 pivot = isHd ? new Vector2(0.5f, 18f / 189f) : new Vector2(0.5f, 12f / 128f);
        float ppu = isHd ? 140f : 100f;

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                Sprite s = Sprite.Create(
                    tex,
                    new Rect(c * cw, rowY[r], cw, ch),
                    pivot,
                    ppu,
                    0,
                    SpriteMeshType.FullRect
                );
                s.name = $"{resourcePath}_r{r}_c{c}";
                result[r][c] = s;
            }
        }
        SheetCache[resourcePath] = result;
        return result;
    }

    public static void EnsureEnemies(
        Transform mapRoot,
        string containerName,
        Func<float, float, Vector2> gridToLocal,
        Material spriteMaterial,
        SpawnDef[] defs)
    {
        if (mapRoot == null || defs == null || defs.Length == 0) return;
        if (mapRoot.Find(containerName) != null) return;

        PlayerMover25D player = UnityEngine.Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = UnityEngine.Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = UnityEngine.Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        if (spriteMaterial == null)
        {
            SpriteRenderer sr = mapRoot.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) spriteMaterial = sr.sharedMaterial;
        }

        GameObject container = new GameObject(containerName);
        container.transform.SetParent(mapRoot, false);

        for (int i = 0; i < defs.Length; i++)
        {
            SpawnDef d = defs[i];
            Sprite[][] walk = LoadAndSlice($"Enemies/{d.sheetKey}_WalkSheet");
            Sprite[][] atk = LoadAndSlice($"Enemies/{d.sheetKey}_AttackSheet");
            if (walk == null)
            {
                Debug.LogWarning($"[DungeonEnemySpawner25D] Missing walk sheet Enemies/{d.sheetKey}_WalkSheet");
                continue;
            }

            GameObject go = new GameObject(d.objectName);
            go.transform.SetParent(container.transform, false);
            Vector2 lp = gridToLocal(d.gridPos.x, d.gridPos.y);
            go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
            go.transform.localScale = Vector3.one * d.scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;

            WolfEnemy25D enemy = go.AddComponent<WolfEnemy25D>();
            enemy.ConfigureRuntime(
                displayName: d.displayName,
                verb: d.attackVerb,
                boss: d.isBoss,
                hp: d.hp,
                damage: d.damage,
                exp: d.exp,
                gold: d.gold,
                speed: d.speed,
                patrolRad: d.patrolRad,
                aggroRad: d.aggroRad,
                leashRad: d.leashRad,
                hitRad: d.hitRad,
                hitCooldown: d.hitCd,
                respawnMin: d.respawnMin,
                respawnMax: d.respawnMax,
                walkSE: walk[1], walkSW: walk[0], walkNE: walk[2], walkNW: walk[3],
                atkSE: atk != null ? atk[1] : null,
                atkSW: atk != null ? atk[0] : null,
                atkNE: atk != null ? atk[2] : null,
                atkNW: atk != null ? atk[3] : null,
                walkFps: 8.5f,
                atkFps: 12f,
                sr: sr,
                player: player != null ? player.transform : null,
                inv: inv,
                gameHud: hud
            );
        }
    }
}
