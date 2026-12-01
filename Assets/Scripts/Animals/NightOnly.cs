using UnityEngine;

// bosses only hang round at night, they slink off at sunrise
// waits till youre not close so it doesnt vanish in your face
public class NightOnly : MonoBehaviour
{
    public float vanishDistance = 30f;   // only goes poof when youre further than this
    Transform player;

    void Start()
    {
        PlayerStats p = FindFirstObjectByType<PlayerStats>();
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (DayNight.Instance == null || DayNight.IsNight) return;   // no daynight in scene = leave it be
        if (player != null && Vector3.Distance(player.position, transform.position) < vanishDistance) return;
        Destroy(gameObject);
    }
}