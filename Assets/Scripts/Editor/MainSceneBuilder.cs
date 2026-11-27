using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds <c>Assets/Scenes/Main.unity</c> entirely from code: canvas, cabinet, the three
    /// reels clipped to the real window rectangles measured from the artwork, HUD, controls,
    /// popup and the GameManager wiring. Running it twice replaces the scene, so it is safe
    /// to re-run after tweaking numbers.
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string SpriteFolder = "Assets/Sprites/";

        private const float DesignWidth = 1920f;
        private const float DesignHeight = 1080f;

        /// <summary>Machine centre offset so the info bar fits under the cabinet.</summary>
        private const float MachineYOffset = 100f;

        /// <summary>Symbol draw size in design pixels (window is 108 wide, art is 96x96).</summary>
        private const float SymbolSize = 96f;

        private const float InfoBarWidth = 900f;
        private const float InfoBarHeight = 380f;
        private const float InfoBarY = -330f;

        private const float SidePanelX = 620f;

        /// <summary>Fallback window rects (top-left origin) if pixel measurement ever fails.</summary>
        private static readonly Rect[] FallbackWindows =
        {
            new Rect(229f, 246f, 108f, 210f),
            new Rect(359f, 246f, 108f, 210f),
            new Rect(489f, 246f, 108f, 210f)
        };

        /// <summary>Visual-only strip per reel: every reel must contain all four symbols.</summary>
        private static readonly string[][] StripOrders =
        {
            new[] { "Bar", "Cherry", "Bell", "Bar", "Seven", "Cherry", "Bar", "Bell" },
            new[] { "Cherry", "Bar", "Seven", "Bell", "Cherry", "Bar", "Bell", "Bar" },
            new[] { "Bell", "Bar", "Cherry", "Bar", "Bell", "Seven", "Bar", "Cherry" }
        };

        private static readonly Color HudTextColor = new Color(0.97f, 0.94f, 0.80f);
        private static readonly Color MessageColor = new Color(1f, 0.85f, 0.35f);
        private static readonly Color PayLineColor = new Color(1f, 0.82f, 0.15f);

        private static Font uiFont;

        [MenuItem("Slot Game/3. Build Main Scene")]
        public static void BuildMainScene()
        {
            // 1) Make sure folders, sprite slicing and symbol assets are in place.
            SlotSetupTools.CreateFolders();
            SpriteImportConfigurator.ConfigureAll();
            SlotSetupTools.CreateSymbolAssets();

            // 2) Load the artwork.
            Sprite background = LoadSprite("bg_gradient");
            Sprite windowBack = LoadSprite("slot-machine5");
            Sprite cabinetFront = LoadSprite("slot-machine4");
            Sprite leverRod = LoadSprite("slot-machine2");
            Sprite leverBase = LoadSprite("slot-machine3");
            Sprite infoBarArt = LoadSprite("slot_machine_Middle_box");
            Sprite popupArt = LoadSprite("popup");
            Sprite arrowRight = LoadSlicedSprite("slot_machine_buttons-03", "ArrowRight_Normal");
            Sprite arrowRightHover = LoadSlicedSprite("slot_machine_buttons-03", "ArrowRight_Highlighted");
            Sprite arrowRightPressed = LoadSlicedSprite("slot_machine_buttons-03", "ArrowRight_Pressed");
            Sprite arrowRightDisabled = LoadSlicedSprite("slot_machine_buttons-03", "ArrowRight_Disabled");
            Sprite arrowLeft = LoadSlicedSprite("slot_machine_buttons-04", "ArrowLeft_Normal");
            Sprite arrowLeftHover = LoadSlicedSprite("slot_machine_buttons-04", "ArrowLeft_Highlighted");
            Sprite arrowLeftPressed = LoadSlicedSprite("slot_machine_buttons-04", "ArrowLeft_Pressed");
            Sprite arrowLeftDisabled = LoadSlicedSprite("slot_machine_buttons-04", "ArrowLeft_Disabled");
            Sprite yesNormal = LoadSlicedSprite("Yes_No_Btn", "Yes_Normal");
            Sprite yesHover = LoadSlicedSprite("Yes_No_Btn", "Yes_Highlighted");
            Sprite yesPressed = LoadSlicedSprite("Yes_No_Btn", "Yes_Pressed");
            Sprite noNormal = LoadSlicedSprite("Yes_No_Btn", "No_Normal");
            Sprite noHover = LoadSlicedSprite("Yes_No_Btn", "No_Highlighted");
            Sprite noPressed = LoadSlicedSprite("Yes_No_Btn", "No_Pressed");

            if (AnyMissing(background, windowBack, cabinetFront, leverRod, leverBase, infoBarArt, popupArt,
                           arrowRight, arrowLeft, yesNormal, noNormal))
            {
                return; // errors already logged
            }

            List<SymbolData> symbols = LoadSymbols();
            if (symbols.Count < 4)
            {
                Debug.LogError("Slot Game: symbol assets missing. Run 'Slot Game/2. Create Symbol Data Assets'.");
                return;
            }

            // 3) Measure the reel windows straight from the artwork pixels (no guessing).
            Rect[] windowPixels = MeasureWindowRects(LoadTextureFromDisk("slot-machine5")) ?? FallbackWindows;
            if (windowPixels.Length != 3)
            {
                Debug.LogWarning("Slot Game: expected 3 reel windows, found " + windowPixels.Length + ". Using fallback rects.");
                windowPixels = FallbackWindows;
            }

            Vector2 machineSize = cabinetFront.rect.size; // 816 x 624, one shared canvas for every machine part
            Rect leverBounds = MeasureOpaqueBounds(LoadTextureFromDisk("slot-machine2"));

            // 4) Build the scene.
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject canvasGo = CreateCanvas();
            CreateEventSystem();
            BuildBackground(canvasGo.transform, background);

            RectTransform machine = BuildMachine(canvasGo.transform, cabinetFront, windowBack, leverRod, leverBase,
                                                 windowPixels, machineSize, leverBounds, symbols);

            BuildBetPanel(canvasGo.transform, arrowLeft, arrowLeftHover, arrowLeftPressed, arrowLeftDisabled,
                          arrowRight, arrowRightHover, arrowRightPressed, arrowRightDisabled);
            BuildSpinPanel(canvasGo.transform, arrowRight, arrowRightHover, arrowRightPressed, arrowRightDisabled);

            GameObject popup = BuildPopup(canvasGo.transform, popupArt, yesNormal, yesHover, yesPressed,
                                          noNormal, noHover, noPressed);

            Text balanceText;
            Text betText;
            Text winText;
            Text messageText;
            BuildInfoBar(canvasGo.transform, infoBarArt, out balanceText, out betText, out winText,
                         out messageText);

            Button spinButton = FindButton(canvasGo.transform, "SpinButton");
            Button betUpButton = FindButton(canvasGo.transform, "BetUpButton");
            Button betDownButton = FindButton(canvasGo.transform, "BetDownButton");
            Button leverButton = FindButton(machine, "LeverHitArea");
            Button yesButton = FindButton(popup.transform, "YesButton");
            Button noButton = FindButton(popup.transform, "NoButton");

            BuildGameManager(machine, symbols, new[] { balanceText, betText, winText, messageText }, popup,
                             new[] { spinButton, betUpButton, betDownButton, leverButton, yesButton, noButton });

            // 5) Save and register for the WebGL build.
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = null;

            Debug.Log("Slot Game: scene built and saved to " + ScenePath +
                      " (windows measured at " + FormatRects(windowPixels) + ").");
        }

        // ---------------------------------------------------------------------------------------
        // Scene objects
        // ---------------------------------------------------------------------------------------

        private static GameObject CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(DesignWidth, DesignHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static void CreateEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static void BuildBackground(Transform parent, Sprite sprite)
        {
            Image image = CreateImage("Background", parent, sprite);
            Stretch(image.rectTransform);
        }

        private static RectTransform BuildMachine(Transform parent, Sprite cabinetFront, Sprite windowBack,
                                                   Sprite leverRod, Sprite leverBase, Rect[] windowPixels,
                                                   Vector2 machineSize, Rect leverBounds, List<SymbolData> symbols)
        {
            GameObject machine = CreateUiObject("Machine", parent);
            RectTransform machineRect = machine.GetComponent<RectTransform>();
            machineRect.anchorMin = machineRect.anchorMax = new Vector2(0.5f, 0.5f);
            machineRect.pivot = new Vector2(0.5f, 0.5f);
            machineRect.sizeDelta = machineSize;
            machineRect.anchoredPosition = new Vector2(0f, MachineYOffset);

            // White reel-window backgrounds (slot-machine5 is exactly the three windows).
            Stretch(CreateImage("WindowBackground", machine.transform, windowBack).rectTransform);

            // Reels, each clipped to its measured window rectangle.
            for (int i = 0; i < windowPixels.Length; i++)
            {
                BuildReel(machine.transform, i, windowPixels[i], machineSize, symbols);
            }

            // Pay line: sits behind the cabinet front, so it only shows inside the windows.
            BuildPayLine(machine.transform, windowPixels, machineSize);

            // Cabinet front (slot-machine4) has transparent windows, so the symbols show through.
            Stretch(CreateImage("CabinetFront", machine.transform, cabinetFront).rectTransform);

            // Lever: visual only, but clickable thanks to a Button on the rod image.
            Image rodImage = CreateImage("LeverHandle", machine.transform, leverRod, raycastTarget: true);
            Stretch(rodImage.rectTransform);

            RectTransform rodRect = rodImage.rectTransform;
            if (leverBounds.width > 1f)
            {
                // Pivot on the base of the rod so the handle swings around it.
                rodRect.pivot = new Vector2(
                    (leverBounds.x + leverBounds.width * 0.5f) / machineSize.x,
                    (machineSize.y - (leverBounds.y + leverBounds.height)) / machineSize.y);
            }
            else
            {
                rodRect.pivot = new Vector2(0.881f, 0.093f); // measured fallback
            }

            LeverAnimator lever = rodImage.gameObject.AddComponent<LeverAnimator>();
            SetReference(lever, "leverHandle", rodRect);

            // Click target: a tight, invisible rect over the visible rod. The rod image itself
            // spans the whole cabinet, so making it the hit area would make every click a spin.
            Image hitArea = CreateImage("LeverHitArea", machine.transform, null, raycastTarget: true);
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            if (leverBounds.width > 1f)
            {
                Place(hitArea.rectTransform, SpritePixelToLocal(leverBounds, machineSize),
                      new Vector2(leverBounds.width, leverBounds.height));
            }
            else
            {
                Place(hitArea.rectTransform, new Vector2(311f, -119f), new Vector2(92f, 270f));
            }

            Button leverButton = hitArea.gameObject.AddComponent<Button>();
            leverButton.targetGraphic = hitArea;
            leverButton.transition = Selectable.Transition.ColorTint;

            Stretch(CreateImage("LeverBase", machine.transform, leverBase).rectTransform);

            return machineRect;
        }

        private static void BuildReel(Transform machine, int index, Rect windowPixels, Vector2 machineSize,
                                      List<SymbolData> symbols)
        {
            Vector2 centre = SpritePixelToLocal(windowPixels, machineSize);

            GameObject reelGo = CreateUiObject("Reel" + (index + 1), machine);
            RectTransform reelRect = reelGo.GetComponent<RectTransform>();
            reelRect.anchorMin = reelRect.anchorMax = new Vector2(0.5f, 0.5f);
            reelRect.pivot = new Vector2(0.5f, 0.5f);
            reelRect.sizeDelta = new Vector2(windowPixels.width, windowPixels.height);
            reelRect.anchoredPosition = centre;

            GameObject windowGo = CreateUiObject("Window", reelGo.transform);
            Stretch(windowGo.GetComponent<RectTransform>());
            windowGo.AddComponent<RectMask2D>();

            Reel reel = reelGo.AddComponent<Reel>();
            SetReference(reel, "symbolContainer", windowGo.GetComponent<RectTransform>());
            SetFloat(reel, "symbolSize", SymbolSize);
            SetFloat(reel, "windowHeight", windowPixels.height);
            SetReferenceList(reel, "strip", BuildStrip(index, symbols));
        }

        private static void BuildPayLine(Transform machine, Rect[] windowPixels, Vector2 machineSize)
        {
            float left = float.MaxValue;
            float right = float.MinValue;
            float centerY = 0f;

            foreach (Rect window in windowPixels)
            {
                Vector2 centre = SpritePixelToLocal(window, machineSize);
                left = Mathf.Min(left, centre.x - window.width * 0.5f);
                right = Mathf.Max(right, centre.x + window.width * 0.5f);
                centerY = centre.y;
            }

            Image line = CreateImage("PayLine", machine, null);
            line.color = new Color(PayLineColor.r, PayLineColor.g, PayLineColor.b, 0.25f);

            RectTransform lineRect = line.rectTransform;
            lineRect.anchorMin = lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.sizeDelta = new Vector2(right - left + 12f, 8f);
            lineRect.anchoredPosition = new Vector2((left + right) * 0.5f, centerY);

            WinLineFlash flash = line.gameObject.AddComponent<WinLineFlash>();
            SetReference(flash, "lineImage", line);
        }

        private static void BuildBetPanel(Transform parent, Sprite left, Sprite leftHover, Sprite leftPressed,
                                          Sprite leftDisabled, Sprite right, Sprite rightHover, Sprite rightPressed,
                                          Sprite rightDisabled)
        {
            GameObject panel = CreateUiObject("BetControls", parent);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420f, 320f);
            rect.anchoredPosition = new Vector2(-SidePanelX, 60f);

            Text label = CreateText("BetLabel", panel.transform, "BET", 44, TextAnchor.MiddleCenter, MessageColor);
            Place(label.rectTransform, new Vector2(0f, 130f), new Vector2(360f, 70f));

            Button down = CreateButton("BetDownButton", panel.transform, left, leftHover, leftPressed, leftDisabled);
            Place(down.GetComponent<RectTransform>(), new Vector2(-80f, 10f), new Vector2(130f, 130f));

            Button up = CreateButton("BetUpButton", panel.transform, right, rightHover, rightPressed, rightDisabled);
            Place(up.GetComponent<RectTransform>(), new Vector2(80f, 10f), new Vector2(130f, 130f));

            Text less = CreateText("BetLessLabel", panel.transform, "less", 26, TextAnchor.MiddleCenter, HudTextColor);
            Place(less.rectTransform, new Vector2(-80f, -95f), new Vector2(160f, 40f));

            Text more = CreateText("BetMoreLabel", panel.transform, "more", 26, TextAnchor.MiddleCenter, HudTextColor);
            Place(more.rectTransform, new Vector2(80f, -95f), new Vector2(160f, 40f));
        }

        private static void BuildSpinPanel(Transform parent, Sprite play, Sprite playHover, Sprite playPressed,
                                           Sprite playDisabled)
        {
            GameObject panel = CreateUiObject("SpinControl", parent);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(360f, 380f);
            rect.anchoredPosition = new Vector2(SidePanelX, 60f);

            Button spin = CreateButton("SpinButton", panel.transform, play, playHover, playPressed, playDisabled);
            Place(spin.GetComponent<RectTransform>(), new Vector2(0f, 50f), new Vector2(240f, 240f));

            Text label = CreateText("SpinLabel", panel.transform, "SPIN", 48, TextAnchor.MiddleCenter, MessageColor);
            Place(label.rectTransform, new Vector2(0f, -120f), new Vector2(320f, 80f));
        }

        private static void BuildInfoBar(Transform parent, Sprite art, out Text balanceText, out Text betText,
                                         out Text winText, out Text messageText)
        {
            Image bar = CreateImage("InfoBar", parent, art);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.sizeDelta = new Vector2(InfoBarWidth, InfoBarHeight);
            barRect.anchoredPosition = new Vector2(0f, InfoBarY);

            balanceText = CreateText("BalanceText", bar.transform, "Balance: 1000", 34, TextAnchor.MiddleCenter, HudTextColor);
            Place(balanceText.rectTransform, new Vector2(-225f, 55f), new Vector2(300f, 60f));

            betText = CreateText("BetText", bar.transform, "Bet: 10", 34, TextAnchor.MiddleCenter, HudTextColor);
            Place(betText.rectTransform, new Vector2(225f, 55f), new Vector2(300f, 60f));

            winText = CreateText("WinText", bar.transform, "Win: 0", 40, TextAnchor.MiddleCenter, MessageColor);
            Place(winText.rectTransform, new Vector2(-225f, -35f), new Vector2(300f, 70f));

            messageText = CreateText("MessageText", bar.transform, "Press SPIN to play", 32, TextAnchor.MiddleCenter, HudTextColor);
            Place(messageText.rectTransform, new Vector2(150f, -35f), new Vector2(560f, 70f));
        }

        private static GameObject BuildPopup(Transform parent, Sprite popupArt, Sprite yes, Sprite yesHover,
                                             Sprite yesPressed, Sprite no, Sprite noHover, Sprite noPressed)
        {
            Image overlay = CreateImage("Popup", parent, null);
            overlay.color = new Color(0f, 0f, 0f, 0.45f);
            overlay.raycastTarget = true;
            Stretch(overlay.rectTransform);

            Image frame = CreateImage("PopupFrame", overlay.transform, popupArt);
            RectTransform frameRect = frame.rectTransform;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.sizeDelta = new Vector2(900f, 454f);
            frameRect.anchoredPosition = Vector2.zero;

            Text message = CreateText("PopupText", frame.transform, "Out of coins!\nPlay again?", 42,
                                      TextAnchor.MiddleCenter, HudTextColor);
            Place(message.rectTransform, new Vector2(0f, 95f), new Vector2(760f, 180f));
            message.horizontalOverflow = HorizontalWrapMode.Wrap;

            Button yesButton = CreateButton("YesButton", frame.transform, yes, yesHover, yesPressed, null);
            Place(yesButton.GetComponent<RectTransform>(), new Vector2(-170f, -110f), new Vector2(280f, 130f));

            Button noButton = CreateButton("NoButton", frame.transform, no, noHover, noPressed, null);
            Place(noButton.GetComponent<RectTransform>(), new Vector2(170f, -110f), new Vector2(280f, 130f));

            overlay.gameObject.SetActive(false); // UIManager.ShowPopup() turns it on
            return overlay.gameObject;
        }

        private static void BuildGameManager(RectTransform machine, List<SymbolData> symbols, Text[] walletTexts,
                                             GameObject popupPanel, Button[] buttons)
        {
            GameObject gameManager = new GameObject("GameManager");
            WalletManager wallet = gameManager.AddComponent<WalletManager>();
            AudioManager audio = gameManager.AddComponent<AudioManager>();
            UIManager ui = gameManager.AddComponent<UIManager>();
            SlotMachineController controller = gameManager.AddComponent<SlotMachineController>();

            // UIManager: display only.
            SetReference(ui, "wallet", wallet);
            SetReference(ui, "balanceText", walletTexts[0]);
            SetReference(ui, "betText", walletTexts[1]);
            SetReference(ui, "winText", walletTexts[2]);
            SetReference(ui, "messageText", walletTexts[3]);
            SetReference(ui, "spinButton", buttons[0]);
            SetReference(ui, "betUpButton", buttons[1]);
            SetReference(ui, "betDownButton", buttons[2]);
            SetReference(ui, "popupPanel", popupPanel);
            SetReference(ui, "popupText", FindText(popupPanel.transform, "PopupText"));

            // SlotMachineController: flow only.
            Reel[] reels = FindReels(machine);
            SetReferenceArray(controller, "reels", reels);
            SetReference(controller, "wallet", wallet);
            SetReference(controller, "ui", ui);
            SetReference(controller, "audioManager", audio);
            SetReferenceList(controller, "symbols", symbols);

            LeverAnimator lever = FindComponent<LeverAnimator>(machine, "LeverHandle");
            SetReference(controller, "lever", lever);

            WinLineFlash winLine = FindComponent<WinLineFlash>(machine, "PayLine");
            SetReference(controller, "winLine", winLine);

            // Bonus: three BARs grant free spins (see WinEvaluator).
            SetReference(controller, "freeSpinSymbol", symbols.Find(symbol => symbol.DisplayName == "Bar"));
            SetInt(controller, "freeSpinsAwarded", 3);

            // Button wiring (persistent listeners, so it survives entering Play mode).
            AddClick(buttons[0], controller.OnSpinPressed);
            AddClick(buttons[1], controller.OnBetUpPressed);
            AddClick(buttons[2], controller.OnBetDownPressed);
            AddClick(buttons[3], controller.OnSpinPressed);   // the lever
            AddClick(buttons[4], controller.OnRestartPressed); // popup: yes, play again
            AddClick(buttons[5], ui.HidePopup);                // popup: no, dismiss
        }

        // ---------------------------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------------------------

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, bool raycastTarget = false)
        {
            GameObject go = CreateUiObject(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Button CreateButton(string name, Transform parent, Sprite normal, Sprite highlighted,
                                           Sprite pressed, Sprite disabled)
        {
            Image image = CreateImage(name, parent, normal, raycastTarget: true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            if (highlighted != null && pressed != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = highlighted,
                    pressedSprite = pressed,
                    disabledSprite = disabled != null ? disabled : pressed
                };
            }

            return button;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize,
                                       TextAnchor alignment, Color color)
        {
            GameObject go = CreateUiObject(name, parent);
            Text text = go.AddComponent<Text>();
            text.font = GetUiFont();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Font GetUiFont()
        {
            if (uiFont == null)
            {
                // Arial.ttf was removed from Unity; LegacyRuntime.ttf is the built-in UI font.
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return uiFont;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void AddClick(Button button, UnityAction action)
        {
            if (button == null)
            {
                Debug.LogError("Slot Game: cannot wire a click on a missing button.");
                return;
            }

            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        }

        /// <summary>Converts a top-left-origin sprite pixel rect into Machine-local coordinates.</summary>
        private static Vector2 SpritePixelToLocal(Rect pixelRect, Vector2 spriteSize)
        {
            return new Vector2(
                pixelRect.x + pixelRect.width * 0.5f - spriteSize.x * 0.5f,
                spriteSize.y * 0.5f - (pixelRect.y + pixelRect.height * 0.5f));
        }

        private static List<SymbolData> BuildStrip(int reelIndex, List<SymbolData> symbols)
        {
            var byName = new Dictionary<string, SymbolData>();
            foreach (SymbolData symbol in symbols)
            {
                byName[symbol.DisplayName] = symbol;
            }

            string[] order = StripOrders[reelIndex];
            var strip = new List<SymbolData>(order.Length);
            foreach (string name in order)
            {
                if (!byName.TryGetValue(name, out SymbolData symbol))
                {
                    Debug.LogError("Slot Game: symbol '" + name + "' not found for strip " + reelIndex + ".");
                    continue;
                }

                strip.Add(symbol);
            }

            return strip;
        }

        private static List<SymbolData> LoadSymbols()
        {
            string[] names = { "Seven", "Bell", "Cherry", "Bar" };
            var symbols = new List<SymbolData>(names.Length);
            foreach (string name in names)
            {
                SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>("Assets/ScriptableObjects/" + name + ".asset");
                if (asset != null)
                {
                    symbols.Add(asset);
                }
                else
                {
                    Debug.LogError("Slot Game: missing asset Assets/ScriptableObjects/" + name + ".asset");
                }
            }

            return symbols;
        }

        private static Sprite LoadSprite(string fileName)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + fileName + ".png");
            if (sprite == null)
            {
                Debug.LogError("Slot Game: sprite not found: " + SpriteFolder + fileName + ".png");
            }

            return sprite;
        }

        private static Sprite LoadSlicedSprite(string fileName, string spriteName)
        {
            string path = SpriteFolder + fileName + ".png";
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite && sprite.name == spriteName)
                {
                    return sprite;
                }
            }

            Debug.LogError("Slot Game: sliced sprite '" + spriteName + "' not found in " + path +
                           ". Run 'Slot Game/Sprites/Configure and Slice Now'.");
            return null;
        }

        private static bool AnyMissing(params Sprite[] sprites)
        {
            bool missing = false;
            foreach (Sprite sprite in sprites)
            {
                missing |= sprite == null;
            }

            return missing;
        }

        private static Texture2D LoadTextureFromDisk(string fileName)
        {
            string path = Path.Combine(Application.dataPath, "Sprites", fileName + ".png");
            if (!File.Exists(path))
            {
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Object.DestroyImmediate(texture);
                return null;
            }

            return texture;
        }

        /// <summary>
        /// Finds the opaque column runs of a sheet that contains only three window shapes,
        /// and returns them as top-left-origin rects (sprite pixel space).
        /// </summary>
        private static Rect[] MeasureWindowRects(Texture2D texture)
        {
            if (texture == null)
            {
                return null;
            }

            int width = texture.width;
            int height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            var opaqueColumns = new bool[width];
            int minRow = height;
            int maxRow = -1;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a <= 8)
                    {
                        continue;
                    }

                    opaqueColumns[x] = true;
                    if (y < minRow) minRow = y;
                    if (y > maxRow) maxRow = y;
                }
            }

            Object.DestroyImmediate(texture);

            if (maxRow < 0)
            {
                return null;
            }

            var rects = new List<Rect>(3);
            int runStart = -1;
            int topY = height - 1 - maxRow; // pixels[] starts at the bottom, sprite rects at the top

            for (int x = 0; x <= width; x++)
            {
                bool opaque = x < width && opaqueColumns[x];
                if (opaque && runStart < 0)
                {
                    runStart = x;
                }
                else if (!opaque && runStart >= 0)
                {
                    rects.Add(new Rect(runStart, topY, x - runStart, maxRow - minRow + 1));
                    runStart = -1;
                }
            }

            return rects.ToArray();
        }

        /// <summary>Tight opaque bounding box of a sheet that contains a single object (the lever rod).</summary>
        private static Rect MeasureOpaqueBounds(Texture2D texture)
        {
            if (texture == null)
            {
                return Rect.zero;
            }

            int width = texture.width;
            int height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            int minX = width, maxX = -1, minY = height, maxY = -1;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a <= 8)
                    {
                        continue;
                    }

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            Object.DestroyImmediate(texture);
            if (maxX < 0)
            {
                return Rect.zero;
            }

            return new Rect(minX, height - 1 - maxY, maxX - minX + 1, maxY - minY + 1);
        }

        private static string FormatRects(Rect[] rects)
        {
            var parts = new string[rects.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                parts[i] = rects[i].ToString("F0");
            }

            return string.Join(", ", parts);
        }

        private static Button FindButton(Transform root, string objectName)
        {
            Transform child = FindChild(root, objectName);
            return child != null ? child.GetComponent<Button>() : null;
        }

        private static Text FindText(Transform root, string objectName)
        {
            Transform child = FindChild(root, objectName);
            return child != null ? child.GetComponent<Text>() : null;
        }

        private static T FindComponent<T>(Transform root, string objectName) where T : Component
        {
            Transform child = FindChild(root, objectName);
            return child != null ? child.GetComponent<T>() : null;
        }

        private static Transform FindChild(Transform root, string objectName)
        {
            if (root == null)
            {
                return null;
            }

            Transform found = FindChildRecursive(root, objectName);
            if (found == null)
            {
                Debug.LogError("Slot Game: object '" + objectName + "' not found under '" + root.name + "'.");
            }

            return found;
        }

        /// <summary>Depth-first search, because buttons live one or two levels deeper than their panel.</summary>
        private static Transform FindChildRecursive(Transform root, string objectName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == objectName)
                {
                    return child;
                }

                Transform nested = FindChildRecursive(child, objectName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static Reel[] FindReels(RectTransform machine)
        {
            var reels = new List<Reel>(3);
            for (int i = 1; i <= 3; i++)
            {
                Transform child = FindChild(machine, "Reel" + i);
                if (child != null && child.TryGetComponent(out Reel reel))
                {
                    reels.Add(reel);
                }
            }

            return reels.ToArray();
        }

        // ---------------------------------------------------------------------------------------
        // Serialized field access (the game code keeps its fields private on purpose)
        // ---------------------------------------------------------------------------------------

        private static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("Slot Game: field '" + fieldName + "' not found on " + target.GetType().Name + ".");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string fieldName, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("Slot Game: field '" + fieldName + "' not found on " + target.GetType().Name + ".");
                return;
            }

            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string fieldName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("Slot Game: field '" + fieldName + "' not found on " + target.GetType().Name + ".");
                return;
            }

            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReferenceArray(Object target, string fieldName, Object[] values)
        {
            SerializedProperty property = GetProperty(target, fieldName);
            if (property == null)
            {
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            new SerializedObject(target).ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReferenceList(Object target, string fieldName, List<SymbolData> values)
        {
            SerializedProperty property = GetProperty(target, fieldName);
            if (property == null)
            {
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            new SerializedObject(target).ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty GetProperty(Object target, string fieldName)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("Slot Game: field '" + fieldName + "' not found on " + target.GetType().Name + ".");
            }

            return property;
        }
    }
}
