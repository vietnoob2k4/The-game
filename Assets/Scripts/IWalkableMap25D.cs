using UnityEngine;

/// <summary>
/// Common walkability contract shared by 2.5D tile maps and walk-bounds components,
/// allowing PlayerMover25D to clamp movement cleanly without a 35-branch ternary chain.
/// </summary>
public interface IWalkableMap25D
{
    Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal);
}
