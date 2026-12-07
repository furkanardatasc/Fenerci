using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fenerci
{
    /// <summary>Ana menü, ayarlar, kontroller, yeni oyun onayı ve duraklatma menüsü.</summary>
    public class Menus
    {
        enum Page { None, Main, Settings, Controls, Confirm, Pause, Map }
        Page page = Page.None, returnTo = Page.Main;
        RectTransform mapContent;
        bool mapFromPlay;

        readonly Canvas canvas;
        readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();
        GameObject dim;
        Button continueBtn;
        Text newGameLabel, hintText;
        readonly List<(Button btn, Lang lang)> langButtons = new List<(Button, Lang)>();
        readonly List<(Text t, System.Func<float> get)> pct = new List<(Text, System.Func<float>)>();

        public bool IsOpen => page != Page.None;
        public bool IsMapOpen => page == Page.Map;

        public Menus()
        {
            canvas = UIKit.Canvas("Menus", 20);
            var root = canvas.transform;
            dim = UIKit.Image(root, new Color(0, 0, 0, 0.55f), null, "dim").gameObject;
            UIKit.Stretch(dim.GetComponent<RectTransform>());
            dim.GetComponent<Image>().raycastTarget = true; // menü açıkken oyuna dokunuş geçmesin

            BuildMain(root);
            BuildSettings(root);
            BuildControls(root);
            BuildConfirm(root);
            BuildPause(root);
            BuildMap(root);
            Show(Page.None);
        }

        // ---------- sayfalar ----------
        RectTransform PanelBox(Transform root, Page p, Vector2 size)
        {
            var box = UIKit.Image(root, UIKit.Panel, null, p.ToString()).rectTransform;
            UIKit.Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            box.pivot = new Vector2(0.5f, 0.5f);
            var o = box.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.91f, 0.89f, 0.82f, 0.25f);
            box.GetComponent<Image>().raycastTarget = true;
            pages[p] = box.gameObject;
            return box;
        }

        void BuildMain(Transform root)
        {
            var page = UIKit.Rect(root, "Main"); UIKit.Stretch(page);
            pages[Page.Main] = page.gameObject;
            var title = UIKit.Text(page, "F E N E R C İ", 92, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1000, 120));
            UIKit.Shadowed(title);
            var sub = UIKit.LText(page, "subtitle", 32, TextAnchor.MiddleCenter, UIKit.InkDim, FontStyle.Italic);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -205), new Vector2(800, 50));

            var col = UIKit.Column(page, "buttons", 16);
            UIKit.Place(col, new Vector2(0.5f, 0.5f), new Vector2(0, -70), Vector2.zero);
            col.pivot = new Vector2(0.5f, 0.5f);
            var size = new Vector2(420, 78);
            continueBtn = UIKit.Button(col, "continue", () => Game.I.StartGame(false), size);
            var ng = UIKit.Button(col, "newgame", () =>
            {
                if (SaveData.Exists) { returnTo = Page.Main; Show(Page.Confirm); }
                else Game.I.StartGame(true);
            }, size);
            newGameLabel = ng.GetComponentInChildren<Text>();
            var row = UIKit.Row(col, "row", 16);
            UIKit.Button(row, "settings", () => { returnTo = Page.Main; Show(Page.Settings); }, new Vector2(202, 70), 26);
            UIKit.Button(row, "controls", () => { returnTo = Page.Main; Show(Page.Controls); }, new Vector2(202, 70), 26);
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer)
                UIKit.Button(col, "quit", Application.Quit, new Vector2(420, 60), 24);

            hintText = UIKit.Text(page, "", 22, TextAnchor.MiddleCenter, UIKit.InkDim);
            UIKit.Place(hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1000, 40));
        }

        void BuildSettings(Transform root)
        {
            var box = PanelBox(root, Page.Settings, new Vector2(820, 600));
            var col = UIKit.Column(box, "col", 22);
            UIKit.Place(col, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Fixed(UIKit.LText(col, "settings", 44, TextAnchor.MiddleCenter, UIKit.Ink), 700, 64);

            // dil
            var langRow = UIKit.Row(col, "lang", 18);
            UIKit.Fixed(UIKit.LText(langRow, "language", 28, TextAnchor.MiddleLeft, UIKit.Ink), 250, 70);
            AddLang(langRow, "Türkçe", Lang.TR);
            AddLang(langRow, "English", Lang.EN);

            AddVolume(col, "master", () => Settings.Master, v => Settings.Master = v);
            AddVolume(col, "music", () => Settings.Music, v => Settings.Music = v);
            AddVolume(col, "sfx", () => Settings.Sfx, v => Settings.Sfx = v);

            UIKit.Button(col, "back", () => Back(), new Vector2(300, 70));
        }

        void AddLang(Transform row, string label, Lang lang)
        {
            var b = UIKit.Button(row, null, () =>
            {
                Loc.Set(lang); Settings.Save(); RefreshLang();
            }, new Vector2(200, 70), 28, label);
            langButtons.Add((b, lang));
        }

        void AddVolume(Transform col, string key, System.Func<float> get, System.Action<float> set)
        {
            var row = UIKit.Row(col, key, 18);
            UIKit.Fixed(UIKit.LText(row, key, 28, TextAnchor.MiddleLeft, UIKit.Ink), 250, 60);
            Text val = null;
            UIKit.Slider(row, get(), v =>
            {
                set(v); Settings.Apply(); Settings.Save();
                if (val) val.text = Mathf.RoundToInt(v * 100) + "%";
            }, new Vector2(330, 56));
            val = UIKit.Fixed(UIKit.Text(row, Mathf.RoundToInt(get() * 100) + "%", 26, TextAnchor.MiddleRight, UIKit.InkDim), 90, 60);
            pct.Add((val, get));
        }

        void RefreshLang()
        {
            foreach (var (btn, lang) in langButtons)
            {
                bool on = Loc.Current == lang;
                btn.GetComponent<Image>().color = on ? new Color(0.35f, 0.25f, 0.12f, 0.95f) : UIKit.ButtonBg;
                btn.GetComponentInChildren<Text>().color = on ? UIKit.Accent : UIKit.Ink;
            }
            RefreshMain();
        }

        void BuildControls(Transform root)
        {
            var box = PanelBox(root, Page.Controls, new Vector2(1060, 710));
            var col = UIKit.Column(box, "col", 4);
            UIKit.Place(col, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Fixed(UIKit.LText(col, "controls", 44, TextAnchor.MiddleCenter, UIKit.Ink), 900, 64);

            var head = UIKit.Row(col, "head", 20);
            UIKit.Fixed(UIKit.Text(head, "", 24, TextAnchor.MiddleLeft, UIKit.Ink), 260, 44);
            UIKit.Fixed(UIKit.LText(head, "ctrl_touch", 26, TextAnchor.MiddleLeft, UIKit.Accent, FontStyle.Bold), 420, 44);
            UIKit.Fixed(UIKit.LText(head, "ctrl_keys", 26, TextAnchor.MiddleLeft, UIKit.Accent, FontStyle.Bold), 260, 44);

            string[,] rows =
            {
                { "act_move", "touch_move", "keys_move" },
                { "act_jump", "touch_jump", "keys_jump" },
                { "act_attack", "touch_attack", "keys_attack" },
                { "act_aim", "touch_aim", "keys_aim" },
                { "act_dash", "touch_dash", "keys_dash" },
                { "act_wall", "touch_wall", "keys_wall" },
                { "act_double", "touch_double", "keys_double" },
                { "act_focus", "touch_focus", "keys_focus" },
                { "act_spell", "touch_spell", "keys_spell" },
                { "act_pause", "touch_pause", "keys_pause" },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                var r = UIKit.Row(col, "r" + i, 20);
                UIKit.Fixed(UIKit.LText(r, rows[i, 0], 22, TextAnchor.MiddleLeft, UIKit.Ink, FontStyle.Bold), 260, 42);
                UIKit.Fixed(UIKit.LText(r, rows[i, 1], 21, TextAnchor.MiddleLeft, UIKit.Ink), 420, 42);
                UIKit.Fixed(UIKit.LText(r, rows[i, 2], 21, TextAnchor.MiddleLeft, UIKit.InkDim), 260, 42);
            }
            UIKit.Button(col, "back", () => Back(), new Vector2(300, 70));
        }

        void BuildConfirm(Transform root)
        {
            var box = PanelBox(root, Page.Confirm, new Vector2(760, 330));
            var col = UIKit.Column(box, "col", 30);
            UIKit.Place(col, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Fixed(UIKit.LText(col, "confirm_new", 30, TextAnchor.MiddleCenter, UIKit.Ink), 640, 100);
            var row = UIKit.Row(col, "row", 24);
            UIKit.Button(row, "yes", () => Game.I.StartGame(true), new Vector2(240, 76));
            UIKit.Button(row, "no", () => Show(Page.Main), new Vector2(240, 76));
        }

        void BuildPause(Transform root)
        {
            var box = PanelBox(root, Page.Pause, new Vector2(560, 640));
            var col = UIKit.Column(box, "col", 16);
            UIKit.Place(col, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Fixed(UIKit.LText(col, "paused", 44, TextAnchor.MiddleCenter, UIKit.Ink), 480, 70);
            var size = new Vector2(400, 74);
            UIKit.Button(col, "resume", () => Game.I.Resume(), size);
            UIKit.Button(col, "map", () => ShowMap(false), size);
            UIKit.Button(col, "settings", () => { returnTo = Page.Pause; Show(Page.Settings); }, size);
            UIKit.Button(col, "controls", () => { returnTo = Page.Pause; Show(Page.Controls); }, size);
            UIKit.Button(col, "tomenu", () => Game.I.ToMainMenu(), size);
        }

        void BuildMap(Transform root)
        {
            var box = PanelBox(root, Page.Map, new Vector2(1180, 660));
            var title = UIKit.LText(box, "map", 40, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(600, 56));
            mapContent = UIKit.Rect(box, "content");
            UIKit.Place(mapContent, new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(1080, 460));
            mapContent.pivot = new Vector2(0.5f, 0.5f);
            var legend = UIKit.LText(box, "map_legend", 20, TextAnchor.MiddleCenter, UIKit.InkDim);
            UIKit.Place(legend.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(1000, 30));
            var back = UIKit.Button(box, "back", () => Back(), new Vector2(260, 64));
            UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(260, 64));
        }

        /// <summary>Gezilen odaları dünya konumlarına göre çizer.</summary>
        void DrawMap()
        {
            for (int i = mapContent.childCount - 1; i >= 0; i--) Object.Destroy(mapContent.GetChild(i).gameObject);
            var save = SaveData.Current;
            var game = Game.I;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var d in RoomDefs.All)
            {
                if (!save.visited.Contains(d.id)) continue;
                minX = Mathf.Min(minX, d.wx); minY = Mathf.Min(minY, d.wy);
                maxX = Mathf.Max(maxX, d.wx + d.W); maxY = Mathf.Max(maxY, d.wy + d.H);
            }
            if (minX > maxX) return;
            float s = Mathf.Min(1060f / (maxX - minX), 440f / (maxY - minY), 9f);
            float ox = (minX + maxX) / 2f, oy = (minY + maxY) / 2f;
            RectTransform Box(float x, float y, float w, float h, Color c, string name)
            {
                var img = UIKit.Image(mapContent, c, null, name);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2((x - ox) * s, -(y - oy) * s);
                rt.sizeDelta = new Vector2(w * s, h * s);
                return rt;
            }
            void Dot(float x, float y, Color c, float size, string name)
            {
                var img = UIKit.Image(mapContent, c, Art.Disc, name);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((x - ox) * s, -(y - oy) * s);
                rt.sizeDelta = new Vector2(size, size);
            }
            foreach (var d in RoomDefs.All)
            {
                if (!save.visited.Contains(d.id)) continue;
                bool here = game != null && game.Room != null && game.Room.Id == d.id;
                Box(d.wx, d.wy, d.W, d.H, here ? new Color(0.55f, 0.5f, 0.42f, 0.9f) : new Color(0.25f, 0.24f, 0.28f, 0.9f), d.id)
                    .gameObject.AddComponent<Outline>().effectColor = new Color(0.91f, 0.89f, 0.82f, 0.6f);
                // içi: kayaları koyu çiz (yalnızca kabaca: satır satır)
                for (int y = 0; y < d.H; y++)
                {
                    int run = -1;
                    for (int x = 0; x <= d.W; x++)
                    {
                        bool solid = x < d.W && (d.g[y][x] == '#' || d.g[y][x] == '%'); // gizli duvarlar haritada da kaya
                        if (solid && run < 0) run = x;
                        if (!solid && run >= 0) { Box(d.wx + run, d.wy + y, x - run, 1, new Color(0.05f, 0.05f, 0.07f, 0.85f), "r"); run = -1; }
                    }
                }
                var label = UIKit.Text(mapContent, Loc.Get(d.nameKey), 15, TextAnchor.UpperCenter, UIKit.Ink);
                var lr = label.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f); lr.pivot = new Vector2(0.5f, 1);
                lr.anchoredPosition = new Vector2((d.wx + d.W / 2f - ox) * s, -(d.wy - oy) * s - 4);
                lr.sizeDelta = new Vector2(Mathf.Max(120, d.W * s), 40);
                UIKit.Shadowed(label);
                foreach (var e in d.ents) if (e.type == "bench") Dot(d.wx + e.x + 0.5f, d.wy + e.y, UIKit.Accent, 12, "bench");
            }
            if (save.HasShade && save.visited.Contains(save.shadeRoom))
            {
                var sd = RoomDefs.Get(save.shadeRoom);
                Dot(sd.wx + save.shadeX / Phys.T, sd.wy + save.shadeY / Phys.T - 1, new Color(0.7f, 0.5f, 1f), 16, "shade");
            }
            if (game != null && game.Room != null)
            {
                var d = game.Room.Def; var p = game.Player;
                Dot(d.wx + p.cx / Phys.T, d.wy + p.cy / Phys.T, Color.white, 14, "you");
            }
        }

        public void ShowMap(bool fromPlay)
        {
            mapFromPlay = fromPlay;
            Show(Page.Map);
            DrawMap();
        }

        // ---------- gezinme ----------
        void Show(Page p)
        {
            page = p;
            foreach (var kv in pages) kv.Value.SetActive(kv.Key == p);
            dim.SetActive(p != Page.None && p != Page.Main);
            if (p == Page.Main) RefreshMain();
            if (p == Page.Settings)
            {
                RefreshLang();
                foreach (var (t, get) in pct) t.text = Mathf.RoundToInt(get() * 100) + "%";
            }
        }

        void RefreshMain()
        {
            if (continueBtn == null) return;
            bool has = SaveData.Exists;
            continueBtn.gameObject.SetActive(has);
            if (newGameLabel) newGameLabel.GetComponent<LocText>().key = has ? "newgame" : "start";
            newGameLabel?.GetComponent<LocText>().Refresh();
            if (hintText) hintText.text = Loc.Get(Game.I != null && Game.I.In.TouchMode ? "hint_touch" : "hint_keys");
        }

        public void ShowMain() => Show(Page.Main);
        public void ShowPause() => Show(Page.Pause);
        public void Hide() => Show(Page.None);

        /// <summary>Geri tuşu / Esc. true dönerse menü olayı tüketti.</summary>
        public bool Back()
        {
            switch (page)
            {
                case Page.Settings:
                case Page.Controls:
                case Page.Confirm:
                    Show(page == Page.Confirm ? Page.Main : returnTo); return true;
                case Page.Pause: Game.I.Resume(); return true;
                case Page.Map:
                    if (mapFromPlay) Game.I.Resume(); else Show(Page.Pause);
                    return true;
                default: return false;
            }
        }
    }
}
