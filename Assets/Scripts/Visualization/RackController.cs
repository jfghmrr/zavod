using UnityEngine;
using System.Collections.Generic;
using FactoryDigitalTwin.Devices;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Контроллер 19" стойки с оборудованием
    /// </summary>
    public class RackController : MonoBehaviour
    {
        [Header("Rack Info")]
        public string rackId;
        public string rackName = "Rack-01";

        [Header("Rack Specifications")]
        [Tooltip("Высота стойки в юнитах (1U = 44.45mm)")]
        public int heightInU = 42;

        [Header("Equipment Slots")]
        [Tooltip("Оборудование по слотам (индекс = U-позиция)")]
        public List<RackSlot> slots = new List<RackSlot>();

        [Header("Visual")]
        public Transform rackFrame;
        public Transform equipmentContainer;

        private RoomController parentRoom;

        void Start()
        {
            if (string.IsNullOrEmpty(rackId))
                rackId = $"RACK_{Random.Range(10, 99):00}";

            parentRoom = GetComponentInParent<RoomController>();
            InitializeSlots();
        }

        /// <summary>
        /// Инициализировать слоты стойки
        /// </summary>
        private void InitializeSlots()
        {
            // Создаем пустые слоты если нет
            if (slots.Count == 0)
            {
                for (int u = 1; u <= heightInU; u++)
                {
                    slots.Add(new RackSlot { uPosition = u, isEmpty = true });
                }
            }

            // Находим оборудование в стойке
            if (equipmentContainer != null)
            {
                var equipment = equipmentContainer.GetComponentsInChildren<ProductionEquipmentBase>();
                foreach (var eq in equipment)
                {
                    // Пытаемся определить U-позицию по Y-координате
                    int uPosition = CalculateUPositionFromY(eq.transform.localPosition.y);
                    if (uPosition > 0 && uPosition <= heightInU)
                    {
                        slots[uPosition - 1].equipment = eq;
                        slots[uPosition - 1].isEmpty = false;
                    }
                }
            }
        }

        /// <summary>
        /// Рассчитать U-позицию по Y-координате
        /// </summary>
        private int CalculateUPositionFromY(float yPosition)
        {
            // 1U = 0.04445 метра в Unity (если 1 unit = 1 метр)
            const float unitHeight = 0.04445f;
            return Mathf.RoundToInt((yPosition / unitHeight) + 1);
        }

        /// <summary>
        /// Получить оборудование на позиции U
        /// </summary>
        public ProductionEquipmentBase GetEquipmentAtU(int uPosition)
        {
            if (uPosition < 1 || uPosition > heightInU) return null;
            return slots[uPosition - 1].equipment;
        }

        /// <summary>
        /// Установить оборудование на позицию U
        /// </summary>
        public bool MountEquipment(ProductionEquipmentBase equipment, int uPosition, int uHeight = 1)
        {
            if (uPosition < 1 || uPosition + uHeight - 1 > heightInU)
                return false;

            // Проверяем, свободны ли слоты
            for (int u = uPosition; u < uPosition + uHeight; u++)
            {
                if (!slots[u - 1].isEmpty)
                    return false;
            }

            // Монтируем
            for (int u = uPosition; u < uPosition + uHeight; u++)
            {
                slots[u - 1].equipment = equipment;
                slots[u - 1].isEmpty = false;
            }

            // Позиционируем
            if (equipmentContainer != null)
            {
                equipment.transform.SetParent(equipmentContainer);
                equipment.transform.localPosition = new Vector3(0, (uPosition - 1) * 0.04445f, 0);
            }

            return true;
        }

        /// <summary>
        /// Получить информацию о стойке
        /// </summary>
        public string GetInfo()
        {
            int usedSlots = slots.FindAll(s => !s.isEmpty).Count;
            return $"{rackName}\n" +
                   $"ID: {rackId}\n" +
                   $"Высота: {heightInU}U\n" +
                   $"Занято: {usedSlots}/{heightInU}U\n" +
                   $"Свободно: {heightInU - usedSlots}U";
        }

        void OnMouseDown()
        {
            // Переход на уровень Rack
            FactoryHierarchyManager.Instance?.FocusOnRack(this);
        }
    }

    /// <summary>
    /// Слот в стойке
    /// </summary>
    [System.Serializable]
    public class RackSlot
    {
        public int uPosition;
        public bool isEmpty = true;
        public ProductionEquipmentBase equipment;
    }
}
