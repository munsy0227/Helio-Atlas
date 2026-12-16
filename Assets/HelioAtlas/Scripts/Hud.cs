// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static HelioAtlas.Widgets;

namespace HelioAtlas
{
    internal sealed partial class Hud
    {
        private readonly Widgets ui;
        private readonly Sky sky;
        private readonly AtlasTime clock;
        private readonly OrbitView view;
        private readonly Orrery planets;
        private readonly OrbitLines orbits;
        private readonly RectTransform top, right, detail, bottom, back, scaleChip, modal;
        private readonly CanvasGroup detailGroup, bottomGroup;
        private readonly Image curtain;
        private readonly CanvasGroup caption;
        private readonly RectTransform skipHint;
        private readonly TMP_Text name, english, classification, description;
        private readonly TMP_Text[] info = new TMP_Text[4];
        private readonly TMP_Text[] data = new TMP_Text[4];
        private readonly Control calendar, play, speed, backward, forward, scale;
        private readonly RectTransform[] markers = new RectTransform[Catalog.All.Length];
        private readonly TMP_Text[] labels = new TMP_Text[Catalog.All.Length];
        private readonly RectTransform hoverRing;
        private readonly Rect[] used = new Rect[Catalog.All.Length];
        private readonly TMP_Text mapCredit, phase;
        private readonly Control moonObserver;
        private int lastSecond = -1;
        private float lastInput;
        private int lastId = -1;
        private bool showLabels = true;
        private bool hidden;
        private readonly CultureInfo numbers = CultureInfo.InvariantCulture;
        public int Highlight { get; private set; } = -1;
        public bool Hidden => hidden;
        public int PanelOpacityPercent => ui.Opacity;
        public float PanelOpacity => detailGroup.alpha;

