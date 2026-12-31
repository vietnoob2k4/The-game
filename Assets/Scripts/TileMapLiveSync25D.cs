using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared runtime/editor helper that derives isometric grid colliders, interior divider
/// wall segments, and accurate 2.5D depth-sorting orders directly from live scene Transforms.
/// Automatically handles manually moved, deleted, disabled, scaled, and Unity-duplicated
/// objects (e.g. "Gondola_3 (4)", "LockerBench_2 (7)", "DeskPod_4 (1)").
/// </summary>
public static class TileMapLiveSync25D
{
    [Serializable]
    public struct GridRect
    {
        public float x0;
        public float x1;
        public float y0;
        public float y1;

        public GridRect(float ax, float bx, float ay, float by)
        {
            x0 = ax;
            x1 = bx;
            y0 = ay;
            y1 = by;
        }

        public bool Contains(float gx, float gy)
        {
            return gx > x0 && gx < x1 && gy > y0 && gy < y1;
        }
    }

    [Serializable]
    public struct WallSegment
    {
        /// <summary>
        /// True = SE wall at constant gx (lineCoord), spanning gy in [spanMin, spanMax].
        /// False = SW wall at constant gy (lineCoord), spanning gx in [spanMin, spanMax].
        /// </summary>
        public bool alongY;
        public float lineCoord;
        public float spanMin;
        public float spanMax;

        public WallSegment(bool alongYAxis, float line, float minSpan, float maxSpan)
        {
            alongY = alongYAxis;
            lineCoord = line;
            spanMin = minSpan;
            spanMax = maxSpan;
        }

        public bool BlocksStep(Vector2 a, Vector2 b)
        {
            if (alongY)
            {
                if (!CrossedLine(a.x, b.x, lineCoord)) return false;
                float cy = LerpAtCross(a.y, b.y, a.x, b.x, lineCoord);
                return cy >= spanMin && cy <= spanMax;
            }
            else
            {
                if (!CrossedLine(a.y, b.y, lineCoord)) return false;
                float cx = LerpAtCross(a.x, b.x, a.y, b.y, lineCoord);
                return cx >= spanMin && cx <= spanMax;
            }
        }
    }

    public struct PropSpec
    {
        public bool solid;
        public float halfX;
        public float halfY;
        public float offsetX;
        public float offsetY;
        public float defaultScale;
        public int sortBias;

        public static PropSpec NonSolid(int sortBias = 0)
        {
            return new PropSpec
            {
                solid = false,
                defaultScale = 1f,
                sortBias = sortBias
            };
        }

        public static PropSpec Solid(float halfX, float halfY, float defaultScale = 0.96f, int sortBias = 0, float offsetX = 0f, float offsetY = 0f)
        {
            return new PropSpec
            {
                solid = true,
                halfX = halfX,
                halfY = halfY,
                offsetX = offsetX,
                offsetY = offsetY,
                defaultScale = defaultScale > 0.01f ? defaultScale : 1f,
                sortBias = sortBias
            };
        }
    }

    public struct WallSpec
    {
        public bool isInteriorBlocking;
        public bool alongY; // true = SE wall (blocks crossing gx), false = SW wall (blocks crossing gy)
        public float halfSpan;
        public bool refreshSort;
        public int sortBias;

        public static WallSpec Ignore(bool refreshSort = false, int sortBias = 0)
        {
            return new WallSpec
            {
                isInteriorBlocking = false,
                refreshSort = refreshSort,
                sortBias = sortBias
            };
        }

        public static WallSpec Interior(bool alongY, float halfSpan = 0.95f, int sortBias = -6, bool refreshSort = true)
        {
            return new WallSpec
            {
                isInteriorBlocking = true,
                alongY = alongY,
                halfSpan = halfSpan,
                refreshSort = refreshSort,
                sortBias = sortBias
            };
        }
    }

