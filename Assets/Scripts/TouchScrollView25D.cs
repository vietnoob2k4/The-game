using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drop-in replacement for GUI.BeginScrollView that adds smooth finger-drag (touch)
/// and mouse-drag scrolling with inertia, tap-vs-drag deadzone, and axis locking
/// (so horizontal sliders inside vertical lists keep working smoothly).
/// </summary>
public static class TouchScrollView25D
{
    private const float DragThresholdPx = 10f;
    private const float ScrollbarReservePx = 16f;
    private const float InertiaDecel = 5.5f;
    private const float MinVelocity = 8f;

    private sealed class ScrollState
    {
        public bool isDown;
        public bool isDragging;
        public Vector2 pressPos;
        public Vector2 lastPos;
        public Vector2 velocity;
        public float lastMoveTime;
        public int lastFrameUsed;
    }

    private static readonly Dictionary<int, ScrollState> States = new Dictionary<int, ScrollState>();
    private static int _lastCleanupFrame = -1;

    /// <summary>
    /// Drop-in replacement for GUI.BeginScrollView(position, scrollPosition, viewRect).
    /// Supports touch/finger drag directly anywhere on the content area + inertia.
    /// </summary>
    public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect)
    {
        return BeginScrollViewInternal(position, scrollPosition, viewRect, false, false, null, null, false);
    }

    /// <summary>
    /// Drop-in replacement for GUI.BeginScrollView with explicit scrollbar flags.
    /// </summary>
    public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, bool alwaysShowHorizontal, bool alwaysShowVertical)
    {
        return BeginScrollViewInternal(position, scrollPosition, viewRect, alwaysShowHorizontal, alwaysShowVertical, null, null, true);
    }

    /// <summary>
    /// Drop-in replacement for GUI.BeginScrollView with custom scrollbar GUIStyles.
    /// </summary>
    public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar)
    {
        return BeginScrollViewInternal(position, scrollPosition, viewRect, false, false, horizontalScrollbar, verticalScrollbar, false);
    }

    private static Vector2 BeginScrollViewInternal(
        Rect position,
        Vector2 scrollPosition,
        Rect viewRect,
        bool alwaysShowH,
        bool alwaysShowV,
        GUIStyle hStyle,
        GUIStyle vStyle,
        bool useBoolOverload)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if (!States.TryGetValue(id, out ScrollState st))
        {
            st = new ScrollState();
            States[id] = st;
        }
        st.lastFrameUsed = Time.frameCount;

        float maxX = Mathf.Max(0f, viewRect.width - position.width);
        float maxY = Mathf.Max(0f, viewRect.height - position.height);
        bool canScrollX = maxX > 1f;
        bool canScrollY = maxY > 1f;

        if (canScrollX || canScrollY)
        {
            Event e = Event.current;
            if (e != null)
            {
                // Leave the narrow native scrollbar strip untouched so dragging the thumb still works
                Rect dragArea = new Rect(
                    position.x,
                    position.y,
                    Mathf.Max(0f, position.width - (canScrollY ? ScrollbarReservePx : 0f)),
                    Mathf.Max(0f, position.height - (canScrollX ? ScrollbarReservePx : 0f))
                );

                float now = Time.realtimeSinceStartup;

                switch (e.type)
                {
                    case EventType.MouseDown:
                        if (e.button == 0 && dragArea.Contains(e.mousePosition))
                        {
                            st.isDown = true;
                            st.isDragging = false;
                            st.pressPos = e.mousePosition;
                            st.lastPos = e.mousePosition;
                            st.velocity = Vector2.zero;
                            st.lastMoveTime = now;
                        }
                        break;

                    case EventType.MouseDrag:
                        if (st.isDown)
                        {
                            Vector2 total = e.mousePosition - st.pressPos;
                            Vector2 delta = e.mousePosition - st.lastPos;
                            st.lastPos = e.mousePosition;

                            if (!st.isDragging)
                            {
                                bool shouldDrag = false;
                                if (canScrollY && !canScrollX)
                                {
                                    // Vertical-only list: require mostly vertical movement so horizontal sliders keep working!
                                    shouldDrag = Mathf.Abs(total.y) >= DragThresholdPx &&
                                                 Mathf.Abs(total.y) >= Mathf.Abs(total.x) * 0.85f;
                                }
                                else if (canScrollX && !canScrollY)
                                {
                                    shouldDrag = Mathf.Abs(total.x) >= DragThresholdPx &&
                                                 Mathf.Abs(total.x) >= Mathf.Abs(total.y) * 0.85f;
                                }
                                else
                                {
                                    shouldDrag = total.magnitude >= DragThresholdPx;
                                }

                                if (shouldDrag)
                                {
                                    st.isDragging = true;
                                    // Release any pressed button inside the list so lifting the finger never clicks it
                                    if (GUIUtility.hotControl != 0)
                                    {
                                        GUIUtility.hotControl = 0;
                                    }
                                }
                                else if (total.magnitude >= DragThresholdPx * 1.4f)
                                {
                                    // User intentionally dragged along the non-scrollable axis (e.g., volume slider)
                                    st.isDown = false;
                                }
                            }

                            if (st.isDragging)
                            {
                                float dt = Mathf.Max(0.004f, now - st.lastMoveTime);
                                st.lastMoveTime = now;

                                Vector2 move = Vector2.zero;
                                if (canScrollX) move.x = -delta.x;
                                if (canScrollY) move.y = -delta.y;

                                scrollPosition += move;
                                scrollPosition.x = Mathf.Clamp(scrollPosition.x, 0f, maxX);
                                scrollPosition.y = Mathf.Clamp(scrollPosition.y, 0f, maxY);

                                st.velocity = Vector2.Lerp(st.velocity, move / dt, 0.35f);
                                e.Use();
                            }
                        }
                        break;

                    case EventType.MouseUp:
                        if (st.isDown)
                        {
                            bool wasDragging = st.isDragging;
                            st.isDown = false;
                            st.isDragging = false;
                            if (wasDragging)
                            {
                                // Discard stale velocity if finger paused before lifting
                                if (now - st.lastMoveTime > 0.12f)
                                    st.velocity = Vector2.zero;
                                if (GUIUtility.hotControl != 0)
                                    GUIUtility.hotControl = 0;
                                e.Use();
                            }
                        }
                        break;

                    case EventType.Repaint:
                        // Smooth coast/inertia after finger release
                        if (!st.isDown && st.velocity.sqrMagnitude > MinVelocity * MinVelocity)
                        {
                            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
                            scrollPosition += st.velocity * dt;
                            if (scrollPosition.x <= 0f || scrollPosition.x >= maxX) st.velocity.x = 0f;
                            if (scrollPosition.y <= 0f || scrollPosition.y >= maxY) st.velocity.y = 0f;
                            scrollPosition.x = Mathf.Clamp(scrollPosition.x, 0f, maxX);
                            scrollPosition.y = Mathf.Clamp(scrollPosition.y, 0f, maxY);
                            st.velocity *= Mathf.Exp(-InertiaDecel * dt);
                            if (st.velocity.magnitude < MinVelocity) st.velocity = Vector2.zero;
                        }
                        break;
                }
            }
        }
        else
        {
            st.isDown = false;
            st.isDragging = false;
            st.velocity = Vector2.zero;
        }

        // Periodic cleanup of stale IDs from closed panels
        if (Time.frameCount - _lastCleanupFrame > 300)
        {
            _lastCleanupFrame = Time.frameCount;
            if (States.Count > 64)
            {
                List<int> dead = null;
                foreach (var kv in States)
                {
                    if (Time.frameCount - kv.Value.lastFrameUsed > 300)
                    {
                        if (dead == null) dead = new List<int>();
                        dead.Add(kv.Key);
                    }
                }
                if (dead != null)
                {
                    for (int i = 0; i < dead.Count; i++) States.Remove(dead[i]);
                }
            }
        }

        scrollPosition.x = Mathf.Clamp(scrollPosition.x, 0f, maxX);
        scrollPosition.y = Mathf.Clamp(scrollPosition.y, 0f, maxY);

        if (hStyle != null && vStyle != null)
            return GUI.BeginScrollView(position, scrollPosition, viewRect, hStyle, vStyle);
        if (useBoolOverload)
            return GUI.BeginScrollView(position, scrollPosition, viewRect, alwaysShowH, alwaysShowV);
        return GUI.BeginScrollView(position, scrollPosition, viewRect);
    }
}
