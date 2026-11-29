using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DuckSoup.Features.GameFeel.UI
{
    [DisallowMultipleComponent]
    public sealed class UIResultRainEmitter : MonoBehaviour
    {
        private enum EffectType
        {
            Confetti,
            Rain
        }

        [Header("REFERENCES")]
        [Tooltip("Rectangulo completo de resultados de este jugador.")]
        [SerializeField] private RectTransform area;

        [Tooltip("Se ajusta automaticamente al Area para aislar los efectos.")]
        [SerializeField] private RectTransform renderRoot;

        [Header("ORIENTATION")]
        [Tooltip("Invierte la caida respecto a la orientacion del Area.")]
        [SerializeField] private bool invertFallDirection = false;

        [Header("EMISSION")]
        [SerializeField] private bool continuousEmission = true;

        [SerializeField, Min(0.1f)]
        private float emissionDuration = 4f;

        [SerializeField, Min(1f)]
        private float confettiPerSecond = 55f;

        [SerializeField, Min(1f)]
        private float rainPerSecond = 120f;

        [SerializeField, Min(0f)]
        private float horizontalPadding = 4f;

        [Header("FALL SPEED")]
        [SerializeField, Min(0.1f)]
        private float confettiFallTime = 2.8f;

        [SerializeField, Min(0.1f)]
        private float rainFallTime = 0.7f;

        [Header("CONFETTI")]
        [SerializeField]
        private Vector2 confettiWidthRange = new Vector2(12f, 22f);

        [SerializeField]
        private Vector2 confettiHeightRange = new Vector2(9f, 17f);

        [SerializeField, Min(0f)]
        private float confettiSway = 18f;

        [SerializeField]
        private Color[] confettiColors =
        {
            new Color32(255, 212, 90, 255),
            new Color32(255, 110, 100, 255),
            new Color32(95, 190, 245, 255),
            new Color32(115, 213, 145, 255)
        };

        [Header("RAIN")]
        [SerializeField]
        private Vector2 rainWidthRange = new Vector2(10f, 16f);

        [SerializeField]
        private Vector2 rainLengthRange = new Vector2(50f, 80f);

        [SerializeField]
        private Color rainColor = new Color32(120, 200, 255, 255);

        private sealed class Piece
        {
            public RectTransform rect;
            public Image image;
            public Color color;

            public float age;
            public float lifetime;
            public float startX;
            public float phase;
            public float sway;
            public float angle;
            public float rotationSpeed;
        }

        private readonly List<Piece> active = new List<Piece>();
        private readonly Stack<Piece> pool = new Stack<Piece>();

        private RectTransform viewport;
        private EffectType currentEffect;

        private bool emitting;
        private float emissionLeft;
        private float spawnAccumulator;

        public void PlayWinner()
        {
            StartEffect(EffectType.Confetti);
        }

        public void PlayLoser()
        {
            StartEffect(EffectType.Rain);
        }

        public void StopEffect()
        {
            emitting = false;
            emissionLeft = 0f;
            spawnAccumulator = 0f;

            for (int i = active.Count - 1; i >= 0; i--)
                Recycle(i);

            if (viewport != null)
                viewport.gameObject.SetActive(false);
        }

        [ContextMenu("TEST - Winner Confetti")]
        private void TestWinner()
        {
            if (UnityEngine.Application.isPlaying)
                PlayWinner();
        }

        [ContextMenu("TEST - Loser Rain")]
        private void TestLoser()
        {
            if (UnityEngine.Application.isPlaying)
                PlayLoser();
        }

        [ContextMenu("STOP - Effects")]
        private void TestStop()
        {
            StopEffect();
        }

        private void StartEffect(EffectType effect)
        {
            StopEffect();

            if (!isActiveAndEnabled)
                return;

            if (area == null)
            {
                Debug.LogError(
                    "[UIResultRainEmitter] Asigna el Area del jugador.",
                    this);

                return;
            }

            if (!area.gameObject.activeInHierarchy)
                return;

            EnsureViewport();

            viewport.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();

            if (viewport.rect.width <= 0f ||
                viewport.rect.height <= 0f)
            {
                viewport.gameObject.SetActive(false);

                Debug.LogError(
                    "[UIResultRainEmitter] El Area tiene un tamano cero.",
                    this);

                return;
            }

            currentEffect = effect;
            emitting = true;

            emissionLeft = Mathf.Max(0.1f, emissionDuration);
            spawnAccumulator = 0f;

            int initial = effect == EffectType.Rain ? 24 : 12;

            for (int i = 0; i < initial; i++)
                SpawnPiece(true);
        }

        private void EnsureViewport()
        {
            // Cada emisor dibuja dentro de su propia zona.
            renderRoot = area;

            if (viewport == null)
            {
                GameObject go = new GameObject(
                    "ResultFX_" + gameObject.name,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Mask));

                viewport = go.GetComponent<RectTransform>();
                go.layer = area.gameObject.layer;

                Image maskImage = go.GetComponent<Image>();

                maskImage.sprite = null;
                maskImage.type = Image.Type.Simple;
                maskImage.color = Color.white;
                maskImage.raycastTarget = false;
                maskImage.maskable = true;

                // La imagen sirve para recortar,
                // pero no se muestra como fondo.
                go.GetComponent<Mask>().showMaskGraphic = false;
            }

            viewport.SetParent(renderRoot, false);

            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.pivot = new Vector2(0.5f, 0.5f);

            viewport.localRotation = Quaternion.identity;
            viewport.localScale = Vector3.one;

            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            viewport.SetAsLastSibling();
        }

        private Piece GetPiece()
        {
            if (pool.Count > 0)
                return pool.Pop();

            GameObject go = new GameObject(
                "FallingPiece",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            RectTransform rect = go.GetComponent<RectTransform>();

            go.layer = viewport.gameObject.layer;

            rect.SetParent(viewport, false);

            rect.anchorMin = rect.anchorMax =
                new Vector2(0.5f, 0.5f);

            rect.pivot = new Vector2(0.5f, 0.5f);

            Image image = go.GetComponent<Image>();

            image.sprite = null;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            image.maskable = true;

            return new Piece
            {
                rect = rect,
                image = image
            };
        }

        private void SpawnPiece(bool randomizeProgress)
        {
            Piece p = GetPiece();

            p.rect.gameObject.SetActive(true);

            p.age = 0f;
            p.phase = Random.Range(0f, Mathf.PI * 2f);

            if (currentEffect == EffectType.Rain)
            {
                p.lifetime =
                    Mathf.Max(0.1f, rainFallTime) *
                    Random.Range(0.9f, 1.1f);

                p.rect.sizeDelta = new Vector2(
                    Between(rainWidthRange),
                    Between(rainLengthRange));

                p.color = rainColor;
                p.sway = 0f;
                p.angle = 0f;
                p.rotationSpeed = 0f;
            }
            else
            {
                p.lifetime =
                    Mathf.Max(0.1f, confettiFallTime) *
                    Random.Range(0.85f, 1.15f);

                p.rect.sizeDelta = new Vector2(
                    Between(confettiWidthRange),
                    Between(confettiHeightRange));

                p.color =
                    confettiColors != null &&
                    confettiColors.Length > 0
                        ? confettiColors[
                            Random.Range(0, confettiColors.Length)]
                        : Color.yellow;

                p.sway = Random.Range(
                    0f,
                    Mathf.Max(0f, confettiSway));

                p.angle = Random.Range(0f, 360f);
                p.rotationSpeed = Random.Range(-150f, 150f);
            }

            float halfWidth = Mathf.Max(
                0f,
                viewport.rect.width * 0.5f -
                horizontalPadding -
                p.rect.sizeDelta.x * 0.5f);

            p.startX = Random.Range(-halfWidth, halfWidth);

            if (randomizeProgress)
                p.age = p.lifetime * Random.Range(0f, 0.75f);

            p.rect.localScale = Vector3.one;
            p.image.enabled = true;

            active.Add(p);
            RenderPiece(p);
        }

        private static float Between(Vector2 range)
        {
            return Random.Range(
                Mathf.Max(1f, Mathf.Min(range.x, range.y)),
                Mathf.Max(1f, Mathf.Max(range.x, range.y)));
        }

        private void Update()
        {
            if (!emitting && active.Count == 0)
                return;

            if (area == null ||
                !area.gameObject.activeInHierarchy ||
                viewport == null)
            {
                StopEffect();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (emitting)
            {
                float emissionDt = continuousEmission
                    ? dt
                    : Mathf.Min(dt, Mathf.Max(0f, emissionLeft));

                float rate = currentEffect == EffectType.Rain
                    ? rainPerSecond
                    : confettiPerSecond;

                spawnAccumulator +=
                    emissionDt * Mathf.Max(0f, rate);

                int amount = Mathf.Min(
                    40,
                    Mathf.FloorToInt(spawnAccumulator));

                spawnAccumulator -= amount;

                for (int i = 0; i < amount; i++)
                    SpawnPiece(false);

                if (!continuousEmission)
                {
                    emissionLeft -= dt;

                    if (emissionLeft <= 0f)
                        emitting = false;
                }
            }

            for (int i = active.Count - 1; i >= 0; i--)
            {
                Piece p = active[i];
                p.age += dt;

                if (p.age >= p.lifetime)
                    Recycle(i);
                else
                    RenderPiece(p);
            }

            if (!emitting && active.Count == 0)
                viewport.gameObject.SetActive(false);
        }

        private void RenderPiece(Piece p)
        {
            float t = Mathf.Clamp01(p.age / p.lifetime);

            float halfHeight = viewport.rect.height * 0.5f;
            float margin = p.rect.sizeDelta.y;

            float startY = invertFallDirection
                ? -halfHeight - margin
                : halfHeight + margin;

            float endY = invertFallDirection
                ? halfHeight + margin
                : -halfHeight - margin;

            float x = p.startX +
                p.sway * Mathf.Sin(p.age * 3.5f + p.phase);

            p.rect.anchoredPosition = new Vector2(
                x,
                Mathf.Lerp(startY, endY, t));

            p.rect.localRotation = Quaternion.Euler(
                0f,
                0f,
                p.angle + p.rotationSpeed * p.age);

            Color color = p.color;

            color.a *= Mathf.Clamp01(
                (1f - t) / 0.12f);

            p.image.color = color;
        }

        private void Recycle(int index)
        {
            Piece p = active[index];
            active.RemoveAt(index);

            if (p.rect == null)
                return;

            p.rect.gameObject.SetActive(false);
            pool.Push(p);
        }

        private void OnDisable()
        {
            StopEffect();
        }

        private void OnDestroy()
        {
            if (viewport != null)
                Destroy(viewport.gameObject);
        }
    }
}