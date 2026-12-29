using UnityEngine;

/// <summary>
/// Shared responsive GUI scaling & safe-area helper based on a 1280x720 virtual reference canvas.
/// Keeps OnGUI HUD panels, bars, fonts, modals, and prompts proportional and strictly inside
/// Screen.safeArea across phones (landscape/portrait, notched), tablets, laptops, and ultrawide displays.
/// </summary>
public static class ResponsiveGUI25D
{
    private const float ReferenceWidth = 1280f;
    private const float ReferenceHeight = 720f;
    private const float MinScale = 0.36f;
    private const float MaxScale = 2.60f;

    public static float UserScaleMultiplier { get; set; } = 1.0f;
    public static float LastScale { get; private set; } = 1.0f;
    public static float LastVirtualWidth { get; private set; } = ReferenceWidth;
    public static float LastVirtualHeight { get; private set; } = ReferenceHeight;

    public static Matrix4x4 Begin(out float virtualWidth, out float virtualHeight)
    {
        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);

        // Drive base scale from safe area size so notched/cutout screens keep comfortable proportions.
        Rect sa = Screen.safeArea;
        float basisW = (sa.width >= 64f && sa.width <= sw) ? sa.width : sw;
        float basisH = (sa.height >= 64f && sa.height <= sh) ? sa.height : sh;

        float sx = basisW / ReferenceWidth;
        float sy = basisH / ReferenceHeight;
        float userMul = Mathf.Clamp(UserScaleMultiplier, 0.75f, 1.35f);
        float scale = Mathf.Clamp(Mathf.Min(sx, sy) * userMul, MinScale, MaxScale);

        LastScale = scale;
        virtualWidth = sw / scale;
        virtualHeight = sh / scale;
        LastVirtualWidth = virtualWidth;
        LastVirtualHeight = virtualHeight;

        Matrix4x4 prev = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        return prev;
    }

    public static void End(Matrix4x4 previousMatrix)
    {
        GUI.matrix = previousMatrix;
    }

    /// <summary>
    /// Converts Unity's bottom-left Screen.safeArea into top-left virtual GUI coordinates.
    /// Falls back cleanly to the full virtual screen if safeArea is invalid (e.g. headless/editor quirks).
    /// </summary>
    public static Rect GetSafeRect(float virtualWidth, float virtualHeight)
    {
        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);
        float scale = LastScale > 0.001f ? LastScale : (sw / Mathf.Max(1f, virtualWidth));
        Rect sa = Screen.safeArea;
        if (sa.width < 64f || sa.height < 64f || sa.width > sw + 1f || sa.height > sh + 1f)
            return new Rect(0f, 0f, virtualWidth, virtualHeight);

        float left = Mathf.Clamp(sa.xMin / scale, 0f, virtualWidth * 0.35f);
        float right = Mathf.Clamp((sw - sa.xMax) / scale, 0f, virtualWidth * 0.35f);
        float top = Mathf.Clamp((sh - sa.yMax) / scale, 0f, virtualHeight * 0.35f);
        float bottom = Mathf.Clamp(sa.yMin / scale, 0f, virtualHeight * 0.35f);
        return new Rect(left, top, Mathf.Max(120f, virtualWidth - left - right), Mathf.Max(120f, virtualHeight - top - bottom));
    }

    /// <summary>
    /// Centers a modal rect of up to (maxW x maxH) strictly inside the safe area with guaranteed margins.
    /// </summary>
    public static Rect FitModal(Rect safe, float maxW, float maxH, float minMargin = 14f)
    {
        float mx = Mathf.Min(minMargin, safe.width * 0.04f);
        float my = Mathf.Min(minMargin, safe.height * 0.04f);
        float availW = Mathf.Max(220f, safe.width - mx * 2f);
        float availH = Mathf.Max(200f, safe.height - my * 2f);
        float pw = Mathf.Min(maxW, availW);
        float ph = Mathf.Min(maxH, availH);
        return new Rect(safe.x + (safe.width - pw) * 0.5f, safe.y + (safe.height - ph) * 0.5f, pw, ph);
    }

    /// <summary>
    /// Converts a bottom-left Screen/InputSystem pointer position to top-left virtual GUI coordinates.
    /// </summary>
    public static Vector2 ScreenToVirtual(Vector2 screenBottomLeftPos)
    {
        float scale = LastScale > 0.001f ? LastScale : 1f;
        return new Vector2(screenBottomLeftPos.x / scale, (Screen.height - screenBottomLeftPos.y) / scale);
    }

    /// <summary>
    /// Projects a world position to top-left virtual GUI coordinates using the active camera.
    /// Returns false if behind the camera.
    /// </summary>
    public static bool WorldToVirtual(Camera cam, Vector3 worldPos, float virtualWidth, float virtualHeight, out Vector2 virtualPos)
    {
        virtualPos = Vector2.zero;
        if (cam == null || Screen.width <= 0 || Screen.height <= 0) return false;
        Vector3 sp = cam.WorldToScreenPoint(worldPos);
        if (sp.z <= 0f) return false;
        virtualPos = new Vector2(sp.x * (virtualWidth / Screen.width), (Screen.height - sp.y) * (virtualHeight / Screen.height));
        return true;
    }

    public static bool IsCompact(Rect safe)
    {
        return safe.width < 820f || safe.height < 520f;
    }
}
