using UnityEngine;
using UnityEngine.InputSystem;

namespace LastSignal
{
    /// <summary>North-up terrain chart with live player position; no second world-rendering camera.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class IslandMapView : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Terrain terrain;
        [SerializeField] InputRouter input;
        [SerializeField] Texture2D chart;
        [SerializeField] Vector3 startPosition;
        [SerializeField] float localSpan = 450f;
        Texture2D arrow;
        GUIStyle title, caption, label;
        InputRouter.Context previousContext;
        CursorLockMode previousLock;
        bool previousCursor;
        public bool IsOpen { get; private set; }
        public Vector2 PlayerUV => WorldToUV(player.position);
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
        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.mKey.wasPressedThisFrame) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen && k.escapeKey.wasPressedThisFrame) Close();
        }
        public void Open()
        {
            if (IsOpen || player == null || chart == null) return;
            previousContext = input.Current; previousLock = Cursor.lockState; previousCursor = Cursor.visible;
            IsOpen = true; input.SetContext(InputRouter.Context.UI);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false; input.SetContext(previousContext);
            Cursor.lockState = previousLock; Cursor.visible = previousCursor;
        }
        void OnDisable() => Close();
        void OnDestroy() { if (arrow != null) Destroy(arrow); }
        void InitStyle()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(.91f, .95f, .89f);
            caption = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            caption.normal.textColor = new Color(.64f, .76f, .73f);
            label = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            label.normal.textColor = Color.white;
            arrow = new Texture2D(32, 40, TextureFormat.RGBA32, false) { name = "Map player direction", filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 40; y++) for (int x = 0; x < 32; x++)
            {
                float half = (39 - y) * .39f;
                bool inside = Mathf.Abs(x - 15.5f) <= half && (y >= 9 || Mathf.Abs(x - 15.5f) > (9 - y) * 1.15f);
                bool edge = Mathf.Abs(x - 15.5f) > half - 2 || y < 2;
                arrow.SetPixel(x, y, !inside ? Color.clear : edge ? new Color(.08f,.14f,.15f) : new Color(1f,.69f,.28f));
            }
            arrow.Apply();
        }
        static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
        static Vector2 Point(Rect map, Rect uv, Vector2 p) => new Vector2(map.x + (p.x - uv.x) / uv.width * map.width, map.yMax - (p.y - uv.y) / uv.height * map.height);
        void DrawMarker(Rect map, Rect uv)
        {
            var point = Point(map, uv, PlayerUV);
            point.x = Mathf.Clamp(point.x, map.x + 12, map.xMax - 12);
            point.y = Mathf.Clamp(point.y, map.y + 14, map.yMax - 14);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(player.eulerAngles.y, point);
            GUI.DrawTexture(new Rect(point.x - 12, point.y - 15, 24, 30), arrow);
            GUI.matrix = matrix;
        }
        void DrawChart(Rect map, Rect uv)
        {
            Fill(new Rect(map.x-2,map.y-2,map.width+4,map.height+4), new Color(.42f,.58f,.53f));
            GUI.DrawTextureWithTexCoords(map, chart, uv);
            var start = WorldToUV(startPosition);
            if (uv.Contains(start))
            {
                var point = Point(map, uv, start);
                Fill(new Rect(point.x-4,point.y-4,8,8), new Color(.83f,.94f,.91f));
                if (IsOpen) GUI.Label(new Rect(point.x+8,point.y-12,130,24), "BEACH START", caption);
            }
            DrawMarker(map, uv);
            Fill(new Rect(map.center.x-15,map.y+7,30,23),new Color(.04f,.1f,.12f,.85f));
            GUI.Label(new Rect(map.center.x-15,map.y+7,30,23),"N",label);
        }
        void OnGUI()
        {
            if (player == null || terrain == null || chart == null) return;
            InitStyle(); var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            if (!IsOpen)
            {
                var box = new Rect(width-262,18,244,288);
                Fill(box,new Color(.035f,.08f,.095f,.94f));
                GUI.Label(new Rect(box.x+14,box.y+8,160,26),"ISLAND",title);
                GUI.Label(new Rect(box.xMax-73,box.y+12,65,20),"[M] MAP",caption);
                var map = new Rect(box.x+14,box.y+42,216,216);var uv = LocalUVRect;DrawChart(map,uv);
                float metres = uv.width * terrain.terrainData.size.x / 4;
                Fill(new Rect(map.x+10,map.yMax-18,map.width/4,2),Color.white);
                GUI.Label(new Rect(map.x+10,map.yMax-43,100,24),metres.ToString("0")+" m",caption);
                GUI.Label(new Rect(box.x+14,box.y+263,215,21),"NORTH UP  /  YOU ▲",caption);
            }
            else
            {
                Fill(new Rect(0,0,width,height),new Color(.015f,.035f,.045f,.94f));
                float side = Mathf.Min(height-160,width-220,740);
                var map = new Rect((width-side)/2,82,side,side);
                GUI.Label(new Rect(map.x,23,400,30),"LAST SIGNAL  /  ISLAND MAP",title);
                GUI.Label(new Rect(map.x,54,500,24),"NORTH UP  ·  250 m GRID  ·  ORANGE ARROW: YOU",caption);
                DrawChart(map,new Rect(0,0,1,1));
                var pos=player.position-terrain.transform.position;
                GUI.Label(new Rect(map.x,map.yMax+14,450,25),"E "+pos.x.ToString("0000")+" m   /   N "+pos.z.ToString("0000")+" m",caption);
                if(GUI.Button(new Rect(map.xMax-170,map.yMax+12,170,32),"RETURN  [M / ESC]"))Close();
            }
            GUI.matrix = matrix;
        }
    }
}
