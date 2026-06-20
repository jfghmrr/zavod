using UnityEngine;
using FactoryDigitalTwin.Core;

namespace FactoryDigitalTwin.Visualization
{
    /// <summary>
    /// Визуальный индикатор статуса устройства
    /// </summary>
    public class EquipmentStatusIndicator : MonoBehaviour
    {
        [Header("Light Settings")]
        public Light statusLight;
        public float blinkSpeed = 2f;

        [Header("Colors")]
        public Color activeColor = Color.green;
        public Color warningColor = Color.yellow;
        public Color criticalColor = Color.red;
        public Color offlineColor = Color.gray;

        private EquipmentStatus currentStatus;
        private float blinkTimer;

        void Update()
        {
            if (statusLight != null && currentStatus == EquipmentStatus.Critical)
            {
                // Мигание при критическом статусе
                blinkTimer += Time.deltaTime * blinkSpeed;
                statusLight.intensity = Mathf.PingPong(blinkTimer, 1f);
            }
        }

        public void SetStatus(EquipmentStatus status)
        {
            currentStatus = status;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (statusLight == null) return;

            statusLight.color = currentStatus switch
            {
                EquipmentStatus.Active => activeColor,
                EquipmentStatus.Warning => warningColor,
                EquipmentStatus.Critical => criticalColor,
                _ => offlineColor
            };

            statusLight.intensity = currentStatus == EquipmentStatus.Offline ? 0.2f : 1f;
        }
    }
}
