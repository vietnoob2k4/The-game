using System;
using UnityEngine;

/// <summary>
/// Centralized runtime language switcher (Vietnamese / English) backed by PlayerPrefs.
/// Instant live switching with zero scene reload required.
/// </summary>
public static class GameLocalization25D
{
    public enum GameLanguage
    {
        Vietnamese = 0,
        English = 1
    }

    public const string PrefLanguage = "Fantasia_Language";

    private static bool _loaded;
    private static GameLanguage _current = GameLanguage.Vietnamese;

    public static event Action<GameLanguage> OnLanguageChanged;

    public static GameLanguage CurrentLanguage
    {
        get
        {
            if (!_loaded)
            {
                _current = (GameLanguage)Mathf.Clamp(
                    PlayerPrefs.GetInt(PrefLanguage, (int)GameLanguage.Vietnamese),
                    0, 1);
                _loaded = true;
            }
            return _current;
        }
    }

    public static bool IsEnglish => CurrentLanguage == GameLanguage.English;

    public static void SetLanguage(GameLanguage lang, bool savePrefs = true)
    {
        GameLanguage clamped = lang == GameLanguage.English ? GameLanguage.English : GameLanguage.Vietnamese;
        bool changed = !_loaded || _current != clamped;
        _current = clamped;
        _loaded = true;
        if (savePrefs)
        {
            PlayerPrefs.SetInt(PrefLanguage, (int)_current);
            PlayerPrefs.Save();
        }
        if (changed) OnLanguageChanged?.Invoke(_current);
    }

    public static string GetLanguageLabel(GameLanguage lang)
    {
        return lang == GameLanguage.English ? "English" : "Tiếng Việt";
    }

    /// <summary>Returns the Vietnamese or English string based on the active game language.</summary>
    public static string T(string vi, string en)
    {
        return IsEnglish ? en : vi;
    }

    /// <summary>Translates common dynamic NPC/drawer button labels when switching to English.</summary>
    public static string TranslateActionLabel(string raw)
    {
        if (!IsEnglish || string.IsNullOrEmpty(raw)) return raw;
        switch (raw)
        {
            case "Đóng": return "Close";
            case "Nói chuyện": return "Talk";
            case "Bỏ qua": return "Skip";
            case "Tiếp ▶": return "Next ▶";
            case "Mở shop": return "Open Shop";
            case "Mở Tiệm Rèn & Giáp Trụ": return "Open Forge & Armor";
            case "Mời đồng hành": return "Recruit";
            case "Rời tổ đội": return "Dismiss";
            case "Chờ tại đây": return "Wait Here";
            case "Đi theo": return "Follow";
            case "Kết bạn ♥": return "Add Friend ♥";
            case "Đi thử": return "Give It a Try";
            case "Đi tới Fantasia": return "Go to Fantasia";
            case "Quay lại thành phố": return "Return to City";
            default:
                if (raw.StartsWith("Tiếp ▶ (")) return "Next ▶ (" + raw.Substring(8);
                return raw;
        }
    }
}