    /// <summary>
    /// Strips trailing Unity duplicate suffixes like " (1)", " (2)", " (12)" and trims whitespace.
    /// </summary>
    public static string NormalizeName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName)) return string.Empty;
        string s = rawName.Trim();
        while (s.EndsWith(")"))
        {
            int open = s.LastIndexOf(" (", StringComparison.Ordinal);
            if (open <= 0) break;
            bool allDigits = true;
            for (int i = open + 2; i < s.Length - 1; i++)
            {
                if (!char.IsDigit(s[i]))
                {
                    allDigits = false;
                    break;
                }
            }
            if (!allDigits || open + 2 >= s.Length - 1) break;
            s = s.Substring(0, open).TrimEnd();
        }
        return s;
    }

    /// <summary>
    /// Scans all active children of <paramref name="propsContainer"/>, rebuilds <paramref name="obstacles"/>
    /// from their live Transform positions/scales, zeroes stray Z drift, and refreshes 2.5D sortingOrder.
    /// Returns true if a valid Props container was found.
    /// </summary>
    public static bool CollectLiveProps(
        Transform propsContainer,
        Func<Vector2, Vector2> localToGrid,
        Func<string, PropSpec> resolveSpec,
        List<GridRect> obstacles,
        float sortScale = 100f,
        bool syncVisuals = true,
        int sortOrderOffset = 0)
    {
        if (propsContainer == null) return false;

        for (int i = 0; i < propsContainer.childCount; i++)
        {
            Transform child = propsContainer.GetChild(i);
            if (child == null || !child.gameObject.activeInHierarchy) continue;

            Vector3 lp = child.localPosition;
            if (syncVisuals && Mathf.Abs(lp.z) > 0.0001f)
            {
                lp.z = 0f;
                child.localPosition = lp;
            }

            string baseName = NormalizeName(child.name);
            PropSpec spec = resolveSpec(baseName);

            if (syncVisuals)
            {
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale) + spec.sortBias + sortOrderOffset;
                }
            }

            if (!spec.solid) continue;

            Vector2 g = localToGrid(new Vector2(lp.x, lp.y));
            float sx = Mathf.Abs(child.localScale.x);
            float sy = Mathf.Abs(child.localScale.y);
            float avgScale = (sx > 0.01f && sy > 0.01f) ? (sx + sy) * 0.5f : spec.defaultScale;
            float scaleRatio = Mathf.Clamp(avgScale / Mathf.Max(0.05f, spec.defaultScale), 0.35f, 3.0f);

            float hx = spec.halfX * scaleRatio;
            float hy = spec.halfY * scaleRatio;
            float cx = g.x + spec.offsetX * scaleRatio;
            float cy = g.y + spec.offsetY * scaleRatio;

            obstacles.Add(new GridRect(cx - hx, cx + hx, cy - hy, cy + hy));
        }

        return true;
    }

    /// <summary>
    /// Scans all active children of <paramref name="wallsContainer"/>, refreshes sortingOrder on
    /// moved walls if requested, and appends blocking interior wall segments to <paramref name="segments"/>.
    /// </summary>
    public static bool CollectLiveWalls(
        Transform wallsContainer,
        Func<Vector2, Vector2> localToGrid,
        Func<string, WallSpec> resolveSpec,
        List<WallSegment> segments,
        float sortScale = 100f,
        bool syncVisuals = true)
    {
        if (wallsContainer == null) return false;

        for (int i = 0; i < wallsContainer.childCount; i++)
        {
            Transform child = wallsContainer.GetChild(i);
            if (child == null || !child.gameObject.activeInHierarchy) continue;

            Vector3 lp = child.localPosition;
            if (syncVisuals && Mathf.Abs(lp.z) > 0.0001f)
            {
                lp.z = 0f;
                child.localPosition = lp;
            }

            string baseName = NormalizeName(child.name);
            WallSpec spec = resolveSpec(baseName);

            if (syncVisuals && spec.refreshSort)
            {
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale) + spec.sortBias;
                }
            }

            if (!spec.isInteriorBlocking) continue;

            Vector2 g = localToGrid(new Vector2(lp.x, lp.y));
            float sx = Mathf.Abs(child.localScale.x);
            float spanScale = sx > 0.01f ? Mathf.Clamp(sx, 0.35f, 3.0f) : 1f;
            float halfSpan = spec.halfSpan * spanScale;

            if (spec.alongY)
            {
                segments.Add(new WallSegment(true, g.x, g.y - halfSpan, g.y + halfSpan));
            }
            else
            {
                segments.Add(new WallSegment(false, g.y, g.x - halfSpan, g.x + halfSpan));
            }
        }

        return true;
    }

    public static bool AnyWallBlocks(List<WallSegment> segments, Vector2 fromGrid, Vector2 toGrid)
    {
        for (int i = 0; i < segments.Count; i++)
        {
            if (segments[i].BlocksStep(fromGrid, toGrid))
            {
                return true;
            }
        }
        return false;
    }

    public static bool CrossedLine(float a, float b, float line)
    {
        return (a < line && b >= line) || (a >= line && b < line);
    }

    public static float LerpAtCross(float u0, float u1, float v0, float v1, float line)
    {
        float denom = v1 - v0;
        if (Mathf.Abs(denom) < 0.0001f) return 0.5f * (u0 + u1);
        float t = Mathf.Clamp01((line - v0) / denom);
        return Mathf.Lerp(u0, u1, t);
    }

    /// <summary>
    /// Draws live isometric prop collider footprints and interior wall lines in Scene View
    /// when a map root is selected, so manual tilemap edits can be visually verified immediately.
    /// </summary>
    public static void DrawCollisionGizmos(
        Transform mapTransform,
        Func<float, float, Vector2> gridToLocal,
        List<GridRect> obstacles,
        List<WallSegment> wallSegments = null)
    {
        if (mapTransform == null || gridToLocal == null) return;

        if (obstacles != null)
        {
            Gizmos.color = new Color(1f, 0.35f, 0.25f, 0.85f);
            for (int i = 0; i < obstacles.Count; i++)
            {
                GridRect r = obstacles[i];
                Vector3 p0 = mapTransform.TransformPoint(gridToLocal(r.x0, r.y0));
                Vector3 p1 = mapTransform.TransformPoint(gridToLocal(r.x1, r.y0));
                Vector3 p2 = mapTransform.TransformPoint(gridToLocal(r.x1, r.y1));
                Vector3 p3 = mapTransform.TransformPoint(gridToLocal(r.x0, r.y1));
                Gizmos.DrawLine(p0, p1);
                Gizmos.DrawLine(p1, p2);
                Gizmos.DrawLine(p2, p3);
                Gizmos.DrawLine(p3, p0);
            }
        }

        if (wallSegments != null)
        {
            Gizmos.color = new Color(0.25f, 0.88f, 1f, 0.95f);
            for (int i = 0; i < wallSegments.Count; i++)
            {
                WallSegment s = wallSegments[i];
                Vector3 a = s.alongY
                    ? mapTransform.TransformPoint(gridToLocal(s.lineCoord, s.spanMin))
                    : mapTransform.TransformPoint(gridToLocal(s.spanMin, s.lineCoord));
                Vector3 b = s.alongY
                    ? mapTransform.TransformPoint(gridToLocal(s.lineCoord, s.spanMax))
                    : mapTransform.TransformPoint(gridToLocal(s.spanMax, s.lineCoord));
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
