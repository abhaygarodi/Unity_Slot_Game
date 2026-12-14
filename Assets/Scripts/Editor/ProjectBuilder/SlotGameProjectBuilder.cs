using System.Collections.Generic;
using System.Linq;
using SlotGame.Audio;
using SlotGame.Data;
using SlotGame.Gameplay;
using SlotGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Generates the whole playable project content from code: animations, data assets,
    /// prefabs and the SlotMachine scene, with every reference wired up.
    /// </summary>
    /// <remarks>
    /// Why a builder: the layout is derived from measurements of the provided art (reel window
    /// positions, lever bounds, cabinet display panel), so generating it keeps everything
    /// pixel-aligned and reproducible. The generated assets are committed as normal Unity
    /// assets and can be edited by hand afterwards. Re-running the builder updates assets in
    /// place, so GUIDs stay stable.
    ///
    /// Command line:
    /// <code>Unity -batchmode -quit -projectPath . -executeMethod SlotGame.EditorTools.SlotGameProjectBuilder.BuildAll</code>
    /// </remarks>
    public static class SlotGameProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // Cabinet art is 816x624 px; it is drawn at 1.5x, anchored to the bottom of the screen
        // (the art is cut off at the bottom, as if the machine continues below the screen).
        private static readonly Vector2 MachineArtSize = new Vector2(816f, 624f);
        private const float MachineScale = 1.5f;
        private const float MachineOffsetX = -64f; // centres cabinet + lever as a whole

        // Measured from the alpha channel of the cabinet art, relative to the art's centre (+y up).
        private static readonly float[] ReelCentresX = { -125.5f, 4.5f, 134.5f };
        private const float ReelCentreY = -38.5f;
        private static readonly Vector2 PaylineCentre = new Vector2(4.5f, ReelCentreY);
        private const float PaylineWidth = 372f;
        private static readonly Vector2 LeverHandleCentre = new Vector2(311f, -148f);
        private static readonly Vector2 LeverHandleSize = new Vector2(96f, 330f);
        private static readonly Vector2 MessageDisplayCentre = new Vector2(8f, -291.5f);
        private static readonly Vector2 MessageDisplaySize = new Vector2(400f, 41f);

        private static readonly Color MeterInk = Color.white;

        [MenuItem("Tools/Slot Game/2. Build Scene, Prefabs and Animations", priority = 1)]
        public static void BuildAll()
        {
            if (!TextMeshProSetup.IsImported)
            {
                throw new System.InvalidOperationException(
                    "Import TextMesh Pro essentials first: Tools > Slot Game > 1. Import TextMesh Pro Essentials.");
            }

            foreach (string folder in new[] { "Assets/Animations", PrefabAssets.MachineFolder, PrefabAssets.UiFolder, "Assets/Data", "Assets/Scenes" })
            {
                AssetFolders.Ensure(folder);
            }

            // Make sure SpriteImportRules has been applied to every texture.
            AssetDatabase.ImportAsset("Assets/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Sprites", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            // Open the new scene before creating any asset: switching scenes in Single mode
            // unloads assets nothing references yet, which would turn a just-created
            // ScriptableObject reference into null before it is wired into the scene.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameArt art = GameArt.Load();
            AnimationAssets animations = AnimationAssets.Create(art);
            DataAssets.Create(art);
            AssetDatabase.SaveAssets();
            SlotMachineConfig config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(DataAssets.ConfigPath);

            PrefabAssets prefabs = PrefabAssets.Create(art, animations);
            BuildScene(art, animations, config, prefabs);
            ReportUnassignedReferences(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[SlotGameProjectBuilder] Scene, prefabs, animations and data generated.");
        }

        /// <summary>
        /// Logs a warning for every empty object reference on the game's own components, so a
        /// wiring mistake shows up in the build log instead of as a NullReferenceException in play.
        /// </summary>
        private static void ReportUnassignedReferences(Scene scene)
        {
            int missing = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string ns = component.GetType().Namespace;
                    if (ns == null || !ns.StartsWith("SlotGame"))
                    {
                        continue;
                    }

                    SerializedProperty property = new SerializedObject(component).GetIterator();
                    while (property.NextVisible(true))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference &&
                            property.objectReferenceValue == null &&
                            property.name != "m_Script")
                        {
                            missing++;
                            Debug.LogWarning($"[SlotGameProjectBuilder] Unassigned reference: " +
                                             $"{component.GetType().Name}.{property.propertyPath} on '{component.name}'.");
                        }
                    }
                }
            }

            if (missing == 0)
            {
                Debug.Log("[SlotGameProjectBuilder] All serialized references are assigned.");
            }
        }

        // ----------------------------------------------------------------- scene

        private static void BuildScene(GameArt art, AnimationAssets animations, SlotMachineConfig config, PrefabAssets prefabs)
        {
            CreateCamera();
            CreateEventSystem();

            Canvas canvas = CreateCanvas();
            var hud = canvas.gameObject.AddComponent<HudView>();
            var hudFields = new Dictionary<string, Object>();

            CreateBackground(canvas.transform, art);
            CreateJackpotSign(canvas.transform, art, hudFields);
            MachineParts machine = CreateMachine(canvas.transform, art, animations, prefabs, hudFields);
            CreateMeterPanel(canvas.transform, art, hudFields);
            CreateControlPanel(canvas.transform, art, animations, prefabs, hudFields);
            CreateResetButton(canvas.transform, art, hudFields);

            PaytablePopup paytable = Instantiate(prefabs.PaytablePopup, canvas.transform);
            WinPopup winPopup = Instantiate(prefabs.WinPopup, canvas.transform);
            ConfirmPopup confirm = Instantiate(prefabs.ConfirmPopup, canvas.transform);

            SerializedFields.Edit(hud, so =>
            {
                foreach (KeyValuePair<string, Object> field in hudFields)
                {
                    SerializedFields.SetReference(so, field.Key, field.Value);
                }
            });

            CreateGameController(art, config, machine, hud, winPopup, confirm, paytable);
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.02f, 0.1f);
            camera.orthographic = true;
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateCanvas()
        {
            var canvasObject = new GameObject("GameCanvas", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateBackground(Transform canvas, GameArt art)
        {
            Image background = UiFactory.CreateImage("Background", canvas, art.Background, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(background.rectTransform);
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = ReferenceResolution.x / ReferenceResolution.y;
        }

        /// <summary>Progressive jackpot meter above the cabinet's arch.</summary>
        private static void CreateJackpotSign(Transform canvas, GameArt art, IDictionary<string, Object> hudFields)
        {
            float archCentreX = MachineOffsetX + (412.5f - MachineArtSize.x * 0.5f) * MachineScale;
            Image sign = UiFactory.CreateSlicedImage("JackpotSign", canvas, art.DisplayBox, Vector2.zero, new Vector2(400f, 136f), 0.8f);
            UiFactory.Anchor(sign.rectTransform, new Vector2(0.5f, 1f), new Vector2(archCentreX, -74f));

            TextStyles text = art.Text;
            UiFactory.CreateText("Label", sign.transform, text, "PROGRESSIVE JACKPOT", 24f, UiFactory.Gold, new Vector2(0f, 36f), new Vector2(340f, 32f));
            TextMeshProUGUI value = UiFactory.CreateText("Value", sign.transform, text, "1,000", 60f, MeterInk, new Vector2(0f, -14f), new Vector2(340f, 72f), text.Title);
            hudFields["jackpotCounter"] = value.gameObject.AddComponent<CounterText>();
        }

        private sealed class MachineParts
        {
            public ReelView[] Reels;
            public LeverView Lever;
        }

        private static MachineParts CreateMachine(Transform canvas, GameArt art, AnimationAssets animations, PrefabAssets prefabs, IDictionary<string, Object> hudFields)
        {
            RectTransform machine = UiFactory.CreateRect("Machine", canvas, Vector2.zero, MachineArtSize);
            machine.anchorMin = machine.anchorMax = machine.pivot = new Vector2(0.5f, 0f);
            machine.anchoredPosition = new Vector2(MachineOffsetX, 0f);
            machine.localScale = new Vector3(MachineScale, MachineScale, 1f);

            // Back to front: reel window backdrop, reels, payline, cabinet frame, lever.
            UiFactory.CreateImage("ReelWindows", machine, art.ReelWindows, Vector2.zero, MachineArtSize);

            RectTransform reelsRoot = UiFactory.CreateStretched("Reels", machine);
            // A nested canvas means the per-frame reel motion only rebuilds this small canvas,
            // not the whole HUD.
            reelsRoot.gameObject.AddComponent<Canvas>();

            var reels = new ReelView[ReelCentresX.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i] = Instantiate(prefabs.Reel, reelsRoot);
                reels[i].name = $"Reel_{i + 1}";
                ((RectTransform)reels[i].transform).anchoredPosition = new Vector2(ReelCentresX[i], ReelCentreY);
            }

            UiFactory.CreateBlock("Payline", machine, new Color(1f, 0.28f, 0.22f, 0.55f), PaylineCentre, new Vector2(PaylineWidth, 3f));
            UiFactory.CreateImage("Cabinet", machine, art.Cabinet, Vector2.zero, MachineArtSize);

            // Small arrows either side of the windows marking the payline.
            UiFactory.CreateImage("PaylineMarkerLeft", machine, art.ArrowRightButton.Normal, new Vector2(-193f, ReelCentreY), new Vector2(22f, 22f)).preserveAspect = true;
            UiFactory.CreateImage("PaylineMarkerRight", machine, art.ArrowLeftButton.Normal, new Vector2(203f, ReelCentreY), new Vector2(22f, 22f)).preserveAspect = true;

            LeverView lever = CreateLever(machine, art, animations);
            CreateMessageDisplay(machine, art, hudFields);

            return new MachineParts { Reels = reels, Lever = lever };
        }

        private static LeverView CreateLever(Transform machine, GameArt art, AnimationAssets animations)
        {
            // The lever frames are full-size overlays aligned with the cabinet art.
            Image leverImage = UiFactory.CreateImage("Lever", machine, art.LeverUp, Vector2.zero, MachineArtSize);
            var animator = leverImage.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animations.Lever;

            Image handleArea = UiFactory.CreateBlock("Handle", leverImage.transform, new Color(1f, 1f, 1f, 0f), LeverHandleCentre, LeverHandleSize, raycastTarget: true);
            var handle = handleArea.gameObject.AddComponent<Button>();
            handle.transition = Selectable.Transition.None;
            handle.navigation = new Navigation { mode = Navigation.Mode.None };

            var lever = leverImage.gameObject.AddComponent<LeverView>();
            SerializedFields.Edit(lever, so =>
            {
                SerializedFields.SetReference(so, "animator", animator);
                SerializedFields.SetReference(so, "handle", handle);
            });
            return lever;
        }

        /// <summary>LED-style message strip in the cabinet's lower panel.</summary>
        private static void CreateMessageDisplay(Transform machine, GameArt art, IDictionary<string, Object> hudFields)
        {
            Image display = UiFactory.CreateBlock("MessageDisplay", machine, new Color(0.05f, 0.02f, 0.13f, 0.94f), MessageDisplayCentre, MessageDisplaySize);
            TextMeshProUGUI message = UiFactory.CreateText("Message", display.transform, art.Text, "PULL THE LEVER OR PRESS SPACE", 24f, UiFactory.Gold, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(message.rectTransform);
            message.rectTransform.offsetMin = new Vector2(10f, 2f);
            message.rectTransform.offsetMax = new Vector2(-10f, -2f);
            hudFields["messageText"] = message;
        }

        /// <summary>Left panel: credits, bet selector, last win and free spins.</summary>
        private static void CreateMeterPanel(Transform canvas, GameArt art, IDictionary<string, Object> hudFields)
        {
            Image panel = UiFactory.CreateSlicedImage("MeterPanel", canvas, art.Panel, Vector2.zero, new Vector2(420f, 660f), 0.9f);
            UiFactory.Anchor(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(250f, 10f));
            Transform root = panel.transform;
            TextStyles text = art.Text;

            UiFactory.CreateText("CreditsLabel", root, text, "CREDITS", 34f, UiFactory.Gold, new Vector2(0f, 255f), new Vector2(360f, 44f));
            hudFields["creditsCounter"] = CreateMeter("Credits", root, art, new Vector2(0f, 192f), new Vector2(350f, 88f), MeterInk).gameObject.AddComponent<CounterText>();

            UiFactory.CreateText("BetLabel", root, text, "BET", 34f, UiFactory.Gold, new Vector2(0f, 112f), new Vector2(360f, 44f));
            hudFields["betDecreaseButton"] = UiFactory.CreateSpriteSwapButton("BetDecrease", root, art.ArrowLeftButton, new Vector2(-138f, 50f), new Vector2(76f, 78f));
            hudFields["betText"] = CreateMeter("Bet", root, art, new Vector2(0f, 50f), new Vector2(180f, 88f), MeterInk);
            hudFields["betIncreaseButton"] = UiFactory.CreateSpriteSwapButton("BetIncrease", root, art.ArrowRightButton, new Vector2(138f, 50f), new Vector2(76f, 78f));

            UiFactory.CreateText("WinLabel", root, text, "WIN", 34f, UiFactory.Gold, new Vector2(0f, -32f), new Vector2(360f, 44f));
            hudFields["winCounter"] = CreateMeter("Win", root, art, new Vector2(0f, -95f), new Vector2(350f, 88f), UiFactory.MeterGreen).gameObject.AddComponent<CounterText>();

            Image badge = UiFactory.CreateBlock("FreeSpinsBadge", root, new Color(0.1f, 0.45f, 0.18f, 0.92f), new Vector2(0f, -212f), new Vector2(350f, 70f));
            TextMeshProUGUI badgeText = UiFactory.CreateText("Text", badge.transform, text, "5 FREE SPINS LEFT", 32f, Color.white, Vector2.zero, new Vector2(330f, 60f));
            badge.gameObject.SetActive(false);
            hudFields["freeSpinsBadge"] = badge.gameObject;
            hudFields["freeSpinsText"] = badgeText;
        }

        /// <summary>Display box with a large value text inside; returns the text.</summary>
        private static TextMeshProUGUI CreateMeter(string name, Transform parent, GameArt art, Vector2 position, Vector2 size, Color ink)
        {
            Image box = UiFactory.CreateSlicedImage(name + "Box", parent, art.DisplayBox, position, size, 0.55f);
            TextMeshProUGUI value = UiFactory.CreateText(name + "Value", box.transform, art.Text, "0", 54f, ink, Vector2.zero, Vector2.zero, art.Text.Title);
            UiFactory.Stretch(value.rectTransform);
            value.rectTransform.offsetMin = new Vector2(16f, 6f);
            value.rectTransform.offsetMax = new Vector2(-16f, -6f);
            return value;
        }

        /// <summary>Right panel: SPIN, PAYTABLE and SOUND buttons plus a controls cheat sheet.</summary>
        private static void CreateControlPanel(Transform canvas, GameArt art, AnimationAssets animations, PrefabAssets prefabs, IDictionary<string, Object> hudFields)
        {
            Image panel = UiFactory.CreateSlicedImage("ControlPanel", canvas, art.Panel, Vector2.zero, new Vector2(420f, 660f), 0.9f);
            UiFactory.Anchor(panel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-250f, 10f));
            Transform root = panel.transform;

            Button spin = CreateTextButton(prefabs, root, "SpinButton", "SPIN", 76f, new Vector2(0f, 190f), new Vector2(350f, 150f));
            var spinAnimator = spin.gameObject.AddComponent<Animator>();
            spinAnimator.runtimeAnimatorController = animations.SpinButton;
            hudFields["spinButton"] = spin;
            hudFields["spinButtonLabel"] = spin.GetComponentInChildren<TextMeshProUGUI>();
            hudFields["spinButtonAnimator"] = spinAnimator;

            hudFields["paytableButton"] = CreateTextButton(prefabs, root, "PaytableButton", "PAYTABLE", 40f, new Vector2(0f, 30f), new Vector2(320f, 96f));

            Button sound = CreateTextButton(prefabs, root, "SoundButton", "SOUND: ON", 40f, new Vector2(0f, -85f), new Vector2(320f, 96f));
            hudFields["soundButton"] = sound;
            hudFields["soundButtonLabel"] = sound.GetComponentInChildren<TextMeshProUGUI>();

            TextMeshProUGUI help = UiFactory.CreateText("Controls", root, art.Text,
                "SPACE  spin / stop\nLEFT / RIGHT  change bet\nP  paytable    M  mute\n1-4  test mode outcomes",
                24f, new Color(0.9f, 0.88f, 1f, 0.85f), new Vector2(0f, -228f), new Vector2(370f, 140f));
            help.fontStyle = FontStyles.Normal;
            help.lineSpacing = 8f;
        }

        private static Button CreateTextButton(PrefabAssets prefabs, Transform parent, string name, string label, float fontSize, Vector2 position, Vector2 size)
        {
            Button button = Instantiate(prefabs.TextButton, parent);
            button.name = name;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.text = label;
            text.fontSizeMax = fontSize;
            text.fontSize = fontSize;
            return button;
        }

        private static void CreateResetButton(Transform canvas, GameArt art, IDictionary<string, Object> hudFields)
        {
            Button reset = UiFactory.CreateSpriteSwapButton("ResetButton", canvas, art.CloseButton, Vector2.zero, new Vector2(88f, 88f));
            UiFactory.Anchor((RectTransform)reset.transform, Vector2.one, new Vector2(-66f, -64f));
            TextMeshProUGUI caption = UiFactory.CreateText("ResetLabel", canvas, art.Text, "RESET", 22f, UiFactory.SoftWhite, Vector2.zero, new Vector2(120f, 30f));
            UiFactory.Anchor(caption.rectTransform, Vector2.one, new Vector2(-66f, -124f));
            hudFields["resetButton"] = reset;
        }

        private static void CreateGameController(
            GameArt art,
            SlotMachineConfig config,
            MachineParts machine,
            HudView hud,
            WinPopup winPopup,
            ConfirmPopup confirmPopup,
            PaytablePopup paytablePopup)
        {
            var controllerObject = new GameObject("SlotMachine");

            // Audio: one source for one-shots, two looping sources.
            AudioSource effects = controllerObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            AudioSource reelLoop = CreateLoopSource(controllerObject, art.ReelSpinLoop, 0.5f);
            AudioSource anticipation = CreateLoopSource(controllerObject, art.AnticipationLoop, 0.45f);

            var audio = controllerObject.AddComponent<SlotAudio>();
            SerializedFields.Edit(audio, so =>
            {
                SerializedFields.SetReference(so, "effectsSource", effects);
                SerializedFields.SetReference(so, "reelLoopSource", reelLoop);
                SerializedFields.SetReference(so, "anticipationSource", anticipation);

                SerializedProperty sounds = SerializedFields.Find(so, "sounds");
                KeyValuePair<SoundEffect, AudioClip>[] entries = art.SoundEffects.OrderBy(entry => entry.Key).ToArray();
                sounds.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    SerializedProperty element = sounds.GetArrayElementAtIndex(i);
                    SerializedFields.FindRelative(element, "effect").enumValueIndex = (int)entries[i].Key;
                    SerializedFields.FindRelative(element, "clip").objectReferenceValue = entries[i].Value;
                    SerializedFields.FindRelative(element, "volume").floatValue = entries[i].Key == SoundEffect.CoinTick ? 0.5f : 0.9f;
                }
            });

            var controller = controllerObject.AddComponent<SlotMachineController>();
            SerializedFields.Edit(controller, so =>
            {
                SerializedFields.SetReference(so, "config", config);
                SerializedFields.SetReferences(so, "reels", machine.Reels);
                SerializedFields.SetReference(so, "lever", machine.Lever);
                SerializedFields.SetReference(so, "hud", hud);
                SerializedFields.SetReference(so, "winPopup", winPopup);
                SerializedFields.SetReference(so, "confirmPopup", confirmPopup);
                SerializedFields.SetReference(so, "paytablePopup", paytablePopup);
                SerializedFields.SetReference(so, "slotAudio", audio);
            });

            var keyboard = controllerObject.AddComponent<KeyboardShortcuts>();
            SerializedFields.Edit(keyboard, so => SerializedFields.SetReference(so, "machine", controller));
        }

        private static AudioSource CreateLoopSource(GameObject owner, AudioClip clip, float volume)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.playOnAwake = false;
            return source;
        }

        /// <summary>Instantiates a prefab as a linked prefab instance (not a plain copy).</summary>
        private static T Instantiate<T>(T prefab, Transform parent) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            return instance.GetComponent<T>();
        }

        // ----------------------------------------------------------------- player settings

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "Jackpot Slots";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // Gzip + decompression fallback: the build runs from any static file host
            // (GitHub Pages, python -m http.server) without special Content-Encoding headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            EnsureLegacyInputEnabled();
        }

        /// <summary>
        /// The game reads the keyboard through UnityEngine.Input and the EventSystem uses the
        /// StandaloneInputModule, both of which need the legacy Input Manager. Some Unity 6
        /// defaults enable only the new Input System package, so the setting is pinned here.
        /// </summary>
        /// <remarks>
        /// "Active Input Handling" has no public scripting API; it is the serialized
        /// activeInputHandler field of PlayerSettings (0 = Input Manager, 1 = Input System
        /// package, 2 = both). It is read by the next script compilation and player build.
        /// </remarks>
        private static void EnsureLegacyInputEnabled()
        {
            const int InputManagerOnly = 0;
            const int InputSystemOnly = 1;

            Object playerSettings = AssetDatabase
                .LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")
                .FirstOrDefault(asset => asset is PlayerSettings);
            if (playerSettings == null)
            {
                Debug.LogWarning("[SlotGameProjectBuilder] PlayerSettings asset not found; " +
                                 "check that Active Input Handling includes the Input Manager.");
                return;
            }

            var serialized = new SerializedObject(playerSettings);
            SerializedProperty handler = serialized.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue == InputSystemOnly)
            {
                handler.intValue = InputManagerOnly;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[SlotGameProjectBuilder] Switched Active Input Handling to the Input Manager.");
            }
        }
    }
}
