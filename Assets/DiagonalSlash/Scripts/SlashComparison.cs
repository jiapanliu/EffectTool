using UnityEngine;

namespace EffectTest.Slashes
{
    public enum SlashStyle { Platinum, Flame, Water, Lightning }

    public sealed class SlashComparison : MonoBehaviour
    {
        public Transform swingPlane, bladeRoot, bladeTip;
        public AnimationClip motion;
        public SlashEffect platinumPrefab, flamePrefab, waterPrefab, lightningPrefab;
        [SerializeField] SlashLayers layers = SlashLayers.Both;
        [SerializeField] SlashStyle style;
        const int SampleRate = 120;
        const float LoopHold = .52f;

        SlashEffect platinum, fire, water, lightning, current;
        float begin, end, clock;
        float strokePattern;
        int lastTick;
        bool paused, slow;
        Font font;
        GUIStyle text;
        static readonly Color panel = new Color(.065f,.086f,.115f,.96f);
        static readonly Color well = new Color(.12f,.145f,.18f);
        static readonly Color brass = new Color(.89f,.75f,.49f);

        public float Playhead => Mathf.Min(clock, motion.length);
        public bool Paused { get => paused; set => paused = value; }

        void Start()
        {
            platinum = Instantiate(platinumPrefab, transform);
            fire = Instantiate(flamePrefab, transform);
            if (waterPrefab) water = Instantiate(waterPrefab, transform);
            if (lightningPrefab) lightning = Instantiate(lightningPrefab, transform);
            foreach (var marker in motion.events)
            {
                if (marker.functionName == "BeginSwing") begin = marker.time;
                if (marker.functionName == "EndSwing") end = marker.time;
            }
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Arial Unicode MS", "Arial" }, 18);
            strokePattern = Random.value;
            Select(style, layers);
        }

        public void Select(bool useFlame, SlashLayers mode)
        {
            Select(useFlame ? SlashStyle.Flame : SlashStyle.Platinum, mode);
        }

        public void Select(SlashStyle value, SlashLayers mode)
        {
            if ((value == SlashStyle.Water && !water) || (value == SlashStyle.Lightning && !lightning)) value = SlashStyle.Platinum;
            bool changed = current == null || style != value;
            style = value;
            layers = mode;
            if (changed)
            {
                if (current) current.Clear();
                current = style == SlashStyle.Lightning ? lightning : style == SlashStyle.Water ? water : style == SlashStyle.Flame ? fire : platinum;
                if (current) Seek(Playhead);
            }
            if (current) current.SetLayers(layers);
        }

        public void Seek(float seconds)
        {
            clock = Mathf.Clamp(seconds, 0, motion.length);
            current.Clear();
            lastTick = -1;
            AdvanceSamples(clock);
        }

        void AdvanceSamples(float target)
        {
            int tick = Mathf.FloorToInt(target * SampleRate + .0001f);
            int releaseTick = Mathf.RoundToInt(begin * SampleRate);
            while (lastTick < tick)
            {
                float t = ++lastTick / (float)SampleRate;
                motion.SampleAnimation(swingPlane.gameObject, t);
                if (lastTick == releaseTick)
                    current.BeginSwing(swingPlane, bladeTip.position, strokePattern);
                if (lastTick >= releaseTick)
                    current.Sample(t - begin, end - begin, 1f / SampleRate, bladeRoot.position, bladeTip.position);
            }
        }

        void StartNextSwing(float seconds)
        {
            // Seeking or changing layers reconstructs this attack with the same elemental pattern.
            strokePattern = Random.value;
            Seek(seconds);
        }

        void Replay() { paused = false; StartNextSwing(0); }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Select(style, SlashLayers.Trail);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Select(style, SlashLayers.Arc);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Select(style, SlashLayers.Both);
            if (Input.GetKeyDown(KeyCode.Tab)) Select((SlashStyle)(((int)style + 1) % (lightning ? 4 : water ? 3 : 2)), layers);
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            if (Input.GetKeyDown(KeyCode.R)) Replay();
            if (paused) return;
            float next = clock + Mathf.Min(Time.unscaledDeltaTime, .2f) * (slow ? .25f : 1f);
            if (next >= motion.length + LoopHold)
            {
                StartNextSwing(next - motion.length - LoopHold);
                return;
            }
            clock = next;
            AdvanceSamples(Playhead);
        }

        static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void Label(Rect rect, string value, Color color, int size = 14, TextAnchor align = TextAnchor.MiddleCenter)
        {
            text.alignment = align;
            text.fontSize = size;
            text.normal.textColor = color;
            GUI.Label(rect, value, text);
        }

