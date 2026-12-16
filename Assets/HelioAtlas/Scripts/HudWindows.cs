// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using static HelioAtlas.Widgets;

namespace HelioAtlas
{
    internal sealed partial class Hud
    {
        private enum Window
        {
            None, List, Options, Date, Help, Quit
        }

        private Window window;
        private readonly RectTransform[] windows = new RectTransform[6];
        private readonly Control[] presets = new Control[3];
        private readonly Control[] choices = new Control[3];
        private readonly Control[] entries = new Control[Catalog.All.Length];
        private readonly TMP_Text[] fields = new TMP_Text[6];
        private TMP_Text typedDate, opacity;
        private Control display, bloom;
        private static readonly string[] BloomLabels = { "끔", "약하게", "기본", "강하게" };
        private string digits = "";
        private DateTime draft;
        private bool restorePlay;

        private RectTransform WindowPanel(Window id, string title, float w, float h)
        {
            var panel = ui.Panel(modal, title, 0, 0, w, h, Rgb(0x090909, .935f));
            ui.Text(panel, title, 36, 29, w - 136, 48, 30, ui.Ink, 2);
            ui.Button(panel, "close", "", w - 79, 25, 52, 52, () => Open(Window.None));
            ui.Rule(panel, 36, 98, w - 72);
            windows[(int)id] = panel;
            return panel;
        }

        private void MakeWindows()
        {
            var list = WindowPanel(Window.List, "천체 목록", 1140, 846);
            void Group(string label, int first, int count, float y)
            {
                ui.Text(list, label, 38, y, 400, 34, 19, ui.Warm, 1);
                for (int j = 0; j < count; j++)
                {
                    int id = first + j;
                    float w = id == 32 ? 322 : 171;
                    entries[id] = ui.Button(list, "", Catalog.All[id].Name,
                        36 + (j % 6) * 179, y + 42 + (j / 6) * 59, w, 51,
                        () => Select(id), 19, true);
                    ui.Portrait(entries[id], id);
                }
            }
            Group("태양과 행성", 0, 9, 124);
            Group("왜행성", 9, 5, 300);
            Group("위성", 14, 17, 420);
            Group("혜성", 31, 2, 663);
            ui.Text(list, "좌우 방향키로 천체를 넘겨 볼 수 있습니다.", 38, 780, 710, 32, 17, ui.Muted);
            ui.Text(list, "33개 천체", 924, 780, 178, 32, 17, ui.Muted, 1, TextAlignmentOptions.MidlineRight);

            var settings = WindowPanel(Window.Options, "표시 설정", 720, 802);
            ui.Text(settings, "그래픽 품질", 36, 121, 540, 39, 20, ui.Warm, 1);
            string[] quality = { "Performance  ·  2K", "High  ·  4K", "Ultra  ·  8K" };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                presets[i] = ui.Button(settings, "", quality[n], 36 + n * 218, 174, 210, 59,
                    () => planets.SetQuality((Fidelity)n), 19, true);
            }
            string[] options = { "공전 궤도선", "천체 이름표", "전체 보기 축척" };
            string[] keys = { "O", "L", "R" };
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                ui.Text(settings, options[i], 36, 265 + i * 70, 285, 53, 21, ui.Ink);
                ui.Text(settings, keys[i], 364, 265 + i * 70, 64, 53, 17, ui.Muted, 1);
                choices[i] = ui.Button(settings, "", "표시", 474, 265 + i * 70, 210, 53,
                    () => ToggleOption(index), 19, true);
            }
            ui.Text(settings, "빛 번짐  ·  Bloom", 36, 475, 320, 53, 21, ui.Ink);
            bloom = ui.Button(settings, "", "기본", 474, 475, 210, 53,
                () => planets.Optics.SetBloom((planets.Optics.BloomLevel + 1) % 4), 19, true);
            ui.Text(settings, "메뉴 불투명도", 36, 545, 320, 53, 21, ui.Ink);
            ui.Button(settings, "minus", "", 474, 545, 53, 53, () => ui.ChangeOpacity(-5), 19, true);
            opacity = ui.Text(settings, "", 527, 545, 104, 53, 20, ui.Ink, 1, TextAlignmentOptions.Midline);
            ui.Button(settings, "plus", "", 631, 545, 53, 53, () => ui.ChangeOpacity(5), 19, true);
            ui.Rule(settings, 36, 631, 648);
            ui.Text(settings, "관측용 축척은 천체를 키우고 먼 궤도 사이의 간격을 줄여 보여 줍니다.",
                36, 652, 652, 42, 18, ui.Muted);

