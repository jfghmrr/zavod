using UnityEngine;
using System.Collections.Generic;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Процедурное создание парковки с автомобилями.
    /// Использует URP/Lit. Создаёт асфальт, разметку, машины разных цветов.
    /// </summary>
    public static class ParkingBuilder
    {
        // Build(Transform parent, Vector3 origin, int rows, int colsPerRow, Vector3 spotSize)
        public static void Build(Transform parent, Vector3 origin, int rows = 2, int colsPerRow = 8)
        {
            // Размер одной парковочной зоны
            float spotW = 2.6f;   // ширина одного места
            float spotL = 5f;     // длина одного места
            float aisle = 5f;     // проезд между рядами
            float totalW = colsPerRow * spotW;
            float totalL = rows * spotL + (rows - 1) * aisle;

            var root = new GameObject("Parking");
            root.transform.SetParent(parent, false);
            root.transform.position = origin;

            // 1. Асфальт (плоский cube)
            var asphalt = CreatePlane(root.transform, "Asphalt",
                origin + new Vector3(0, 0.02f, 0),
                new Vector3(totalW + 2f, 0.05f, totalL + 2f),
                new Color(0.18f, 0.18f, 0.20f), metal: 0.1f, smooth: 0.5f);

            // 2. Разметка — белые полосы между местами
            var lineMat = MakeMat(new Color(0.95f, 0.95f, 0.95f), metal: 0.0f, smooth: 0.4f);
            for (int r = 0; r < rows; r++)
            {
                float zRow = origin.z - totalL / 2 + r * (spotL + aisle) + spotL / 2;
                for (int c = 0; c <= colsPerRow; c++)
                {
                    float x = origin.x - totalW / 2 + c * spotW;
                    var line = CreatePlane(root.transform, $"Line_{r}_{c}",
                        new Vector3(x, 0.06f, zRow),
                        new Vector3(0.10f, 0.02f, spotL * 0.95f),
                        new Color(1, 1, 1), 0f, 0.4f);
                    // линии плоско, mat шарингом lineMat
                    line.GetComponent<Renderer>().sharedMaterial = lineMat;
                }
            }

            // 3. Автомобили — в каждом месте, разные цвета и направления
            Color[] palette = {
                new Color(0.85f, 0.20f, 0.20f), // красный
                new Color(0.20f, 0.40f, 0.85f), // синий
                new Color(0.95f, 0.95f, 0.95f), // белый
                new Color(0.15f, 0.15f, 0.15f), // чёрный
                new Color(0.85f, 0.85f, 0.20f), // жёлтый
                new Color(0.55f, 0.55f, 0.55f), // серый
                new Color(0.20f, 0.60f, 0.30f), // зелёный
                new Color(0.65f, 0.45f, 0.25f), // коричневый
            };
            var rng = new System.Random(42);
            for (int r = 0; r < rows; r++)
            {
                float zRow = origin.z - totalL / 2 + r * (spotL + aisle) + spotL / 2;
                // Машины в чётных рядах смотрят вперёд (+Z), нечётные назад (-Z)
                float carRotY = (r % 2 == 0) ? 0f : 180f;
                for (int c = 0; c < colsPerRow; c++)
                {
                    float x = origin.x - totalW / 2 + c * spotW + spotW / 2;
                    Color col = palette[(c + r) % palette.Length];
                    BuildCar(root.transform, new Vector3(x, 0.05f, zRow), col, carRotY);
                }
            }
        }

        // Машина: корпус (cube 4×1.4×1.8), окна (тёмный cube тоньше), колёса (4 цилиндра), фары (2 эмиссивных)
        private static void BuildCar(Transform parent, Vector3 pos, Color body, float yawDeg)
        {
            var root = new GameObject("Car");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, yawDeg, 0);

            var bodyMat = MakeMat(body, metal: 0.4f, smooth: 0.7f);
            var windowMat = MakeMat(new Color(0.10f, 0.15f, 0.22f), metal: 0.3f, smooth: 0.9f);
            var wheelMat = MakeMat(new Color(0.05f, 0.05f, 0.07f), metal: 0.2f, smooth: 0.5f);
            var headlightMat = MakeMat(new Color(1, 0.95f, 0.85f), 0.5f, 0.9f,
                emission: new Color(1, 0.95f, 0.85f) * 0.4f);
            var tailMat = MakeMat(new Color(0.85f, 0.1f, 0.1f), 0.4f, 0.8f,
                emission: new Color(0.85f, 0.1f, 0.1f) * 0.4f);

            // Нижний корпус (длинный, плоский)
            var lower = CreateCube(root.transform, "Lower",
                Vector3.zero, new Vector3(1.8f, 0.6f, 4.0f), bodyMat);
            lower.transform.localPosition = new Vector3(0, 0.55f, 0);

            // Верхний корпус (кабина, короче и уже)
            var upper = CreateCube(root.transform, "Cabin",
                Vector3.zero, new Vector3(1.6f, 0.55f, 2.4f), bodyMat);
            upper.transform.localPosition = new Vector3(0, 1.10f, -0.3f);

            // Окна — поверх кабины, тонкая прослойка
            var window = CreateCube(root.transform, "Window",
                Vector3.zero, new Vector3(1.55f, 0.4f, 2.3f), windowMat);
            window.transform.localPosition = new Vector3(0, 1.15f, -0.3f);

            // Колёса (4)
            float wheelY = 0.30f;
            float wheelX = 0.85f;
            float wheelZ = 1.30f;
            CreateWheel(root.transform, "WheelFL", new Vector3(-wheelX, wheelY,  wheelZ), wheelMat);
            CreateWheel(root.transform, "WheelFR", new Vector3( wheelX, wheelY,  wheelZ), wheelMat);
            CreateWheel(root.transform, "WheelBL", new Vector3(-wheelX, wheelY, -wheelZ), wheelMat);
            CreateWheel(root.transform, "WheelBR", new Vector3( wheelX, wheelY, -wheelZ), wheelMat);

            // Фары (2 спереди)
            var hL = CreateCube(root.transform, "HeadlightL",
                Vector3.zero, new Vector3(0.35f, 0.18f, 0.05f), headlightMat);
            hL.transform.localPosition = new Vector3(-0.55f, 0.7f, 2.02f);
            var hR = CreateCube(root.transform, "HeadlightR",
                Vector3.zero, new Vector3(0.35f, 0.18f, 0.05f), headlightMat);
            hR.transform.localPosition = new Vector3(0.55f, 0.7f, 2.02f);

            // Задние огни (2)
            var tL = CreateCube(root.transform, "TaillightL",
                Vector3.zero, new Vector3(0.35f, 0.15f, 0.05f), tailMat);
            tL.transform.localPosition = new Vector3(-0.55f, 0.85f, -2.02f);
            var tR = CreateCube(root.transform, "TaillightR",
                Vector3.zero, new Vector3(0.35f, 0.15f, 0.05f), tailMat);
            tR.transform.localPosition = new Vector3(0.55f, 0.85f, -2.02f);
        }

        private static GameObject CreateWheel(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            w.name = name;
            w.transform.SetParent(parent, false);
            w.transform.localPosition = localPos;
            w.transform.localRotation = Quaternion.Euler(0, 0, 90); // лёжа
            w.transform.localScale = new Vector3(0.35f, 0.10f, 0.35f);
            w.GetComponent<MeshRenderer>().sharedMaterial = mat;
            SafeDestroy(w.GetComponent<Collider>());
            return w;
        }

        private static GameObject CreateCube(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.position = worldPos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            SafeDestroy(c.GetComponent<Collider>());
            return c;
        }

        private static GameObject CreatePlane(Transform parent, string name, Vector3 worldPos, Vector3 scale, Color col, float metal, float smooth)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.position = worldPos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = MakeMat(col, metal, smooth);
            SafeDestroy(c.GetComponent<Collider>());
            return c;
        }

        // Edit-mode safe destruction (Object.Destroy logs warnings in edit mode).
        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private static Material MakeMat(Color col, float metal = 0.2f, float smooth = 0.5f, Color? emission = null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", col);
            m.color = col;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue) {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }
    }
}
