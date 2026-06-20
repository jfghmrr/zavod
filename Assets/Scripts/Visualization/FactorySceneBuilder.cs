using UnityEngine;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;
using TelecomDigitalTwin.Visualization;
using FactoryDigitalTwin.Managers;
using System;

namespace TelecomDigitalTwin
{
    /// <summary>
    /// Строит полную 3D-сцену промышленного завода с телекоммуникационной
    /// инфраструктурой согласно ТЗ.
    /// </summary>
    public class FactorySceneBuilder : MonoBehaviour
    {
        public static FactorySceneBuilder Instance { get; private set; }

        [Header("Materials (auto-created)")]
        public Material normalMat;
        public Material warningMat;
        public Material criticalMat;
        public Material maintenanceMat;
        public Material wallMat;
        public Material floorMat;
        public Material roofMat;
        public Material roadMat;
        public Material fenceMat;

        // Registered devices for external access
        private readonly List<NetworkDevice> allDevices = new List<NetworkDevice>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Build()
        {
            Debug.Log("[FactorySceneBuilder] Начало построения завода...");
            CreateMaterials();
            CreateNetworkCableRenderer(); // Must be first — buildings register cables on creation
            CreateTerritory();
            CreateBuildingA_Production();
            CreateBuildingB_ServerRoom();
            CreateBuildingC_Administration();
            CreateRoads();
            CreateCableTrays();
            // Парковка перед Корпусом C (Административный)
            TelecomDigitalTwin.Visualization.ParkingBuilder.Build(
                transform, new Vector3(45, 0, -28), rows: 2, colsPerRow: 8);
            Debug.Log($"[FactorySceneBuilder] Завод построен. Устройств: {allDevices.Count}");
        }

        // ──────────────────────────────────────────────
        // MATERIALS
        // ──────────────────────────────────────────────
        private void CreateMaterials()
        {
            normalMat = MakeMat("Normal", new Color(0.15f, 0.75f, 0.25f), new Color(0.05f, 0.35f, 0.1f));
            warningMat = MakeMat("Warning", new Color(1f, 0.55f, 0f), new Color(0.5f, 0.25f, 0f));
            criticalMat = MakeMat("Critical", new Color(0.85f, 0.1f, 0.1f), new Color(0.5f, 0f, 0f));
            maintenanceMat = MakeMat("Maintenance", new Color(0.2f, 0.5f, 0.9f), new Color(0.05f, 0.15f, 0.45f));
            wallMat = MakeMat("Wall", new Color(0.35f, 0.35f, 0.38f), Color.black);
            floorMat = MakeMat("Floor", new Color(0.25f, 0.25f, 0.28f), Color.black, 0.1f, 0.7f);
            roofMat = MakeMat("Roof", new Color(0.28f, 0.28f, 0.32f), Color.black, 0.2f, 0.3f);
            roadMat = MakeMat("Road", new Color(0.2f, 0.2f, 0.22f), Color.black, 0.1f, 0.5f);
            fenceMat = MakeMat("Fence", new Color(0.4f, 0.42f, 0.45f), Color.black, 0.6f, 0.7f);
        }

