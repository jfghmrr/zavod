using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Библиотека промышленных материалов для завода
    /// Создает и управляет материалами для оборудования, зданий, кабелей
    /// </summary>
    public class MaterialLibrary : MonoBehaviour
    {
        public static MaterialLibrary Instance { get; private set; }

        [Header("Metals")]
        public Material brushedSteel;
        public Material paintedMetal;
        public Material rustyMetal;
        public Material chrome;

        [Header("Concrete & Floors")]
        public Material concreteFloor;
        public Material concreteWall;
        public Material industrialTile;
        public Material epoxyConcrete;

        [Header("Glass & Plastics")]
        public Material industrialGlass;
        public Material transparentPlastic;
        public Material yellowPlastic;

        [Header("Equipment")]
        public Material equipmentHousing;
        public Material controlPanel;
        public Material conveyorBelt;
        public Material rubberMat;

        [Header("Indicators & Signs")]
        public Material ledGreen;
        public Material ledRed;
        public Material ledYellow;
        public Material ledBlue;
        public Material warningStripes;
        public Material cautionYellow;

        [Header("Cables")]
        public Material cableBlack;
        public Material cableBlue;
        public Material cableOrange;
        public Material fiberOptic;

        private Dictionary<string, Material> materialCache;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeMaterials();
        }

        private static Shader ResolveLitShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        /// <summary>
        /// Opaque PBR surface: предпочитает URP Lit, иначе встроенный Standard.
        /// </summary>
        private Material CreateLitOpaque(string matName, Color color, float metallic, float glossOrSmoothness)
        {
            var shader = ResolveLitShader();
            if (shader == null)
            {
                Debug.LogError("MaterialLibrary: ни URP Lit, ни Standard не найдены.");
                shader = Shader.Find("Hidden/InternalErrorShader");
            }

            var mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor"))
            {
                if (mat.HasProperty("_Surface"))
                    mat.SetFloat("_Surface", 0f);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Metallic", metallic);
                if (mat.HasProperty("_Smoothness"))
                    mat.SetFloat("_Smoothness", glossOrSmoothness);
            }
            else
            {
                mat.color = color;
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Glossiness", glossOrSmoothness);
            }

            return mat;
        }

        private void ApplyEmission(Material mat, Color emissionHdr)
        {
            if (!mat.HasProperty("_EmissionColor")) return;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionHdr);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        /// <summary>
        /// Прозрачность для URP Lit (alpha blend) или fallback Standard transparent.
        /// </summary>
        private Material CreateLitTransparent(string matName, Color color, float metallic, float smoothness)
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                var matUrp = new Material(urpLit) { name = matName };
                matUrp.SetColor("_BaseColor", color);
                matUrp.SetFloat("_Metallic", metallic);
                matUrp.SetFloat("_Smoothness", smoothness);
                matUrp.SetFloat("_Surface", 1f);
                matUrp.SetFloat("_Blend", 0f);
                matUrp.SetFloat("_AlphaClip", 0f);
                if (matUrp.HasProperty("_BlendModePreserveSpecular"))
                    matUrp.SetFloat("_BlendModePreserveSpecular", 1f);
                matUrp.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                matUrp.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (matUrp.HasProperty("_SrcBlendAlpha"))
                    matUrp.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (matUrp.HasProperty("_DstBlendAlpha"))
                    matUrp.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                matUrp.SetFloat("_ZWrite", 0f);
                matUrp.renderQueue = (int)RenderQueue.Transparent;
                matUrp.SetOverrideTag("RenderType", "Transparent");
                matUrp.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                matUrp.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                matUrp.DisableKeyword("_ALPHAMODULATE_ON");
                matUrp.DisableKeyword("_ALPHATEST_ON");
                return matUrp;
            }

            var shaderStd = Shader.Find("Standard");
            if (shaderStd == null)
            {
                Debug.LogError("MaterialLibrary: Standard shader недоступен для прозрачного материала.");
                return CreateLitOpaque(matName, color, metallic, smoothness);
            }

            var matStd = new Material(shaderStd) { name = matName };
            matStd.color = color;
            matStd.SetFloat("_Mode", 3);
            matStd.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            matStd.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            matStd.SetInt("_ZWrite", 0);
            matStd.DisableKeyword("_ALPHATEST_ON");
            matStd.EnableKeyword("_ALPHABLEND_ON");
            matStd.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            matStd.renderQueue = (int)RenderQueue.Transparent;
            matStd.SetFloat("_Metallic", metallic);
            matStd.SetFloat("_Glossiness", smoothness);
            return matStd;
        }

        private void RegisterCache(string key, Material m)
        {
            if (m != null && !string.IsNullOrEmpty(key))
                materialCache[key] = m;
        }

        /// <summary>
        /// Инициализировать все материалы
        /// </summary>
        private void InitializeMaterials()
        {
            materialCache = new Dictionary<string, Material>();

            brushedSteel = CreateBrushedSteel();
            paintedMetal = CreatePaintedMetal(new Color(0.3f, 0.4f, 0.5f));
            rustyMetal = CreateRustyMetal();
            chrome = CreateChrome();

            concreteFloor = CreateConcreteFloor();
            concreteWall = CreateConcreteWall();
            industrialTile = CreateIndustrialTile();
            epoxyConcrete = CreateEpoxyConcrete();

            industrialGlass = CreateGlass(0.3f);
            transparentPlastic = CreatePlastic(new Color(0.9f, 0.9f, 0.9f, 0.5f));
            yellowPlastic = CreatePlastic(new Color(1f, 0.9f, 0f, 1f));

            equipmentHousing = CreateEquipmentHousing();
            controlPanel = CreateControlPanel();
            conveyorBelt = CreateConveyorBelt();
            rubberMat = CreateRubberMat();

            ledGreen = CreateLED(Color.green);
            ledRed = CreateLED(Color.red);
            ledYellow = CreateLED(Color.yellow);
            ledBlue = CreateLED(Color.cyan);
            warningStripes = CreateWarningStripes();
            cautionYellow = CreateCautionYellow();

            cableBlack = CreateCable(Color.black);
            cableBlue = CreateCable(new Color(0.2f, 0.4f, 0.8f));
            cableOrange = CreateCable(new Color(1f, 0.5f, 0f));
            fiberOptic = CreateFiberOptic();

            RegisterCache("steel", brushedSteel);
            RegisterCache("metal", paintedMetal);
            RegisterCache("chrome", chrome);
            RegisterCache("concrete", concreteFloor);
            RegisterCache("glass", industrialGlass);
            RegisterCache("plastic", transparentPlastic);
            RegisterCache("equipment", equipmentHousing);
            RegisterCache("panel", controlPanel);
            RegisterCache("conveyor", conveyorBelt);
            RegisterCache("ledgreen", ledGreen);
            RegisterCache("ledred", ledRed);
            RegisterCache("ledyellow", ledYellow);
            RegisterCache("cable", cableBlack);

            Debug.Log("MaterialLibrary: Создано материалов: " + CountMaterials());
        }

        private Material CreateBrushedSteel()
        {
            return CreateLitOpaque("BrushedSteel", new Color(0.7f, 0.7f, 0.75f), 0.9f, 0.6f);
        }

        private Material CreatePaintedMetal(Color color)
        {
            return CreateLitOpaque("PaintedMetal", color, 0.3f, 0.5f);
        }

        private Material CreateRustyMetal()
        {
            return CreateLitOpaque("RustyMetal", new Color(0.5f, 0.3f, 0.2f), 0.5f, 0.2f);
        }

        private Material CreateChrome()
        {
            return CreateLitOpaque("Chrome", new Color(0.9f, 0.9f, 0.95f), 1f, 0.95f);
        }

        private Material CreateConcreteFloor()
        {
            return CreateLitOpaque("ConcreteFloor", new Color(0.4f, 0.4f, 0.42f), 0f, 0.2f);
        }

        private Material CreateConcreteWall()
        {
            return CreateLitOpaque("ConcreteWall", new Color(0.6f, 0.6f, 0.6f), 0f, 0.1f);
        }

        private Material CreateIndustrialTile()
        {
            return CreateLitOpaque("IndustrialTile", new Color(0.3f, 0.35f, 0.3f), 0f, 0.4f);
        }

        private Material CreateEpoxyConcrete()
        {
            return CreateLitOpaque("EpoxyConcrete", new Color(0.5f, 0.5f, 0.52f), 0f, 0.7f);
        }

        private Material CreateGlass(float transparency)
        {
            var c = new Color(0.8f, 0.9f, 1f, transparency);
            return CreateLitTransparent("IndustrialGlass", c, 0.1f, 0.9f);
        }

        private Material CreatePlastic(Color color)
        {
            if (color.a < 0.99f)
                return CreateLitTransparent("Plastic", color, 0f, 0.6f);
            return CreateLitOpaque("Plastic", color, 0f, 0.6f);
        }

        private Material CreateEquipmentHousing()
        {
            return CreateLitOpaque("EquipmentHousing", new Color(0.85f, 0.85f, 0.88f), 0.4f, 0.5f);
        }

        private Material CreateControlPanel()
        {
            return CreateLitOpaque("ControlPanel", new Color(0.2f, 0.2f, 0.25f), 0.1f, 0.3f);
        }

        private Material CreateConveyorBelt()
        {
            return CreateLitOpaque("ConveyorBelt", new Color(0.15f, 0.15f, 0.15f), 0f, 0.2f);
        }

        private Material CreateRubberMat()
        {
            return CreateLitOpaque("RubberMat", new Color(0.25f, 0.25f, 0.25f), 0f, 0.1f);
        }

        private Material CreateLED(Color color)
        {
            var mat = CreateLitOpaque($"LED_{color}", color, 0f, 0.8f);
            ApplyEmission(mat, color * 2f);
            return mat;
        }

        private Material CreateWarningStripes()
        {
            var mat = CreateLitOpaque("WarningStripes", Color.yellow, 0f, 0.3f);
            if (mat.HasProperty("_BaseMap"))
                mat.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            return mat;
        }

        private Material CreateCautionYellow()
        {
            return CreateLitOpaque("CautionYellow", new Color(1f, 0.8f, 0f), 0f, 0.4f);
        }

        private Material CreateCable(Color color)
        {
            return CreateLitOpaque($"Cable_{color}", color, 0.1f, 0.3f);
        }

        private Material CreateFiberOptic()
        {
            var mat = CreateLitOpaque("FiberOptic", new Color(1f, 0.5f, 0f, 0.8f), 0f, 0.9f);
            ApplyEmission(mat, new Color(1f, 0.5f, 0f) * 0.5f);
            return mat;
        }

        /// <summary>
        /// Получить материал по имени
        /// </summary>
        public Material GetMaterial(string materialName)
        {
            if (string.IsNullOrEmpty(materialName))
                return paintedMetal;

            var key = materialName.ToLowerInvariant();
            if (materialCache != null && materialCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            switch (key)
            {
                case "steel": return brushedSteel;
                case "metal": return paintedMetal;
                case "chrome": return chrome;
                case "concrete": return concreteFloor;
                case "glass": return industrialGlass;
                case "plastic": return transparentPlastic;
                case "equipment": return equipmentHousing;
                case "panel": return controlPanel;
                case "conveyor": return conveyorBelt;
                case "ledgreen": return ledGreen;
                case "ledred": return ledRed;
                case "ledyellow": return ledYellow;
                case "cable": return cableBlack;
                default: return paintedMetal;
            }
        }

        /// <summary>
        /// Создать кастомный цветной материал
        /// </summary>
        public Material CreateColoredMetal(Color color)
        {
            return CreateLitOpaque("ColoredMetal", color, 0.5f, 0.5f);
        }

        private int CountMaterials()
        {
            return materialCache != null ? materialCache.Count : 0;
        }
    }
}
