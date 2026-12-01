using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// strip at the top, letters slide past as you turn
// tracked pin or place sits at its direction with how far it is
public class CompassBar : MonoBehaviour
{
    public RectTransform bar;              // the strip, give it a RectMask2D so letters clip at the ends
    public Transform cam;                  // finds main camera if empty
    public Transform player;               // for distance, finds it if empty
    public TMP_FontAsset font;             // crimson bold to match the map
    public float visibleDegrees = 180f;    // how much of the circle fits across the bar
    public float letterSize = 26f;
    public float minorSize = 16f;
    public Color letterColor = new Color(0.96f, 0.9f, 0.76f);
    public Color minorColor = new Color(0.96f, 0.9f, 0.76f, 0.55f);
    public float iconSize = 30f;
    public bool showDistance = true;
    public Color haloColor = new Color(1f, 0.78f, 0.3f, 0.95f);      // gold glow behind the tracked icon
    public Color distanceColor = new Color(1f, 0.85f, 0.45f);         // gold metres

    static readonly string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

    RectTransform[] marks;
    RectTransform targetHolder;
    Image targetIcon;
    TextMeshProUGUI distanceText;

    void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (player == null)
        {
            PlayerStats p = FindFirstObjectByType<PlayerStats>();
            if (p != null) player = p.transform;
        }

        // letters, big ones on n/e/s/w
        marks = new RectTransform[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            bool major = i % 2 == 0;
            marks[i] = MakeText(names[i], major ? letterSize : minorSize, major ? letterColor : minorColor, bar).rectTransform;
        }

        // little line in the middle so you know where youre facing
        Image tick = new GameObject("Centre", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tick.rectTransform.SetParent(bar, false);
        tick.rectTransform.sizeDelta = new Vector2(2f, bar.rect.height * 0.6f);
        tick.color = letterColor;
        tick.raycastTarget = false;

        // tracked thing, gold glow + icon inside the bar
        targetHolder = new GameObject("Target", typeof(RectTransform)).GetComponent<RectTransform>();
        targetHolder.SetParent(bar, false);

        Image halo = new GameObject("Glow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        halo.rectTransform.SetParent(targetHolder, false);
        halo.rectTransform.sizeDelta = new Vector2(iconSize * 2f, bar.rect.height);
        halo.sprite = MakeGlow();
        halo.color = haloColor;
        halo.raycastTarget = false;

        targetIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        targetIcon.rectTransform.SetParent(targetHolder, false);
        targetIcon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
        targetIcon.preserveAspect = true;
        targetIcon.raycastTarget = false;
        targetHolder.gameObject.SetActive(false);

        // metres live outside the mask so they show under the bar
        distanceText = MakeText("", minorSize, distanceColor, bar.parent != null ? bar.parent : bar);
        distanceText.outlineWidth = 0.3f;
        distanceText.outlineColor = new Color(0.12f, 0.08f, 0.03f);   // dark edge so it reads on any sky
        distanceText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (cam == null) return;
        float yaw = cam.eulerAngles.y;   // 0 = facing +z = north on the map

        for (int i = 0; i < marks.Length; i++)
        {
            marks[i].anchoredPosition = new Vector2(AngleToX(i * 45f, yaw), 0f);
        }

        MapPins pins = MapPins.Instance;
        bool show = pins != null && pins.HasTarget;
        targetHolder.gameObject.SetActive(show);
        distanceText.gameObject.SetActive(show && showDistance);   // not inside target, hide it too
        if (!show) return;

        targetIcon.sprite = pins.TargetIcon;
        Vector3 from = player != null ? player.position : cam.position;
        Vector3 to = pins.TargetPosition - from;
        to.y = 0f;
        float angle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;

        // stuck to the edge when its behind you so you know which way to turn
        float half = bar.rect.width * 0.5f - iconSize * 0.5f;
        float x = Mathf.Clamp(AngleToX(angle, yaw), -half, half);
        targetHolder.anchoredPosition = new Vector2(x, 0f);

        // gold metres under the bar, follows the icon
        if (showDistance)
        {
            distanceText.text = Mathf.RoundToInt(to.magnitude) + " m";
            distanceText.rectTransform.position = bar.TransformPoint(bar.rect.center + new Vector2(x, -bar.rect.height * 0.5f - minorSize * 0.7f));
        }
    }

    // how far along the bar an angle sits, 0 = middle
    float AngleToX(float angle, float yaw)
    {
        return Mathf.DeltaAngle(yaw, angle) / visibleDegrees * bar.rect.width;
    }

    TextMeshProUGUI MakeText(string text, float size, Color color, Transform parent)
    {
        TextMeshProUGUI t = new GameObject(text == "" ? "Distance" : text, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        t.rectTransform.sizeDelta = new Vector2(80f, size * 1.4f);
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    // soft round glow made in code, no extra art
    Sprite MakeGlow()
    {
        int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));   // solid middle, fades out
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}