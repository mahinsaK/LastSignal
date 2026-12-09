using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>
    /// North-up island chart with the live player position: a corner minimap and a full-screen map panel, both uGUI,
    /// built at runtime under this object's own canvases. No second world-rendering camera.
    /// With a <see cref="GameSession"/> the full map is a modal panel opened through <see cref="GameUI.OpenMap"/>;
    /// without one (asset previews) it toggles itself on the Map action and switches the input context itself.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class IslandMapView : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Terrain terrain;
        [SerializeField] InputRouter input;
        [SerializeField] Texture2D chart;
        [SerializeField] Vector3 startPosition;
        [SerializeField] float localSpan = 450f;
        [SerializeField] string startLabel = "BEACH START";

        static readonly Color Panel = new Color(.035f, .08f, .095f, .94f);
        static readonly Color Frame = new Color(.42f, .58f, .53f);
        static readonly Color TitleColor = new Color(.91f, .95f, .89f);
        static readonly Color CaptionColor = new Color(.64f, .76f, .73f);
        static readonly Color ArrowColor = new Color(1f, .69f, .28f);

        GameSession session;
        bool built;
        Sprite arrowSprite;
        Texture2D arrowTexture;
        Font font;
        Canvas miniCanvas, fullCanvas;
        ChartView mini, full;
        Text scaleText, coordsText;
        InputRouter.Context previousContext;
        CursorLockMode previousLock;
        bool previousCursor;

        public bool IsOpen { get; private set; }
        public bool IsReady => player != null && terrain != null && chart != null;
        /// <summary>The full-screen panel; GameUI shows and hides it as a modal.</summary>
        public GameObject FullPanel { get { Build(); return fullCanvas != null ? fullCanvas.gameObject : null; } }
        public bool MinimapVisible => miniCanvas != null && miniCanvas.enabled;
        public Vector2 PlayerUV => WorldToUV(player.position);
        /// <summary>Screen-space anchored position of the player arrow inside the full chart (for tests).</summary>
        public Vector2 FullArrowPosition => full != null ? full.Arrow.anchoredPosition : Vector2.zero;
        public Vector2 FullChartSize => full != null ? full.Chart.rectTransform.rect.size : Vector2.zero;

        public Vector2 WorldToUV(Vector3 world)
        {
            var p = world - terrain.transform.position;
            return new Vector2(p.x / terrain.terrainData.size.x, p.z / terrain.terrainData.size.z);
        }

        public Rect LocalUVRect
        {
            get
            {
                var uv = PlayerUV;
                float span = Mathf.Clamp01(localSpan / terrain.terrainData.size.x);
                return new Rect(Mathf.Clamp(uv.x - span / 2, 0, 1 - span), Mathf.Clamp(uv.y - span / 2, 0, 1 - span), span, span);
            }
        }

        /// <summary>Hands open/close control to the session: the map becomes a GameUI modal.</summary>
        public void Bind(GameSession owner) => session = owner;

        void Awake() => Build();

        void Update()
        {
            if (!IsReady || !built) return;
            if (session == null && input != null)
            {
                // Standalone (preview scenes): own the toggle and the input context.
                if (input.MapPressed) { if (IsOpen) Close(); else Open(); }
                else if (IsOpen && input.BackPressed) Close();
            }
            var playing = session != null ? session.Mode == GameMode.Playing : input == null || input.Current == InputRouter.Context.Gameplay;
            miniCanvas.enabled = playing && !IsOpen;
            if (miniCanvas.enabled) RefreshMini();
            if (IsOpen) RefreshFull();
        }

        public void Open()
        {
            if (IsOpen || !IsReady) return;
            Build();
            IsOpen = true;
            fullCanvas.gameObject.SetActive(true);
            fullCanvas.enabled = true;
            RefreshFull();
            if (session == null && input != null)
            {
                previousContext = input.Current; previousLock = Cursor.lockState; previousCursor = Cursor.visible;
                input.SetContext(InputRouter.Context.UI);
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (fullCanvas != null) fullCanvas.gameObject.SetActive(false);
            if (session == null && input != null)
            {
                input.SetContext(previousContext);
                Cursor.lockState = previousLock; Cursor.visible = previousCursor;
            }
        }

        void OnDisable() { if (session == null) Close(); }

        void OnDestroy()
        {
            if (arrowSprite != null) Destroy(arrowSprite);
            if (arrowTexture != null) Destroy(arrowTexture);
        }

        // ---------------------------------------------------------------- refresh

        void RefreshMini()
        {
            var uv = LocalUVRect;
            mini.Show(uv, PlayerUV, WorldToUV(startPosition), player.eulerAngles.y);
            float quarter = uv.width * terrain.terrainData.size.x / 4f;
            scaleText.text = quarter.ToString("0") + " m";
        }

        void RefreshFull()
        {
            full.Show(new Rect(0, 0, 1, 1), PlayerUV, WorldToUV(startPosition), player.eulerAngles.y);
            var pos = player.position - terrain.transform.position;
            coordsText.text = "E " + pos.x.ToString("0000") + " m   /   N " + pos.z.ToString("0000") + " m";
        }

        // ---------------------------------------------------------------- construction

        void Build()
        {
            if (built || !IsReady) return;
            built = true;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            arrowTexture = new Texture2D(32, 40, TextureFormat.RGBA32, false) { name = "Map player direction", filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 40; y++) for (int x = 0; x < 32; x++)
            {
                float half = (39 - y) * .39f;
                bool inside = Mathf.Abs(x - 15.5f) <= half && (y >= 9 || Mathf.Abs(x - 15.5f) > (9 - y) * 1.15f);
                bool edge = Mathf.Abs(x - 15.5f) > half - 2 || y < 2;
                arrowTexture.SetPixel(x, y, !inside ? Color.clear : edge ? new Color(.08f, .14f, .15f) : ArrowColor);
            }
            arrowTexture.Apply();
            arrowSprite = Sprite.Create(arrowTexture, new Rect(0, 0, 32, 40), new Vector2(.5f, .5f));

            // Minimap: below GameUI (10) so pause and readers cover it.
            miniCanvas = MakeCanvas("Minimap", 5);
            var box = Box(miniCanvas.transform, "Box", Panel, new Vector2(1, 1), new Vector2(-18, -18), new Vector2(244, 288), new Vector2(1, 1));
            Label(box, "Title", "ISLAND", 20, true, TitleColor, TextAnchor.UpperLeft, new Vector2(14, -8), new Vector2(160, 26));
            Label(box, "Hint", "[M] MAP", 12, false, CaptionColor, TextAnchor.UpperRight, new Vector2(-8, -12), new Vector2(90, 20), right: true);
            mini = new ChartView(box, new Vector2(14, -42), 216, chart, arrowSprite, font, false, startLabel);
            Box(mini.Root, "Scale bar", Color.white, new Vector2(0, 0), new Vector2(10, 16), new Vector2(54, 2), new Vector2(0, 0));
            scaleText = Label(mini.Root, "Scale", "", 12, false, CaptionColor, TextAnchor.LowerLeft, new Vector2(10, 20), new Vector2(100, 20), bottom: true);
            Label(box, "Footer", "NORTH UP  /  YOU ▲", 12, false, CaptionColor, TextAnchor.UpperLeft, new Vector2(14, -263), new Vector2(215, 21));

            // Full map: above the HUD so objectives and prompts do not draw over the chart.
            fullCanvas = MakeCanvas("Full map", 15);
            var dim = Box(fullCanvas.transform, "Backdrop", new Color(.015f, .035f, .045f, .96f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
            var frame = Box(dim, "Frame", new Color(0, 0, 0, 0), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(740, 860), new Vector2(.5f, .5f));
            Label(frame, "Title", "LAST SIGNAL  /  ISLAND MAP", 20, true, TitleColor, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(500, 30));
            Label(frame, "Legend", "NORTH UP  ·  250 m GRID  ·  ORANGE ARROW: YOU", 12, false, CaptionColor, TextAnchor.UpperLeft, new Vector2(0, -31), new Vector2(560, 24));
            full = new ChartView(frame, new Vector2(0, -60), 740, chart, arrowSprite, font, true, startLabel);
            coordsText = Label(frame, "Coordinates", "", 12, false, CaptionColor, TextAnchor.UpperLeft, new Vector2(0, -812), new Vector2(450, 25));
            var close = Box(frame, "Close", new Color(.12f, .2f, .22f, 1f), new Vector2(1, 1), new Vector2(0, -808), new Vector2(190, 34), new Vector2(1, 1));
            var button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = close.GetComponent<Image>();
            button.onClick.AddListener(() => { if (session != null) session.UI.CloseModal(); else Close(); });
            Label(close, "Text", "RETURN  [M / ESC]", 14, true, TitleColor, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(190, 34));
            fullCanvas.gameObject.SetActive(false);
        }

        Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static RectTransform Box(Transform parent, string name, Color color, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = position; rt.sizeDelta = size;
            return rt;
        }

        Text Label(Transform parent, string name, string text, int size, bool bold, Color color, TextAnchor align, Vector2 position, Vector2 dimensions,
            bool right = false, bool bottom = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = (RectTransform)go.transform;
            var anchor = new Vector2(right ? 1 : 0, bottom ? 0 : 1);
            if (align == TextAnchor.MiddleCenter) anchor = new Vector2(.5f, .5f);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position; rt.sizeDelta = dimensions;
            return t;
        }

        /// <summary>A square chart window with start marker, player arrow and north badge.</summary>
        sealed class ChartView
        {
            public readonly RectTransform Root;
            public readonly RawImage Chart;
            public readonly RectTransform Arrow;
            readonly RectTransform start;
            readonly Text startText;
            readonly float side;

            public ChartView(Transform parent, Vector2 topLeft, float side, Texture2D chart, Sprite arrow, Font font, bool showStartLabel, string startLabel)
            {
                this.side = side;
                Root = Box(parent, "Chart frame", Frame, new Vector2(0, 1), topLeft + new Vector2(-2, 2), new Vector2(side + 4, side + 4), new Vector2(0, 1));
                var chartGo = new GameObject("Chart", typeof(RectTransform));
                chartGo.transform.SetParent(Root, false);
                Chart = chartGo.AddComponent<RawImage>();
                Chart.texture = chart; Chart.raycastTarget = false;
                var crt = Chart.rectTransform;
                crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(.5f, .5f);
                crt.sizeDelta = new Vector2(side, side);
                chartGo.AddComponent<RectMask2D>();
                start = Box(crt, "Start", new Color(.83f, .94f, .91f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8), new Vector2(.5f, .5f));
                if (showStartLabel)
                {
                    var go = new GameObject("Start label", typeof(RectTransform));
                    go.transform.SetParent(start, false);
                    startText = go.AddComponent<Text>();
                    startText.font = font; startText.text = startLabel; startText.fontSize = 12; startText.color = CaptionColor; startText.raycastTarget = false;
                    startText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var rt = startText.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, .5f);
                    rt.anchoredPosition = new Vector2(10, 0); rt.sizeDelta = new Vector2(140, 20);
                }
                var arrowGo = new GameObject("You", typeof(RectTransform));
                arrowGo.transform.SetParent(crt, false);
                var image = arrowGo.AddComponent<Image>();
                image.sprite = arrow; image.raycastTarget = false;
                Arrow = image.rectTransform;
                Arrow.anchorMin = Arrow.anchorMax = Arrow.pivot = new Vector2(.5f, .5f);
                Arrow.sizeDelta = new Vector2(24, 30);
                var north = Box(crt, "North", new Color(.04f, .1f, .12f, .85f), new Vector2(.5f, 1), new Vector2(0, -7), new Vector2(30, 23), new Vector2(.5f, 1));
                var ngo = new GameObject("N", typeof(RectTransform));
                ngo.transform.SetParent(north, false);
                var n = ngo.AddComponent<Text>();
                n.font = font; n.text = "N"; n.fontSize = 13; n.fontStyle = FontStyle.Bold; n.alignment = TextAnchor.MiddleCenter; n.color = Color.white; n.raycastTarget = false;
                var nrt = n.rectTransform; nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.one; nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            }

            Vector2 Local(Rect uv, Vector2 p) => new Vector2((p.x - uv.x) / uv.width - .5f, (p.y - uv.y) / uv.height - .5f) * side;

            public void Show(Rect uv, Vector2 playerUV, Vector2 startUV, float yaw)
            {
                Chart.uvRect = uv;
                var inside = uv.Contains(startUV);
                start.gameObject.SetActive(inside);
                if (inside) start.anchoredPosition = Local(uv, startUV);
                var p = Local(uv, playerUV);
                var limit = side / 2f - 14f;
                Arrow.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -limit, limit), Mathf.Clamp(p.y, -limit, limit));
                // uGUI rotates counter-clockwise; world yaw is clockwise from north.
                Arrow.localRotation = Quaternion.Euler(0, 0, -yaw);
            }
        }
    }
}
