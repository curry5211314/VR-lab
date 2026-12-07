using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

internal sealed class MarketRestockView : IDisposable
{
    private static readonly Color Ink = new Color32(19, 41, 40, 255);
    private static readonly Color Paper = new Color32(248, 244, 228, 255);
    private static readonly Color Cream = new Color32(232, 228, 208, 255);
    private static readonly Color Left = new Color32(253, 186, 76, 255);
    private static readonly Color Right = new Color32(104, 224, 188, 255);

    private readonly GameObject root;
    private readonly MarketRestockWorld world;
    private readonly Font font;
    private readonly int total;
    private readonly RectTransform panel;
    private readonly RectTransform intro;
    private readonly RectTransform training;
    private readonly RectTransform handoff;
    private readonly Image[] progressCells;
    private readonly Text preparation;
    private readonly Text progress;
    private readonly Text feedback;
    private readonly Text recycleInstruction;
    private readonly Text[] markerLabels = new Text[2];
    private readonly string[] markerSides = { "左", "右" };
    private readonly string[] shownMarker = new string[2];
    private readonly AudioSource audio;
    private readonly AudioClip stockedSound;

    public MarketRestockView(Camera camera, Font font, MarketRestockWorld world, int perSide, bool desktop,
        Action start, Action recycle, Action back)
    {
        this.font = font;
        total = perSide * 2;
        root = new GameObject("超市 · 营业前补货");
        Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        root.transform.SetPositionAndRotation(camera.transform.position, Quaternion.LookRotation(forward));
        this.world = world;
        world.AlignWithPlayer(root.transform);
        for (int side = 0; side < markerLabels.Length; side++)
        {
            markerLabels[side] = WorldLabel(world.Marker(side), markerSides[side],
                new Vector3(0f, 0.079f, -0.02f), new Vector2(150f, 33f), 23, Ink, Paper, 0.00110f);
        }

        audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.volume = 0.43f;
        stockedSound = Tone("商品上架", 620f, 815f);

        panel = MakeCanvas(root.transform, "补货界面", Vector3.zero, 0.0022f);
        var canvas = panel.GetComponent<Canvas>();
        canvas.worldCamera = camera;
        canvas.sortingOrder = 30;
        panel.gameObject.AddComponent<GraphicRaycaster>();
        panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        intro = Rect(panel, "任务说明", 0, 0, 500, 362);
        Fill(intro, Paper);
        Fill(Rect(intro, "顶部色条", 0, 177, 500, 8), Left);
        Label(intro, "鲜选超市 / 营业前", -202, 135, 404, 30, 21, Ink);
        Label(intro, "营业前理货", -202, 82, 404, 60, 46, Ink, bold: true);
        Label(intro, "先上架商品，再回收拆下的空盒。", -202, 28, 404, 37, 22, Ink);
        Label(intro, desktop ? "鼠标按住物品，沿标记拖放。" : "靠近物品按住侧握键，放好后松开。", -202, -12, 404, 37, 21, Ink);
        preparation = Label(intro, "", -202, -62, 404, 57, 19, Ink);
        Button(intro, "开始补货", -103, -126, 198, 56, Ink, Paper, start);
        Button(intro, "返回校准", 103, -126, 198, 56, Cream, Ink, back);

        training = Rect(panel, "补货进度", 0, 0, 492, 143);
        Fill(training, Ink);
        progress = Label(training, "", -221, 43, 296, 33, 28, Paper, bold: true);
        Button(training, "返回菜单", 162, 39, 126, 42, Cream, Ink, back);
        progressCells = new Image[total];
        float cellWidth = 444f / total;
        for (int i = 0; i < total; i++)
        {
            float x = -222f + cellWidth * (i + 0.5f);
            progressCells[i] = Fill(Rect(training, "货位 " + (i + 1), x, -1, cellWidth - 5, 11),
                new Color32(78, 100, 91, 255));
        }
        feedback = Label(training, "", -221, -38, 442, 48, 20, Paper);
        SetProgress(0);

        handoff = Rect(panel, "交接 · 空盒回收", 0, 0, 465, 276);
        Fill(handoff, Paper);
        Fill(Rect(handoff, "顶部色条", 0, 134, 465, 8), Right);
        Label(handoff, "货架已补齐", -185, 81, 370, 48, 38, Ink, bold: true);
        Label(handoff, "回收补货后留下的两个空盒。", -185, 25, 370, 37, 22, Ink);
        recycleInstruction = Label(handoff, desktop ? "按住空盒并沿亮点拖到回收筐。" : "向下看，屈肘贴身，握住空盒向内转。", -185, -18, 370, 40, 19, Ink);
        Button(handoff, "开始回收", -94, -82, 175, 52, Ink, Paper, recycle);
        Button(handoff, "返回菜单", 94, -82, 175, 52, Cream, Ink, back);

        training.gameObject.SetActive(false);
        handoff.gameObject.SetActive(false);
    }