        private Material MakeMat(string name, Color col, Color emit, float metal = 0.2f, float smooth = 0.5f)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = name, color = col };
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (emit != Color.black)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emit * 0.4f);
            }
            return m;
        }

        // ──────────────────────────────────────────────
        // TERRITORY
        // ──────────────────────────────────────────────
        private void CreateTerritory()
        {
            var root = new GameObject("Territory");

            // Ground plane
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(20, 1, 16);
            ground.GetComponent<MeshRenderer>().material = floorMat;

            // Perimeter fence (4 sides)
            CreateFenceRow(new Vector3(0, 0.5f, 75), new Vector3(200, 1, 1), "Fence_N", root.transform);
            CreateFenceRow(new Vector3(0, 0.5f, -75), new Vector3(200, 1, 1), "Fence_S", root.transform);
            CreateFenceRow(new Vector3(-100, 0.5f, 0), new Vector3(1, 1, 150), "Fence_W", root.transform);
            CreateFenceRow(new Vector3(100, 0.5f, 0), new Vector3(1, 1, 150), "Fence_E", root.transform);

            // Gate at entrance
            CreateFenceRow(new Vector3(-12, 0.5f, -75), new Vector3(8, 1, 1), "Gate_L", root.transform);
            CreateFenceRow(new Vector3(12, 0.5f, -75), new Vector3(8, 1, 1), "Gate_R", root.transform);
        }

        private void CreateFenceRow(Vector3 pos, Vector3 scale, string name, Transform parent)
        {
            var fence = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fence.name = name;
            fence.transform.SetParent(parent);
            fence.transform.position = pos;
            fence.transform.localScale = scale;
            fence.GetComponent<MeshRenderer>().material = fenceMat;
        }

        // ──────────────────────────────────────────────
        // BUILDING A — PRODUCTION
        // ──────────────────────────────────────────────
        private void CreateBuildingA_Production()
        {
            var root = new GameObject("Building_A_Production");
            Vector3 origin = new Vector3(-38, 0, -5);

            CreateBuilding(root.transform, origin, new Vector3(55, 9, 32), "Производственный корпус А",
                new Color(0.30f, 0.30f, 0.35f));

            // Rooms (floor markers)
            CreateRoomMarker(root.transform, origin + new Vector3(-18, 0.02f, -8), new Vector3(18, 0.05f, 14), "Цех №1", new Color(0.2f, 0.3f, 0.5f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(2, 0.02f, -8), new Vector3(18, 0.05f, 14), "Цех №2", new Color(0.2f, 0.35f, 0.3f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(20, 0.02f, -8), new Vector3(14, 0.05f, 14), "Цех №3 (Сборка)", new Color(0.3f, 0.3f, 0.2f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(-18, 0.02f, 10), new Vector3(18, 0.05f, 10), "Конвейерный зал", new Color(0.25f, 0.35f, 0.25f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(12, 0.02f, 10), new Vector3(20, 0.05f, 10), "Сетевая комната", new Color(0.2f, 0.25f, 0.45f, 0.6f));

            // Interior — богатый индустриальный декор + потолочный свет для каждого цеха
            // Размеры цехов соответствуют CreateRoomMarker'ам выше
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildWorkshopInterior(
                root.transform, origin + new Vector3(-18, 0, -8), new Vector3(18, 5, 14), "machining");
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildWorkshopInterior(
                root.transform, origin + new Vector3(2, 0, -8), new Vector3(18, 5, 14), "assembly");
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildWorkshopInterior(
                root.transform, origin + new Vector3(20, 0, -8), new Vector3(14, 5, 14), "assembly");
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildWorkshopInterior(
                root.transform, origin + new Vector3(-12, 0, 10), new Vector3(18, 5, 10), "conveyor");
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildWorkshopInterior(
                root.transform, origin + new Vector3(12, 0, 10), new Vector3(20, 5, 10), "network");

            // Потолочное освещение для каждого цеха — яркий тёплый промышленный свет.
            // Увеличены lightCount, intensity и range для нормальной видимости интерьера.
            var warmColor = new Color(1f, 0.95f, 0.85f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(-18, 0, -8), new Vector3(18, 5, 14), lightCount: 3,
                color: warmColor, intensity: 4.5f, range: 18f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(2, 0, -8), new Vector3(18, 5, 14), lightCount: 3,
                color: warmColor, intensity: 4.5f, range: 18f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(20, 0, -8), new Vector3(14, 5, 14), lightCount: 3,
                color: warmColor, intensity: 4.5f, range: 18f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(-12, 0, 10), new Vector3(18, 5, 10), lightCount: 3,
                color: warmColor, intensity: 4.5f, range: 18f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(12, 0, 10), new Vector3(20, 5, 10), lightCount: 3,
                color: warmColor, intensity: 4.0f, range: 18f);

            // === NETWORK DEVICES ===
            // Коммутаторы — отдельная стойка на полу перед стеллажами (1.5 м перед ними),
            // в центральной зоне цеха где открытое пространство. Не пересекаются с
            // верстаками (запад), стеллажами (север), CNC (центр).
            var dswProd = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(12, 1.5f, 12.7f),
                "DSW-PROD-01", "Коммутатор распределения (Корпус А)", "Корпус А / Сетевая комната",
                "10.1.1.1", true);

            // Access Switches — отдельная стойка перед стеллажом в каждом цехе
            var asw1 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-18, 1.5f, -3.5f),
                "ASW-PROD-01", "Коммутатор доступа (Цех №1)", "Корпус А / Цех №1", "10.1.1.11");
            var asw2 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(2, 1.5f, -3.5f),
                "ASW-PROD-02", "Коммутатор доступа (Цех №2)", "Корпус А / Цех №2", "10.1.1.12");
            var asw3 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(20, 1.5f, -3.5f),
                "ASW-PROD-03", "Коммутатор доступа (Цех №3)", "Корпус А / Цех №3", "10.1.1.13");
            var asw4 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-12, 1.5f, 12.7f),
                "ASW-PROD-04", "Коммутатор доступа (Конвейеры)", "Корпус А / Конвейерный зал", "10.1.1.14");

            // Access Points
            var ap1 = CreateAPDevice(root.transform, origin + new Vector3(-18, 5f, -8), "AP-PROD-01", "Точка доступа (Цех №1)", "Корпус А / Цех №1", "10.2.1.1");
            var ap2 = CreateAPDevice(root.transform, origin + new Vector3(2, 5f, -8), "AP-PROD-02", "Точка доступа (Цех №2)", "Корпус А / Цех №2", "10.2.1.2");
            var ap3 = CreateAPDevice(root.transform, origin + new Vector3(20, 5f, -5), "AP-PROD-03", "Точка доступа (Цех №3)", "Корпус А / Цех №3", "10.2.1.3");
            var ap4 = CreateAPDevice(root.transform, origin + new Vector3(-8, 5f, 10), "AP-PROD-04", "Точка доступа (Конвейеры)", "Корпус А / Конвейеры", "10.2.1.4");

            // Визуализация активности портов на всех коммутаторах
            AttachPortVisualizer(dswProd);
            AttachPortVisualizer(asw1);
            AttachPortVisualizer(asw2);
            AttachPortVisualizer(asw3);
            AttachPortVisualizer(asw4);

            // Network label signs
            BuildingADswProd = dswProd;
            CreateNetworkLabel(asw1.transform, "ASW-01");
            CreateNetworkLabel(asw2.transform, "ASW-02");
            CreateNetworkLabel(dswProd.transform, "DSW-PROD");

            // Connections
            ConnectDevices(dswProd, asw1);
            ConnectDevices(dswProd, asw2);
            ConnectDevices(dswProd, asw3);
            ConnectDevices(dswProd, asw4);
            ConnectDevices(asw1, ap1);
            ConnectDevices(asw2, ap2);
            ConnectDevices(asw3, ap3);
            ConnectDevices(asw4, ap4);

            // Telecom racks (visual only)
            CreateRack(root.transform, origin + new Vector3(16, 0, 9));
            CreateRack(root.transform, origin + new Vector3(20, 0, 9));
        }

        // ──────────────────────────────────────────────
        // BUILDING B — SERVER ROOM / DATA CENTER
        // ──────────────────────────────────────────────
        private void CreateBuildingB_ServerRoom()
        {
            var root = new GameObject("Building_B_ServerRoom");
            Vector3 origin = new Vector3(3, 0, 38);

            CreateBuilding(root.transform, origin, new Vector3(32, 7, 20), "Серверная / ЦОД",
                new Color(0.22f, 0.25f, 0.38f));

            // Rooms
            CreateRoomMarker(root.transform, origin + new Vector3(-7, 0.02f, 0), new Vector3(16, 0.05f, 18), "Серверный зал", new Color(0.15f, 0.2f, 0.5f, 0.7f));
            CreateRoomMarker(root.transform, origin + new Vector3(10, 0.02f, 0), new Vector3(12, 0.05f, 18), "НОЦ (NOC)", new Color(0.2f, 0.15f, 0.4f, 0.7f));

            // Server racks row
            for (int i = 0; i < 4; i++)
                CreateRack(root.transform, origin + new Vector3(-12 + i * 3.5f, 0, -4));
            for (int i = 0; i < 4; i++)
                CreateRack(root.transform, origin + new Vector3(-12 + i * 3.5f, 0, 4));

            // === CORE NETWORK DEVICES ===
            // Core Router 1 & 2
            var router1 = CreateNetworkDevice<NetworkRouter>(
                root.transform, origin + new Vector3(-11, 0.5f, -3),
                "CORE-RTR-01", "Маршрутизатор ядра 1", "Серверная / Стойка A1", "10.0.0.1", true);
            var router2 = CreateNetworkDevice<NetworkRouter>(
                root.transform, origin + new Vector3(-7, 0.5f, -3),
                "CORE-RTR-02", "Маршрутизатор ядра 2 (резерв)", "Серверная / Стойка A2", "10.0.0.2", true);

            // Firewall
            var firewall = CreateDeviceObj<NetworkSwitch>(
                root.transform, origin + new Vector3(-11, 0.5f, 3),
                new Vector3(1.0f, 0.35f, 0.6f),
                "FW-01", "Межсетевой экран", "Серверная / Стойка B1", "10.0.0.3");
            firewall.deviceType = NetworkDeviceType.Firewall;
            SetDeviceMaterials(firewall);

            // Core Distribution Switch
            var dswCore = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-3, 0.5f, -3),
                "DSW-CORE-01", "Коммутатор ядра", "Серверная / Стойка A3", "10.0.1.1", true);
            var dswCore2 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-3, 0.5f, 3),
                "DSW-CORE-02", "Коммутатор ядра (резерв)", "Серверная / Стойка B3", "10.0.1.2", true);

            // Load Balancer
            var lb = CreateDeviceObj<NetworkSwitch>(
                root.transform, origin + new Vector3(1, 0.5f, -3),
                new Vector3(1.0f, 0.35f, 0.6f),
                "LB-01", "Балансировщик нагрузки", "Серверная / Стойка A4", "10.0.0.10");
            lb.deviceType = NetworkDeviceType.LoadBalancer;
            SetDeviceMaterials(lb);

            // Servers
            var srv1 = CreateServerDevice(root.transform, origin + new Vector3(-10, 0.5f, 3), "SRV-WEB-01", "Web-сервер 1", "10.10.1.10", "Web Server");
            var srv2 = CreateServerDevice(root.transform, origin + new Vector3(-7, 0.5f, 3), "SRV-WEB-02", "Web-сервер 2", "10.10.1.11", "Web Server");
            var srv3 = CreateServerDevice(root.transform, origin + new Vector3(-4, 0.5f, 3), "SRV-DB-01", "База данных 1", "10.10.1.20", "DB Server");
            var srv4 = CreateServerDevice(root.transform, origin + new Vector3(-1, 0.5f, 3), "SRV-DB-02", "База данных 2", "10.10.1.21", "DB Server");
            var srv5 = CreateServerDevice(root.transform, origin + new Vector3(2, 0.5f, -3), "SRV-FILE-01", "Файловый сервер", "10.10.1.30", "File Server");
            var srv6 = CreateServerDevice(root.transform, origin + new Vector3(5, 0.5f, -3), "SRV-BKP-01", "Сервер резервного копирования", "10.10.1.40", "Backup Server");

            // Визуализация активности портов
            AttachPortVisualizer(dswCore);
            AttachPortVisualizer(dswCore2);

            // Точечный свет в серверном зале (синеватый, как от ЦОД-освещения)
            var serverLight = new GameObject("ServerRoom_Light");
            serverLight.transform.SetParent(root.transform);
            serverLight.transform.position = origin + new Vector3(-3f, 5f, 0f);
            var li = serverLight.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(0.55f, 0.75f, 1f);
            li.intensity = 2.5f;
            li.range = 20f;
            li.shadows = LightShadows.None;

            // Дополнительные потолочные лампы серверной (синеватый «дата-центр»)
            var dcColor = new Color(0.65f, 0.78f, 1.0f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(-7, 0, 0), new Vector3(16, 5, 18), lightCount: 4,
                color: dcColor, intensity: 3.2f, range: 20f, ceilingHeight: 5.0f);

            // NOC-зона: стол оператора + видеостена + кондиционер
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildServerNocInterior(
                root.transform, origin + new Vector3(10, 0, 0), new Vector3(12, 6, 18));
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(10, 0, 0), new Vector3(12, 5, 18), lightCount: 3,
                color: new Color(0.92f, 0.96f, 1f), intensity: 3.6f, range: 18f);

            CreateNetworkLabel(router1.transform, "CORE-RTR-01");
            CreateNetworkLabel(dswCore.transform, "DSW-CORE");

            // Connections (network hierarchy)
            ConnectDevices(router1, router2);
            ConnectDevices(router1, firewall);
            ConnectDevices(firewall, dswCore);
            ConnectDevices(dswCore, dswCore2);
            ConnectDevices(dswCore, lb);
            ConnectDevices(lb, srv1);
            ConnectDevices(lb, srv2);
            ConnectDevices(lb, srv3);
            ConnectDevices(lb, srv4);
            ConnectDevices(dswCore2, srv5);
            ConnectDevices(dswCore2, srv6);

            // Store DSW references for inter-building connections
            BuildingBDswCore = dswCore;
        }

        public NetworkSwitch BuildingBDswCore  { get; private set; }
        public NetworkSwitch BuildingADswProd  { get; private set; }
        public NetworkSwitch BuildingCDswAdmin { get; private set; }

        // ──────────────────────────────────────────────
        // BUILDING C — ADMINISTRATION
        // ──────────────────────────────────────────────
        private void CreateBuildingC_Administration()
        {
            var root = new GameObject("Building_C_Administration");
            Vector3 origin = new Vector3(45, 0, -2);

            CreateBuilding(root.transform, origin, new Vector3(36, 8, 28), "Административный корпус В",
                new Color(0.32f, 0.28f, 0.28f));

            CreateRoomMarker(root.transform, origin + new Vector3(-10, 0.02f, -7), new Vector3(14, 0.05f, 12), "Офис 1", new Color(0.35f, 0.28f, 0.2f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(6, 0.02f, -7), new Vector3(14, 0.05f, 12), "Офис 2", new Color(0.3f, 0.3f, 0.22f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(-4, 0.02f, 8), new Vector3(26, 0.05f, 8), "Конференц-зал", new Color(0.28f, 0.25f, 0.35f, 0.6f));
            CreateRoomMarker(root.transform, origin + new Vector3(-14, 0.02f, 5), new Vector3(6, 0.05f, 12), "Коммутационная", new Color(0.2f, 0.22f, 0.42f, 0.6f));

            // === NETWORK DEVICES ===
            // Коммутаторы перед шкафами/стеллажами в офисах — на стойках высотой 1.5м
            var dswAdmin = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-14, 1.5f, 8.5f),
                "DSW-ADMIN-01", "Коммутатор распределения (Корпус В)", "Корпус В / Коммутационная", "10.1.2.1", true);

            var asw5 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(-10, 1.5f, -2.5f),
                "ASW-ADMIN-01", "Коммутатор доступа (Офис 1)", "Корпус В / Офис 1", "10.1.2.11");
            var asw6 = CreateNetworkDevice<NetworkSwitch>(
                root.transform, origin + new Vector3(6, 1.5f, -2.5f),
                "ASW-ADMIN-02", "Коммутатор доступа (Офис 2)", "Корпус В / Офис 2", "10.1.2.12");

            var ap5 = CreateAPDevice(root.transform, origin + new Vector3(-10, 5f, -5), "AP-ADMIN-01", "Точка доступа (Офис 1)", "Корпус В / Офис 1", "10.2.2.1");
            var ap6 = CreateAPDevice(root.transform, origin + new Vector3(6, 5f, -5), "AP-ADMIN-02", "Точка доступа (Офис 2)", "Корпус В / Офис 2", "10.2.2.2");
            var ap7 = CreateAPDevice(root.transform, origin + new Vector3(-2, 5f, 8), "AP-ADMIN-03", "Точка доступа (Конференц-зал)", "Корпус В / Конференц-зал", "10.2.2.3");

            // Визуализация активности портов
            AttachPortVisualizer(dswAdmin);
            AttachPortVisualizer(asw5);
            AttachPortVisualizer(asw6);

            CreateRack(root.transform, origin + new Vector3(-15, 0, 4));
            CreateNetworkLabel(dswAdmin.transform, "DSW-ADMIN");

            // Офисы + конференц-зал
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildOfficeInterior(
                root.transform, origin + new Vector3(-10, 0, -7), new Vector3(14, 5, 12), desks: 4);
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildOfficeInterior(
                root.transform, origin + new Vector3(6, 0, -7), new Vector3(14, 5, 12), desks: 4);
            TelecomDigitalTwin.Visualization.InteriorDecorator.BuildConferenceInterior(
                root.transform, origin + new Vector3(-4, 0, 8), new Vector3(26, 5, 8));

            // Освещение
            var officeColor = new Color(1f, 1f, 1f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(-10, 0, -7), new Vector3(14, 5, 12), lightCount: 3,
                color: officeColor, intensity: 3.4f, range: 16f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(6, 0, -7), new Vector3(14, 5, 12), lightCount: 3,
                color: officeColor, intensity: 3.4f, range: 16f);
            TelecomDigitalTwin.Visualization.InteriorDecorator.AddCeilingLights(
                root.transform, origin + new Vector3(-4, 0, 8), new Vector3(26, 5, 8), lightCount: 4,
                color: new Color(0.92f, 0.94f, 1f), intensity: 3.0f, range: 16f);

            ConnectDevices(dswAdmin, asw5);
            ConnectDevices(dswAdmin, asw6);
            ConnectDevices(asw5, ap5);
            ConnectDevices(asw6, ap6);
            ConnectDevices(dswAdmin, ap7);

            BuildingCDswAdmin = dswAdmin;
        }

        // ──────────────────────────────────────────────
        // ROADS
        // ──────────────────────────────────────────────
        private void CreateRoads()
        {
            var root = new GameObject("Roads");
            // Main road N-S
            CreateRoadSegment(root.transform, new Vector3(0, 0.02f, 0), new Vector3(8, 0.05f, 100), "Road_Main");
            // Road to Building A
            CreateRoadSegment(root.transform, new Vector3(-20, 0.02f, -5), new Vector3(40, 0.05f, 7), "Road_A");
            // Road to Building C
            CreateRoadSegment(root.transform, new Vector3(22, 0.02f, 0), new Vector3(40, 0.05f, 7), "Road_C");
            // Road to Building B
            CreateRoadSegment(root.transform, new Vector3(0, 0.02f, 20), new Vector3(8, 0.05f, 30), "Road_B");

            // Road markings (center stripe)
            CreateRoadSegment(root.transform, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.05f, 100), "CenterLine_Main",
                new Color(0.9f, 0.8f, 0.1f));
        }

        private void CreateRoadSegment(Transform parent, Vector3 pos, Vector3 scale, string name, Color? col = null)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            var mat = col.HasValue ? MakeMat(name, col.Value, Color.black) : roadMat;
            obj.GetComponent<MeshRenderer>().material = mat;
        }

        // ──────────────────────────────────────────────
        // CABLE TRAYS (visual)
        // ──────────────────────────────────────────────
        private void CreateCableTrays()
        {
            var root = new GameObject("CableTrays");
            var trayMat = MakeMat("CableTray", new Color(0.5f, 0.5f, 0.55f), Color.black, 0.5f, 0.8f);

            // External cable tray: Building B to Building A
            CreateCableTray(root.transform, new Vector3(-17, 1.2f, 18), new Vector3(0.4f, 0.15f, 44), trayMat, "Tray_B_to_A");
            // External cable tray: Building B to Building C
            CreateCableTray(root.transform, new Vector3(30, 1.2f, 20), new Vector3(0.4f, 0.15f, 40), trayMat, "Tray_B_to_C");
        }

        private void CreateCableTray(Transform parent, Vector3 pos, Vector3 scale, Material mat, string name)
        {
            // U-профиль кабельного лотка: дно + 2 боковины
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            float w = scale.x;
            float h = scale.y;
            float d = scale.z;
            float thick = 0.03f;

            // Дно
            CreateTrayPart(root.transform, "Bottom", new Vector3(0, 0, 0),   new Vector3(w, thick, d), mat);
            // Левая боковина
            CreateTrayPart(root.transform, "SideL",  new Vector3(-w/2f + thick/2f, h/2f, 0), new Vector3(thick, h, d), mat);
            // Правая боковина
            CreateTrayPart(root.transform, "SideR",  new Vector3( w/2f - thick/2f, h/2f, 0), new Vector3(thick, h, d), mat);

            // Поперечные рёбра жёсткости каждые 2 метра
            int ribs = Mathf.Max(1, Mathf.RoundToInt(d / 2f));
            for (int i = 0; i <= ribs; i++)
            {
                float z = -d/2f + i * (d / ribs);
                CreateTrayPart(root.transform, $"Rib_{i}", new Vector3(0, h/2f, z), new Vector3(w, h, thick * 0.5f), mat);
            }
        }

        private void CreateTrayPart(Transform parent, string name, Vector3 lpos, Vector3 scale, Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = lpos;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = scale;
            obj.GetComponent<MeshRenderer>().material = mat;
            Destroy(obj.GetComponent<Collider>());
        }

        // ──────────────────────────────────────────────
        // INTER-BUILDING CONNECTIONS (after all built)
        // ──────────────────────────────────────────────
        private void CreateNetworkCableRenderer()
        {
            var cableRoot = new GameObject("NetworkCables");
            cableRoot.AddComponent<NetworkCableRenderer>();

            // We'll wire inter-building after a frame
            // (devices are registered, cables will connect via ConnectDevices)
        }

        // ──────────────────────────────────────────────
        // BUILDING HELPERS
        // ──────────────────────────────────────────────
        private void CreateBuilding(Transform parent, Vector3 origin, Vector3 size, string label, Color wallColor)
        {
            var mat = MakeMat("Wall_" + label, wallColor, Color.black, 0.15f, 0.4f);

            // Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = origin + new Vector3(0, -0.1f, 0);
            floor.transform.localScale = new Vector3(size.x, 0.2f, size.z);
            floor.GetComponent<MeshRenderer>().material = floorMat;

            // Roof
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof";
            roof.transform.SetParent(parent);
            roof.transform.position = origin + new Vector3(0, size.y, 0);
            roof.transform.localScale = new Vector3(size.x + 0.5f, 0.3f, size.z + 0.5f);
            roof.GetComponent<MeshRenderer>().material = roofMat;

            // Walls (4 sides)
            float wallThick = 0.4f;
            // North wall
            CreateWall(parent, origin + new Vector3(0, size.y / 2f, size.z / 2f),
                new Vector3(size.x, size.y, wallThick), mat, "Wall_N");
            // South wall
            CreateWall(parent, origin + new Vector3(0, size.y / 2f, -size.z / 2f),
                new Vector3(size.x, size.y, wallThick), mat, "Wall_S");
            // East wall
            CreateWall(parent, origin + new Vector3(size.x / 2f, size.y / 2f, 0),
                new Vector3(wallThick, size.y, size.z), mat, "Wall_E");
            // West wall
            CreateWall(parent, origin + new Vector3(-size.x / 2f, size.y / 2f, 0),
                new Vector3(wallThick, size.y, size.z), mat, "Wall_W");

            // Building label
            CreateBuildingLabel(parent, origin + new Vector3(0, size.y + 1f, 0), label);
        }

        private void CreateWall(Transform parent, Vector3 pos, Vector3 scale, Material mat, string name)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            var r = obj.GetComponent<MeshRenderer>();
            r.material = mat;
        }

        private void CreateRoomMarker(Transform parent, Vector3 pos, Vector3 scale, string roomName, Color col)
        {
            // Цветная заливка пола убрана — выглядела как «тёмные пятна» при приближении.
            // Оставляем только текстовую метку — она достаточно идентифицирует помещение.
            // Если потом захочется зонирование — добавить тонкие рамки-периметр вместо заливки.
            CreateSmallLabel(parent, pos + Vector3.up * 0.1f, roomName, col);
        }

        private void CreateMachineDecor(Transform parent, Vector3 pos, Color col, string name)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;

            // Основной корпус станка
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(2f, 1f, 1.5f);
            var bodyMat = new Material(sh) { color = col };
            bodyMat.SetFloat("_Metallic", 0.5f);
            bodyMat.SetFloat("_Smoothness", 0.6f);
            body.GetComponent<MeshRenderer>().material = bodyMat;

            // Монитор-экран сверху
            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Screen";
            screen.transform.SetParent(root.transform);
            screen.transform.localPosition = new Vector3(0.6f, 0.8f, 0f);
            screen.transform.localScale = new Vector3(0.5f, 0.4f, 0.05f);
            var screenMat = new Material(sh) { color = new Color(0.05f, 0.15f, 0.4f) };
            screenMat.EnableKeyword("_EMISSION");
            screenMat.SetColor("_EmissionColor", new Color(0.02f, 0.06f, 0.3f));
            screen.GetComponent<MeshRenderer>().material = screenMat;
            Destroy(screen.GetComponent<Collider>());

            // Панель управления (спереди снизу)
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "ControlPanel";
            panel.transform.SetParent(root.transform);
            panel.transform.localPosition = new Vector3(-0.5f, 0.45f, -0.78f);
            panel.transform.localScale = new Vector3(0.8f, 0.08f, 0.05f);
            var panelMat = new Material(sh) { color = new Color(0.18f, 0.18f, 0.22f) };
            panelMat.SetFloat("_Metallic", 0.7f);
            panel.GetComponent<MeshRenderer>().material = panelMat;
            Destroy(panel.GetComponent<Collider>());

            // Кнопки на панели (3 маленьких куба)
            Color[] btnCols = { new Color(0.2f, 0.8f, 0.2f), new Color(1f, 0.6f, 0f), new Color(0.8f, 0.1f, 0.1f) };
            for (int i = 0; i < 3; i++)
            {
                var btn = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                btn.name = $"Btn_{i}";
                btn.transform.SetParent(panel.transform);
                btn.transform.localPosition = new Vector3(-0.25f + i * 0.25f, 0f, -0.6f);
                btn.transform.localScale = Vector3.one * 0.15f;
                var btnMat = new Material(sh) { color = btnCols[i] };
                btnMat.EnableKeyword("_EMISSION");
                btnMat.SetColor("_EmissionColor", btnCols[i] * 0.5f);
                btn.GetComponent<MeshRenderer>().material = btnMat;
                Destroy(btn.GetComponent<Collider>());
            }

            // Предупредительные полосы (hazard stripes) — жёлто-чёрные
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "HazardStripe";
            stripe.transform.SetParent(root.transform);
            stripe.transform.localPosition = new Vector3(0f, -0.52f, 0f);
            stripe.transform.localScale = new Vector3(2.05f, 0.07f, 1.55f);
            var stripeMat = new Material(sh) { color = new Color(0.9f, 0.75f, 0f) };
            stripeMat.SetFloat("_Metallic", 0.2f);
            stripe.GetComponent<MeshRenderer>().material = stripeMat;
            Destroy(stripe.GetComponent<Collider>());
        }

        private void CreateConveyorDecor(Transform parent, Vector3 pos, string name)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(12f, 0.3f, 0.8f);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(sh) { color = new Color(0.35f, 0.35f, 0.4f) };
            mat.SetFloat("_Metallic", 0.6f);
            obj.GetComponent<MeshRenderer>().material = mat;
        }

        private void CreateRack(Transform parent, Vector3 pos)
        {
            var rack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rack.name = "NetworkRack";
            rack.transform.SetParent(parent);
            rack.transform.position = pos + Vector3.up * 1.1f;
            rack.transform.localScale = new Vector3(0.7f, 2.2f, 0.8f);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(sh);
            mat.color = new Color(0.12f, 0.12f, 0.15f);
            mat.SetFloat("_Metallic", 0.7f);
            mat.SetFloat("_Smoothness", 0.8f);
            rack.GetComponent<MeshRenderer>().material = mat;

            // Улучшенная детализация стойки
            ProceduralDeviceBuilder.DecorateRack(rack);
        }

        // ──────────────────────────────────────────────
        // DEVICE CREATION HELPERS
        // ──────────────────────────────────────────────
        private T CreateNetworkDevice<T>(Transform parent, Vector3 pos, string id, string name,
            string location, string ip, bool isDistribution = false) where T : NetworkDevice
        {
            Vector3 scale = typeof(T) == typeof(NetworkRouter)
                ? new Vector3(1.2f, 0.5f, 0.8f)
                : isDistribution ? new Vector3(1.2f, 0.4f, 0.7f)
                : new Vector3(0.8f, 0.3f, 0.5f);

            return CreateDeviceObj<T>(parent, pos, scale, id, name, location, ip, isDistribution);
        }

        private T CreateDeviceObj<T>(Transform parent, Vector3 pos, Vector3 scale,
            string id, string dname, string loc, string ip, bool isDistribution = false) where T : NetworkDevice
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = dname;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;

            var device = obj.AddComponent<T>();
            device.deviceId = id;
            device.deviceName = dname;
            device.location = loc;
            device.ipAddress = ip;

            if (device is NetworkSwitch sw)
                sw.isDistribution = isDistribution;

            // Улучшенная процедурная геометрия
            if (typeof(T) == typeof(NetworkServer))
                ProceduralDeviceBuilder.DecorateServer(obj, false);
            else if (typeof(T) == typeof(NetworkSwitch))
                ProceduralDeviceBuilder.DecorateSwitch(obj, isDistribution);
            else if (typeof(T) == typeof(NetworkRouter))
                ProceduralDeviceBuilder.DecorateRouter(obj);

            SetDeviceMaterials(device);

            allDevices.Add(device);
            return device;
        }

        private NetworkServer CreateServerDevice(Transform parent, Vector3 pos, string id, string name, string ip, string role)
        {
            var srv = CreateNetworkDevice<NetworkServer>(parent, pos,
                id, name, $"Серверная / Стойка {id.Substring(id.Length - 2)}", ip);
            srv.serverRole = role;
            // Масштаб устанавливается внутри ProceduralDeviceBuilder.DecorateServer
            // (1U плоский корпус 0.65×0.12×0.7)
            return srv;
        }

        private WirelessAccessPoint CreateAPDevice(Transform parent, Vector3 pos, string id, string name, string loc, string ip)
        {
            var apObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            apObj.name = name;
            apObj.transform.SetParent(parent);
            apObj.transform.position = pos;
            apObj.transform.localScale = new Vector3(0.5f, 0.15f, 0.5f);

            // Pole
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(apObj.transform);
            pole.transform.localPosition = new Vector3(0, -10f, 0);
            pole.transform.localScale = new Vector3(0.1f, 5f, 0.1f);
            Shader ish = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            pole.GetComponent<MeshRenderer>().material = new Material(ish) { color = new Color(0.5f, 0.5f, 0.55f) };
            Destroy(pole.GetComponent<Collider>());

            var ap = apObj.AddComponent<WirelessAccessPoint>();
            ap.deviceId = id;
            ap.deviceName = name;
            ap.location = loc;
            ap.ipAddress = ip;
            ap.ssid = "Factory-WiFi-" + id.Substring(id.Length - 2);

            SetDeviceMaterials(ap);
            allDevices.Add(ap);
            return ap;
        }

        private void AttachPortVisualizer(NetworkSwitch sw)
        {
            if (sw == null) return;
            var pav = sw.gameObject.AddComponent<PortActivityVisualizer>();
            var front = ProceduralDeviceBuilder.GetFrontFaceAnchor(sw.gameObject);
            pav.Initialize(front, sw.portCount);
        }

        private void SetDeviceMaterials(NetworkDevice device)
        {
            device.normalMaterial = normalMat;
            device.warningMaterial = warningMat;
            device.criticalMaterial = criticalMat;
            device.maintenanceMaterial = maintenanceMat;
        }

        private void ConnectDevices(NetworkDevice a, NetworkDevice b)
        {
            if (a == null || b == null) return;
            if (!a.connectedDevices.Contains(b)) a.connectedDevices.Add(b);
            if (!b.connectedDevices.Contains(a)) b.connectedDevices.Add(a);

            // Register cable for rendering (on next frame, renderer should exist)
            var cableRenderer = NetworkCableRenderer.Instance;
            if (cableRenderer != null)
                cableRenderer.RegisterConnection(a, b);
        }

        // ──────────────────────────────────────────────
        // LABELS
        // ──────────────────────────────────────────────
        private void CreateBuildingLabel(Transform parent, Vector3 pos, string text)
        {
            var go = new GameObject("BuildingLabel");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 28;
            tm.characterSize = 0.22f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.9f, 0.95f, 1f);
            tm.fontStyle = FontStyle.Bold;
            go.AddComponent<FactoryDigitalTwin.Managers.Billboard>();
        }

        private void CreateNetworkLabel(Transform parent, string text)
        {
            var go = new GameObject("DeviceLabel");
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.up * 0.7f;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 18;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.7f, 0.95f, 1f);
            go.AddComponent<FactoryDigitalTwin.Managers.Billboard>();
        }

        private void CreateSmallLabel(Transform parent, Vector3 pos, string text, Color col)
        {
            var go = new GameObject("RoomLabel");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 20;
            tm.characterSize = 0.15f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(col.r + 0.4f, col.g + 0.4f, col.b + 0.4f, 1f);
        }

        public List<NetworkDevice> GetAllDevices() => new List<NetworkDevice>(allDevices);
    }
}