            display = ui.Button(settings, "", "창 모드로 전환", 36, 715, 210, 54, ToggleDisplay, 19, true);
            ui.Button(settings, "", "게임 종료", 498, 715, 185, 54, () => Open(Window.Quit), 19, true);
            var quit = WindowPanel(Window.Quit, "관측을 마칠까요?", 598, 230);
            ui.Button(quit, "", "계속 관측", 36, 136, 255, 56, () => Open(Window.None), 20, true);
            ui.Button(quit, "", "종료", 307, 136, 255, 56, Quit, 20, true).Foreground = ui.Warm;

            var date = WindowPanel(Window.Date, "관측 시각  ·  UTC", 842, 527);
            string[] unit = { "년", "월", "일", "시", "분", "초" };
            for (int i = 0; i < fields.Length; i++)
            {
                int index = i;
                float x = 37 + i * 130;
                ui.Text(date, unit[i], x, 118, 118, 29, 17, ui.Muted, 1, TextAlignmentOptions.Midline);
                fields[i] = ui.Text(date, "", x, 149, 118, 62, 36, ui.Ink, 1, TextAlignmentOptions.Midline);
                ui.Button(date, "minus", "", x, 221, 56, 40, () => Change(index, -1), 18, true);
                ui.Button(date, "plus", "", x + 62, 221, 56, 40, () => Change(index, 1), 18, true);
            }
            typedDate = ui.Text(date, "", 38, 275, 772, 53, 18, ui.Muted);
            ui.Rule(date, 36, 333, 770);
            ui.Button(date, "", "2024.04.08  일식", 36, 356, 248, 50,
                () => Eclipse(3, new DateTime(2024, 4, 8, 18, 17, 0, DateTimeKind.Utc)), 19, true);
            ui.Button(date, "", "2022.11.08  월식", 296, 356, 248, 50,
                () => Eclipse(14, new DateTime(2022, 11, 8, 10, 59, 0, DateTimeKind.Utc)), 19, true);
            ui.Button(date, "clock", "현재 시각", 36, 439, 160, 54, () =>
            {
                draft = DateTime.UtcNow;
                digits = "";
            }, 19, true);
            ui.Button(date, "", "취소", 560, 439, 105, 54, () => Open(Window.None));
            ui.Button(date, "check", "적용", 678, 439, 128, 54, ApplyDate, 20, true).Foreground = ui.Warm;

