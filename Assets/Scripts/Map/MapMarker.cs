using UnityEngine;

public class MapMarker : MonoBehaviour
{
    public Color color = new Color(0.45f, 0.30f, 0.18f, 0.85f);    // brown ink, for outlines
    public Sprite icon;                 // pack drawing, empty = draws the building outline instead
    public float iconSize = 48f;        // px on the map
    public string label;                // name under the icon, empty = uses the MapDiscovery place name
}