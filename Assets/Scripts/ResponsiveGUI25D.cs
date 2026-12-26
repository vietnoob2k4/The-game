using UnityEngine;

/// <summary>
/// Shared responsive GUI scaling helper based on a 1280x720 virtual reference canvas.
/// Keeps OnGUI HUD panels, bars, fonts, and prompts proportional across any screen size.
/// </summary>
public static class ResponsiveGUI25D
{
    private const float ReferenceWidth = 1280f;
    private const float ReferenceHeight = 720f;
    private const float MinScale = 0.50f;
    private const float MaxScale = 2.40f;

    public static float UserScaleMultiplier { get; set; } = 1.0f;

    public static Matrix4x4 Begin(out float virtualWidth, out float virtualHeight)
    {
        float sx = Screen.width / ReferenceWidth;
        float sy = Screen.height / ReferenceHeight;
        float scale = Mathf.Clamp(Mathf.Min(sx, sy) * Mathf.Clamp(UserScaleMultiplier, 0.75f, 1.35f), MinScale, MaxScale);

        virtualWidth = Screen.width / scale;
        virtualHeight = Screen.height / scale;

        Matrix4x4 prev = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        return prev;
    }

    public static void End(Matrix4x4 previousMatrix)
    {
        GUI.matrix = previousMatrix;
    }
}