            var help = WindowPanel(Window.Help, "관측 안내", 860, 736);
            string[,] rows =
            {
                { "천체 선택", "천체 또는 이름 클릭   /   C  천체 목록" },
                { "시점 조작", "드래그로 회전   /   휠로 확대 및 축소" },
                { "이전 · 다음 천체", "왼쪽 · 오른쪽 방향키   /   I  일출 다시 보기" },
                { "전체 보기", "Esc  돌아가기   /   Home  시점 초기화" },
                { "시간 제어", "Space  재생·정지   /   위·아래 방향키  속도" },
                { "관측 시각", "T  날짜 선택   /   하단 날짜 클릭" },
                { "표시 전환", "O  궤도선    L  이름표    R  축척    F  감상 모드" },
                { "키보드 탐색", "Tab  이동   /   Enter  선택   /   H  안내" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                ui.Text(help, rows[i,0], 36, 124 + 52 * i, 220, 42, 20, ui.Muted);
                ui.Text(help, rows[i,1], 266, 124 + 52 * i, 561, 42, 20, ui.Ink, 1);
            }
            ui.Rule(help, 36, 555, 788);
            ui.Text(help, "NASA JPL Horizons   ·   2020–2035 UTC   ·   태양 중심 기하학적 위치",
                36, 579, 800, 34, 18, ui.Warm, 1);
            ui.Text(help, "일부 지형과 구름은 추정 표현입니다. 두 천체대는 분포를 보여 줍니다.",
                36, 620, 800, 34, 18, ui.Muted);
            ui.Text(help, "NASA / USGS   ·   Solar System Scope   ·   HYG   ·   Pretendard   ·   출처는 Credits 참조",
                36, 662, 800, 34, 17, ui.Muted);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void ToggleDisplay()
        {
            var desktop = Screen.currentResolution;
            if (Screen.fullScreen)
            {
                Screen.SetResolution(desktop.width * 4 / 5, desktop.height * 4 / 5, FullScreenMode.Windowed);
            }
            else
            {
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            }
        }

        private void ToggleOption(int index)
        {
            switch (index)
            {
                case 0: orbits.Enabled = !orbits.Enabled; break;
                case 1: showLabels = !showLabels; break;
                case 2: view.ToggleScale(); break;
            }
        }

        private void Open(Window next)
        {
            if (window == Window.Date)
            {
                clock.Paused = !restorePlay;
            }
            hover = null;
            if (next == Window.Date)
            {
                draft = clock.Utc;
                digits = "";
                restorePlay = !clock.Paused;
                clock.Paused = true;
            }
            window = next;
            modal.gameObject.SetActive(next != Window.None);
            for (int i = 1; i < windows.Length; i++)
            {
                windows[i].gameObject.SetActive(i == (int)next);
            }
        }

        private void Eclipse(int id, DateTime date)
        {
            clock.Seek(date);
            Select(id);
            clock.Paused = true;
            view.FaceSun();
        }

        private void Change(int unit, int sign)
        {
            digits = "";
            DateTime candidate = unit switch
            {
                0 => draft.AddYears(sign),
                1 => draft.AddMonths(sign),
                2 => draft.AddDays(sign),
                3 => draft.AddHours(sign),
                4 => draft.AddMinutes(sign),
                _ => draft.AddSeconds(sign)
            };
            draft = candidate < AtlasTime.Epoch ? AtlasTime.Epoch : candidate > AtlasTime.Last ? AtlasTime.Last : candidate;
        }

        private bool ReadDigits(out DateTime date)
        {
            date = draft;
            if (digits.Length == 0)
            {
                return true;
            }
            return DateTime.TryParseExact(digits, new[] { "yyyyMMdd", "yyyyMMddHHmm", "yyyyMMddHHmmss" },
                numbers, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out date)
                && date >= AtlasTime.Epoch && date <= AtlasTime.Last;
        }

        public void Type(char c)
        {
            if (window != Window.Date)
            {
                return;
            }
            if (c >= '0' && c <= '9' && digits.Length < 14)
            {
                digits += c;
            }
            else if (c == '\b' && digits.Length > 0)
            {
                digits = digits.Substring(0, digits.Length - 1);
            }
        }

        private void ApplyDate()
        {
            if (ReadDigits(out var date))
            {
                clock.Seek(date);
                Open(Window.None);
                clock.Paused = true;
            }
        }

        private void DrawWindows()
        {
            if (window == Window.List)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    entries[i].Selected = view.Target == i;
                }
            }
            if (window == Window.Options)
            {
                for (int i = 0; i < presets.Length; i++)
                {
                    presets[i].Selected = (int)planets.Quality == i;
                }
                opacity.text = ui.Opacity + "%";
                bloom.Selected = planets.Optics.BloomLevel > 0;
                bloom.Title.text = BloomLabels[planets.Optics.BloomLevel];
                display.Title.text = Screen.fullScreen ? "창 모드로 전환" : "전체 화면으로 전환";
                choices[0].Selected = orbits.Enabled;
                choices[1].Selected = showLabels;
                choices[2].Selected = view.RealScale;
                choices[0].Title.text = orbits.Enabled ? "표시" : "숨김";
                choices[1].Title.text = showLabels ? "표시" : "숨김";
                choices[2].Title.text = view.RealScale ? "실제 비율" : "관측용 축척";
            }
            if (window == Window.Date)
            {
                bool valid = ReadDigits(out var date);
                if (!valid)
                {
                    date = draft;
                }
                fields[0].text = date.Year.ToString();
                fields[1].text = date.Month.ToString("00");
                fields[2].text = date.Day.ToString("00");
                fields[3].text = date.Hour.ToString("00");
                fields[4].text = date.Minute.ToString("00");
                fields[5].text = date.Second.ToString("00");
                typedDate.color = valid ? ui.Muted : ui.Warm;
                typedDate.text = digits.Length == 0 ? "2020–2035년  ·  숫자로 연월일 또는 연월일시분초를 입력할 수 있습니다." :
                    digits + (valid ? "    Enter로 적용" : "    2020–2035년 사이의 올바른 날짜와 시각을 입력하세요.");
            }
        }
    }
}
