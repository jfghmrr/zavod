using UnityEngine;
using System.Collections.Generic;
using FactoryDigitalTwin.Devices;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер помещения (цех, серверная, щитовая)
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        [Header("Room Info")]
        public string roomId;
        public string roomName = "Цех 1";
        public RoomType roomType = RoomType.Workshop;

        [Header("Equipment")]
        public List<ProductionEquipmentBase> equipment = new List<ProductionEquipmentBase>();
        public List<RackController> racks = new List<RackController>();

        [Header("Visual")]
        public Transform floorHeatmap;
        public Color normalFloorColor = new Color(0.2f, 0.2f, 0.2f);
        public Color warningFloorColor = new Color(1f, 0.8f, 0f);
        public Color criticalFloorColor = new Color(1f, 0.2f, 0.2f);

        private FloorController parentFloor;

        void Start()
        {
            if (string.IsNullOrEmpty(roomId))
                roomId = $"ROOM_{Random.Range(100, 999)}";

            parentFloor = GetComponentInParent<FloorController>();
            DiscoverEquipment();
        }

        /// <summary>
        /// Найти всё оборудование в помещении
        /// </summary>
        private void DiscoverEquipment()
        {
            equipment.Clear();
            racks.Clear();

            var equipmentControllers = GetComponentsInChildren<ProductionEquipmentBase>();
            equipment.AddRange(equipmentControllers);

            var rackControllers = GetComponentsInChildren<RackController>();
            racks.AddRange(rackControllers);

            Debug.Log($"Room {roomName}: оборудование={equipment.Count}, стойки={racks.Count}");
        }

        /// <summary>
        /// Обновить heatmap пола на основе состояния оборудования
        /// </summary>
        public void UpdateFloorHeatmap()
        {
            if (floorHeatmap == null) return;

            int criticalCount = 0;
            int warningCount = 0;

            foreach (var eq in equipment)
            {
                if (eq.equipmentData.status == Core.EquipmentStatus.Critical)
                    criticalCount++;
                else if (eq.equipmentData.status == Core.EquipmentStatus.Warning)
                    warningCount++;
            }

            Color floorColor = normalFloorColor;
            if (criticalCount > 0)
                floorColor = criticalFloorColor;
            else if (warningCount > 0)
                floorColor = warningFloorColor;

            var renderer = floorHeatmap.GetComponent<Renderer>();
            if (renderer != null)
                renderer.material.color = floorColor;
        }

        /// <summary>
        /// Получить информацию о помещении
        /// </summary>
        public string GetInfo()
        {
            return $"{roomName}\n" +
                   $"ID: {roomId}\n" +
                   $"Тип: {GetRoomTypeName()}\n" +
                   $"Оборудование: {equipment.Count}\n" +
                   $"Стойки: {racks.Count}";
        }

        private string GetRoomTypeName()
        {
            return roomType switch
            {
                RoomType.Workshop => "Цех",
                RoomType.ServerRoom => "Серверная",
                RoomType.SwitchRoom => "Коммутационная",
                RoomType.ElectricalRoom => "Щитовая",
                RoomType.Office => "Офис",
                _ => "Неизвестно"
            };
        }

        void OnMouseDown()
        {
            // Переход на уровень Room
            FactoryHierarchyManager.Instance?.FocusOnRoom(this);
        }
    }

    public enum RoomType
    {
        Workshop,           // Цех
        ServerRoom,         // Серверная
        SwitchRoom,         // Коммутационная
        ElectricalRoom,     // Щитовая
        Office,             // Офис
        Storage             // Склад
    }
}
