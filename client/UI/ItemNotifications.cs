using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace APMenu
{
    public class ItemNotifications : MonoBehaviour
    {
        private static ItemNotifications instance;

        private static readonly Queue<string> notifications = new();

        private static readonly object gate = new();

        private CanvasGroup group;
        private RectTransform panel;

        private Text title;
        private Text message;
        private Image accentImage;

        private static bool clearRequested;
        private bool displaying;
        private float elapsed;

        private const float FadeIn = 0.2f;
        private const float DisplayTime = 2.5f;
        private const float FadeOut = 0.3f;

        private const float Width = 470f;
        private const float Height = 76f;

        public static void Initialize()
        {
            if (instance != null)
                return;

            var root =
                new GameObject("Archipelago Notifications", typeof(RectTransform), typeof(Canvas));

            DontDestroyOnLoad(root);

            var canvas = root.GetComponent<Canvas>();

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32100;

            var scaler = root.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution = new Vector2(1280, 720);

            scaler.matchWidthOrHeight = 0.5f;

            instance = root.AddComponent<ItemNotifications>();
            instance.Build();
        }

        public static void Enqueue(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            lock (gate)
            {
                notifications.Enqueue(text);
            }
        }

        public static void Clear()
        {
            lock (gate)
            {
                notifications.Clear();
                clearRequested = true;
            }
        }

        private void Build()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Notification background
            panel = CreateRect(transform, "Notification", Width, Height);

            panel.anchorMin = new Vector2(0.5f, 0f);
            panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);

            panel.anchoredPosition = new Vector2(0f, 40f);

            var background = panel.gameObject.AddComponent<Image>();

            background.color = new Color(0.10f, 0.15f, 0.18f, 0.96f);

            background.raycastTarget = false;

            group = panel.gameObject.AddComponent<CanvasGroup>();

            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            // Green accent
            var accent = CreateRect(panel, "Accent", 6f, Height);

            accent.anchoredPosition = new Vector2(-Width / 2f + 3f, 0f);

            accentImage = accent.gameObject.AddComponent<Image>();

            accentImage.color = new Color(0.29f, 0.84f, 0.59f);

            accentImage.raycastTarget = false;

            // Notification title
            title = CreateText(panel, font, 15, 15f, new Color(0.45f, 0.92f, 0.70f));

            title.text = "ARCHIPELAGO";
            title.fontStyle = FontStyle.Bold;

            // Notification message
            message = CreateText(panel, font, 20, -12f, Color.white);

            message.resizeTextForBestFit = true;
            message.resizeTextMinSize = 13;
            message.resizeTextMaxSize = 20;

            panel.gameObject.SetActive(false);
        }

        private RectTransform CreateRect(Transform parent, string name, float width, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform));

            var rect = obj.GetComponent<RectTransform>();

            rect.SetParent(parent, false);

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;

            return rect;
        }

        private Text CreateText(Transform parent, Font font, int size, float y, Color color)
        {
            var rect = CreateRect(parent, "Text", Width - 40f, 30f);

            rect.anchoredPosition = new Vector2(5f, y);

            var text = rect.gameObject.AddComponent<Text>();

            text.font = font;
            text.fontSize = size;
            text.color = color;

            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.supportRichText = false;

            return text;
        }

        private void Show(string text)
        {
            elapsed = 0f;
            displaying = true;

            string category = "RECEIVED";
            string content = text;

            int separator = text.IndexOf('|');

            if (separator >= 0)
            {
                category = text.Substring(0, separator);
                content = text.Substring(separator + 1);
            }

            Color color;

            switch (category)
            {
            case "RECEIVED":
                title.text = "ITEM RECEIVED";
                color = new Color(0.35f, 0.88f, 0.60f);
                break;

            case "SENT":
                title.text = "ITEM SENT";
                color = new Color(0.35f, 0.72f, 1.00f);
                break;

            case "CITY":
                title.text = "CITY UNLOCKED";
                color = new Color(0.77f, 0.55f, 1.00f);
                break;

            case "CHECK":
                title.text = "LOCATION CHECKED";
                color = new Color(1.00f, 0.84f, 0.38f);
                break;

            case "COMPLETE":
                title.text = "CITY COMPLETED";
                color = new Color(1.00f, 0.68f, 0.22f);
                break;

            case "TRAP":
                title.text = "TRAP RECEIVED";
                color = new Color(1.00f, 0.25f, 0.25f);
                break;

            case "DEATH":
                title.text = "DEATHLINK";
                color = new Color(1.00f, 0.32f, 0.32f);
                break;

            case "VICTORY":
                title.text = "GOAL COMPLETE";
                color = new Color(1.00f, 0.85f, 0.25f);
                break;

            default:
                title.text = "ARCHIPELAGO";
                color = Color.white;
                break;
            }


            title.color = color;
            accentImage.color = color;

            message.text = content;

            group.alpha = 0f;

            panel.gameObject.SetActive(true);
        }

        private void Update()
        {
            string next = null;
            bool reset;

            lock (gate)
            {
                reset = clearRequested;
                clearRequested = false;

                if ((reset || !displaying) && notifications.Count > 0)
                    next = notifications.Dequeue();
            }

            // Clear active notifications on disconnect.
            if (reset)
            {
                displaying = false;
                panel.gameObject.SetActive(false);
            }

            // Display the next queued notification.
            if (!displaying)
            {
                if (next == null)
                    return;

                Show(next);
            }

            elapsed += Time.unscaledDeltaTime;

            // Fade in.
            if (elapsed < FadeIn)
            {
                float progress = elapsed / FadeIn;

                group.alpha = progress;

                panel.anchoredPosition = new Vector2(
                    0f,
                    Mathf.Lerp(20f, 40f, progress)
                );

                return;
            }

            // Remain visible.
            if (elapsed < FadeIn + DisplayTime)
            {
                group.alpha = 1f;
                panel.anchoredPosition = new Vector2(0f, 40f);

                return;
            }

            // Fade out.
            float fadeProgress =
                (elapsed - FadeIn - DisplayTime) / FadeOut;

            group.alpha = 1f - Mathf.Clamp01(fadeProgress);

            if (fadeProgress >= 1f)
            {
                displaying = false;
                panel.gameObject.SetActive(false);
            }
        }
    }
}