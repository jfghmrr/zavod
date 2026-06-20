using UnityEngine;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.Visualization
{
    /// <summary>
    /// Анимированный поток данных по кабелю: движущиеся сферы вдоль кривой Безье.
    /// Скорость и количество частиц определяются загрузкой соединённых устройств.
    /// Добавляется как компонент на кабельный GameObject NetworkCableRenderer'ом.
    /// </summary>
    public class AnimatedCableFlow : MonoBehaviour
    {
        public NetworkDevice sourceDevice;
        public NetworkDevice targetDevice;

        private const int PoolSize = 6;

        private Vector3[] pathPoints = new Vector3[3]; // P0, mid-arc, P2
        private GameObject[] particles = new GameObject[PoolSize];
        private float[] progress = new float[PoolSize];
        private Material sharedParticleMat;

        private float nextSpeedUpdate = 0f;
        private float speed  = 2f;
        private int   activeCount = 2;
        private Color currentColor = Color.green;

        // ─── Инициализация ────────────────────────────────────────────────

        public void Initialize(Vector3[] path, NetworkDevice from, NetworkDevice to)
        {
            sourceDevice = from;
            targetDevice = to;
            SetPath(path);
        }

        public void SetPath(Vector3[] p)
        {
            if (p == null || p.Length < 3) return;
            pathPoints[0] = p[0];
            pathPoints[1] = p[1];
            pathPoints[2] = p[2];

            // Обновить позиции частиц сразу
            for (int i = 0; i < PoolSize; i++)
                if (particles[i] != null && particles[i].activeSelf)
                    particles[i].transform.position = Bezier(progress[i]);
        }

        // ─── Unity lifecycle ──────────────────────────────────────────────

        private void Awake()
        {
            CreateParticlePool();
        }

        private void Update()
        {
            // Раз в секунду пересчитываем скорость и количество активных частиц
            if (Time.time >= nextSpeedUpdate)
            {
                nextSpeedUpdate = Time.time + 1f;
                UpdateFlowParameters();
            }

            // Двигаем активные частицы
            float delta = speed * Time.deltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                if (particles[i] == null || !particles[i].activeSelf) continue;

                progress[i] += delta;
                if (progress[i] > 1f)
                {
                    // Обёртка с небольшим случайным сдвигом фазы
                    progress[i] -= 1f;
                    progress[i] += Random.Range(-0.03f, 0.03f);
                    progress[i] = Mathf.Clamp01(progress[i]);
                }

                particles[i].transform.position = Bezier(progress[i]);
            }
        }

        // ─── Вспомогательные ──────────────────────────────────────────────

        private void CreateParticlePool()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            sharedParticleMat = new Material(sh);
            sharedParticleMat.color = Color.green;
            sharedParticleMat.EnableKeyword("_EMISSION");
            sharedParticleMat.SetColor("_EmissionColor", Color.green * 0.8f);
            sharedParticleMat.SetFloat("_Metallic", 0f);
            sharedParticleMat.SetFloat("_Smoothness", 0.9f);

            for (int i = 0; i < PoolSize; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = $"FlowParticle_{i}";
                p.transform.SetParent(transform);
                p.transform.localScale = Vector3.one * 0.055f;
                Destroy(p.GetComponent<Collider>());

                // Каждая частица — собственный материал (для независимого цвета)
                var mat = new Material(sharedParticleMat);
                p.GetComponent<MeshRenderer>().material = mat;

                // Равномерно распределить по пути
                progress[i] = (float)i / PoolSize;
                p.transform.position = Bezier(progress[i]);
                p.SetActive(i < 2); // По умолчанию активны 2 частицы

                particles[i] = p;
            }
        }

        private void UpdateFlowParameters()
        {
            float utilA = sourceDevice != null ? sourceDevice.bandwidthUtilization : 20f;
            float utilB = targetDevice  != null ? targetDevice.bandwidthUtilization  : 20f;
            float avg   = (utilA + utilB) * 0.5f;

            // Скорость: от 0.5 (пустой) до 7.0 (100% загрузка)
            speed = Mathf.Lerp(0.5f, 7f, avg / 100f);

            // Число активных частиц: 1-6 в зависимости от загрузки
            activeCount = Mathf.Max(1, Mathf.RoundToInt(avg / 100f * PoolSize));

            // Цвет
            currentColor = GetLoadColor(avg);

            // Применить к материалам и активировать нужное число частиц
            for (int i = 0; i < PoolSize; i++)
            {
                if (particles[i] == null) continue;
                bool active = i < activeCount;
                particles[i].SetActive(active);

                if (active)
                {
                    var rend = particles[i].GetComponent<MeshRenderer>();
                    if (rend != null && rend.material != null)
                    {
                        rend.material.color = currentColor;
                        rend.material.SetColor("_EmissionColor", currentColor * 1.2f);
                    }
                }
            }
        }

        /// <summary>Квадратичная кривая Безье по трём точкам.</summary>
        private Vector3 Bezier(float t)
        {
            float u = 1f - t;
            return u * u * pathPoints[0]
                 + 2f * u * t * pathPoints[1]
                 + t * t * pathPoints[2];
        }

        private static Color GetLoadColor(float util)
        {
            if (util < 40f)  return new Color(0.05f, 0.9f, 0.2f);  // зелёный
            if (util < 60f)  return new Color(0.85f, 0.85f, 0.05f); // жёлтый
            if (util < 80f)  return new Color(1f, 0.5f, 0f);        // оранжевый
            return new Color(1f, 0.1f, 0.1f);                       // красный
        }

        private void OnDestroy()
        {
            if (sharedParticleMat != null) Destroy(sharedParticleMat);
            for (int i = 0; i < PoolSize; i++)
            {
                if (particles[i] != null)
                {
                    var m = particles[i].GetComponent<MeshRenderer>()?.material;
                    if (m != null) Destroy(m);
                }
            }
        }
    }
}
