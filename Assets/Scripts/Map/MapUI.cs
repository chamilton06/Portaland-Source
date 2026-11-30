using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class MapUI : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.M;
    public bool pauseGameWhileOpen = true;
    public GameObject mapRoot;                  // tan paper panel
    public RectTransform mapArea;               // the world area on the paper
    public RectTransform playerIcon;            // child of mapArea
    public Transform player;

    public Terrain terrain;                     // bounds from terrain
    public Vector2 worldMin = new Vector2(0f, 0f);      // or set corners by hand
    public Vector2 worldMax = new Vector2(100f, 100f);

    public TMP_FontAsset labelFont;                                 // crimson bold from the map pack
    public Color labelColor = new Color(0.6f, 0.08f, 0.06f);         // red ink
    public Color labelOutline = new Color(0.96f, 0.9f, 0.76f);       // paper colour round the letters
    public float labelSize = 18f;
    public Color haloColor = new Color(0.96f, 0.9f, 0.76f, 0.85f);   // soft paper blob so icons pop out of forests

    private bool markersBuilt = false;
    private Sprite haloSprite;

    private readonly HashSet<MapMarker> drawn = new HashSet<MapMarker>();   // so redraws dont double up

    void Awake()
    {
        if (terrain != null)
        {
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            worldMin = new Vector2(origin.x, origin.z);
            worldMax = new Vector2(origin.x + size.x, origin.z + size.z);
        }

        // stop the map stretching
        AspectRatioFitter fitter = mapArea.GetComponent<AspectRatioFitter>();
        if (fitter != null)
        {
            Vector2 worldSize = worldMax - worldMin;
            fitter.aspectRatio = worldSize.x / worldSize.y;
        }

        if (mapRoot == gameObject)
        {
            Debug.LogError("MapUI must sit on an object that stays active, not on mapRoot itself (M would stop working).");
        }
        mapRoot.SetActive(false);
        MapDiscovery.Discovered += OnPlaceDiscovered;
    }

    void OnDestroy()
    {
        MapDiscovery.Discovered -= OnPlaceDiscovered;   // static event, unhook or it sticks round after a reload
    }

    // new place found, draw it next open (or now if its already open)
    void OnPlaceDiscovered(MapDiscovery place)
    {
        markersBuilt = false;
        if (mapRoot.activeSelf) BuildMarkers();
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            SetOpen(!mapRoot.activeSelf);
        }

        if (mapRoot.activeSelf && player != null)
        {
            PlaceOnMap(playerIcon, player.position);
            playerIcon.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);
            playerIcon.SetAsLastSibling();      // keep on top of markers
        }
    }

    public void SetOpen(bool open)
    {
        if (open && !markersBuilt)
        {
            BuildMarkers();
        }
        mapRoot.SetActive(open);
        MenuState.SetOpen(this, open);   // free the cursor + stop camera turning while the map is open
        if (pauseGameWhileOpen) Time.timeScale = open ? 0f : 1f;

    }

    Vector2 WorldToMap(Vector3 worldPos)
    {
        return new Vector2(
            Mathf.InverseLerp(worldMin.x, worldMax.x, worldPos.x),
            Mathf.InverseLerp(worldMin.y, worldMax.y, worldPos.z));
    }

    void PlaceOnMap(RectTransform element, Vector3 worldPos)
    {
        Vector2 p = WorldToMap(worldPos);
        element.anchorMin = p;
        element.anchorMax = p;
        element.anchoredPosition = Vector2.zero;
    }

    // map spot (0-1) back to the world, for pins + compass
    public Vector3 MapToWorld(Vector2 p)
    {
        float x = Mathf.Lerp(worldMin.x, worldMax.x, p.x);
        float z = Mathf.Lerp(worldMin.y, worldMax.y, p.y);
        float y = terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f;
        return new Vector3(x, y, z);
    }

    void BuildMarkers()
    {
        markersBuilt = true;

        MapMarker[] markers = FindObjectsByType<MapMarker>(FindObjectsSortMode.None);
        foreach (MapMarker marker in markers)
        {
            if (drawn.Contains(marker)) continue;
            MapDiscovery place = marker.GetComponentInParent<MapDiscovery>();
            if (place != null && !place.IsDiscovered) continue;   // not found yet, stays blank
            drawn.Add(marker);

            if (marker.icon != null) DrawIcon(marker);
            else DrawFootprint(marker);
        }
    }

    // halo + pack drawing + name, all in one holder on the spot
    void DrawIcon(MapMarker marker)
    {
        RectTransform holder = new GameObject(marker.name + " (icon)", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(mapArea, false);
        PlaceOnMap(holder, marker.transform.position);
        holder.sizeDelta = Vector2.zero;

        float s = marker.iconSize;
        MakeImage("Halo", holder, GetHalo(), haloColor, new Vector2(s * 2.2f, s * 2f), new Vector2(0f, -s * 0.3f));
        Image icon = MakeImage("Icon", holder, marker.icon, Color.white, new Vector2(s, s), Vector2.zero);
        icon.preserveAspect = true;
        icon.raycastTarget = true;   // clickable to track it

        MapPlaceIcon click = holder.gameObject.AddComponent<MapPlaceIcon>();
        click.worldPos = marker.transform.position;
        click.icon = marker.icon;

        string text = marker.label;
        MapDiscovery place = marker.GetComponentInParent<MapDiscovery>();
        if (string.IsNullOrEmpty(text) && place != null) text = place.placeName;
        if (!string.IsNullOrEmpty(text)) MakeLabel(holder, text, s);
    }

    Image MakeImage(string name, RectTransform parent, Sprite sprite, Color color, Vector2 size, Vector2 offset)
    {
        Image img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.rectTransform.sizeDelta = size;
        img.rectTransform.anchoredPosition = offset;
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;   // dont block pin clicks
        return img;
    }

    // red name under the icon with a paper edge, old map style
    void MakeLabel(RectTransform parent, string text, float iconSize)
    {
        TextMeshProUGUI label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(240f, labelSize * 1.5f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -iconSize * 0.5f - labelSize * 0.6f);
        if (labelFont != null) label.font = labelFont;
        label.text = text;
        label.fontSize = labelSize;
        label.color = labelColor;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        label.outlineWidth = 0.15f;
        label.outlineColor = labelOutline;
    }

    // soft round blob made once in code, no extra art needed
    Sprite GetHalo()
    {
        if (haloSprite != null) return haloSprite;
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
        haloSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        return haloSprite;
    }

    // old way, ink blocks over the building shapes
    void DrawFootprint(MapMarker marker)
    {
        foreach (Renderer rend in marker.GetComponentsInChildren<Renderer>())
        {
            Bounds b = rend.bounds;

            GameObject shape = new GameObject(rend.name + " (map)", typeof(RectTransform), typeof(Image));
            RectTransform rt = shape.GetComponent<RectTransform>();
            rt.SetParent(mapArea, false);

            // stretch over its footprint
            rt.anchorMin = WorldToMap(b.min);
            rt.anchorMax = WorldToMap(b.max);
            rt.offsetMin = new Vector2(-1f, -1f);   // so thin poles show
            rt.offsetMax = new Vector2(1f, 1f);

            Image img = shape.GetComponent<Image>();
            img.color = marker.color;
            img.raycastTarget = false;
        }
    }
}
