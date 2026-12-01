using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// click the map to drop a pin, right click a pin to remove it
// left click a pin or a found place to track it on the compass
public class MapPins : MonoBehaviour, IPointerClickHandler
{
    public RectTransform mapArea;
    public RectTransform content;                                   // MapContent, to read the zoom
    public Sprite[] pinIcons;                                       // swords, bush, ?, location, skull, chest
    public Button[] pickerButtons;                                  // same order as pinIcons

    public float pinSize = 36f;
    public float zoomGrow = 0.5f;   // 0 = same size at any zoom, 1 = grows fully with the map
    public MapUI map;                 // turns map spots back into world spots
    public float trackedGrow = 1.35f; // tracked one shows a bit bigger

    public static MapPins Instance { get; private set; }
    public bool HasTarget => tracked != null;
    public Vector3 TargetPosition { get; private set; }
    public Sprite TargetIcon { get; private set; }
    public event System.Action TargetChanged;   // compass listens

    private readonly List<RectTransform> pins = new List<RectTransform>();
    private RectTransform pinLayer;
    private int selected;
    private RectTransform tracked;    // pin or place icon being followed

    void Awake()
    {
        Instance = this;

        // own layer so pins sit above the forests
        pinLayer = new GameObject("Pins", typeof(RectTransform)).GetComponent<RectTransform>();
        pinLayer.SetParent(mapArea, false);
        pinLayer.anchorMin = Vector2.zero;
        pinLayer.anchorMax = Vector2.one;
        pinLayer.offsetMin = Vector2.zero;
        pinLayer.offsetMax = Vector2.zero;

        for (int i = 0; i < pickerButtons.Length; i++)
        {
            int index = i;
            pickerButtons[i].onClick.AddListener(() => Select(index));
        }
        Select(0);
    }

    // keep pins the same size whatever the zoom
    void LateUpdate()
    {
        float zoom = content.localScale.x;
        float size = Mathf.Pow(zoom, zoomGrow) / zoom;   // grows a bit when zoomed in, not as much as the trees
        foreach (RectTransform pin in pins)
        {
            float s = pin == tracked ? size * trackedGrow : size;
            pin.localScale = new Vector3(s, s, 1f);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;   // that was a drag, not a click
        GameObject hit = eventData.pointerCurrentRaycast.gameObject;

        // clicked a found place
        MapPlaceIcon place = hit != null ? hit.GetComponentInParent<MapPlaceIcon>() : null;
        if (place != null)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Track((RectTransform)place.transform, place.worldPos, place.icon);
            return;
        }

        // clicked an existing pin, left = track, right = bin it
        RectTransform hitPin = hit != null ? hit.transform as RectTransform : null;
        if (hitPin != null && pins.Contains(hitPin))
        {
            if (eventData.button == PointerEventData.InputButton.Right) RemovePin(hitPin);
            else Track(hitPin, map.MapToWorld(hitPin.anchorMin), hitPin.GetComponent<Image>().sprite);
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left) AddPin(eventData);
    }

    void AddPin(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapArea, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
        if (!mapArea.rect.Contains(local)) return;   // clicked the paper outside the world
        Vector2 point = Rect.PointToNormalized(mapArea.rect, local);

        GameObject go = new GameObject("Pin", typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(pinLayer, false);
        rt.anchorMin = point;
        rt.anchorMax = point;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(pinSize, pinSize);

        Image img = go.GetComponent<Image>();
        img.sprite = pinIcons[selected];

        img.preserveAspect = true;   // raycast stays on so right click can find it

        pins.Add(rt);
    }

    void RemovePin(RectTransform pin)
    {
        if (pin == tracked) Untrack();
        pins.Remove(pin);
        Destroy(pin.gameObject);
    }

    void Select(int index)
    {
        selected = index;
    }

    // follow this one on the compass, click it again to stop
    void Track(RectTransform target, Vector3 worldPos, Sprite icon)
    {
        bool same = target == tracked;
        Untrack();
        if (same) return;

        tracked = target;
        TargetPosition = worldPos;
        TargetIcon = icon;
        if (!pins.Contains(target)) target.localScale = Vector3.one * trackedGrow;   // pins grow in LateUpdate
        TargetChanged?.Invoke();
    }

    public void Untrack()
    {
        if (tracked == null) return;
        if (!pins.Contains(tracked)) tracked.localScale = Vector3.one;
        tracked = null;
        TargetChanged?.Invoke();
    }
}
