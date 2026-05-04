using PepelulkaRacers.Race;
using PepelulkaRacers.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace PepelulkaRacers.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasScaler))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public sealed class RaceHudController : MonoBehaviour
    {
        private static Font fallbackHudFont;

        private RaceManager raceManager;
        private HudMessageFeed messageFeed;
        private VehicleStatusView observedStatusView;
        private Font hudFont;

        private Text lapText;
        private Text placeText;
        private Text countdownText;
        private Text resultText;
        private Text nitroText;
        private Text messageText;
        private Slider nitroSlider;

        private void Awake()
        {
            EnsureCanvasComponents();
            BuildHud();

            messageFeed = GetComponent<HudMessageFeed>();
            if (messageFeed == null)
            {
                messageFeed = gameObject.AddComponent<HudMessageFeed>();
            }
        }

        private void OnEnable()
        {
            ResolveRaceManager();
            TryBindPlayerStatusView();
        }

        private void OnDisable()
        {
            UnbindPlayerStatusView();
        }

        private void Update()
        {
            ResolveRaceManager();
            TryBindPlayerStatusView();
            RefreshHud();
        }

        private void ResolveRaceManager()
        {
            if (raceManager != null)
            {
                return;
            }

            raceManager = Object.FindAnyObjectByType<RaceManager>(FindObjectsInactive.Exclude);
        }

        private void TryBindPlayerStatusView()
        {
            VehicleStatusView targetStatusView = null;
            if (raceManager != null && raceManager.PlayerParticipant != null)
            {
                targetStatusView = raceManager.PlayerParticipant.GetComponent<VehicleStatusView>();
            }

            if (targetStatusView == observedStatusView)
            {
                return;
            }

            UnbindPlayerStatusView();
            if (targetStatusView == null)
            {
                return;
            }

            observedStatusView = targetStatusView;
            observedStatusView.StatusMessageRaised += HandleVehicleStatusMessage;
        }

        private void UnbindPlayerStatusView()
        {
            if (observedStatusView == null)
            {
                return;
            }

            observedStatusView.StatusMessageRaised -= HandleVehicleStatusMessage;
            observedStatusView = null;
        }

        private void HandleVehicleStatusMessage(string message)
        {
            if (messageFeed != null)
            {
                messageFeed.PushMessage(message);
            }
        }

        private void RefreshHud()
        {
            RefreshRaceTexts();
            RefreshNitroView();
            messageText.text = messageFeed != null ? messageFeed.CurrentMessage : string.Empty;
        }

        private void RefreshRaceTexts()
        {
            if (raceManager == null)
            {
                lapText.text = "Lap -/-";
                placeText.text = "Place -/-";
                countdownText.text = string.Empty;
                resultText.text = string.Empty;
                return;
            }

            int totalLaps = Mathf.Max(1, raceManager.TotalLaps);
            lapText.text = $"Lap {raceManager.PlayerDisplayLap}/{totalLaps}";

            int playerPlace = raceManager.PlayerPlace;
            int participantCount = Mathf.Max(1, raceManager.ParticipantCount);
            placeText.text = playerPlace > 0 ? $"Place {playerPlace}/{participantCount}" : $"Place -/{participantCount}";

            countdownText.text = raceManager.IsCountdownActive ? raceManager.CountdownText : string.Empty;
            resultText.text = raceManager.ResultText;
        }

        private void RefreshNitroView()
        {
            if (observedStatusView == null || observedStatusView.NitroMaxCharge <= 0f)
            {
                nitroText.text = "Nitro --";
                nitroSlider.maxValue = 1f;
                nitroSlider.value = 0f;
                return;
            }

            float nitroMax = observedStatusView.NitroMaxCharge;
            float nitroCurrent = Mathf.Clamp(observedStatusView.NitroCharge, 0f, nitroMax);
            nitroText.text = $"Nitro {nitroCurrent:0}/{nitroMax:0}";
            nitroSlider.maxValue = nitroMax;
            nitroSlider.value = nitroCurrent;
        }

        private void EnsureCanvasComponents()
        {
            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void BuildHud()
        {
            hudFont = ResolveHudFont();

            RectTransform rootRect = EnsureRectTransform(transform, "HudRoot");
            Stretch(rootRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform racePanel = EnsurePanel(rootRect, "RacePanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(320f, 96f));
            lapText = EnsureText(racePanel, "LapText", new Vector2(10f, -10f), new Vector2(300f, 34f), 22, TextAnchor.UpperLeft, new Vector2(0f, 1f));
            placeText = EnsureText(racePanel, "PlaceText", new Vector2(10f, -42f), new Vector2(300f, 34f), 22, TextAnchor.UpperLeft, new Vector2(0f, 1f));

            RectTransform centerPanel = EnsurePanel(rootRect, "CenterPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(520f, 140f));
            countdownText = EnsureText(centerPanel, "CountdownText", new Vector2(0f, -8f), new Vector2(500f, 68f), 58, TextAnchor.UpperCenter, new Vector2(0.5f, 1f));
            resultText = EnsureText(centerPanel, "ResultText", new Vector2(0f, -78f), new Vector2(500f, 48f), 34, TextAnchor.UpperCenter, new Vector2(0.5f, 1f));

            RectTransform nitroPanel = EnsurePanel(rootRect, "NitroPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 18f), new Vector2(360f, 90f));
            nitroText = EnsureText(nitroPanel, "NitroText", new Vector2(10f, -8f), new Vector2(340f, 34f), 22, TextAnchor.UpperLeft, new Vector2(0f, 1f));
            nitroSlider = EnsureSlider(nitroPanel, "NitroSlider", new Vector2(10f, 10f), new Vector2(340f, 28f));

            RectTransform messagePanel = EnsurePanel(rootRect, "MessagePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(600f, 52f));
            messageText = EnsureText(messagePanel, "MessageText", Vector2.zero, new Vector2(580f, 40f), 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f));
        }

        private static Font ResolveHudFont()
        {
            if (fallbackHudFont != null)
            {
                return fallbackHudFont;
            }

            try
            {
                fallbackHudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (System.ArgumentException)
            {
                fallbackHudFont = null;
            }

            return fallbackHudFont;
        }

        private RectTransform EnsurePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            RectTransform panelRect = EnsureRectTransform(parent, name);
            Stretch(panelRect, anchorMin, anchorMax, anchoredPosition, size, pivot);

            Image panelImage = panelRect.GetComponent<Image>();
            if (panelImage == null)
            {
                panelImage = panelRect.gameObject.AddComponent<Image>();
            }

            panelImage.color = new Color(0f, 0f, 0f, 0.35f);
            return panelRect;
        }

        private Slider EnsureSlider(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
        {
            RectTransform sliderRect = EnsureRectTransform(parent, name);
            Stretch(sliderRect, new Vector2(0f, 0f), new Vector2(0f, 0f), anchoredPosition, size, new Vector2(0f, 0f));

            Slider slider = sliderRect.GetComponent<Slider>();
            if (slider == null)
            {
                slider = sliderRect.gameObject.AddComponent<Slider>();
            }

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            RectTransform backgroundRect = EnsureRectTransform(sliderRect, "Background");
            Stretch(backgroundRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image backgroundImage = backgroundRect.GetComponent<Image>();
            if (backgroundImage == null)
            {
                backgroundImage = backgroundRect.gameObject.AddComponent<Image>();
            }

            backgroundImage.color = new Color(0f, 0f, 0f, 0.6f);

            RectTransform fillRect = EnsureRectTransform(sliderRect, "Fill");
            Stretch(fillRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillRect.offsetMin = new Vector2(5f, 4f);
            fillRect.offsetMax = new Vector2(-5f, -4f);
            Image fillImage = fillRect.GetComponent<Image>();
            if (fillImage == null)
            {
                fillImage = fillRect.gameObject.AddComponent<Image>();
            }

            fillImage.color = new Color(0.2f, 0.85f, 1f, 0.95f);
            slider.targetGraphic = backgroundImage;
            slider.fillRect = fillRect;
            slider.handleRect = null;

            return slider;
        }

        private Text EnsureText(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, int fontSize, TextAnchor alignment, Vector2 pivot)
        {
            RectTransform textRect = EnsureRectTransform(parent, name);
            Stretch(textRect, pivot, pivot, anchoredPosition, size, pivot);

            Component existingTmp = textRect.GetComponent("TextMeshProUGUI");
            if (existingTmp != null)
            {
                DestroyImmediate(existingTmp);
            }

            Text text = textRect.GetComponent<Text>();
            if (text == null)
            {
                text = textRect.gameObject.AddComponent<Text>();
            }

            text.font = hudFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = string.Empty;
            return text;
        }

        private static RectTransform EnsureRectTransform(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                RectTransform existingRect = existing as RectTransform;
                if (existingRect != null)
                {
                    return existingRect;
                }
            }

            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            Stretch(rect, anchorMin, anchorMax, anchoredPosition, sizeDelta, rect.pivot);
        }

        private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 pivot)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }
    }
}
