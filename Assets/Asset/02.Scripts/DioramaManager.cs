using UnityEngine;
using TMPro;

public class DioramaManager : MonoBehaviour
{
    public BuildingPreviewController previewController;
    
    // 현재 마우스가 올라가 있는(Hover) 건물을 기억하는 변수
    private BuildingData hoveredBuilding = null;
    
    [Header("건물 그룹 및 등급별 머티리얼")]
    public Transform buildingGroup;
    public Material gradeAMaterial;
    public Material gradeBMaterial;
    public Material gradeCMaterial;

    [Header("UI 팝업 설정")]
    public GameObject infoCanvas; 
    public TextMeshProUGUI txtAddress;
    public TextMeshProUGUI txtGrade;
    public TextMeshProUGUI txtCapacity;
    public TextMeshProUGUI txtGeneration;
    public TextMeshProUGUI txtSavings;
    
    void Start()
    {
        if (infoCanvas != null) infoCanvas.SetActive(false);
        AnalyzeAllBuildings();
    }

    void Update()
    {
        // 1. 매 프레임마다 마우스 위치를 감지하여 발광(Glow) 처리
        DetectBuildingHover();

        // 2. 마우스를 클릭했을 때 정보 UI 띄우기
        if (Input.GetMouseButtonDown(0))
        {
            DetectBuildingClick();
        }
    }

    void AnalyzeAllBuildings()
    {
        foreach (Transform t in buildingGroup)
        {
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;

            if (t.GetComponent<Collider>() == null)
            {
                t.gameObject.AddComponent<BoxCollider>();
            }

            BuildingData bData = t.GetComponent<BuildingData>();
            if (bData == null)
            {
                bData = t.gameObject.AddComponent<BuildingData>();
            }

            float area = r.bounds.size.x * r.bounds.size.z;
            bData.CalculateSolarPotential(area, gradeAMaterial, gradeBMaterial, gradeCMaterial);
        }
    }

    // [핵심 변경점] 마우스 오버(Hover) 감지 함수
    void DetectBuildingHover()
    {
        if (Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                BuildingData hitBuilding = hit.collider.GetComponent<BuildingData>();

                if (hitBuilding != null)
                {
                    // 마우스가 새로운 건물 위에 올라갔을 때
                    if (hoveredBuilding != hitBuilding)
                    {
                        // 1. 기존에 빛나던 건물 불 끄기
                        if (hoveredBuilding != null) 
                            hoveredBuilding.SetGlow(false);

                        // 2. 새 건물 불 켜기
                        hoveredBuilding = hitBuilding;
                        hoveredBuilding.SetGlow(true);
                    }
                }
                else
                {
                    ClearHover(); // 땅이나 다른 오브젝트에 마우스가 가면 불 끄기
                }
            }
            else
            {
                ClearHover(); // 허공에 마우스가 가면 불 끄기
            }
        }
    }

    // 마우스가 건물을 벗어났을 때 불을 끄고 초기화하는 함수
    void ClearHover()
    {
        if (hoveredBuilding != null)
        {
            hoveredBuilding.SetGlow(false);
            hoveredBuilding = null;
        }
    }

    // 클릭 감지 함수 (마우스가 올라간 상태에서 클릭하면 UI 팝업)
    void DetectBuildingClick()
    {
        if (hoveredBuilding != null)
        {
            // 현재 마우스가 올라가서 빛나고 있는 건물을 클릭했다면 정보 띄우기
            ShowBuildingInfo(hoveredBuilding);
        }
        else
        {
            // 허공이나 땅을 클릭했다면 UI 끄기
            if (infoCanvas != null) infoCanvas.SetActive(false);
            if (previewController != null) previewController.HidePreview();
        }
    }

    void ShowBuildingInfo(BuildingData data)
    {
        if (infoCanvas == null) return;

        txtAddress.text = $"건물 정보: {data.address}";
        txtGrade.text = $"태양광 설치 등급: {data.grade}";
        txtCapacity.text = $"예상 설치 용량: {data.capacityKW:F1} kW";
        txtGeneration.text = $"월 예상 발전량: {data.monthlyKWh:N0} kWh";
        txtSavings.text = $"월 예상 절감액: {data.monthlySavings:N0} 원";

        infoCanvas.SetActive(true);
        if (previewController != null)
        {
            previewController.ShowPreview(data.gameObject);
        }
    }
}