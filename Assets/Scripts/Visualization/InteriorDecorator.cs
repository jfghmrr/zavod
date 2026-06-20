using UnityEngine;
using System.Collections.Generic;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Процедурный конструктор «богатого индустриального» интерьера:
    /// верстаки, стеллажи, паллеты, мониторы, кабельные лотки, потолочные светильники.
    /// Использует URP/Lit; все объекты — дети переданного parent.
    /// </summary>
    public static class InteriorDecorator
    {
        // ============================================================
        //  ОБЩИЕ ХЕЛПЕРЫ
        // ============================================================
        private static Shader UrpLit => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static Material Mat(Color col, float metal = 0.2f, float smooth = 0.5f, Color? emission = null)
        {
            var m = new Material(UrpLit);
            m.SetColor("_BaseColor", col);
            m.color = col;
            if (m.HasProperty("_Metallic"))   m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue && emission.Value != Color.black)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        // ============================================================
        //  ПОТОЛОЧНОЕ ОСВЕЩЕНИЕ
        // ============================================================

        /// <summary>
        /// Делает плафон полупрозрачным (URP Transparent) и отключает тени,
        /// чтобы он не блокировал обзор устройств снизу при виде сверху.
        /// </summary>
        private static void MakeLampTransparent(GameObject lamp, float alpha)
        {
            var r = lamp.GetComponent<Renderer>();
            if (r == null) return;

            var src = r.sharedMaterial;
            var newMat = (src != null) ? new Material(src) : new Material(UrpLit);

            Color col = newMat.HasProperty("_BaseColor")
                ? newMat.GetColor("_BaseColor")
                : newMat.color;
            col.a = alpha;
            if (newMat.HasProperty("_BaseColor")) newMat.SetColor("_BaseColor", col);
            newMat.color = col;

            // URP Transparent setup
            if (newMat.HasProperty("_Surface")) newMat.SetFloat("_Surface", 1f); // 1 = Transparent
            if (newMat.HasProperty("_Blend"))   newMat.SetFloat("_Blend", 0f);   // 0 = Alpha
            if (newMat.HasProperty("_ZWrite"))  newMat.SetInt("_ZWrite", 0);
            if (newMat.HasProperty("_SrcBlend"))
                newMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (newMat.HasProperty("_DstBlend"))
                newMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            newMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            newMat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
            newMat.renderQueue = 3000;

            r.sharedMaterial = newMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public static void AddCeilingLights(Transform parent, Vector3 origin, Vector3 roomSize,
            int lightCount, Color color, float intensity, float range, float ceilingHeight = 4.5f)
        {
            var fixtureMat = Mat(new Color(0.92f, 0.92f, 0.95f), 0.2f, 0.5f,
                emission: color * 1.4f);

            for (int i = 0; i < lightCount; i++)
            {
                float t = (lightCount == 1) ? 0.5f : (i + 0.5f) / lightCount;
                float x = Mathf.Lerp(-roomSize.x * 0.35f, roomSize.x * 0.35f, t);
                Vector3 worldPos = origin + new Vector3(x, ceilingHeight, 0f);

                // Декоративный плафон — маленький, полупрозрачный, прижат к крыше,
                // без теней, чтобы не закрывать обзор устройств сверху.
                var lamp = Cube(parent, "CeilingLamp", worldPos + Vector3.down * 0.02f,
                    new Vector3(0.5f, 0.06f, 0.25f), fixtureMat);
                MakeLampTransparent(lamp, 0.6f);

                // Сам Light
                var lightObj = new GameObject("CeilingPointLight");
                lightObj.transform.SetParent(parent, false);
                lightObj.transform.position = worldPos + Vector3.down * 0.2f;
                var li = lightObj.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = color;
                li.intensity = intensity;
                li.range = range;
                li.shadows = LightShadows.None;
            }
        }

        // ============================================================
        //  ЦЕХ — производственный
        //  type: "machining" | "assembly" | "conveyor" | "network"
        // ============================================================
        public static void BuildWorkshopInterior(Transform parent, Vector3 origin, Vector3 roomSize, string type)
        {
            var floorMat   = Mat(new Color(0.30f, 0.30f, 0.32f), 0.2f, 0.6f);
            var metalMat   = Mat(new Color(0.45f, 0.45f, 0.50f), 0.7f, 0.6f);
            var darkMat    = Mat(new Color(0.18f, 0.18f, 0.22f), 0.6f, 0.5f);
            var yellowMat  = Mat(new Color(0.92f, 0.74f, 0.10f), 0.2f, 0.5f);
            var woodMat    = Mat(new Color(0.55f, 0.40f, 0.22f), 0.0f, 0.3f);
            var screenMat  = Mat(new Color(0.05f, 0.10f, 0.20f), 0.0f, 0.8f,
                emission: new Color(0.10f, 0.30f, 0.55f));
            var greenLed   = Mat(new Color(0.1f, 0.85f, 0.30f), 0.2f, 0.7f,
                emission: new Color(0.05f, 0.50f, 0.15f) * 1.5f);

            // Стеллаж у северной стены (внутри помещения)
            BuildShelving(parent, origin + new Vector3(0, 0, roomSize.z * 0.42f),
                length: roomSize.x * 0.6f, metalMat, woodMat);

            // Верстак у западной стены
            BuildWorkbench(parent, origin + new Vector3(-roomSize.x * 0.38f, 0, -roomSize.z * 0.1f),
                length: 3.5f, metalMat, woodMat, darkMat);

            // Кабельный лоток вдоль потолка (восток-запад)
            Cube(parent, "CableTray_Top", origin + new Vector3(0, 4.2f, 0),
                new Vector3(roomSize.x * 0.85f, 0.15f, 0.3f), metalMat);

            // Тип-специфичный декор
            switch (type)
            {
                case "machining":
                    // 2 CNC станка + ящик инструментов
                    BuildCNC(parent, origin + new Vector3(-2.5f, 0, -2.5f), metalMat, darkMat, screenMat, yellowMat);
                    BuildCNC(parent, origin + new Vector3( 2.5f, 0, -2.5f), metalMat, darkMat, screenMat, yellowMat);
                    BuildToolbox(parent, origin + new Vector3(-roomSize.x*0.38f, 0, 2f), darkMat, yellowMat);
                    break;

                case "assembly":
                    // Длинный сборочный стол + паллеты с заготовками
                    BuildAssemblyTable(parent, origin + new Vector3(0, 0, -1.5f), length: 6f, metalMat, woodMat, screenMat);
                    BuildPallet(parent, origin + new Vector3(-roomSize.x*0.30f, 0, 2.5f), woodMat, darkMat);
                    BuildPallet(parent, origin + new Vector3( roomSize.x*0.30f, 0, 2.5f), woodMat, darkMat);
                    BuildCrate(parent, origin + new Vector3(-roomSize.x*0.30f, 0.7f, 2.5f), woodMat);
                    break;

                case "conveyor":
                    // Конвейерная линия (длинная)
                    BuildConveyor(parent, origin + new Vector3(0, 0, 0), length: roomSize.x * 0.75f, metalMat, darkMat, greenLed);
                    BuildCrate(parent, origin + new Vector3(-roomSize.x*0.30f, 0, -roomSize.z*0.32f), woodMat);
                    BuildCrate(parent, origin + new Vector3(-roomSize.x*0.15f, 0, -roomSize.z*0.32f), woodMat);
                    BuildCrate(parent, origin + new Vector3( roomSize.x*0.20f, 0, -roomSize.z*0.32f), woodMat);
                    break;

                case "network":
                    // Стол админа + патч-панель (стойки уже есть снаружи метода)
                    BuildOperatorDesk(parent, origin + new Vector3(0, 0, -2.5f), metalMat, woodMat, screenMat, 2);
                    Cube(parent, "PatchPanel", origin + new Vector3(roomSize.x*0.38f, 1.5f, -roomSize.z*0.35f),
                        new Vector3(0.15f, 1.2f, 0.6f), darkMat);
                    break;
            }

            // Плакат безопасности на восточной стене
            BuildSafetyPoster(parent, origin + new Vector3(roomSize.x*0.42f, 2.2f, -roomSize.z*0.35f),
                Quaternion.Euler(0, -90, 0), yellowMat, darkMat);
        }

        // ============================================================
        //  СОСТАВНЫЕ ОБЪЕКТЫ
        // ============================================================

        private static void BuildShelving(Transform parent, Vector3 pos, float length, Material frame, Material shelf)
        {
            var root = new GameObject("Shelving");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Боковые рамы
            Cube(root.transform, "FrameL", pos + new Vector3(-length*0.5f, 1.0f, 0), new Vector3(0.08f, 2.0f, 0.6f), frame);
            Cube(root.transform, "FrameR", pos + new Vector3( length*0.5f, 1.0f, 0), new Vector3(0.08f, 2.0f, 0.6f), frame);
            // Полки (3 уровня)
            for (int i = 0; i < 3; i++)
            {
                float y = 0.4f + i * 0.7f;
                Cube(root.transform, $"Shelf{i}", pos + new Vector3(0, y, 0), new Vector3(length, 0.05f, 0.5f), shelf);
                // Кладём ящики на полки
                if (i < 2) {
                    Cube(root.transform, $"BoxA{i}", pos + new Vector3(-length*0.30f, y + 0.25f, 0), new Vector3(0.5f, 0.4f, 0.4f), shelf);
                    Cube(root.transform, $"BoxB{i}", pos + new Vector3( length*0.05f, y + 0.30f, 0), new Vector3(0.7f, 0.5f, 0.4f), shelf);
                }
            }
        }

        private static void BuildWorkbench(Transform parent, Vector3 pos, float length, Material frame, Material top, Material tools)
        {
            var root = new GameObject("Workbench");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Ноги (4)
            float h = 0.9f;
            float w = 0.7f;
            Vector3[] legPos = {
                new Vector3(-length*0.45f, h*0.5f,  w*0.5f),
                new Vector3( length*0.45f, h*0.5f,  w*0.5f),
                new Vector3(-length*0.45f, h*0.5f, -w*0.5f),
                new Vector3( length*0.45f, h*0.5f, -w*0.5f),
            };
            foreach (var lp in legPos)
                Cube(root.transform, "Leg", pos + lp, new Vector3(0.08f, h, 0.08f), frame);
            // Столешница
            Cube(root.transform, "Top", pos + new Vector3(0, h, 0), new Vector3(length, 0.06f, w), top);
            // Полка под верстаком
            Cube(root.transform, "Shelf", pos + new Vector3(0, h*0.4f, 0), new Vector3(length*0.95f, 0.04f, w*0.85f), top);
            // Инструменты сверху
            Cube(root.transform, "Tool1", pos + new Vector3(-length*0.30f, h+0.10f, 0), new Vector3(0.20f, 0.15f, 0.40f), tools);
            Cube(root.transform, "Tool2", pos + new Vector3( length*0.10f, h+0.08f, 0), new Vector3(0.30f, 0.10f, 0.10f), tools);
            // Тиски
            Cube(root.transform, "Vise", pos + new Vector3(length*0.40f, h+0.10f, 0), new Vector3(0.18f, 0.18f, 0.30f), frame);
        }

        private static void BuildCNC(Transform parent, Vector3 pos, Material body, Material dark, Material screen, Material hazard)
        {
            var root = new GameObject("CNC");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            // Основание
            Cube(root.transform, "Base", pos + new Vector3(0, 0.5f, 0), new Vector3(2.0f, 1.0f, 1.4f), body);
            // Корпус-станина выше
            Cube(root.transform, "Spindle", pos + new Vector3(0, 1.6f, 0.1f), new Vector3(1.4f, 1.2f, 1.0f), dark);
            // Монитор-экран
            Cube(root.transform, "Screen", pos + new Vector3(0.7f, 1.5f, -0.6f), new Vector3(0.5f, 0.4f, 0.05f), screen);
            // Светофор статуса (3 шарика наверху)
            Color[] cols = { new Color(0.2f, 0.85f, 0.25f), new Color(0.95f, 0.75f, 0.10f), new Color(0.9f, 0.15f, 0.15f) };
            for (int i = 0; i < 3; i++) {
                var bulbMat = Mat(cols[i], 0.2f, 0.7f, emission: cols[i] * 0.8f);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = $"StatusBulb{i}";
                bulb.transform.SetParent(root.transform, false);
                bulb.transform.position = pos + new Vector3(0.8f, 2.4f - i * 0.18f, -0.3f);
                bulb.transform.localScale = Vector3.one * 0.12f;
                bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;
                Object.Destroy(bulb.GetComponent<Collider>());
            }
            // Жёлто-чёрная защитная полоса по периметру основания
            Cube(root.transform, "HazardStripe", pos + new Vector3(0, 0.02f, 0), new Vector3(2.1f, 0.04f, 1.5f), hazard);
        }

        private static void BuildToolbox(Transform parent, Vector3 pos, Material body, Material accent)
        {
            var root = new GameObject("Toolbox");
            root.transform.SetParent(parent, false);
            // Корпус с ящиками
            Cube(root.transform, "Body", pos + new Vector3(0, 0.6f, 0), new Vector3(1.0f, 1.2f, 0.6f), body);
            for (int i = 0; i < 4; i++) {
                Cube(root.transform, $"Drawer{i}", pos + new Vector3(0, 0.15f + i * 0.27f, -0.32f), new Vector3(0.92f, 0.20f, 0.04f), accent);
            }
            // Колёса (намёк)
            Cube(root.transform, "WheelL", pos + new Vector3(-0.4f, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.5f), accent);
            Cube(root.transform, "WheelR", pos + new Vector3( 0.4f, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.5f), accent);
        }

        private static void BuildAssemblyTable(Transform parent, Vector3 pos, float length, Material frame, Material top, Material screen)
        {
            var root = new GameObject("AssemblyTable");
            root.transform.SetParent(parent, false);
            float h = 0.95f;
            float w = 1.2f;
            // 4 ноги
            Vector3[] legPos = {
                new Vector3(-length*0.45f, h*0.5f,  w*0.5f),
                new Vector3( length*0.45f, h*0.5f,  w*0.5f),
                new Vector3(-length*0.45f, h*0.5f, -w*0.5f),
                new Vector3( length*0.45f, h*0.5f, -w*0.5f),
            };
            foreach (var lp in legPos)
                Cube(root.transform, "Leg", pos + lp, new Vector3(0.10f, h, 0.10f), frame);
            // Столешница
            Cube(root.transform, "Top", pos + new Vector3(0, h, 0), new Vector3(length, 0.07f, w), top);
            // Три монитора-планшета для сборщиков
            for (int i = -1; i <= 1; i++)
                Cube(root.transform, $"Display{i}", pos + new Vector3(i * length * 0.3f, h + 0.45f, -w*0.3f), new Vector3(0.6f, 0.4f, 0.05f), screen);
        }

        private static void BuildPallet(Transform parent, Vector3 pos, Material wood, Material accent)
        {
            var root = new GameObject("Pallet");
            root.transform.SetParent(parent, false);
            // 3 продольных бруса снизу
            for (int i = -1; i <= 1; i++)
                Cube(root.transform, $"SkidB{i}", pos + new Vector3(0, 0.06f, i * 0.4f), new Vector3(1.1f, 0.10f, 0.10f), wood);
            // Верхние доски
            for (int i = -2; i <= 2; i++)
                Cube(root.transform, $"DeckT{i}", pos + new Vector3(0, 0.14f, i * 0.20f), new Vector3(1.1f, 0.04f, 0.12f), wood);
        }

        private static void BuildCrate(Transform parent, Vector3 pos, Material wood)
        {
            Cube(parent, "Crate", pos + new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.7f, 0.8f), wood);
            // Накладки (X-крест на стороне)
            var darkWood = Mat(new Color(0.40f, 0.28f, 0.15f), 0.0f, 0.3f);
            Cube(parent, "CrateStrap", pos + new Vector3(0, 0.40f, 0.41f), new Vector3(0.85f, 0.04f, 0.02f), darkWood);
        }

        private static void BuildConveyor(Transform parent, Vector3 pos, float length, Material frame, Material belt, Material led)
        {
            var root = new GameObject("Conveyor");
            root.transform.SetParent(parent, false);
            // Лента
            Cube(root.transform, "Belt", pos + new Vector3(0, 0.55f, 0), new Vector3(length, 0.05f, 0.7f), belt);
            // Боковые рамы
            Cube(root.transform, "FrameL", pos + new Vector3(0, 0.30f,  0.40f), new Vector3(length, 0.6f, 0.05f), frame);
            Cube(root.transform, "FrameR", pos + new Vector3(0, 0.30f, -0.40f), new Vector3(length, 0.6f, 0.05f), frame);
            // Ножки
            for (float x = -length*0.45f; x <= length*0.45f; x += length*0.30f)
                Cube(root.transform, "Leg", pos + new Vector3(x, 0.25f, 0), new Vector3(0.08f, 0.5f, 0.08f), frame);
            // LED-индикаторы (зелёные точки)
            for (int i = -2; i <= 2; i++)
                Cube(root.transform, $"LED{i}", pos + new Vector3(i*length*0.18f, 0.62f, 0.44f), new Vector3(0.06f, 0.04f, 0.04f), led);
        }

        private static void BuildSafetyPoster(Transform parent, Vector3 pos, Quaternion rot, Material yellow, Material dark)
        {
            var root = new GameObject("SafetyPoster");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;
            // Подложка
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "Bg";
            bg.transform.SetParent(root.transform, false);
            bg.transform.localPosition = Vector3.zero;
            bg.transform.localScale = new Vector3(0.6f, 0.8f, 0.04f);
            bg.GetComponent<MeshRenderer>().sharedMaterial = yellow;
            Object.Destroy(bg.GetComponent<Collider>());
            // Чёрная рамка (тонкая)
            var border = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border.name = "Border";
            border.transform.SetParent(root.transform, false);
            border.transform.localPosition = new Vector3(0, 0, -0.025f);
            border.transform.localScale = new Vector3(0.65f, 0.85f, 0.01f);
            border.GetComponent<MeshRenderer>().sharedMaterial = dark;
            Object.Destroy(border.GetComponent<Collider>());
        }

        // ============================================================
        //  NOC / СЕРВЕРНАЯ
        // ============================================================
        public static void BuildServerNocInterior(Transform parent, Vector3 origin, Vector3 size)
        {
            var metal     = Mat(new Color(0.45f, 0.45f, 0.50f), 0.7f, 0.6f);
            var dark      = Mat(new Color(0.15f, 0.15f, 0.18f), 0.6f, 0.5f);
            var screenMat = Mat(new Color(0.02f, 0.10f, 0.30f), 0.0f, 0.85f,
                emission: new Color(0.10f, 0.40f, 0.85f));
            var wood      = Mat(new Color(0.45f, 0.32f, 0.20f), 0.0f, 0.3f);

            // Стол оператора NOC (большой) + 3 монитора
            BuildOperatorDesk(parent, origin + new Vector3(0, 0, 2.5f), metal, wood, screenMat, 3);

            // Стенд с большими экранами на стене (видеостена 2×2)
            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++) {
                    Cube(parent, $"WallScreen_{x}{y}", origin + new Vector3(-size.x*0.40f, 2.5f + y*1.2f, -1.0f + x*1.4f),
                        new Vector3(0.05f, 1.0f, 1.2f), screenMat);
                }

            // Кондиционер на потолке у южной стены
            Cube(parent, "AC_Unit", origin + new Vector3(0, size.y - 0.6f, -size.z*0.35f),
                new Vector3(1.8f, 0.5f, 0.8f), Mat(new Color(0.92f, 0.94f, 0.96f), 0.2f, 0.7f));

            // Кабельный лоток над проходом
            Cube(parent, "CableTray", origin + new Vector3(0, size.y - 1.0f, 0),
                new Vector3(0.4f, 0.15f, size.z * 0.7f), metal);
        }

        // ============================================================
        //  ОФИСЫ
        // ============================================================
        public static void BuildOfficeInterior(Transform parent, Vector3 origin, Vector3 size, int desks)
        {
            var metal  = Mat(new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.6f);
            var wood   = Mat(new Color(0.60f, 0.45f, 0.28f), 0.0f, 0.4f);
            var dark   = Mat(new Color(0.18f, 0.18f, 0.20f), 0.4f, 0.5f);
            var screen = Mat(new Color(0.04f, 0.08f, 0.18f), 0.0f, 0.85f,
                emission: new Color(0.12f, 0.30f, 0.55f));
            var cabMat = Mat(new Color(0.42f, 0.32f, 0.20f), 0.0f, 0.35f);

            // Стенка-шкаф у северной стены
            Cube(parent, "Cabinet", origin + new Vector3(0, 1.0f, size.z*0.42f),
                new Vector3(size.x * 0.6f, 2.0f, 0.5f), cabMat);

            // Ряд столов
            for (int i = 0; i < desks; i++) {
                float t = (i + 0.5f) / desks;
                float x = Mathf.Lerp(-size.x * 0.35f, size.x * 0.35f, t);
                BuildOfficeDesk(parent, origin + new Vector3(x, 0, -size.z*0.15f), metal, wood, screen, dark);
            }
        }

        private static void BuildOperatorDesk(Transform parent, Vector3 pos, Material frame, Material top, Material screen, int monitors)
        {
            var root = new GameObject("OperatorDesk");
            root.transform.SetParent(parent, false);
            float h = 0.75f;
            float w = 0.8f;
            float length = monitors >= 3 ? 3.0f : 2.0f;
            // Опоры
            Cube(root.transform, "SideL", pos + new Vector3(-length*0.48f, h*0.5f, 0), new Vector3(0.06f, h, w*0.9f), frame);
            Cube(root.transform, "SideR", pos + new Vector3( length*0.48f, h*0.5f, 0), new Vector3(0.06f, h, w*0.9f), frame);
            // Столешница
            Cube(root.transform, "Top", pos + new Vector3(0, h, 0), new Vector3(length, 0.05f, w), top);
            // Мониторы на подставках
            for (int i = 0; i < monitors; i++) {
                float t = monitors == 1 ? 0.5f : (float)i / (monitors - 1);
                float mx = Mathf.Lerp(-length*0.35f, length*0.35f, t);
                Cube(root.transform, $"Stand{i}", pos + new Vector3(mx, h + 0.10f, w*0.15f), new Vector3(0.20f, 0.20f, 0.04f), frame);
                Cube(root.transform, $"Monitor{i}", pos + new Vector3(mx, h + 0.50f, w*0.15f), new Vector3(0.85f, 0.55f, 0.04f), screen);
            }
            // Клавиатура
            Cube(root.transform, "Keyboard", pos + new Vector3(0, h + 0.04f, -w*0.15f), new Vector3(0.5f, 0.03f, 0.2f), frame);
            // Стул
            BuildChair(root.transform, pos + new Vector3(0, 0, -w*0.85f), frame);
        }

        private static void BuildOfficeDesk(Transform parent, Vector3 pos, Material frame, Material top, Material screen, Material dark)
        {
            var root = new GameObject("OfficeDesk");
            root.transform.SetParent(parent, false);
            float h = 0.72f;
            float w = 0.7f;
            float length = 1.4f;
            Cube(root.transform, "SideL", pos + new Vector3(-length*0.48f, h*0.5f, 0), new Vector3(0.04f, h, w*0.9f), frame);
            Cube(root.transform, "SideR", pos + new Vector3( length*0.48f, h*0.5f, 0), new Vector3(0.04f, h, w*0.9f), frame);
            Cube(root.transform, "Top", pos + new Vector3(0, h, 0), new Vector3(length, 0.04f, w), top);
            // Монитор + клавиатура
            Cube(root.transform, "Stand", pos + new Vector3(0, h + 0.10f, w*0.15f), new Vector3(0.18f, 0.20f, 0.03f), dark);
            Cube(root.transform, "Monitor", pos + new Vector3(0, h + 0.45f, w*0.15f), new Vector3(0.6f, 0.4f, 0.04f), screen);
            Cube(root.transform, "Keyboard", pos + new Vector3(0, h + 0.03f, -w*0.10f), new Vector3(0.4f, 0.02f, 0.15f), dark);
            // Стул
            BuildChair(root.transform, pos + new Vector3(0, 0, -w*0.75f), frame);
        }

        private static void BuildChair(Transform parent, Vector3 pos, Material frame)
        {
            var seatMat  = Mat(new Color(0.15f, 0.15f, 0.20f), 0.1f, 0.6f);
            // Сиденье
            Cube(parent, "Seat", pos + new Vector3(0, 0.48f, 0), new Vector3(0.50f, 0.06f, 0.50f), seatMat);
            // Спинка
            Cube(parent, "Back", pos + new Vector3(0, 0.82f, -0.22f), new Vector3(0.50f, 0.55f, 0.05f), seatMat);
            // Ножка-крестовина (упрощённая — один цилиндр)
            Cyl(parent, "Pole", pos + new Vector3(0, 0.24f, 0), new Vector3(0.05f, 0.24f, 0.05f), frame);
            Cube(parent, "BaseCross", pos + new Vector3(0, 0.05f, 0), new Vector3(0.55f, 0.05f, 0.10f), frame);
            Cube(parent, "BaseCross2", pos + new Vector3(0, 0.05f, 0), new Vector3(0.10f, 0.05f, 0.55f), frame);
        }

        public static void BuildConferenceInterior(Transform parent, Vector3 origin, Vector3 size)
        {
            var metal  = Mat(new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.6f);
            var wood   = Mat(new Color(0.50f, 0.36f, 0.22f), 0.0f, 0.4f);
            var screen = Mat(new Color(0.04f, 0.08f, 0.18f), 0.0f, 0.85f,
                emission: new Color(0.20f, 0.40f, 0.85f));

            // Длинный стол по центру
            Cube(parent, "ConferenceTop", origin + new Vector3(0, 0.75f, 0),
                new Vector3(size.x * 0.55f, 0.05f, size.z * 0.35f), wood);
            for (int i = -1; i <= 1; i += 2)
                Cube(parent, $"ConferenceLeg{i}", origin + new Vector3(i * size.x * 0.25f, 0.375f, 0),
                    new Vector3(0.08f, 0.72f, size.z * 0.30f), metal);
            // Стулья вокруг
            int chairsPerSide = 4;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < chairsPerSide; i++) {
                    float t = (i + 0.5f) / chairsPerSide;
                    float x = Mathf.Lerp(-size.x * 0.25f, size.x * 0.25f, t);
                    BuildChair(parent, origin + new Vector3(x, 0, side * size.z * 0.26f), metal);
                }

            // Большой экран на стене
            Cube(parent, "BigScreen", origin + new Vector3(0, 2.2f, -size.z * 0.42f),
                new Vector3(size.x * 0.45f, 1.6f, 0.05f), screen);
        }
    }
}
