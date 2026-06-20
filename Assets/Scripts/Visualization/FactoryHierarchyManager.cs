using UnityEngine;
using System.Collections.Generic;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Менеджер иерархии завода
    /// Управляет навигацией между уровнями: Site → Building → Room → Rack
    /// </summary>
    public class FactoryHierarchyManager : MonoBehaviour
    {
        public static FactoryHierarchyManager Instance { get; private set; }

        [Header("Current Level")]
        public FactoryHierarchyLevel currentLevel = FactoryHierarchyLevel.Site;

        [Header("Site Level")]
        public Transform siteRoot;
        public List<BuildingController> buildings = new List<BuildingController>();

        [Header("Current Focus")]
        public BuildingController currentBuilding;
        public FloorController currentFloor;
        public RoomController currentRoom;
        public RackController currentRack;

        [Header("Camera")]
        public CameraNavigationController cameraController;

        [Header("UI")]
        public bool showHierarchyPath = true;
        public string hierarchyPath = "";

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void Start()
        {
            DiscoverBuildings();
            UpdateHierarchyPath();
        }

        /// <summary>
        /// Найти все здания на территории
        /// </summary>
        private void DiscoverBuildings()
        {
            buildings.Clear();

            if (siteRoot == null)
                siteRoot = transform;

            var buildingControllers = siteRoot.GetComponentsInChildren<BuildingController>();
            buildings.AddRange(buildingControllers);

            Debug.Log($"FactoryHierarchyManager: найдено {buildings.Count} зданий");
        }

        /// <summary>
        /// Сфокусироваться на здании
        /// </summary>
        public void FocusOnBuilding(BuildingController building)
        {
            if (building == null) return;

            // Снимаем выбор с предыдущего
            if (currentBuilding != null)
                currentBuilding.Deselect();

            currentBuilding = building;
            currentBuilding.Select();

            currentLevel = FactoryHierarchyLevel.Building;
            currentFloor = null;
            currentRoom = null;
            currentRack = null;

            UpdateHierarchyPath();

            // Перемещаем камеру
            if (cameraController != null)
            {
                cameraController.FocusOnBuilding(building.transform);
            }

            Debug.Log($"Фокус на здании: {building.buildingName}");
        }

        /// <summary>
        /// Сфокусироваться на помещении
        /// </summary>
        public void FocusOnRoom(RoomController room)
        {
            if (room == null) return;

            currentRoom = room;
            currentLevel = FactoryHierarchyLevel.Room;
            currentRack = null;

            // Определяем родительское здание и этаж
            currentFloor = room.GetComponentInParent<FloorController>();
            if (currentFloor != null)
                currentBuilding = currentFloor.GetComponentInParent<BuildingController>();

            UpdateHierarchyPath();

            // Перемещаем камеру
            if (cameraController != null)
            {
                cameraController.FocusOnRoom(room.transform);
            }

            // Обновляем heatmap
            room.UpdateFloorHeatmap();

            Debug.Log($"Фокус на помещении: {room.roomName}");
        }

        /// <summary>
        /// Сфокусироваться на стойке
        /// </summary>
        public void FocusOnRack(RackController rack)
        {
            if (rack == null) return;

            currentRack = rack;
            currentLevel = FactoryHierarchyLevel.Rack;

            // Определяем родительское помещение
            currentRoom = rack.GetComponentInParent<RoomController>();
            if (currentRoom != null)
            {
                currentFloor = currentRoom.GetComponentInParent<FloorController>();
                if (currentFloor != null)
                    currentBuilding = currentFloor.GetComponentInParent<BuildingController>();
            }

            UpdateHierarchyPath();

            // Перемещаем камеру
            if (cameraController != null)
            {
                cameraController.FocusOnRack(rack.transform);
            }

            Debug.Log($"Фокус на стойке: {rack.rackName}");
        }

        /// <summary>
        /// Вернуться на уровень выше
        /// </summary>
        public void NavigateUp()
        {
            switch (currentLevel)
            {
                case FactoryHierarchyLevel.Rack:
                    if (currentRoom != null)
                        FocusOnRoom(currentRoom);
                    else
                        GoToSiteLevel();
                    break;

                case FactoryHierarchyLevel.Room:
                    if (currentBuilding != null)
                        FocusOnBuilding(currentBuilding);
                    else
                        GoToSiteLevel();
                    break;

                case FactoryHierarchyLevel.Building:
                    GoToSiteLevel();
                    break;

                case FactoryHierarchyLevel.Site:
                    // Уже на верхнем уровне
                    break;
            }
        }

        /// <summary>
        /// Вернуться на уровень Site
        /// </summary>
        public void GoToSiteLevel()
        {
            if (currentBuilding != null)
                currentBuilding.Deselect();

            currentLevel = FactoryHierarchyLevel.Site;
            currentBuilding = null;
            currentFloor = null;
            currentRoom = null;
            currentRack = null;

            UpdateHierarchyPath();

            if (cameraController != null)
            {
                cameraController.FocusOnSite();
            }

            Debug.Log("Возврат на уровень Site");
        }

        /// <summary>
        /// Обновить путь иерархии
        /// </summary>
        private void UpdateHierarchyPath()
        {
            hierarchyPath = "Завод";

            if (currentBuilding != null)
                hierarchyPath += $" → {currentBuilding.buildingName}";

            if (currentFloor != null)
                hierarchyPath += $" → {currentFloor.floorName}";

            if (currentRoom != null)
                hierarchyPath += $" → {currentRoom.roomName}";

            if (currentRack != null)
                hierarchyPath += $" → {currentRack.rackName}";
        }

        /// <summary>
        /// Получить текущий путь
        /// </summary>
        public string GetHierarchyPath()
        {
            return hierarchyPath;
        }

        /// <summary>
        /// Найти ближайшее критическое оборудование
        /// </summary>
        public void FocusOnNearestCriticalEquipment()
        {
            // Собираем всё оборудование
            var allEquipment = new List<Devices.ProductionEquipmentBase>();

            foreach (var building in buildings)
            {
                foreach (var floor in building.floors)
                {
                    foreach (var room in floor.rooms)
                    {
                        allEquipment.AddRange(room.equipment);
                    }
                }
            }

            // Находим критическое
            var criticalEquipment = allEquipment.FindAll(
                eq => eq.equipmentData.status == Core.EquipmentStatus.Critical
            );

            if (criticalEquipment.Count > 0)
            {
                // Фокусируемся на первом
                var equipment = criticalEquipment[0];
                var room = equipment.GetComponentInParent<RoomController>();
                if (room != null)
                {
                    FocusOnRoom(room);

                    // Затем на само оборудование
                    if (cameraController != null)
                    {
                        cameraController.FocusOnEquipment(equipment.transform);
                    }
                }

                Debug.Log($"Focus Mode: Найдено критическое оборудование {equipment.equipmentData.equipmentName}");
            }
            else
            {
                Debug.Log("Focus Mode: Критическое оборудование не найдено");
            }
        }

        void OnGUI()
        {
            if (!showHierarchyPath) return;

            // Отображаем путь в углу экрана
            GUI.Label(new Rect(10, Screen.height - 30, 800, 30),
                $"<size=14><b>{hierarchyPath}</b></size>");

            // Кнопка "Вверх"
            if (currentLevel != FactoryHierarchyLevel.Site)
            {
                if (GUI.Button(new Rect(10, Screen.height - 60, 100, 25), "↑ Вверх"))
                {
                    NavigateUp();
                }
            }

            // Кнопка "Site"
            if (currentLevel != FactoryHierarchyLevel.Site)
            {
                if (GUI.Button(new Rect(120, Screen.height - 60, 100, 25), "🏭 Завод"))
                {
                    GoToSiteLevel();
                }
            }

            // Кнопка Focus на критическое
            if (GUI.Button(new Rect(230, Screen.height - 60, 150, 25), "🚨 Критическое"))
            {
                FocusOnNearestCriticalEquipment();
            }
        }
    }
}
