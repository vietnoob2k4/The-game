using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Places all NPCs listed in Resources/FantasiaReserveVault/assigned_npcs_manifest.json
/// into their target map roots (reparenting baked Reserve Vault objects in-place to avoid
/// duplicating textures/sprites, or loading from Resources/ for runtime-only Vault entries).
/// Safe to call multiple times (idempotent) from ZoneTransitionManager25D and GameArchiveUI25D.
/// </summary>
public static class AssignedNpcSpawner25D
{
    private const string ManifestResourcePath = "FantasiaReserveVault/assigned_npcs_manifest";
    private const string VaultRootName = "FantasiaReserveVaultRoot";
    private const float SortScale = 100f;

    [System.Serializable]
    private class AssignedNpcEntry
    {
        public string objectName;
        public string displayName;
        public string role;
        public string sourceType;
        public string resourcePath;
        public string targetRootName;
        public string sceneRootName;
        public string targetMapName;
        public float gridX;
        public float gridY;
        public float localX;
        public float localY;
        public float scale = 0.45f;
        public string facing = "SE";
        public string[] dialogueLines;
    }

    [System.Serializable]
    private class AssignedNpcManifest
    {
        public AssignedNpcEntry[] npcs;
    }

    private static bool _applied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _applied = false;
    }

    public static void EnsureAssignedNpcs(bool forceRetry = false)
    {
        if (_applied && !forceRetry) return;

        TextAsset manifestAsset = Resources.Load<TextAsset>(ManifestResourcePath);
        if (manifestAsset == null || string.IsNullOrEmpty(manifestAsset.text))
        {
            return;
        }

        AssignedNpcManifest manifest = JsonUtility.FromJson<AssignedNpcManifest>(manifestAsset.text);
        if (manifest == null || manifest.npcs == null || manifest.npcs.Length == 0)
        {
            _applied = true;
            return;
        }

        Dictionary<string, GameObject> roots = CollectSceneRoots();
        if (roots.Count == 0)
        {
            // During early Awake() in Unity, sc.isLoaded can still be false; retry cleanly in Start().
            return;
        }
        roots.TryGetValue(VaultRootName, out GameObject vaultRootGo);
        Transform vaultRoot = vaultRootGo != null ? vaultRootGo.transform : null;

        PlayerMover25D pc = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        Transform playerTf = pc != null ? pc.transform : null;
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        Dictionary<Transform, Material> materialCache = new Dictionary<Transform, Material>();
        Material fallbackMat = null;
        if (vaultRoot != null)
        {
            SpriteRenderer vsr = vaultRoot.GetComponentInChildren<SpriteRenderer>(true);
            if (vsr != null) fallbackMat = vsr.sharedMaterial;
        }

        int missingRoots = 0;
        for (int i = 0; i < manifest.npcs.Length; i++)
        {
            AssignedNpcEntry e = manifest.npcs[i];
            if (e == null || string.IsNullOrEmpty(e.objectName)) continue;

            string rootKey = !string.IsNullOrEmpty(e.sceneRootName) ? e.sceneRootName : e.targetRootName;
            if (!roots.TryGetValue(rootKey, out GameObject targetGo) || targetGo == null)
            {
                if (!roots.TryGetValue(e.targetRootName, out targetGo) || targetGo == null)
                {
                    missingRoots++;
                    continue;
                }
            }

            Transform targetRoot = targetGo.transform;
            if (targetRoot.Find(e.objectName) != null) continue;

            Material targetMat = ResolveTargetMaterial(targetRoot, materialCache, fallbackMat);
            NeighborNPC25D.DefaultFacing facing = ParseFacing(e.facing);
            float sc = e.scale > 0.05f ? e.scale : 0.45f;
            float radius = sc >= 0.56f ? 0.95f : 1.15f;

            // 1. Reparent baked GameObject from FantasiaReserveVaultRoot (preserves baked sprites & avoids dupes)
            Transform baked = vaultRoot != null ? vaultRoot.Find(e.objectName) : null;
            if (baked != null)
            {
                baked.SetParent(targetRoot, false);
                baked.localPosition = new Vector3(e.localX, e.localY, 0f);
                baked.localRotation = Quaternion.identity;
                baked.localScale = new Vector3(sc, sc, 1f);
                baked.gameObject.SetActive(true);

                SpriteRenderer sr = baked.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (targetMat != null) sr.sharedMaterial = targetMat;
                    sr.sortingOrder = -Mathf.RoundToInt(e.localY * SortScale)
                        + ModernCityWorld25D.GetSortOrderOffset(targetRoot);
                }

                NeighborNPC25D npc = baked.GetComponent<NeighborNPC25D>();
                if (npc != null)
                {
                    npc.ReassignToMap(playerTf, inv, hud, e.displayName, e.dialogueLines, facing, radius);
                    npc.EnableFreeRoam();
                }
                continue;
            }

            // 2. Spawn runtime-only Vault NPC from Resources/
            if (string.IsNullOrEmpty(e.resourcePath)) continue;
            Texture2D tex = Resources.Load<Texture2D>(e.resourcePath);
            if (tex == null)
            {
                Debug.LogWarning($"[AssignedNpcSpawner25D] Missing texture at Resources/{e.resourcePath} for {e.objectName}");
                continue;
            }

            const int cols = 8;
            const int rows = 4;
            const float ppu = 120f;
            const float bottomPadPx = 6f;

            int cw = tex.width / cols;
            int ch = tex.height / rows;
            Vector2 pivot = new Vector2(0.5f, bottomPadPx / ch);

            Sprite[] walkSE = new Sprite[cols];
            Sprite[] walkSW = new Sprite[cols];
            Sprite[] walkNE = new Sprite[cols];
            Sprite[] walkNW = new Sprite[cols];
            for (int c = 0; c < cols; c++)
            {
                walkSE[c] = Sprite.Create(tex, new Rect(c * cw, ch * 3, cw, ch), pivot, ppu);
                walkSW[c] = Sprite.Create(tex, new Rect(c * cw, ch * 2, cw, ch), pivot, ppu);
                walkNE[c] = Sprite.Create(tex, new Rect(c * cw, ch * 1, cw, ch), pivot, ppu);
                walkNW[c] = Sprite.Create(tex, new Rect(c * cw, 0, cw, ch), pivot, ppu);
            }

            GameObject go = new GameObject(e.objectName);
            go.transform.SetParent(targetRoot, false);
            go.transform.localPosition = new Vector3(e.localX, e.localY, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sc, sc, 1f);

            SpriteRenderer newSr = go.AddComponent<SpriteRenderer>();
            newSr.sprite = GetFacingSprite(facing, walkSE[0], walkSW[0], walkNE[0], walkNW[0]);
            if (targetMat != null) newSr.sharedMaterial = targetMat;
            newSr.sortingOrder = -Mathf.RoundToInt(e.localY * SortScale)
                + ModernCityWorld25D.GetSortOrderOffset(targetRoot);

            NeighborNPC25D newNpc = go.AddComponent<NeighborNPC25D>();
            string[] lines = (e.dialogueLines != null && e.dialogueLines.Length > 0)
                ? e.dialogueLines
                : new[] { $"{e.displayName}: Chào mừng bạn đến với {e.targetMapName}!" };
            newNpc.ConfigureTalkNpc(
                newSr, playerTf, inv, hud,
                e.displayName,
                walkSE[0], walkSW[0], walkNE[0], walkNW[0],
                lines,
                facing,
                radius);
            newNpc.SetArchiveWalkFrames(walkSE, walkSW, walkNE, walkNW);
            newNpc.EnableFreeRoam();
        }

        if (missingRoots == 0)
        {
            _applied = true;
        }
    }

    private static Dictionary<string, GameObject> CollectSceneRoots()
    {
        Dictionary<string, GameObject> map = new Dictionary<string, GameObject>();
        int sceneCount = SceneManager.sceneCount;
        for (int s = 0; s < sceneCount; s++)
        {
            Scene sc = SceneManager.GetSceneAt(s);
            if (!sc.isLoaded) continue;
            GameObject[] objs = sc.GetRootGameObjects();
            for (int i = 0; i < objs.Length; i++)
            {
                GameObject go = objs[i];
                if (go != null && !map.ContainsKey(go.name))
                {
                    map[go.name] = go;
                }
            }
        }
        return map;
    }

    private static Material ResolveTargetMaterial(Transform targetRoot, Dictionary<Transform, Material> cache, Material fallback)
    {
        if (cache.TryGetValue(targetRoot, out Material cached)) return cached;

        Material found = null;
        NeighborNPC25D existingNpc = targetRoot.GetComponentInChildren<NeighborNPC25D>(true);
        if (existingNpc != null)
        {
            SpriteRenderer nsr = existingNpc.GetComponent<SpriteRenderer>();
            if (nsr != null && nsr.sharedMaterial != null) found = nsr.sharedMaterial;
        }
        if (found == null)
        {
            SpriteRenderer anySr = targetRoot.GetComponentInChildren<SpriteRenderer>(true);
            if (anySr != null && anySr.sharedMaterial != null) found = anySr.sharedMaterial;
        }
        if (found == null) found = fallback;

        cache[targetRoot] = found;
        return found;
    }

    private static NeighborNPC25D.DefaultFacing ParseFacing(string s)
    {
        switch (s)
        {
            case "SW": return NeighborNPC25D.DefaultFacing.SW;
            case "NE": return NeighborNPC25D.DefaultFacing.NE;
            case "NW": return NeighborNPC25D.DefaultFacing.NW;
            default: return NeighborNPC25D.DefaultFacing.SE;
        }
    }

    private static Sprite GetFacingSprite(NeighborNPC25D.DefaultFacing facing, Sprite sSE, Sprite sSW, Sprite sNE, Sprite sNW)
    {
        switch (facing)
        {
            case NeighborNPC25D.DefaultFacing.SW: return sSW != null ? sSW : sSE;
            case NeighborNPC25D.DefaultFacing.NE: return sNE != null ? sNE : sSE;
            case NeighborNPC25D.DefaultFacing.NW: return sNW != null ? sNW : sSE;
            default: return sSE;
        }
    }
}