    public void ShowIntroduction(int armLength, bool desktop)
    {
        preparation.text = desktop ? "桌面试玩 · 使用鼠标检验取放流程。"
            : $"当前臂长 {armLength} cm\n开始前请完成身体追踪校准。";
        panel.localPosition = new Vector3(0f, -0.04f, 1.53f);
    }

    public void ShowStage(bool recycling)
    {
        intro.gameObject.SetActive(false);
        handoff.gameObject.SetActive(false);
        panel.localPosition = new Vector3(0f, 0.44f, 1.66f);
        training.gameObject.SetActive(true);
        if (recycling)
        {
            foreach (Image cell in progressCells) cell.gameObject.SetActive(false);
            progress.text = "已回收 0 / 2 盒";
        }
    }

    public void ShowTrackingNeeded(bool recycling)
    {
        const string message = "等待身体追踪，请确认设备已校准。";
        if (recycling) recycleInstruction.text = message;
        else preparation.text = message;
    }

    public void RecordStock(int side, int slot, int stocked)
    {
        SetProgress(stocked);
        progressCells[side * (total / 2) + slot].color = side == 0 ? Left : Right;
        audio.PlayOneShot(stockedSound);
    }

    public void RecordRecycle(int count)
    {
        progress.text = $"已回收 {count} / 2 盒";
        audio.PlayOneShot(stockedSound);
    }

    public void ShowHandoff()
    {
        training.gameObject.SetActive(false);
        panel.localPosition = new Vector3(0f, 0.19f, 1.66f);
        handoff.gameObject.SetActive(true);
    }

    public void SetMarker(int side, bool visible, Vector3 position, string label)
    {
        Transform marker = world.Marker(side);
        if (visible) marker.position = position;
        if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
        if (visible && shownMarker[side] != label)
        {
            markerLabels[side].text = $"{markerSides[side]} · {label}";
            shownMarker[side] = label;
        }
    }

    public void SetFeedback(string message) => feedback.text = message;

    public void Hide() => root.SetActive(false);

    public void Dispose()
    {
        Object.Destroy(stockedSound);
        Object.Destroy(root);
    }

    private void SetProgress(int stocked) => progress.text = $"已上架 {stocked} / {total} 件";

    private Text WorldLabel(Transform parent, string message, Vector3 position, Vector2 size, int fontSize,
        Color foreground, Color? background = null, float scale = 0.0022f)
    {
        RectTransform canvas = MakeCanvas(parent, message, position, scale);
        RectTransform area = Rect(canvas, "标牌", 0, 0, size.x, size.y);
        if (background.HasValue) Fill(area, background.Value);
        return Label(area, message, 0, 0, size.x, size.y, fontSize, foreground, TextAnchor.MiddleCenter, true);
    }

    private static RectTransform MakeCanvas(Transform parent, string name, Vector3 position, float scale)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.localPosition = position;
        rect.localScale = Vector3.one * scale;
        rect.sizeDelta = new Vector2(520f, 380f);
        return rect;
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private Text Label(Transform parent, string message, float x, float y, float width, float height,
        int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
    {
        RectTransform rect = Rect(parent, "文字", x, y, width, height);
        if (anchor == TextAnchor.MiddleLeft)
        {
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
        }
        var label = rect.gameObject.AddComponent<Text>();
        label.text = message;
        label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.color = color;
        label.alignment = anchor;
        label.raycastTarget = false;
        return label;
    }

    private static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void Button(Transform parent, string caption, float x, float y, float width, float height,
        Color background, Color foreground, Action onClick)
    {
        RectTransform rect = Rect(parent, caption, x, y, width, height);
        Image fill = Fill(rect, background);
        fill.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.92f, 0.95f, 0.90f);
        colors.pressedColor = new Color(0.76f, 0.82f, 0.72f);
        button.colors = colors;
        button.onClick.AddListener(() => onClick());
        Label(rect, caption, 0, 0, width, height, 22, foreground, TextAnchor.MiddleCenter, true);
    }

    private static AudioClip Tone(string name, params float[] frequencies)
    {
        const int sampleRate = 22050;
        const int perNote = 2205;
        var samples = new float[perNote * frequencies.Length];
        for (int n = 0; n < frequencies.Length; n++)
        for (int i = 0; i < perNote; i++)
        {
            float envelope = Mathf.Sin(Mathf.PI * i / perNote);
            samples[n * perNote + i] = 0.25f * envelope * Mathf.Sin(2f * Mathf.PI * frequencies[n] * i / sampleRate);
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
