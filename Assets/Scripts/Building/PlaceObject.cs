using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlaceObject : MonoBehaviour
{

    [SerializeField] private bool buildMode;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject objectToPlace;
    [Tooltip("Visual-only copy of objectToPlace with a transparent material and no gameplay scripts.")]
    [SerializeField] private GameObject previewPrefab;
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private LayerMask placementLayers;

    private GameObject previewObject;

    void OnEnable()
    {
        MenuState.SetOpen(this, buildMode);
        if (buildMode) CreatePreview();
    }

    void OnDisable()
    {
        MenuState.SetOpen(this, false);
        DestroyPreview();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            SetBuildMode(!buildMode);
        }

        if (!buildMode) return;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        bool hasPlacementPoint = Physics.Raycast(ray, out RaycastHit hit, maxDistance, placementLayers);

        if (previewObject != null)
        {
            previewObject.SetActive(hasPlacementPoint);
            if (hasPlacementPoint)
            {
                previewObject.transform.SetPositionAndRotation(hit.point, Quaternion.identity);
            }
        }

        if (hasPlacementPoint && previewObject != null && Input.GetMouseButtonDown(0))
        {
            Instantiate(objectToPlace, hit.point, Quaternion.identity);
        }
    }

    private void SetBuildMode(bool enabled)
    {
        buildMode = enabled;
        MenuState.SetOpen(this, buildMode);

        if (buildMode) CreatePreview();
        else DestroyPreview();
    }

    private void CreatePreview()
    {
        if (previewObject != null) return;

        if (objectToPlace == null || previewPrefab == null)
        {
            Debug.LogError("Assign both objectToPlace and a visual-only preview prefab before entering BuildMode.", this);
            return;
        }

        previewObject = Instantiate(previewPrefab);
        previewObject.name = previewPrefab.name + " (Preview)";

        foreach (Collider previewCollider in previewObject.GetComponentsInChildren<Collider>(true))
        {
            previewCollider.enabled = false;
        }

        previewObject.SetActive(false);
    }

    private void DestroyPreview()
    {
        if (previewObject == null) return;

        previewObject.SetActive(false);
        Destroy(previewObject);
        previewObject = null;
    }
}