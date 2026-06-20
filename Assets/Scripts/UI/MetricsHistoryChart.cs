using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using TelecomDigitalTwin.Devices;

namespace TelecomDigitalTwin.UI
{
    /// <summary>
    /// График истории метрик CPU и полосы пропускания за последние 60 секунд.
    /// Расширяет UnityEngine.UI.Graphic для URP-совместимого рисования линий
    /// прямо в UI mesh без дополнительных шейдеров.
    /// </summary>
    public class MetricsHistoryChart : Graphic
    {
        private const int HistoryLength = 60;
        private const float LineThickness = 2.5f;

        private readonly Queue<float> cpuData = new Queue<float>(HistoryLength);
        private readonly Queue<float> bwData  = new Queue<float>(HistoryLength);

        private static readonly Color CpuColor = new Color(1f,   0.48f, 0.25f);  // оранжевый
        private static readonly Color BwColor  = new Color(0.25f, 0.68f, 1f);    // голубой

        // Заголовок и легенда
        private Text legendCpu;
        private Text legendBw;

        // ─── Lifecycle ────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            color = new Color(0.96f, 0.98f, 1f, 0.95f);

            StartCoroutine(WaitAndBuildLegend());
        }

        private IEnumerator WaitAndBuildLegend()
        {
            yield return null; // ждём один кадр — RectTransform должен быть настроен
            BuildLegend();
        }

        // ─── Публичный API ────────────────────────────────────────────────

        /// <summary>Добавить одну выборку данных (вызывается из TelecomDashboard).</summary>
        public void AddSample(float cpu, float bw)
        {
            if (cpuData.Count >= HistoryLength) cpuData.Dequeue();
            if (bwData.Count  >= HistoryLength) bwData.Dequeue();

            cpuData.Enqueue(Mathf.Clamp(cpu, 0f, 100f));
            bwData.Enqueue(Mathf.Clamp(bw,  0f, 100f));

            SetVerticesDirty(); // перерисовать
        }

        // ─── Mesh generation ──────────────────────────────────────────────

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect r = rectTransform.rect;
            if (r.width < 10f || r.height < 10f) return;

            // Внутренние отступы для оси
            float padLeft = 4f, padRight = 4f;
            float padTop  = 6f, padBot  = 4f;
            float chartW  = r.width  - padLeft - padRight;
            float chartH  = r.height - padTop  - padBot;

            // Фон уже рисуется через color Graphic'а — добавим тонкие линии сетки
            var gridCol = new Color(0.2f, 0.28f, 0.38f, 0.12f);
            DrawGridLine(vh, r, padLeft, padRight, padTop + chartH * 0.5f, gridCol);
            DrawGridLine(vh, r, padLeft, padRight, padTop + chartH * 0.25f, new Color(0.2f, 0.28f, 0.38f, 0.08f));
            DrawGridLine(vh, r, padLeft, padRight, padTop + chartH * 0.75f, new Color(0.2f, 0.28f, 0.38f, 0.08f));

            // CPU (оранжевый)
            DrawDataLine(vh, cpuData, CpuColor, r, padLeft, padRight, padTop, padBot, chartW, chartH);

            // Bandwidth (голубой)
            DrawDataLine(vh, bwData, BwColor, r, padLeft, padRight, padTop, padBot, chartW, chartH);
        }

        private void DrawDataLine(VertexHelper vh, Queue<float> data, Color col,
            Rect r, float padL, float padR, float padT, float padB,
            float chartW, float chartH)
        {
            if (data.Count < 2) return;

            float[] values = new float[data.Count];
            data.CopyTo(values, 0);
            int n = values.Length;

            float stepX = chartW / (HistoryLength - 1);

            // Смещение по X: данные выровнены к правому краю
            float offsetX = (HistoryLength - n) * stepX;

            for (int i = 0; i < n - 1; i++)
            {
                float x0 = r.xMin + padL + offsetX + i * stepX;
                float x1 = r.xMin + padL + offsetX + (i + 1) * stepX;
                float y0 = r.yMin + padB + values[i]     / 100f * chartH;
                float y1 = r.yMin + padB + values[i + 1] / 100f * chartH;

                AddLineSegment(vh, new Vector2(x0, y0), new Vector2(x1, y1), col, LineThickness);
            }
        }

        private void DrawGridLine(VertexHelper vh, Rect r,
            float padL, float padR, float localY, Color col)
        {
            float x0 = r.xMin + padL;
            float x1 = r.xMax - padR;
            float y  = r.yMin + localY;
            AddLineSegment(vh, new Vector2(x0, y), new Vector2(x1, y), col, 1f);
        }

        private void AddLineSegment(VertexHelper vh, Vector2 a, Vector2 b, Color col, float thickness)
        {
            Vector2 dir = (b - a);
            if (dir.sqrMagnitude < 0.0001f) return;

            Vector2 perp = new Vector2(-dir.y, dir.x).normalized * (thickness * 0.5f);

            int idx = vh.currentVertCount;

            // 4 вершины квада
            vh.AddVert(new UIVertex { position = a - perp, color = col, uv0 = Vector2.zero });
            vh.AddVert(new UIVertex { position = a + perp, color = col, uv0 = Vector2.zero });
            vh.AddVert(new UIVertex { position = b + perp, color = col, uv0 = Vector2.zero });
            vh.AddVert(new UIVertex { position = b - perp, color = col, uv0 = Vector2.zero });

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        // ─── Легенда ──────────────────────────────────────────────────────

        private void BuildLegend()
        {
            // CPU легенда (правый угол)
            legendCpu = CreateLegendLabel("CPU", CpuColor, new Vector2(-4f, -2f),
                TextAnchor.UpperRight);

            legendBw = CreateLegendLabel("Канал", BwColor, new Vector2(4f, -2f),
                TextAnchor.UpperLeft);
        }

        private Text CreateLegendLabel(string text, Color col, Vector2 anchoredPos, TextAnchor anchor)
        {
            var go = new GameObject("Legend", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor == TextAnchor.UpperRight
                ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot     = rt.anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(80f, 14f);

            var t = go.GetComponent<Text>();
            t.text      = text;
            t.color     = col;
            t.fontSize  = 9;
            t.fontStyle = FontStyle.Bold;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;

            return t;
        }
    }
}
