// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using static HelioAtlas.Widgets;

namespace HelioAtlas
{
    internal sealed partial class Hud
    {
        private Control hover, pressed;
        private Vector2 pointer, begin;
        private bool dragging, watching, navigating;

        private static bool Inside(RectTransform rect, Vector2 point)
        {
            return rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, point);
        }

        private bool Available(Control c)
        {
            return c.Box.gameObject.activeInHierarchy && (window == Window.None || c.Box.IsChildOf(modal));
        }

        private Control ButtonAt(Vector2 point)
        {
            for (int i = ui.Controls.Count - 1; i >= 0; i--)
            {
                var c = ui.Controls[i];
                if (Available(c) && Inside(c.Box, point))
                {
                    return c;
                }
            }
            return null;
        }

        private void Tab(bool reverse)
        {
            int count = ui.Controls.Count;
            int i = hover == null ? (reverse ? 0 : -1) : ui.Controls.IndexOf(hover);
            for (int k = 0; k < count; k++)
            {
                i = (i + (reverse ? -1 : 1) + count) % count;
                if (Available(ui.Controls[i]))
                {
                    navigating = true;
                    hover = ui.Controls[i];
                    return;
                }
            }
        }

        private void Keys(Keyboard keyboard)
        {
            if (keyboard == null || (!keyboard.anyKey.wasPressedThisFrame && !keyboard.tabKey.wasPressedThisFrame))
            {
                return;
            }
            lastInput = Time.unscaledTime;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (window != Window.None)
                {
                    Open(Window.None);
                }
                else if (hidden)
                {
                    ToggleUI();
                }
                else
                {
                    Select(-1);
                }
                return;
            }
            if (window == Window.None && keyboard.fKey.wasPressedThisFrame)
            {
                ToggleUI();
                return;
            }
            if (window == Window.None && !hidden && keyboard.iKey.wasPressedThisFrame)
            {
                hover = pressed = null;
                dragging = navigating = false;
                view.StartOpening();
                return;
            }
            if (!hidden && keyboard.tabKey.wasPressedThisFrame)
            {
                Tab(keyboard.shiftKey.isPressed);
                return;
            }
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                if (navigating && hover != null && Available(hover))
                {
                    hover.OnPress();
                }
                else if (window == Window.Date)
                {
                    ApplyDate();
                }
                return;
            }
            if (window != Window.None)
            {
                return;
            }
            if (!hidden)
            {
                if (keyboard.cKey.wasPressedThisFrame)
                {
                    Open(Window.List);
                }
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    view.ToggleMoonObserver();
                }
                if (keyboard.tKey.wasPressedThisFrame)
                {
                    Open(Window.Date);
                }
                if (keyboard.hKey.wasPressedThisFrame)
                {
                    Open(Window.Help);
                }
                if (keyboard.oKey.wasPressedThisFrame)
                {
                    ToggleOption(0);
                }
                if (keyboard.lKey.wasPressedThisFrame)
                {
                    ToggleOption(1);
                }
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    ToggleOption(2);
                }
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                Pause();
            }
            if (keyboard.homeKey.wasPressedThisFrame)
            {
                view.Reset();
            }
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                Step(keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 1);
            }
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                Rate(keyboard.upArrowKey.wasPressedThisFrame ? 1 : -1);
            }
        }

        public void Input()
        {
            var mouse = Mouse.current;
            Keys(Keyboard.current);
            if (mouse == null)
            {
                return;
            }
            Vector2 now = mouse.position.ReadValue();
            Vector2 delta = now - pointer;
            float scroll = mouse.scroll.ReadValue().y;
            bool down = mouse.leftButton.wasPressedThisFrame;
            bool up = mouse.leftButton.wasReleasedThisFrame;
            if (down || up || delta.sqrMagnitude > 0 || scroll != 0)
            {
                lastInput = Time.unscaledTime;
                navigating = false;
            }
            pointer = now;
            if (!navigating)
            {
                hover = hidden ? null : ButtonAt(now);
            }
            bool over = !hidden && (window != Window.None || Inside(detail, now) || Inside(bottom, now)
                || Inside(right, now) || Inside(back, now) || Inside(scaleChip, now));
            Highlight = over || hidden || dragging ? -1 : Pick(now);
            if (down)
            {
                begin = now;
                pressed = hover;
                watching = !over;
                if (window != Window.None && !Inside(windows[(int)window], now))
                {
                    Open(Window.None);
                }
            }
            if (watching && mouse.leftButton.isPressed)
            {
                dragging |= Vector2.Distance(now, begin) > 5;
                if (dragging)
                {
                    view.Orbit(new Vector2(delta.x, -delta.y) * (.19f / ui.Scale));
                }
            }
            if (!over && scroll != 0)
            {
                view.Zoom(Mathf.Sign(scroll) * Mathf.Max(1, Mathf.Abs(scroll) / 120));
            }
            if (up)
            {
                if (pressed != null && hover == pressed && Available(pressed))
                {
                    pressed.OnPress();
                }
                else if (watching && !dragging && Highlight >= 0)
                {
                    Select(Highlight);
                }
                watching = dragging = false;
                pressed = null;
            }
        }

        private int Pick(Vector2 point)
        {
            float nearest = float.MaxValue;
            int best = -1;
            for (int i = 0; i < markers.Length; i++)
            {
                var body = planets.Bodies[i];
                if (!body.Visible || i == view.Target)
                {
                    continue;
                }
                if (Inside(markers[i], point))
                {
                    return i;
                }
                if (Catalog.All[i].Parent > 0 && body.Pixels < 2 && !markers[i].gameObject.activeSelf)
                {
                    continue;
                }
                float distance = Vector2.Distance(point, body.Screen);
                if (distance < Mathf.Max(body.Pixels * (i == 6 ? 1.9f : 1.1f), 15 * ui.Scale)
                    && distance < nearest)
                {
                    nearest = distance;
                    best = i;
                }
            }
            return best;
        }

        private void PlaceLabels()
        {
            int count = 0;
            float w = ui.Width;
            float h = ui.Height;
            for (int i = 0; i < markers.Length; i++)
            {
                var globe = planets.Bodies[i];
                Vector2 p = globe.Screen / ui.Scale;
                float radius = globe.Pixels / ui.Scale;
                bool moon = Catalog.All[i].Parent > 0;
                bool show = showLabels && globe.Visible && i != view.Target && window == Window.None
                    && (!moon || radius > 3 || (view.Target == Catalog.All[i].Parent && view.Detail > .95f))
                    && (view.Detail < .3f || (!view.Moving && radius > 3))
                    && p.x > 0 && p.x < w && p.y > 0 && p.y < h;
                var marker = markers[i];
                if (!show)
                {
                    marker.gameObject.SetActive(false);
                    continue;
                }
                bool placed = false;
                float gap = Mathf.Max(6, radius * (i == 6 ? 1.7f : 1f) + 7);
                if (i == 0)
                {
                    gap += Mathf.Min(42, radius * .94f);
                }
                float width = marker.sizeDelta.x;
                Rect box = new Rect(p.x - width / 2, h - p.y + gap, width, 32);
                for (int pass = 0; pass < 4; pass++)
                {
                    if (pass == 1)
                    {
                        box.y = h - p.y - gap - 32;
                    }
                    if (pass >= 2)
                    {
                        box.y = h - p.y - 16;
                        box.x = pass == 2 ? p.x + gap : p.x - gap - width;
                    }
                    bool blocked = box.x < 4 || box.xMax > w - 4 || box.y < 85 || box.yMax > h - 113;
                    for (int j = 0; j < count && !blocked; j++)
                    {
                        blocked = used[j].Overlaps(box);
                    }
                    for (int j = 0; j < markers.Length && !blocked; j++)
                    {
                        var other = planets.Bodies[j];
                        if (i == j || !other.Visible || other.Pixels < 2)
                        {
                            continue;
                        }
                        float w2 = other.Pixels / ui.Scale * (j == 6 ? 2.5f : 1.05f) + 4;
                        var q = new Vector2(other.Screen.x / ui.Scale, h - other.Screen.y / ui.Scale);
                        blocked = new Rect(q.x - w2, q.y - w2, w2 * 2, w2 * 2).Overlaps(box);
                    }
                    if (blocked)
                    {
                        continue;
                    }
                    used[count++] = box;
                    Move(marker, box.x, box.y);
                    marker.GetChild(0).gameObject.SetActive(radius < 1.5f);
                    if (radius < 1.5f)
                    {
                        Move((RectTransform)marker.GetChild(0), p.x - box.x - 4, h - p.y - box.y - 4);
                    }
                    labels[i].color = Highlight == i ? ui.Warm : i < 9 ? ui.Ink : ui.Muted;
                    placed = true;
                    break;
                }
                marker.gameObject.SetActive(placed);
            }
            hoverRing.gameObject.SetActive(Highlight >= 0);
            if (Highlight >= 0)
            {
                var planet = planets.Bodies[Highlight];
                float r = Mathf.Max(16, planet.Pixels / ui.Scale + 10);
                hoverRing.sizeDelta = Vector2.one * (2 * r);
                Move(hoverRing, planet.Screen.x / ui.Scale - r, h - planet.Screen.y / ui.Scale - r);
            }
        }
    }
}