        public Hud(Transform parent, Sky sky, OrbitView view, Orrery planets, OrbitLines orbits)
        {
            ui = new Widgets(parent);
            curtain = ui.Box((RectTransform)ui.Root.parent, "Sunrise", 0, 0, 0, 0).gameObject.AddComponent<Image>();
            curtain.raycastTarget = false;
            var strip = ui.Box(curtain.rectTransform, "Low Earth orbit", 0, 0, 0, 0);
            caption = strip.gameObject.AddComponent<CanvasGroup>();
            ui.Mark(strip, "brand", 68, 0, 65, ui.Warm);
            ui.Text(strip, "HELIO ATLAS", 152, -6, 570, 50, 31, ui.Ink, 2).characterSpacing = 12;
            ui.Text(strip, "지구 저궤도    /    고도 420 km", 154, 37, 580, 35, 17, Rgb(0xDDDDDD), 1);
            skipHint = ui.Text(strip, "클릭하여 건너뛰기", 0, 0, 320, 42, 17, Rgb(0xD8D8D8), 0,
                TextAlignmentOptions.MidlineRight).rectTransform;
            curtain.gameObject.SetActive(false);
            this.sky = sky;
            this.view = view;
            this.planets = planets;
            this.orbits = orbits;
            clock = sky.Time;
            foreach (Body body in Catalog.All)
            {
                int i = body.Id;
                float w = i == 32 ? 58 : Mathf.Max(58, body.Name.Length * 19 + 15);
                var rect = ui.Box(ui.Root, "Marker " + body.English, 0, 0, w, 32);
                markers[i] = rect;
                ui.Mark(rect, "dot", w * .5f - 4, -7, 8, ui.Warm);
                labels[i] = ui.Text(rect, i == 32 ? "67P" : body.Name, 0, 2, w, 29, i <= 8 ? 19 : 17, ui.Ink,
                    i <= 8 ? 1 : 0, TextAlignmentOptions.Midline);
                labels[i].gameObject.AddComponent<Shadow>().effectColor = Rgb(0x000000,.97f);
            }
            hoverRing = ui.Mark(ui.Root, "select", 0, 0, 50, ui.Warm).rectTransform;
            hoverRing.gameObject.SetActive(false);

            top = ui.Box(ui.Root, "Helio Atlas", 44, 33, 290, 57);
            ui.Mark(top, "brand", 0, -1, 55, ui.Warm);
            var title = ui.Text(top, "HELIO ATLAS", 68, 1, 264, 52, 25, ui.Ink, 2);
            title.characterSpacing = 7;
            right = ui.Panel(ui.Root, "Actions", 0, 0, 323, 58, ui.Card);
            ui.Button(right, "catalog", "천체 목록", 5, 5, 137, 48, () => Open(Window.List));
            ui.Rule(right, 145, 17, 1, 24);
            ui.Button(right, "options", "", 151, 5, 53, 48, () => Open(Window.Options));
            ui.Button(right, "expand", "", 208, 5, 53, 48, ToggleUI);
            ui.Button(right, "help", "", 265, 5, 53, 48, () => Open(Window.Help));

            detail = ui.Panel(ui.Root, "Observation", 0, 0, 626, 636, Rgb(0x090909, .85f));
            detailGroup = detail.gameObject.AddComponent<CanvasGroup>();
            detailGroup.alpha = 0;
            ui.Mark(detail, "dot", 42, 45, 10, ui.Warm);
            classification = ui.Text(detail, "", 63, 35, 396, 30, 17, ui.Warm, 1);
            ui.Button(detail, "previous", "", 478, 22, 42, 46, () => Step(-1));
            ui.Button(detail, "next", "", 522, 22, 42, 46, () => Step(1));
            ui.Button(detail, "close", "", 566, 22, 42, 46, () => Select(-1));
            name = ui.Text(detail, "", 40, 88, 544, 64, 48, ui.Ink, 2);
            english = ui.Text(detail, "", 43, 159, 542, 28, 18, ui.Muted, 1);
            english.characterSpacing = 10;
            description = ui.Text(detail, "", 42, 223, 542, 197, 22, Rgb(0xE6E6E6), 0, TextAlignmentOptions.TopLeft);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.lineSpacing = 20;
            mapCredit = ui.Text(detail,
                "NASA, ESA, A. Simon (Goddard Space Flight Center), and M.H. Wong\n(University of California, Berkeley)  ·  CC BY 4.0  ·  경도 재정렬 및 극지 보간",
                42, 349, 542, 50, 14, ui.Muted);
            moonObserver = ui.Button(detail, "orbit", "지구에서 보기", 42, 340, 224, 46,
                view.ToggleMoonObserver, 18, true);
            phase = ui.Text(detail, "", 273, 340, 311, 46, 18, ui.Muted, 1, TextAlignmentOptions.MidlineRight);
            ui.Rule(detail, 42, 407, 542);
            for (int j = 0; j < 4; j++)
            {
                info[j] = ui.Text(detail, "", 42, 426 + 44 * j, 210, 42, 19, ui.Muted);
                data[j] = ui.Text(detail, "", 234, 426 + 44 * j, 350, 42, 19, ui.Ink, 1, TextAlignmentOptions.MidlineRight);
            }

            back = ui.Panel(ui.Root, "Return", 0, 0, 157, 58, ui.Card);
            ui.Button(back, "back", "전체 보기", 5, 5, 147, 48, () => Select(-1));
            scaleChip = ui.Panel(ui.Root, "Scale", 0, 0, 174, 58, ui.Card);
            scale = ui.Button(scaleChip, "orbit", "관측용 축척", 5, 5, 164, 48, view.ToggleScale);
            bottom = ui.Panel(ui.Root, "Playback", 0, 0, 745, 76, Rgb(0x050505,.76f));
            bottomGroup = bottom.gameObject.AddComponent<CanvasGroup>();
            calendar = ui.Button(bottom, "calendar", "날짜", 10, 10, 285, 56, () => Open(Window.Date), 18);
            ui.Rule(bottom, 302, 18, 1, 40);
            backward = ui.Button(bottom, "reverse", "", 311, 10, 54, 56, () => Direction(-1));
            play = ui.Button(bottom, "pause", "", 369, 10, 56, 56, Pause, 19, true);
            forward = ui.Button(bottom, "forward", "", 429, 10, 54, 56, () => Direction(1));
            ui.Rule(bottom, 493, 18, 1, 40);
            ui.Button(bottom, "minus", "", 502, 10, 50, 56, () => Rate(-1));
            speed = ui.Button(bottom, "", "실시간", 552, 10, 130, 56, () => Rate(1), 19);
            ui.Button(bottom, "plus", "", 685, 10, 50, 56, () => Rate(1));

            modal = ui.Box(ui.Root, "Modal", 0, 0, 0, 0);
            var shade = modal.gameObject.AddComponent<Image>();
            shade.color = Rgb(0x000000, .62f);
            MakeWindows();
            Open(Window.None);
            lastInput = Time.unscaledTime;
            Layout();
        }

