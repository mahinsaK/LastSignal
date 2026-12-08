using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LastSignal.EditorTools
{
    /// <summary>Builds the uGUI hierarchy once into the scene. After that it is ordinary serialized UI to edit by hand.</summary>
    internal static class UIBuilder
    {
        static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.08f, 0.92f);
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f);
        static DefaultControls.Resources resources;

        public const string ControlsText =
            "WASD / left stick  -  move\n" +
            "Mouse / right stick  -  look\n" +
            "Shift (hold)  -  sprint (uses stamina)\n" +
            "Space  -  jump\n" +
            "E  -  interact (the prompt says what, or what is missing)\n" +
            "J or Tab  -  journal: objectives, items, clues to reread\n" +
            "H  -  use a first-aid kit\n" +
            "Esc  -  pause / close panels\n\n" +
            "Radio panel:  A/D or arrows tune (Shift = coarse),  Enter transmits.\n\n" +
            "Everything essential is written down somewhere on the island.\nSound helps, but you never need it.";

        public static GameUI Build(Transform root, out HudView hud)
        {
            resources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
            };

            var canvasGo = BuildKit.Group("_UI", root);
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var ui = canvasGo.AddComponent<GameUI>();

            var es = BuildKit.Group("EventSystem", root);
            var eventSystem = es.AddComponent<EventSystem>();
            eventSystem.sendNavigationEvents = false; // keyboard keys belong to gameplay/tuning, not menu focus
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var hudView = BuildHud(canvasGo.transform);
            hud = hudView;
            var journal = BuildJournal(canvasGo.transform);
            var tuning = BuildTuning(canvasGo.transform);

            // Reader
            var reader = Window(canvasGo.transform, "ReaderPanel", new Vector2(1100, 720));
            var readerTitle = Txt(reader, "Title", "", 40, TextAnchor.UpperLeft, new Vector2(40, -30), new Vector2(1020, 56), FontStyle.Bold);
            var readerHeader = Txt(reader, "Header", "", 22, TextAnchor.UpperLeft, new Vector2(40, -92), new Vector2(1020, 34), FontStyle.Italic, new Color(0.75f, 0.85f, 0.9f));
            var readerBody = Txt(reader, "Body", "", 28, TextAnchor.UpperLeft, new Vector2(40, -140), new Vector2(1020, 470));
            var readerClose = Btn(reader, "Close  [Esc]", new Vector2(0, -660), new Vector2(260, 56), center: true);

            // Pause
            var pause = Window(canvasGo.transform, "PausePanel", new Vector2(760, 820));
            Txt(pause, "Title", "PAUSED", 48, TextAnchor.UpperCenter, new Vector2(0, -30), new Vector2(700, 64), FontStyle.Bold, center: true);
            var resume = Btn(pause, "Resume  [Esc]", new Vector2(0, -120), new Vector2(420, 60), center: true);
            var pauseHelp = Btn(pause, "Controls / Help", new Vector2(0, -195), new Vector2(420, 60), center: true);
            var restart = Btn(pause, "Restart from the beginning", new Vector2(0, -270), new Vector2(420, 60), center: true);
            var pauseQuit = Btn(pause, "Quit to desktop", new Vector2(0, -345), new Vector2(420, 60), center: true);
            var sensitivity = SliderRow(pause, "Look sensitivity", -440);
            var volume = SliderRow(pause, "Master volume", -510);
            var invert = ToggleRow(pause, "Invert look Y", -580);
            var wildlife = ToggleRow(pause, "Placeholder patrol agent (behaviour demo)", -640);
            Txt(pause, "Note", "Restart clears all progress in this run. There is no save file.", 20, TextAnchor.UpperCenter,
                new Vector2(0, -720), new Vector2(700, 60), FontStyle.Italic, new Color(0.8f, 0.8f, 0.8f), center: true);

            // Help
            var help = Window(canvasGo.transform, "HelpPanel", new Vector2(1000, 760));
            Txt(help, "Title", "CONTROLS", 44, TextAnchor.UpperLeft, new Vector2(40, -30), new Vector2(900, 60), FontStyle.Bold);
            Txt(help, "Body", ControlsText, 27, TextAnchor.UpperLeft, new Vector2(40, -110), new Vector2(920, 540));
            var helpBack = Btn(help, "Back", new Vector2(0, -690), new Vector2(240, 56), center: true);

            // Collapse
            var collapse = FullScreen(canvasGo.transform, "CollapsePanel", new Color(0f, 0f, 0f, 0.88f));
            var collapseText = Txt(collapse, "Text", "", 40, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1400, 400), center: true, middle: true);

            // Win
            var win = FullScreen(canvasGo.transform, "WinPanel", new Color(0.02f, 0.06f, 0.09f, 0.94f));
            var winText = Txt(win, "Text", "", 44, TextAnchor.MiddleCenter, new Vector2(0, 120), new Vector2(1500, 500), center: true, middle: true);
            var winRestart = Btn(win, "Play again", new Vector2(-170, -260), new Vector2(300, 64), center: true, middle: true);
            var winQuit = Btn(win, "Quit", new Vector2(170, -260), new Vector2(300, 64), center: true, middle: true);

            // Title (top-most)
            var title = FullScreen(canvasGo.transform, "TitlePanel", new Color(0.02f, 0.05f, 0.07f, 0.97f));
            Txt(title, "Game", "LAST SIGNAL", 120, TextAnchor.MiddleCenter, new Vector2(0, 300), new Vector2(1600, 160), FontStyle.Bold, center: true, middle: true);
            Txt(title, "Tag", "One island. One survivor. One last chance to be heard.", 30, TextAnchor.MiddleCenter, new Vector2(0, 200), new Vector2(1600, 50), FontStyle.Italic, new Color(0.75f, 0.88f, 0.95f), center: true, middle: true);
            var premise = Txt(title, "Premise", "", 30, TextAnchor.MiddleCenter, new Vector2(0, 60), new Vector2(1200, 200), center: true, middle: true);
            var start = Btn(title, "Start", new Vector2(0, -120), new Vector2(380, 70), center: true, middle: true);
            var titleHelp = Btn(title, "Controls", new Vector2(0, -205), new Vector2(380, 60), center: true, middle: true);
            var titleQuit = Btn(title, "Quit", new Vector2(0, -280), new Vector2(380, 60), center: true, middle: true);
            Txt(title, "Prototype", "Foundation prototype - placeholder art and text. GAMORA 2026 entry in progress.", 20, TextAnchor.MiddleCenter,
                new Vector2(0, -470), new Vector2(1600, 40), FontStyle.Italic, new Color(0.6f, 0.6f, 0.6f), center: true, middle: true);

            help.transform.SetAsLastSibling(); // help can open over the title

            var recording = canvasGo.AddComponent<AudioSource>();
            recording.playOnAwake = false;
            recording.spatialBlend = 0f;

            BuildKit.Wire(ui, so =>
            {
                so.Ref("hud", hudView);
                so.Ref("journal", journal);
                so.Ref("tuning", tuning);
                so.Ref("titlePanel", title);
                so.Ref("pausePanel", pause);
                so.Ref("helpPanel", help);
                so.Ref("readerPanel", reader);
                so.Ref("collapsePanel", collapse);
                so.Ref("winPanel", win);
                so.Ref("premiseText", premise);
                so.Ref("readerTitle", readerTitle);
                so.Ref("readerHeader", readerHeader);
                so.Ref("readerBody", readerBody);
                so.Ref("collapseText", collapseText);
                so.Ref("winText", winText);
                so.Ref("startButton", start);
                so.Ref("titleHelpButton", titleHelp);
                so.Ref("titleQuitButton", titleQuit);
                so.Ref("resumeButton", resume);
                so.Ref("pauseHelpButton", pauseHelp);
                so.Ref("restartButton", restart);
                so.Ref("pauseQuitButton", pauseQuit);
                so.Ref("helpBackButton", helpBack);
                so.Ref("readerCloseButton", readerClose);
                so.Ref("winRestartButton", winRestart);
                so.Ref("winQuitButton", winQuit);
                so.Ref("sensitivitySlider", sensitivity);
                so.Ref("volumeSlider", volume);
                so.Ref("wildlifeToggle", wildlife);
                so.Ref("invertYToggle", invert);
                so.Ref("recordingSource", recording);
            });
            return ui;
        }

        static HudView BuildHud(Transform canvas)
        {
            var go = BuildKit.Group("HUD", canvas);
            Stretch(go.AddComponent<RectTransform>());
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var hud = go.AddComponent<HudView>();

            var flash = Img(go.transform, "DamageFlash", new Color(0.8f, 0.05f, 0.05f, 0f));
            Stretch(flash.rectTransform);

            var cross = Img(go.transform, "Crosshair", new Color(1f, 1f, 1f, 0.5f));
            Anchor(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));

            var objectivesBg = Img(go.transform, "ObjectivesBg", Dim);
            Anchor(objectivesBg.rectTransform, new Vector2(0, 1), new Vector2(330, -95), new Vector2(620, 150));
            var objectives = Txt(go.transform, "Objectives", "OBJECTIVES", 25, TextAnchor.UpperLeft, Vector2.zero, Vector2.zero);
            Anchor(objectives.rectTransform, new Vector2(0, 1), new Vector2(330, -95), new Vector2(590, 140));

            var prompt = Txt(go.transform, "Prompt", "", 32, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, FontStyle.Bold);
            Anchor(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1400, 44));
            Shadow(prompt);
            var detail = Txt(go.transform, "PromptDetail", "", 24, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            Anchor(detail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -128), new Vector2(1400, 36));
            Shadow(detail);

            var toastBg = Img(go.transform, "ToastBg", new Color(0, 0, 0, 0.35f));
            Anchor(toastBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1300, 64));
            var toast = Txt(go.transform, "Toast", "", 26, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            Anchor(toast.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1280, 64));
            Shadow(toast);

            var caption = Txt(go.transform, "Caption", "", 28, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            Anchor(caption.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(1500, 80));
            Shadow(caption);

            var healthFill = Meter(go.transform, "Health", new Vector2(240, 90), new Color(0.85f, 0.3f, 0.25f), out var healthText);
            var staminaFill = Meter(go.transform, "Stamina", new Vector2(240, 50), new Color(0.35f, 0.75f, 0.9f), out var staminaText);

            BuildKit.Wire(hud, so =>
            {
                so.Ref("group", group);
                so.Ref("promptText", prompt);
                so.Ref("promptDetailText", detail);
                so.Ref("objectivesText", objectives);
                so.Ref("toastText", toast);
                so.Ref("captionText", caption);
                so.Ref("healthText", healthText);
                so.Ref("staminaText", staminaText);
                so.Ref("healthFill", healthFill);
                so.Ref("staminaFill", staminaFill);
                so.Ref("crosshair", cross);
                so.Ref("damageFlash", flash);
            });
            return hud;
        }

        static Image Meter(Transform parent, string name, Vector2 position, Color color, out Text label)
        {
            var bg = Img(parent, name + "Bg", new Color(0, 0, 0, 0.6f));
            Anchor(bg.rectTransform, new Vector2(0, 0), position, new Vector2(400, 28));
            var fill = Img(bg.transform, name + "Fill", color);
            fill.sprite = resources.standard;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform);
            label = Txt(bg.transform, name + "Label", name.ToUpperInvariant(), 20, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, FontStyle.Bold);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(10, 0);
            Shadow(label);
            return fill;
        }

        static JournalView BuildJournal(Transform canvas)
        {
            var w = Window(canvas, "JournalPanel", new Vector2(1500, 860));
            var view = w.AddComponent<JournalView>();
            Txt(w, "Title", "JOURNAL", 44, TextAnchor.UpperLeft, new Vector2(40, -26), new Vector2(600, 60), FontStyle.Bold);
            Txt(w, "ObjHeader", "Objectives", 28, TextAnchor.UpperLeft, new Vector2(40, -100), new Vector2(680, 40), FontStyle.Bold);
            var objectives = Txt(w, "Objectives", "", 24, TextAnchor.UpperLeft, new Vector2(40, -145), new Vector2(680, 360));
            Txt(w, "InvHeader", "Carrying", 28, TextAnchor.UpperLeft, new Vector2(40, -520), new Vector2(680, 40), FontStyle.Bold);
            var inventory = Txt(w, "Inventory", "", 24, TextAnchor.UpperLeft, new Vector2(40, -565), new Vector2(680, 200));
            Txt(w, "ClueHeader", "Clues (click to reread)", 28, TextAnchor.UpperLeft, new Vector2(780, -100), new Vector2(680, 40), FontStyle.Bold);

            var list = BuildKit.Group("ClueList", w.transform).AddComponent<RectTransform>();
            TopLeft(list, new Vector2(780, -150), new Vector2(680, 600));
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            var template = Btn(list, "Clue", Vector2.zero, new Vector2(680, 54));
            template.name = "ClueButtonTemplate";
            template.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            template.gameObject.SetActive(false);
            var close = Btn(w, "Close  [Esc]", new Vector2(0, -800), new Vector2(260, 52), center: true);

            BuildKit.Wire(view, so =>
            {
                so.Ref("objectivesText", objectives);
                so.Ref("inventoryText", inventory);
                so.Ref("clueList", list);
                so.Ref("clueButtonTemplate", template);
                so.Ref("closeButton", close);
            });
            return view;
        }

        static TuningView BuildTuning(Transform canvas)
        {
            var w = Window(canvas, "TuningPanel", new Vector2(1200, 760));
            var view = w.AddComponent<TuningView>();
            Txt(w, "Title", "FIELD RADIO - RECEIVER / TRANSMITTER", 34, TextAnchor.UpperCenter, new Vector2(0, -26), new Vector2(1100, 50), FontStyle.Bold, center: true);
            var freq = Txt(w, "Frequency", "26.50 MHz", 96, TextAnchor.UpperCenter, new Vector2(0, -90), new Vector2(1100, 120), FontStyle.Bold, new Color(1f, 0.9f, 0.6f), center: true);

            var barBg = Img(w.transform, "StrengthBg", new Color(0, 0, 0, 0.7f));
            TopCenter(barBg.rectTransform, new Vector2(0, -230), new Vector2(900, 34));
            var fill = Img(barBg.transform, "StrengthFill", new Color(0.55f, 0.9f, 0.6f));
            fill.sprite = resources.standard;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform);
            var strength = Txt(w, "StrengthText", "SIGNAL", 30, TextAnchor.UpperCenter, new Vector2(0, -280), new Vector2(1100, 44), FontStyle.Bold, center: true);
            var reading = Txt(w, "Reading", "", 28, TextAnchor.UpperCenter, new Vector2(0, -335), new Vector2(1100, 44), FontStyle.Italic, center: true);

            var down2 = Btn(w, "<<", new Vector2(-330, -420), new Vector2(120, 64), center: true);
            var down1 = Btn(w, "<", new Vector2(-190, -420), new Vector2(120, 64), center: true);
            var up1 = Btn(w, ">", new Vector2(190, -420), new Vector2(120, 64), center: true);
            var up2 = Btn(w, ">>", new Vector2(330, -420), new Vector2(120, 64), center: true);
            var transmit = Btn(w, "TRANSMIT  [Enter]", new Vector2(0, -420), new Vector2(220, 64), center: true);
            var result = Txt(w, "Result", "", 26, TextAnchor.UpperCenter, new Vector2(0, -510), new Vector2(1100, 90), center: true);
            Txt(w, "Hint", "A/D or arrows: tune 0.05 MHz   Shift: 0.25 MHz   Enter: transmit   Esc: close", 22, TextAnchor.UpperCenter,
                new Vector2(0, -620), new Vector2(1100, 36), FontStyle.Italic, new Color(0.75f, 0.75f, 0.75f), center: true);
            var close = Btn(w, "Close  [Esc]", new Vector2(0, -680), new Vector2(240, 52), center: true);
            foreach (var b in new[] { down2, down1, up1, up2, transmit, close }) b.navigation = new Navigation { mode = Navigation.Mode.None };

            var staticSource = w.AddComponent<AudioSource>();
            var carrierSource = BuildKit.Group("Carrier", w.transform).AddComponent<AudioSource>();
            foreach (var s in new[] { staticSource, carrierSource }) { s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; }

            BuildKit.Wire(view, so =>
            {
                so.Ref("frequencyText", freq);
                so.Ref("strengthText", strength);
                so.Ref("readingText", reading);
                so.Ref("resultText", result);
                so.Ref("strengthFill", fill);
                so.Ref("coarseDown", down2);
                so.Ref("fineDown", down1);
                so.Ref("fineUp", up1);
                so.Ref("coarseUp", up2);
                so.Ref("transmitButton", transmit);
                so.Ref("closeButton", close);
                so.Ref("staticSource", staticSource);
                so.Ref("carrierSource", carrierSource);
            });
            return view;
        }

        // ------------------------------------------------------------ primitives

        static GameObject Window(Transform parent, string name, Vector2 size)
        {
            var img = Img(parent, name, PanelColor);
            Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            img.raycastTarget = true;
            return img.gameObject;
        }

        static GameObject FullScreen(Transform parent, string name, Color color)
        {
            var img = Img(parent, name, color);
            Stretch(img.rectTransform);
            img.raycastTarget = true;
            return img.gameObject;
        }

        static Image Img(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Vector2 position, Vector2 dimensions,
            FontStyle style = FontStyle.Normal, Color? color = null, bool center = false, bool middle = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = BuildKit.Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (dimensions != Vector2.zero)
            {
                var anchor = new Vector2(center ? 0.5f : 0f, middle ? 0.5f : 1f);
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = anchor;
                rt.pivot = new Vector2(center ? 0.5f : 0f, middle ? 0.5f : 1f);
                rt.anchoredPosition = position;
                rt.sizeDelta = dimensions;
            }
            return t;
        }

        static Text Txt(GameObject parent, string name, string text, int size, TextAnchor align, Vector2 position, Vector2 dimensions,
            FontStyle style = FontStyle.Normal, Color? color = null, bool center = false, bool middle = false) =>
            Txt(parent.transform, name, text, size, align, position, dimensions, style, color, center, middle);

        static Button Btn(Component parent, string label, Vector2 position, Vector2 size, bool center = false, bool middle = false) =>
            Btn(parent.transform, label, position, size, center, middle);

        static Button Btn(GameObject parent, string label, Vector2 position, Vector2 size, bool center = false, bool middle = false) =>
            Btn(parent.transform, label, position, size, center, middle);

        static Button Btn(Transform parent, string label, Vector2 position, Vector2 size, bool center, bool middle)
        {
            var go = DefaultControls.CreateButton(resources);
            go.name = "Button_" + label.Split(' ')[0];
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            var anchor = new Vector2(center ? 0.5f : 0f, middle ? 0.5f : 1f);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(center ? 0.5f : 0f, middle ? 0.5f : 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponentInChildren<Text>();
            text.text = label;
            text.font = BuildKit.Font;
            text.fontSize = 26;
            text.color = new Color(0.1f, 0.1f, 0.1f);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = size.y;
            return go.GetComponent<Button>();
        }

        static Slider SliderRow(GameObject parent, string label, float y)
        {
            Txt(parent, label + "Label", label, 24, TextAnchor.MiddleLeft, new Vector2(60, y), new Vector2(320, 40));
            var go = DefaultControls.CreateSlider(resources);
            go.name = "Slider_" + label;
            go.transform.SetParent(parent.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(400, y - 10);
            rt.sizeDelta = new Vector2(300, 24);
            return go.GetComponent<Slider>();
        }

        static Toggle ToggleRow(GameObject parent, string label, float y)
        {
            var go = DefaultControls.CreateToggle(resources);
            go.name = "Toggle_" + label.Split(' ')[0];
            go.transform.SetParent(parent.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(60, y);
            rt.sizeDelta = new Vector2(660, 40);
            var text = go.GetComponentInChildren<Text>();
            text.text = label;
            text.font = BuildKit.Font;
            text.fontSize = 24;
            text.color = Color.white;
            return go.GetComponent<Toggle>();
        }

        static void Shadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.9f);
            s.effectDistance = new Vector2(2, -2);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void TopLeft(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void TopCenter(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
