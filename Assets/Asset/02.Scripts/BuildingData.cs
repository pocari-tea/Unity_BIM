using UnityEngine;

public class BuildingData : MonoBehaviour
{
    public string address = "두곡마을";
    public string grade = "등급 미정";
    public float roofArea = 0f;
    public float capacityKW = 0f;
    public float monthlyKWh = 0f;
    public float monthlySavings = 0f;

    private Renderer rend;
    private Material mat; // 복제된 내 전용 머티리얼
    private Color originalColor; // 원래 색상 기억
    
    [Header("호버 강조 설정")]
    [SerializeField] private Color hoverAddColor = new Color(0.35f, 0.35f, 0.35f, 0f);
    [SerializeField, Range(0f, 1f)] private float hoverBlend = 0.6f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static MaterialPropertyBlock sharedHoverBlock;

    private Renderer[] cachedRenderers;
    private bool isGlowing;

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>();
    }

    private void OnDisable()
    {
        if (isGlowing)
            SetGlow(false);
    }

    public void CalculateSolarPotential(float area, Material gradeA, Material gradeB, Material gradeC)
    {
        roofArea = area;
        capacityKW = roofArea / 10f; 
        monthlyKWh = capacityKW * 3.6f * 30f; 
        monthlySavings = monthlyKWh * 200f; 

        rend = GetComponent<Renderer>();
        if (rend == null) return;

        if (roofArea >= 60f) 
        {
            grade = "A등급 (설치최적)";
            rend.material = gradeA;
        }
        else if (roofArea >= 30f) 
        {
            grade = "B등급 (보통)";
            rend.material = gradeB;
        }
        else 
        {
            grade = "C등급 (설치부적합)";
            rend.material = gradeC;
        }

        // 머티리얼과 원래 색상 저장 (클릭 시 발광 색상 계산을 위함)
        mat = rend.material; 
        originalColor = mat.color;

        // URP에서 코드로 발광(Emission)을 켜기 위한 설정
        mat.EnableKeyword("_EMISSION");
    }

    // 발광 효과를 켜고 끄는 함수
    public void SetGlow(bool isOn)
    {
        if (isGlowing == isOn) return;
        isGlowing = isOn;

        if (cachedRenderers == null)
            cachedRenderers = GetComponentsInChildren<Renderer>();

        if (sharedHoverBlock == null)
            sharedHoverBlock = new MaterialPropertyBlock();

        foreach (Renderer rend in cachedRenderers)
        {
            if (rend == null) continue;

            Material[] materials = rend.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (!isOn)
                {
                    rend.SetPropertyBlock(null, i);
                    continue;
                }

                Material mat = materials[i];
                if (mat == null) continue;

                int propId = mat.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                Color baseColor = mat.HasProperty(propId) ? mat.GetColor(propId) : Color.white;

                // 기존 색상에 더하고 알파값은 원본 유지
                Color highlighted = baseColor + hoverAddColor;
                highlighted.a = baseColor.a;

                sharedHoverBlock.Clear();
                sharedHoverBlock.SetColor(propId, highlighted);
                rend.SetPropertyBlock(sharedHoverBlock, i);
            }
        }
    }
}