        private void Layout()
        {
            ui.Resize();
            float w = ui.Width;
            float h = ui.Height;
            Move(right, w - 367, 32);
            float focus = Mathf.SmoothStep(0, 1, view.Detail);
            float shifted = Mathf.Min(w - 787, w * .32f + Mathf.Min(h * .351f, w * .203f) - 60);
            Move(bottom, Mathf.Lerp((w - 745) / 2, shifted, focus), h - 112);
            Move(back, 44, h - 103);
            Move(scaleChip, 44, h - 103);
            modal.sizeDelta = new Vector2(w,h);
            foreach (var panel in windows)
            {
                if (panel)
                {
                    Move(panel, (w - panel.sizeDelta.x) * .5f, (h - panel.sizeDelta.y) * .5f);
                }
            }
            float x = Mathf.Min(w - 668, w * .32f + Mathf.Min(h * .351f, w * .203f));
            Move(detail, x, .148f * h + 24 * (1 - detailGroup.alpha));
        }

        public void Select(int id)
        {
            Open(Window.None);
            view.Select(id);
            lastInput = Time.unscaledTime;
        }

        private void Step(int n)
        {
            int count = Catalog.All.Length;
            Select(view.Target < 0 ? 3 : (view.Target + count + n) % count);
        }

        private string Format(double value)
        {
            return value.ToString(Math.Abs(value) >= 10000 ? "N0" : "#,0.##", numbers);
        }

        private static string Kind(Body b)
        {
            if (b.Parent > 0)
            {
                return Catalog.All[b.Parent].Name + "의 위성";
            }
            return b.Id == 0 ? "항성" : b.Id <= 8 ? "태양계  ·  제" + b.Id + "행성" :
                b.Id <= 13 ? "왜행성" : "주기 혜성";
        }

        private void DisplayDetails(Body body)
        {
            name.text = body.Name;
            english.text = body.English.ToUpperInvariant();
            classification.text = Kind(body);
            description.text = body.Description;
            mapCredit.gameObject.SetActive(body.Id == 5);
            moonObserver.Box.gameObject.SetActive(body.Id == 14);
            phase.gameObject.SetActive(body.Id == 14);
            info[0].text = "평균 지름";
            data[0].text = Format(2 * body.Radius) + " km";
            info[1].text = body.Id == 0 ? "분광형" : "공전 주기";
            data[1].text = body.Id == 0 ? "G2 V" :
                body.Period >= 730 ? Format(body.Period / 365.25) + "년" :
                body.Period < 1 ? Format(body.Period * 24) + "시간" : Format(body.Period) + "일";
            info[2].text = "자전 주기";
            double period = Math.Abs(body.Rotation);
            data[2].text = (period >= 48 ? Format(period / 24) + "일" : Format(period) + "시간")
                + (body.Rotation < 0 ? "  ·  역행" : "");
            info[3].text = body.Id == 0 ? "지구까지 거리" : body.Parent > 0 ?
                Catalog.All[body.Parent].Name + "까지 거리" : "태양까지 거리";
            lastSecond = -1;
        }

