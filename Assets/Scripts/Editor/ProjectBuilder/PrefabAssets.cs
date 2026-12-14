using SlotGame.Core;
using SlotGame.Gameplay;
using SlotGame.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds the reusable prefabs in Assets/Prefabs. Each prefab is assembled in the open
    /// scene, saved with <see cref="PrefabUtility.SaveAsPrefabAsset(GameObject, string)"/> (which
    /// keeps the GUID when overwriting) and the temporary object is destroyed.
    /// </summary>
    internal sealed class PrefabAssets
    {
        public const string MachineFolder = "Assets/Prefabs/Machine";
        public const string UiFolder = "Assets/Prefabs/UI";

        /// <summary>Reel window size and symbol spacing, measured from the cabinet art (source pixels).</summary>
        public static readonly Vector2 ReelWindowSize = new Vector2(108f, 210f);
        public const float SymbolCellHeight = 100f;
        public const float SymbolIconSize = 92f;
        public const int CellsPerReel = 5;

        private PrefabAssets()
        {
        }

        public SymbolView SymbolCell { get; private set; }

        public ReelView Reel { get; private set; }

        public Button TextButton { get; private set; }

        public PaytableRowView PaytableRow { get; private set; }

        public WinPopup WinPopup { get; private set; }

        public ConfirmPopup ConfirmPopup { get; private set; }

        public PaytablePopup PaytablePopup { get; private set; }

        public static PrefabAssets Create(GameArt art, AnimationAssets animations)
        {
            var prefabs = new PrefabAssets();
            prefabs.SymbolCell = CreateSymbolCell(art, animations);
            prefabs.Reel = CreateReel(art, prefabs.SymbolCell);
            prefabs.TextButton = CreateTextButton(art);
            prefabs.PaytableRow = CreatePaytableRow(art);
            prefabs.WinPopup = CreateWinPopup(art, animations);
            prefabs.ConfirmPopup = CreateConfirmPopup(art, animations);
            prefabs.PaytablePopup = CreatePaytablePopup(art, animations, prefabs.PaytableRow);
            return prefabs;
        }

        // ----------------------------------------------------------------- machine

        private static SymbolView CreateSymbolCell(GameArt art, AnimationAssets animations)
        {
            RectTransform root = UiFactory.CreateRect("SymbolCell", null, Vector2.zero, new Vector2(ReelWindowSize.x, SymbolCellHeight));

            Image glow = UiFactory.CreateImage("Glow", root, art.Glow, Vector2.zero, new Vector2(150f, 150f));
            glow.color = new Color(1f, 0.82f, 0.3f, 0f);

            Image icon = UiFactory.CreateImage("Icon", root, art.Symbols[ClassicMachineLayout.Cherry], Vector2.zero, new Vector2(SymbolIconSize, SymbolIconSize));
            icon.preserveAspect = true;

            var animator = root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animations.SymbolCell;

            var view = root.gameObject.AddComponent<SymbolView>();
            SerializedFields.Edit(view, so =>
            {
                SerializedFields.SetReference(so, "icon", icon);
                SerializedFields.SetReference(so, "animator", animator);
            });

            return Save<SymbolView>(root.gameObject, $"{MachineFolder}/SymbolCell.prefab");
        }

        private static ReelView CreateReel(GameArt art, SymbolView symbolCellPrefab)
        {
            RectTransform root = UiFactory.CreateRect("Reel", null, Vector2.zero, ReelWindowSize);
            root.gameObject.AddComponent<RectMask2D>();

            RectTransform strip = UiFactory.CreateStretched("Strip", root);
            var cells = new SymbolView[CellsPerReel];
            for (int i = 0; i < CellsPerReel; i++)
            {
                var cell = (GameObject)PrefabUtility.InstantiatePrefab(symbolCellPrefab.gameObject, strip);
                cell.name = $"Cell_{i}";
                ((RectTransform)cell.transform).anchoredPosition = new Vector2(0f, (CellsPerReel / 2 - i) * SymbolCellHeight);
                cells[i] = cell.GetComponent<SymbolView>();
            }

            // Dark gradient over the top and bottom of the window, so the flat reel reads as a drum.
            Image shade = UiFactory.CreateImage("Shade", root, art.ReelShade, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(shade.rectTransform);

            var reel = root.gameObject.AddComponent<ReelView>();
            SerializedFields.Edit(reel, so =>
            {
                SerializedFields.SetReferences(so, "cells", cells);
                SerializedFields.Find(so, "cellHeight").floatValue = SymbolCellHeight;
            });

            return Save<ReelView>(root.gameObject, $"{MachineFolder}/Reel.prefab");
        }

        // ----------------------------------------------------------------- UI building blocks

        /// <summary>Display-box button with a text label, used for SPIN, PAYTABLE and SOUND.</summary>
        private static Button CreateTextButton(GameArt art)
        {
            Image background = UiFactory.CreateSlicedImage("TextButton", null, art.DisplayBox, Vector2.zero, new Vector2(320f, 96f), 0.6f);
            background.raycastTarget = true;

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = new Color(0.88f, 0.88f, 0.92f),
                highlightedColor = Color.white,
                pressedColor = new Color(0.62f, 0.58f, 0.7f),
                selectedColor = new Color(0.88f, 0.88f, 0.92f),
                disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.75f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f,
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            TextMeshProUGUI label = UiFactory.CreateText("Label", background.transform, art.Text, "BUTTON", 40f, Color.white, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(16f, 8f);
            label.rectTransform.offsetMax = new Vector2(-16f, -8f);

            return Save<Button>(background.gameObject, $"{UiFolder}/TextButton.prefab");
        }

        private static PaytableRowView CreatePaytableRow(GameArt art)
        {
            RectTransform root = UiFactory.CreateRect("PaytableRow", null, Vector2.zero, new Vector2(980f, 96f));
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 96f;
            layout.preferredWidth = 980f;

            Image background = UiFactory.CreateBlock("Background", root, new Color(0f, 0f, 0f, 0.28f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(background.rectTransform);

            var icons = new Image[3];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = UiFactory.CreateImage($"Icon_{i}", root, art.Symbols[ClassicMachineLayout.Seven], new Vector2(-400f + i * 96f, 0f), new Vector2(84f, 84f));
                icons[i].preserveAspect = true;
            }

            TextMeshProUGUI payout = UiFactory.CreateText("Payout", root, art.Text, "100x BET", 40f, UiFactory.Gold,
                new Vector2(150f, 0f), new Vector2(620f, 80f), alignment: TextAlignmentOptions.Left);

            var view = root.gameObject.AddComponent<PaytableRowView>();
            SerializedFields.Edit(view, so =>
            {
                SerializedFields.SetReferences(so, "icons", icons);
                SerializedFields.SetReference(so, "payoutText", payout);
            });

            return Save<PaytableRowView>(root.gameObject, $"{UiFolder}/PaytableRow.prefab");
        }

        // ----------------------------------------------------------------- popups

        /// <summary>Shared popup structure: full-screen blocker, animated panel and close button.</summary>
        private sealed class PopupShell
        {
            public RectTransform Root;
            public RectTransform Panel;
            public Animator Animator;
            public Button CloseButton;
        }

        private static PopupShell CreatePopupShell(string name, Vector2 panelSize, GameArt art, AnimationAssets animations)
        {
            RectTransform root = UiFactory.CreateStretched(name, null);

            var canvasGroup = root.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            var animator = root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animations.Popup;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;

            Image blocker = UiFactory.CreateBlock("Blocker", root, new Color(0.02f, 0f, 0.07f, 0.72f), Vector2.zero, Vector2.zero, raycastTarget: true);
            UiFactory.Stretch(blocker.rectTransform);

            Image panel = UiFactory.CreateSlicedImage("Panel", root, art.Panel, Vector2.zero, panelSize, 1f);
            panel.raycastTarget = true;

            Button close = UiFactory.CreateSpriteSwapButton("CloseButton", panel.transform, art.CloseButton,
                new Vector2(panelSize.x * 0.5f - 34f, panelSize.y * 0.5f - 34f), new Vector2(84f, 84f));

            return new PopupShell { Root = root, Panel = panel.rectTransform, Animator = animator, CloseButton = close };
        }

        private static void WireShell(SerializedObject so, PopupShell shell)
        {
            SerializedFields.SetReference(so, "animator", shell.Animator);
            SerializedFields.SetReference(so, "closeButton", shell.CloseButton);
        }

        private static WinPopup CreateWinPopup(GameArt art, AnimationAssets animations)
        {
            PopupShell shell = CreatePopupShell("WinPopup", new Vector2(1000f, 540f), art, animations);

            // Coins fly between the dimmed background and the panel.
            RectTransform coinLayer = UiFactory.CreateStretched("CoinShower", shell.Root);
            coinLayer.SetSiblingIndex(1);
            var coinShower = coinLayer.gameObject.AddComponent<CoinShower>();
            SerializedFields.Edit(coinShower, so => SerializedFields.SetReference(so, "coinSprite", art.Coin));

            TextStyles text = art.Text;
            TextMeshProUGUI title = UiFactory.CreateText("Title", shell.Panel, text, "BIG WIN!", 104f, UiFactory.Gold, new Vector2(0f, 150f), new Vector2(880f, 130f), text.Title);
            TextMeshProUGUI amount = UiFactory.CreateText("Amount", shell.Panel, text, "0", 132f, Color.white, new Vector2(0f, -5f), new Vector2(880f, 160f), text.Title);
            var amountCounter = amount.gameObject.AddComponent<CounterText>();
            TextMeshProUGUI detail = UiFactory.CreateText("Detail", shell.Panel, text, string.Empty, 34f, UiFactory.SoftWhite, new Vector2(0f, -150f), new Vector2(880f, 70f));

            var popup = shell.Root.gameObject.AddComponent<WinPopup>();
            SerializedFields.Edit(popup, so =>
            {
                WireShell(so, shell);
                SerializedFields.SetReference(so, "titleText", title);
                SerializedFields.SetReference(so, "amountCounter", amountCounter);
                SerializedFields.SetReference(so, "detailText", detail);
                SerializedFields.SetReference(so, "coinShower", coinShower);
            });

            return Save<WinPopup>(shell.Root.gameObject, $"{UiFolder}/WinPopup.prefab");
        }

        private static ConfirmPopup CreateConfirmPopup(GameArt art, AnimationAssets animations)
        {
            PopupShell shell = CreatePopupShell("ConfirmPopup", new Vector2(880f, 470f), art, animations);

            TextStyles text = art.Text;
            TextMeshProUGUI title = UiFactory.CreateText("Title", shell.Panel, text, "ARE YOU SURE?", 66f, UiFactory.Gold, new Vector2(0f, 148f), new Vector2(740f, 90f), text.Title);
            TextMeshProUGUI message = UiFactory.CreateText("Message", shell.Panel, text, string.Empty, 36f, UiFactory.SoftWhite, new Vector2(0f, 35f), new Vector2(760f, 130f));
            Button yes = UiFactory.CreateSpriteSwapButton("YesButton", shell.Panel, art.YesButton, new Vector2(-165f, -132f), new Vector2(270f, 105f));
            Button no = UiFactory.CreateSpriteSwapButton("NoButton", shell.Panel, art.NoButton, new Vector2(165f, -132f), new Vector2(270f, 105f));

            var popup = shell.Root.gameObject.AddComponent<ConfirmPopup>();
            SerializedFields.Edit(popup, so =>
            {
                WireShell(so, shell);
                SerializedFields.SetReference(so, "titleText", title);
                SerializedFields.SetReference(so, "messageText", message);
                SerializedFields.SetReference(so, "confirmButton", yes);
                SerializedFields.SetReference(so, "cancelButton", no);
            });

            return Save<ConfirmPopup>(shell.Root.gameObject, $"{UiFolder}/ConfirmPopup.prefab");
        }

        private static PaytablePopup CreatePaytablePopup(GameArt art, AnimationAssets animations, PaytableRowView rowPrefab)
        {
            PopupShell shell = CreatePopupShell("PaytablePopup", new Vector2(1180f, 820f), art, animations);

            TextStyles text = art.Text;
            UiFactory.CreateText("Title", shell.Panel, text, "PAYTABLE", 78f, UiFactory.Gold, new Vector2(0f, 330f), new Vector2(900f, 100f), text.Title);

            RectTransform rows = UiFactory.CreateRect("Rows", shell.Panel, new Vector2(0f, 45f), new Vector2(1000f, 440f));
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            TextMeshProUGUI rules = UiFactory.CreateText("Rules", shell.Panel, text, string.Empty, 29f, UiFactory.SoftWhite, new Vector2(0f, -285f), new Vector2(1060f, 150f));

            var popup = shell.Root.gameObject.AddComponent<PaytablePopup>();
            SerializedFields.Edit(popup, so =>
            {
                WireShell(so, shell);
                SerializedFields.SetReference(so, "rowContainer", rows);
                SerializedFields.SetReference(so, "rowPrefab", rowPrefab);
                SerializedFields.SetReference(so, "rulesText", rules);
            });

            return Save<PaytablePopup>(shell.Root.gameObject, $"{UiFolder}/PaytablePopup.prefab");
        }

        // ----------------------------------------------------------------- helpers

        private static T Save<T>(GameObject root, string path) where T : Component
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new System.InvalidOperationException($"Failed to save prefab {path}.");
            }

            return prefab.GetComponent<T>();
        }
    }
}