        bool Button(float x, float y, float w, string label, bool active = false)
        {
            var r = new Rect(x, y, w, 31);
            Color c = active ? brass : well;
            if (r.Contains(Event.current.mousePosition)) c = Color.Lerp(c, Color.white, .12f);
            Fill(r, c);
            Label(r, label, active ? panel : Color.white);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void ElementControls(float x, float y)
        {
            Fill(new Rect(x, y, 754, 35), panel);
            string sizeLabel = style == SlashStyle.Lightning ? "电弧幅度" : style == SlashStyle.Water ? "水浪大小" : "火焰大小";
            string countLabel = style == SlashStyle.Lightning ? "电火花数量" : style == SlashStyle.Water ? "水滴飞溅数量" : "火星飞溅数量";
            Label(new Rect(x+10,y,144,35), $"{sizeLabel}  {current.flameSize:0.00}×", Color.white);
            float size = GUI.HorizontalSlider(new Rect(x+160,y+11,194,18),current.flameSize,.35f,1.8f);
            Label(new Rect(x+375,y,153,35), $"{countLabel}  {current.sparkCount}", Color.white);
            int count = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x+535,y+11,200,18),current.sparkCount,0,SlashEffect.MaxSplashCount));
            if (Mathf.Approximately(size,current.flameSize) && count == current.sparkCount) return;
            current.flameSize = size;
            current.sparkCount = count;
            Seek(Playhead);
        }

        void GlowControls(float x, float y)
        {
            Fill(new Rect(x, y, 754, 35), panel);
            Label(new Rect(x+10,y,144,35), $"泛光大小  {current.GlowSize:0.00}×", Color.white);
            float size = GUI.HorizontalSlider(new Rect(x+160,y+11,194,18), current.GlowSize,
                                              SlashEffect.MinGlowSize, SlashEffect.MaxGlowSize);
            Label(new Rect(x+375,y,153,35), $"泛光亮度  {current.GlowBrightness:0.00}×", Color.white);
            float brightness = GUI.HorizontalSlider(new Rect(x+535,y+11,200,18), current.GlowBrightness,
                                                    0, SlashEffect.MaxGlowBrightness);
            if (!Mathf.Approximately(size, current.GlowSize) || !Mathf.Approximately(brightness, current.GlowBrightness))
                current.SetGlow(size, brightness);
        }

        void OnGUI()
        {
            if (!current) return;
            if (text == null) text = new GUIStyle(GUI.skin.label) { font = font, padding = new RectOffset() };
            float scale = Mathf.Min(Screen.width / 800f, Screen.height / 490f, 1.65f);
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            float x = (width - 754) * .5f, y = height - 92;
            GlowControls(x, y-35);
            if (style != SlashStyle.Platinum) ElementControls(x, y-70);
            Fill(new Rect(x, y, 754, 79), panel);
            Fill(new Rect(x, y, 754, 1), new Color(.40f,.37f,.31f));
            if (Button(x+7,y+10,44,"白金",style == SlashStyle.Platinum)) Select(SlashStyle.Platinum,layers);
            if (Button(x+54,y+10,44,"火焰",style == SlashStyle.Flame)) Select(SlashStyle.Flame,layers);
            if (water && Button(x+101,y+10,44,"水斩",style == SlashStyle.Water)) Select(SlashStyle.Water,layers);
            if (lightning && Button(x+148,y+10,44,"雷斩",style == SlashStyle.Lightning)) Select(SlashStyle.Lightning,layers);
            if (Button(x+201,y+10,66,"仅拖尾",layers == SlashLayers.Trail)) Select(style,SlashLayers.Trail);
            if (Button(x+270,y+10,66,"仅斩光",layers == SlashLayers.Arc)) Select(style,SlashLayers.Arc);
            if (Button(x+339,y+10,54,"叠加",layers == SlashLayers.Both)) Select(style,SlashLayers.Both);
            if (Button(x+407,y+10,52,"1×",!slow)) slow = false;
            if (Button(x+462,y+10,64,"0.25×",slow)) slow = true;
            if (Button(x+543,y+10,93,paused ? "继续" : "暂停")) paused = !paused;
            if (Button(x+640,y+10,101,"重播")) Replay();

            var bar = new Rect(x+16,y+50,624,21);
            Fill(new Rect(bar.x,bar.center.y-1,bar.width,2),well);
            float played = bar.width * Playhead / motion.length;
            Fill(new Rect(bar.x,bar.center.y-1,played,2),brass);
            Fill(new Rect(bar.x+played-2,bar.center.y-5,4,10),brass);
            Label(new Rect(bar.xMax+8,y+48,94,25),Playhead.ToString("0.00")+" s",Color.white,13);
            int id = GUIUtility.GetControlID(FocusType.Passive,bar);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && bar.Contains(e.mousePosition))
                GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                paused = true;
                Seek(Mathf.InverseLerp(bar.x,bar.xMax,e.mousePosition.x) * motion.length);
                e.Use();
            }
            if (GUIUtility.hotControl == id && e.type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                e.Use();
            }
            GUI.matrix = saved;
        }

        void OnDestroy() { if (font) Destroy(font); }
    }
}
