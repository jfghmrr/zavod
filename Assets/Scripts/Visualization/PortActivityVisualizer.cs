using UnityEngine;
using System.Collections.Generic;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Визуализирует активность портов коммутатора: мигающие LED-индикаторы
    /// на передней панели. Частота и цвет мигания зависят от нагрузки.
    /// </summary>
    [RequireComponent(typeof(NetworkSwitch))]
    public class PortActivityVisualizer : MonoBehaviour
    {
        private NetworkSwitch sw;
        private Renderer[] ledRenderers;
        private Material[] ledMaterials;   // уникальный материал на каждый LED
        private float nextBlink = 0f;
        private const float BlinkInterval = 0.12f;

        // Цвета портов
        private static readonly Color ColIdle   = new Color(0f,    0.7f,  0.1f);
        private static readonly Color ColActive  = new Color(1f,    0.85f, 0f);
        private static readonly Color ColError   = new Color(1f,    0.1f,  0.05f);
        private static readonly Color ColOff     = new Color(0.06f, 0.06f, 0.07f);

        /// <summary>
        /// Инициализирует компонент. Вызывать после DecorateSwitch,
        /// передав якорь FrontFace и число портов.
        /// </summary>
        public void Initialize(Transform frontAnchor, int portCount)
        {
            sw = GetComponent<NetworkSwitch>();

            if (frontAnchor == null)
            {
                enabled = false;
                return;
            }

            CollectLEDs(frontAnchor, portCount);
        }

        private void CollectLEDs(Transform anchor, int portCount)
        {
            var list = new List<Renderer>();
            for (int i = 0; i < portCount; i++)
            {
                Transform led = anchor.Find($"PortLED_{i}");
                if (led != null)
                {
                    var r = led.GetComponent<Renderer>();
                    if (r != null) list.Add(r);
                }
            }

            ledRenderers = list.ToArray();

            // Создать уникальный материал для каждого LED (чтобы менять цвет отдельно)
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            ledMaterials = new Material[ledRenderers.Length];
            for (int i = 0; i < ledRenderers.Length; i++)
            {
                ledMaterials[i] = new Material(sh);
                ledMaterials[i].color = ColIdle;
                ledMaterials[i].EnableKeyword("_EMISSION");
                ledMaterials[i].SetColor("_EmissionColor", ColIdle * 0.6f);
                ledMaterials[i].SetFloat("_Metallic", 0.1f);
                ledMaterials[i].SetFloat("_Smoothness", 0.9f);
                ledRenderers[i].material = ledMaterials[i];
            }
        }

        private void Update()
        {
            if (ledRenderers == null || ledRenderers.Length == 0) return;
            if (Time.time < nextBlink) return;
            nextBlink = Time.time + BlinkInterval;
            UpdateLEDs();
        }

        private void UpdateLEDs()
        {
            if (sw == null) return;

            float load = sw.bandwidthUtilization / 100f;
            bool isCritical = sw.state == NetworkDeviceState.Critical;

            for (int i = 0; i < ledRenderers.Length; i++)
            {
                if (ledMaterials[i] == null) continue;

                Color c;
                float rnd = Random.value;

                if (isCritical && rnd < 0.15f)
                {
                    // ~15% портов показывают ошибку при критическом состоянии
                    c = ColError;
                }
                else if (rnd < load)
                {
                    // Активный порт — с небольшим шансом на жёлтый (пик активности)
                    c = (Random.value < 0.3f) ? ColActive : ColIdle;
                }
                else
                {
                    // Порт в режиме ожидания
                    c = (Random.value < 0.05f) ? ColOff : ColIdle;
                }

                ledMaterials[i].color = c;
                ledMaterials[i].SetColor("_EmissionColor", c * (isCritical ? 1.2f : 0.7f));
            }
        }

        private void OnDestroy()
        {
            if (ledMaterials != null)
                foreach (var m in ledMaterials)
                    if (m != null) Destroy(m);
        }
    }
}
