using UnityEngine;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Статический вспомогательный класс для добавления детальной 3D-геометрии
    /// к сетевым устройствам. Принимает уже существующий корневой Cube-объект
    /// (с MeshRenderer — требуется NetworkDevice) и добавляет дочерние элементы.
    /// </summary>
    public static class ProceduralDeviceBuilder
    {
        // ──────────────────────────────────────────────────────────────────────
        // ПУБЛИЧНЫЕ МЕТОДЫ — вызываются из FactorySceneBuilder
        // ──────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Украшает сервер: плоский 1U-корпус, отсеки для дисков, LED-полоска.
        /// Меняет localScale корня на плоский 1U-форм-фактор.
        /// </summary>
        public static void DecorateServer(GameObject root, bool is2U = false)
        {
            // 1U = 0.12 высоты, 2U = 0.22
            float height = is2U ? 0.22f : 0.12f;
            root.transform.localScale = new Vector3(0.65f, height, 0.7f);

            // Материал корпуса (тёмный металлик)
            var bodyMat = MakeMat(new Color(0.13f, 0.13f, 0.15f), 0.8f, 0.7f);
            root.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            // FrontFace anchor (перед корпуса в local space)
            var front = CreateAnchor("FrontFace", root.transform, new Vector3(0f, 0f, -0.51f));

            // Панели отсеков для дисков (2 ряда × 3 слота)
            int rows = is2U ? 3 : 2;
            AddDriveBays(front, rows, 3);

            // Вентиляционные прорези по бокам
            AddVentSlots(root.transform);

            // LED-полоска (4 огня) — правая часть передней панели
            var ledAnchor = CreateAnchor("LEDStripAnchor", front, new Vector3(0.27f, 0f, 0f));
            AddStatusLEDStrip(ledAnchor, 4);

            // Кнопка питания (маленькая сфера)
            var btn = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            btn.name = "PowerButton";
            btn.transform.SetParent(front);
            btn.transform.localPosition = new Vector3(-0.32f, 0f, 0.02f);
            btn.transform.localScale = Vector3.one * 0.06f;
            Object.Destroy(btn.GetComponent<Collider>());
            btn.GetComponent<MeshRenderer>().sharedMaterial =
                MakeMat(new Color(0.1f, 0.9f, 0.2f), 0.3f, 0.8f, new Color(0f, 1f, 0.1f));
        }

        /// <summary>
        /// Украшает коммутатор: плоский корпус, сетка портов на передней панели.
        /// </summary>
        public static void DecorateSwitch(GameObject root, bool isDistribution = false)
        {
            float w = isDistribution ? 1.2f : 0.8f;
            float h = isDistribution ? 0.08f : 0.06f;
            float d = isDistribution ? 0.7f : 0.5f;
            root.transform.localScale = new Vector3(w, h, d);

            var bodyMat = MakeMat(new Color(0.1f, 0.11f, 0.14f), 0.75f, 0.65f);
            root.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            var front = CreateAnchor("FrontFace", root.transform, new Vector3(0f, 0f, -0.51f));

            // Сетка портов
            int ports = isDistribution ? 48 : 24;
            AddPortGrid(front, ports, isDistribution);

            // Порт управления (синий)
            var mgmt = AddBox("MgmtPort", front,
                new Vector3(isDistribution ? 0.44f : 0.33f, 0f, 0.01f),
                new Vector3(0.04f, 0.055f, 0.02f),
                MakeMat(new Color(0.1f, 0.3f, 0.9f), 0.5f, 0.8f, new Color(0.05f, 0.1f, 0.5f)));
            mgmt.name = "MgmtPort";

            // Ряд статус-LED (правый край)
            var ledAnchor = CreateAnchor("StatusLEDAnchor", front,
                new Vector3(isDistribution ? -0.44f : -0.30f, 0f, 0f));
            AddStatusLEDStrip(ledAnchor, 4);
        }

        /// <summary>
        /// Украшает маршрутизатор: 2U-корпус, карты интерфейсов.
        /// </summary>
        public static void DecorateRouter(GameObject root)
        {
            root.transform.localScale = new Vector3(1.2f, 0.18f, 0.8f);

            var bodyMat = MakeMat(new Color(0.08f, 0.09f, 0.12f), 0.85f, 0.7f);
            root.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            var front = CreateAnchor("FrontFace", root.transform, new Vector3(0f, 0f, -0.51f));

            AddInterfaceCards(front, 3);

            // Статус-LED
            var ledAnchor = CreateAnchor("RouterLEDAnchor", front, new Vector3(0.42f, 0f, 0f));
            AddStatusLEDStrip(ledAnchor, 5);

            // Задняя панель с заглушками разъёмов
            var back = CreateAnchor("BackFace", root.transform, new Vector3(0f, 0f, 0.51f));
            AddInterfaceCards(back, 2);
        }

        /// <summary>
        /// Украшает стойку: боковые рейки, кабель-менеджер, улучшенная дверь.
        /// </summary>
        public static void DecorateRack(GameObject root)
        {
            // Основной материал стойки — уже установлен в FactorySceneBuilder
            // Добавляем детали

            // Боковые монтажные рейки
            var railMat = MakeMat(new Color(0.5f, 0.52f, 0.55f), 0.9f, 0.8f);
            AddBox("LeftRail",  root.transform, new Vector3(-0.34f, 0f, 0f), new Vector3(0.03f, 1.01f, 0.04f), railMat);
            AddBox("RightRail", root.transform, new Vector3( 0.34f, 0f, 0f), new Vector3(0.03f, 1.01f, 0.04f), railMat);

            // Горизонтальные перемычки (3 штуки)
            for (int i = 0; i < 3; i++)
            {
                float y = -0.35f + i * 0.35f;
                AddBox($"HBar_{i}", root.transform,
                    new Vector3(0f, y, 0f),
                    new Vector3(0.7f, 0.015f, 0.05f), railMat);
            }

            // Удалить старую Quad-дверь и заменить лучшей
            var oldDoor = root.transform.Find("RackDoor");
            if (oldDoor != null) Object.Destroy(oldDoor.gameObject);

            // Новая дверь: тёмная перфорированная панель
            var doorMat = MakeMat(new Color(0.05f, 0.18f, 0.05f), 0.3f, 0.5f,
                                  new Color(0.01f, 0.12f, 0.01f));
            var door = AddBox("RackDoor_New", root.transform,
                new Vector3(0f, 0f, 0.41f),
                new Vector3(0.62f, 0.9f, 0.015f), doorMat);

            // Перфорация: горизонтальные прорези (2 × 3 сетка)
            var slotMat = MakeMat(new Color(0.02f, 0.02f, 0.02f), 0.1f, 0.1f);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 2; col++)
            {
                float x = -0.13f + col * 0.26f;
                float y = -0.25f + row * 0.25f;
                AddBox($"Perf_{row}_{col}", door.transform,
                    new Vector3(x, y, 0.6f),
                    new Vector3(0.38f, 0.06f, 0.5f), slotMat);
            }

            // Кабель-менеджер на задней стенке
            var cmMat = MakeMat(new Color(0.15f, 0.15f, 0.18f), 0.6f, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float y = -0.3f + i * 0.3f;
                AddBox($"CableMgmt_{i}", root.transform,
                    new Vector3(0f, y, -0.42f),
                    new Vector3(0.65f, 0.04f, 0.02f), cmMat);
            }
        }

        /// <summary>
        /// Возвращает FrontFace anchor для коммутатора (нужен PortActivityVisualizer).
        /// </summary>
        public static Transform GetFrontFaceAnchor(GameObject root)
        {
            return root.transform.Find("FrontFace");
        }

        // ──────────────────────────────────────────────────────────────────────
        // ПРИВАТНЫЕ ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ──────────────────────────────────────────────────────────────────────

        private static Transform CreateAnchor(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static GameObject AddBox(string name, Transform parent, Vector3 lpos, Vector3 scale, Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = lpos;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = scale;
            Object.Destroy(obj.GetComponent<Collider>());
            if (mat != null)
                obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return obj;
        }

        private static Material MakeMat(Color col, float metal, float smooth, Color? emit = null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = col };
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (emit.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emit.Value * 0.8f);
            }
            return m;
        }

        private static void AddDriveBays(Transform anchor, int rows, int cols)
        {
            var bayMat = MakeMat(new Color(0.08f, 0.08f, 0.1f), 0.5f, 0.4f);
            var handleMat = MakeMat(new Color(0.3f, 0.32f, 0.35f), 0.8f, 0.6f);

            float totalW = 0.52f;
            float totalH = 0.07f;
            float padX = totalW / (cols + 0.5f);
            float padY = (rows > 1) ? totalH / (rows + 0.2f) : 0f;

            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                float x = -totalW * 0.5f + padX * 0.5f + c * padX;
                float y = (rows > 1) ? (-totalH * 0.5f + padY * 0.5f + r * padY) : 0f;

                var bay = AddBox($"Bay_{r}_{c}", anchor,
                    new Vector3(x, y, 0.005f),
                    new Vector3(padX * 0.85f, (rows > 1 ? padY * 0.8f : 0.045f), 0.015f),
                    bayMat);

                // Ручка-выступ
                AddBox($"Handle_{r}_{c}", bay.transform,
                    new Vector3(0f, 0f, 0.6f),
                    new Vector3(0.8f, 0.3f, 0.4f), handleMat);
            }
        }

        private static void AddPortGrid(Transform anchor, int ports, bool isDistribution)
        {
            // Для 24 портов: 2 ряда × 12 колонок
            // Для 48 портов: 4 ряда × 12 колонок
            int cols = 12;
            int rows = ports / cols;

            float ledW = isDistribution ? 0.025f : 0.022f;
            float ledH = 0.022f;
            float spacingX = isDistribution ? 0.033f : 0.047f;
            float spacingY = 0.03f;
            float totalW = cols * spacingX;
            float startX = -totalW / 2f + spacingX / 2f;
            float startY = -(rows - 1) * spacingY / 2f;

            var portMat = MakeMat(new Color(0.05f, 0.05f, 0.08f), 0.3f, 0.3f);
            var jackMat = MakeMat(new Color(0.25f, 0.25f, 0.3f), 0.6f, 0.5f);

            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                float x = startX + c * spacingX;
                float y = startY + r * spacingY;

                // Гнездо порта
                var port = AddBox($"Port_{r * cols + c}", anchor,
                    new Vector3(x, y, 0.003f),
                    new Vector3(ledW, ledH, 0.012f), portMat);
                port.name = $"PortSlot_{r * cols + c}";

                // Маленький LED-индикатор над гнездом
                AddBox($"PortLED_{r * cols + c}", anchor,
                    new Vector3(x, y + ledH * 0.7f, 0.002f),
                    new Vector3(ledW * 0.35f, 0.008f, 0.008f),
                    MakeMat(new Color(0f, 0.6f, 0.05f), 0.1f, 0.9f, new Color(0f, 0.4f, 0f)));
            }
        }

        private static void AddVentSlots(Transform root)
        {
            var ventMat = MakeMat(new Color(0.06f, 0.06f, 0.08f), 0.4f, 0.3f);
            int count = 4;
            for (int i = 0; i < count; i++)
            {
                float y = -0.3f + i * 0.2f;
                // Левая сторона
                AddBox($"VentL_{i}", root, new Vector3(-0.51f, y, 0f),
                    new Vector3(0.015f, 0.04f, 0.7f), ventMat);
                // Правая сторона
                AddBox($"VentR_{i}", root, new Vector3( 0.51f, y, 0f),
                    new Vector3(0.015f, 0.04f, 0.7f), ventMat);
            }
        }

        private static void AddStatusLEDStrip(Transform anchor, int count)
        {
            // Цвета в порядке: SYS (зелёный), PWR (зелёный), ACT (жёлтый), ERR (красный)
            Color[] cols = {
                new Color(0f, 1f, 0.2f),
                new Color(0f, 0.9f, 0.1f),
                new Color(1f, 0.8f, 0f),
                new Color(1f, 0.1f, 0.1f)
            };

            float spacing = 0.025f;
            float startX = -(count - 1) * spacing / 2f;

            for (int i = 0; i < count; i++)
            {
                Color c = cols[i % cols.Length];
                var led = AddBox($"LED_{i}", anchor,
                    new Vector3(startX + i * spacing, 0f, 0.005f),
                    new Vector3(0.012f, 0.012f, 0.01f),
                    MakeMat(c, 0.1f, 0.9f, c));
                led.name = $"StatusLED_{i}";
            }
        }

        private static void AddInterfaceCards(Transform anchor, int count)
        {
            var cardMat  = MakeMat(new Color(0.12f, 0.12f, 0.16f), 0.7f, 0.5f);
            var portMat  = MakeMat(new Color(0.06f, 0.06f, 0.08f), 0.3f, 0.3f);
            var labelMat = MakeMat(new Color(0.7f, 0.72f, 0.75f), 0.5f, 0.4f);

            float totalW = 0.75f;
            float cardW = totalW / (count + 0.3f);
            float startX = -totalW / 2f + cardW / 2f;

            for (int i = 0; i < count; i++)
            {
                float x = startX + i * (cardW + 0.02f);

                // Карта
                var card = AddBox($"IFCard_{i}", anchor,
                    new Vector3(x, 0f, 0.005f),
                    new Vector3(cardW * 0.9f, 0.07f, 0.015f), cardMat);

                // 2 порта на карте
                for (int p = 0; p < 2; p++)
                {
                    float px = -0.25f + p * 0.5f;
                    AddBox($"IFPort_{i}_{p}", card.transform,
                        new Vector3(px, 0f, 0.6f),
                        new Vector3(0.25f, 0.5f, 0.4f), portMat);
                }

                // Подпись на карте (светлая полоска)
                AddBox($"IFLabel_{i}", card.transform,
                    new Vector3(0f, -0.35f, 0.6f),
                    new Vector3(0.8f, 0.15f, 0.3f), labelMat);
            }
        }
    }
}
