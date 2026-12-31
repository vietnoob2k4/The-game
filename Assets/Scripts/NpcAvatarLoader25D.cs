using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads optional custom high-res NPC portrait/avatar sprites stored under
/// Assets/Resources/NpcAvatars/&lt;GameObjectName&gt;.png.
/// Used by NPCDrawer25D, GameArchiveUI25D, and FriendshipSystem25D so custom NPC
/// avatars apply automatically everywhere without replacing 8x4 walking sprite sheets.
/// </summary>
public static class NpcAvatarLoader25D
{
    private const string ResourceFolder = "NpcAvatars/";

    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
    private static readonly HashSet<string> Missing = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Cache.Clear();
        Missing.Clear();
    }

    public static Sprite GetCustomAvatar(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return null;

        string key = NormalizeObjectName(objectName);
        if (Cache.TryGetValue(key, out Sprite cached))
        {
            if (cached != null) return cached;
            Cache.Remove(key);
        }
        if (Missing.Contains(key)) return null;

        string path = ResourceFolder + key;
        Sprite sp = Resources.Load<Sprite>(path);
        if (sp == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                sp = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                sp.name = key + "_Avatar";
            }
        }

        if (sp != null)
        {
            Cache[key] = sp;
            return sp;
        }

        Missing.Add(key);
        return null;
    }

    public static Sprite ResolvePortrait(Object owner, Sprite fallback)
    {
        if (owner is Component comp && comp != null)
        {
            Sprite custom = GetCustomAvatar(comp.gameObject.name);
            if (custom != null) return custom;
        }
        else if (owner is GameObject go && go != null)
        {
            Sprite custom = GetCustomAvatar(go.name);
            if (custom != null) return custom;
        }
        return fallback;
    }

    private static string NormalizeObjectName(string name)
    {
        const string cloneSuffix = "(Clone)";
        string trimmed = name.Trim();
        if (trimmed.EndsWith(cloneSuffix))
        {
            trimmed = trimmed.Substring(0, trimmed.Length - cloneSuffix.Length).Trim();
        }
        return trimmed;
    }
}
