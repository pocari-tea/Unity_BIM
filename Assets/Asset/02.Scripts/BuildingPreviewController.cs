using UnityEngine;

[RequireComponent(typeof(Camera))]
public class BuildingPreviewController : MonoBehaviour
{
    [Header("프리뷰 공간 및 레이어 설정")]
    [SerializeField] private string previewLayerName = "BuildingPreview";
    [SerializeField] private Vector3 previewStagePosition = new Vector3(1000f, 0f, 0f);

    [Header("회전 및 구도 설정")]
    [SerializeField] private float rotateSpeed = 25f;
    [SerializeField] private float pitchAngle = 30f;
    [SerializeField] private float initialYaw = 45f;
    [SerializeField] private float padding = 1.4f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Camera previewCamera;
    private GameObject previewInstance;
    private MaterialPropertyBlock cleanPropertyBlock;

    private int previewLayer = -1;
    private Vector3 targetCenter;
    private float cameraDistance;
    private float currentYaw;

    private void Awake()
    {
        previewCamera = GetComponent<Camera>();
        cleanPropertyBlock = new MaterialPropertyBlock();
        cleanPropertyBlock.SetColor(EmissionColorId, Color.black);

        previewLayer = LayerMask.NameToLayer(previewLayerName);
        if (previewLayer == -1)
            Debug.LogWarning($"[BuildingPreview] '{previewLayerName}' 레이어를 찾을 수 없습니다.");

        SetPreviewActive(false);
    }

    private void LateUpdate()
    {
        if (previewInstance == null) return;

        currentYaw += rotateSpeed * Time.deltaTime;
        UpdateCameraTransform();
    }

    private void OnDestroy()
    {
        ClearPreviewInstance();
    }

    public void ShowPreview(GameObject building)
    {
        if (building == null || previewCamera == null || previewLayer == -1) return;

        ClearPreviewInstance();

        // 맵 그림자 간섭이 없는 별도 좌표에 복제본 생성
        previewInstance = Instantiate(building, previewStagePosition, building.transform.rotation);
        previewInstance.name = $"{building.name}_PreviewClone";
        previewInstance.transform.localScale = building.transform.lossyScale;

        StripUnneededComponents(previewInstance);
        SetLayerRecursively(previewInstance, previewLayer);
        ClearEmissionOnClone(previewInstance);

        if (!TryGetCombinedBounds(previewInstance, out Bounds bounds))
        {
            ClearPreviewInstance();
            return;
        }

        targetCenter = bounds.center;
        float radius = Mathf.Max(bounds.extents.magnitude, 0.1f);
        float fovRad = previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        cameraDistance = (radius / Mathf.Sin(fovRad)) * padding;

        currentYaw = initialYaw;
        UpdateCameraTransform();
        SetPreviewActive(true);
    }

    public void HidePreview()
    {
        ClearPreviewInstance();
        SetPreviewActive(false);
    }

    private void SetPreviewActive(bool isActive)
    {
        if (previewCamera != null)
            previewCamera.enabled = isActive;

        enabled = isActive;
    }

    private void UpdateCameraTransform()
    {
        Quaternion rotation = Quaternion.Euler(pitchAngle, currentYaw, 0f);
        previewCamera.transform.position = targetCenter + rotation * (Vector3.back * cameraDistance);
        previewCamera.transform.LookAt(targetCenter);
    }

    private void StripUnneededComponents(GameObject target)
    {
        foreach (Collider col in target.GetComponentsInChildren<Collider>())
            Destroy(col);

        foreach (BuildingData data in target.GetComponentsInChildren<BuildingData>())
            Destroy(data);
    }

    private void ClearEmissionOnClone(GameObject target)
    {
        // 원본 머티리얼을 건드리지 않고 복제본 렌더러의 발광만 차단
        foreach (Renderer rend in target.GetComponentsInChildren<Renderer>())
        {
            rend.SetPropertyBlock(cleanPropertyBlock);
        }
    }

    private bool TryGetCombinedBounds(GameObject target, out Bounds combinedBounds)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            combinedBounds = default;
            return false;
        }

        combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }
        return true;
    }

    private void ClearPreviewInstance()
    {
        if (previewInstance != null)
        {
            Destroy(previewInstance);
            previewInstance = null;
        }
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}