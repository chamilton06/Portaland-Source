using UnityEngine;

// Stops characters floating a few inches above the ground, which Cole spotted.
// Two things added up: the model was lined up about 11 cm above the bottom of the capsule, and
// Unity keeps a CharacterController hovering its Skin Width (8 cm) above whatever it stands on.
// So instead of guessing an offset, this measures the lowest visible point of the model (the
// soles of the boots) and moves the model so that point sits exactly on the ground under the
// capsule. It works for every body, height, outfit and enemy without hand-tuned numbers.
public static class CharacterGrounding
{
    // Call once when the character is set up, before it starts animating.
    public static void PutFeetOnGround(Transform model, CharacterController controller)
    {
        if (model == null || controller == null) return;

        float lowest = float.PositiveInfinity;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            if (renderer.enabled && !(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer))
                lowest = Mathf.Min(lowest, renderer.bounds.min.y);
        if (float.IsInfinity(lowest)) return;

        // Where the controller actually stands: the bottom of its capsule, minus the skin width.
        Transform body = controller.transform;
        float capsuleBottom = body.TransformPoint(controller.center).y - controller.height * 0.5f * body.lossyScale.y;
        float ground = capsuleBottom - controller.skinWidth;

        model.position += Vector3.up * (ground - lowest);
    }
}