        private void DrawClock()
        {
            int now = (int)(clock.Day * 86400);
            int id = view.Target;
            if (id != lastId)
            {
                if (id >= 0)
                {
                    DisplayDetails(Catalog.All[id]);
                }
                lastId = id;
            }
            if (now != lastSecond)
            {
                lastSecond = now;
                calendar.Title.text = clock.Utc.ToString("yyyy.MM.dd  HH:mm:ss", numbers) + " UTC";
                if (id >= 0)
                {
                    int parent = id == 0 ? 3 : Catalog.All[id].Parent;
                    double km = (sky.True[id] - sky.True[parent]).Length;
                    data[3].text = km.ToString("N0", numbers) + " km";
                    if (id == 14)
                    {
                        float percent = sky.IlluminatedMoon * 100;
                        phase.text = "지구 기준 위상   " + percent.ToString("F1", numbers) + "%";
                    }
                }
            }
            if (id == 14)
            {
                moonObserver.Selected = view.EarthObserver;
                moonObserver.Title.text = view.EarthObserver ? "자유 관측   M" : "지구에서 보기   M";
            }
            play.Symbol.sprite = ui.Icon(clock.Paused ? "play" : "pause");
            play.Foreground = ui.Warm;
            backward.Foreground = clock.Direction < 0 ? ui.Accent : ui.Muted;
            forward.Foreground = clock.Direction > 0 ? ui.Accent : ui.Muted;
            speed.Title.text = AtlasTime.Labels[clock.Rate];
            scale.Title.text = view.RealScale ? "실제 비율" : "관측용 축척";
        }

        private void Direction(int sign)
        {
            clock.Direction = sign;
            clock.Paused = false;
        }

        private void Pause()
        {
            if (clock.Paused && (clock.Day == 0 || clock.Day == AtlasTime.End))
            {
                clock.Direction = clock.Day == 0 ? 1 : -1;
            }
            clock.Paused = !clock.Paused;
        }

        private void Rate(int n) => clock.Rate = Math.Clamp(clock.Rate + n, 0, AtlasTime.Rates.Length - 1);

        private void ToggleUI()
        {
            hidden = !hidden;
            ui.Root.gameObject.SetActive(!hidden);
            lastInput = Time.unscaledTime;
        }

        public void Draw(float dt)
        {
            if (view.Opening)
            {
                ui.Root.gameObject.SetActive(false);
                curtain.gameObject.SetActive(true);
                ui.Resize();
                curtain.rectTransform.sizeDelta = new Vector2(ui.Width, ui.Height);
                curtain.color = new Color(0, 0, 0, view.FadeToBlack);
                Move((RectTransform)caption.transform, 0, 64);
                Move(skipHint, ui.Width - 390, 12);
                caption.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1.15f, view.FlightTime))
                    * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3.85f, 4.5f, view.FlightTime));
                return;
            }
            if (curtain.gameObject.activeSelf)
            {
                curtain.gameObject.SetActive(false);
                ui.Root.gameObject.SetActive(!hidden);
                lastInput = Time.unscaledTime;
            }
            if (hidden)
            {
                return;
            }
            bool focused = view.Target >= 0;
            detailGroup.alpha = focused ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, .93f, view.Phase)) : 0;
            detail.gameObject.SetActive(detailGroup.alpha > 0 && window == Window.None);
            bool active = Time.unscaledTime - lastInput < 5 || hover != null;
            bottomGroup.alpha = Mathf.MoveTowards(bottomGroup.alpha, active ? 1 : 0, dt * 4);
            bottom.gameObject.SetActive(bottomGroup.alpha > 0);
            back.gameObject.SetActive(focused);
            scaleChip.gameObject.SetActive(!focused);
            Layout();
            DrawClock();
            PlaceLabels();
            DrawWindows();
            foreach (Control c in ui.Controls)
            {
                if (c.Box.gameObject.activeInHierarchy)
                {
                    c.Paint(ui, hover == c);
                }
            }
        }
    }
}
