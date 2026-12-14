using System.Collections.Generic;
using System.IO;
using SlotGame.Audio;
using SlotGame.Core;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Loads every sprite, sound and font the builder needs, failing with a clear message
    /// if anything is missing or was not imported as a sprite.
    /// </summary>
    internal sealed class GameArt
    {
        private const string ArtFolder = "Assets/Art";
        private const string UiFolder = "Assets/UI/Sprites";
        private const string SoundFolder = "Assets/Sounds";
        private const string FontMaterialFolder = "Assets/UI/Fonts";

        private GameArt()
        {
        }

        public Sprite Background { get; private set; }

        public Sprite Cabinet { get; private set; }

        public Sprite ReelWindows { get; private set; }

        public Sprite LeverUp { get; private set; }

        public Sprite LeverDown { get; private set; }

        public Sprite ReelShade { get; private set; }

        public Sprite Glow { get; private set; }

        public Sprite Coin { get; private set; }

        public Sprite Panel { get; private set; }

        public Sprite DisplayBox { get; private set; }

        /// <summary>Symbol sprites indexed by <see cref="ClassicMachineLayout"/> symbol id.</summary>
        public Sprite[] Symbols { get; private set; }

        public ButtonSprites CloseButton { get; private set; }

        public ButtonSprites ArrowLeftButton { get; private set; }

        public ButtonSprites ArrowRightButton { get; private set; }

        public ButtonSprites YesButton { get; private set; }

        public ButtonSprites NoButton { get; private set; }

        public IReadOnlyDictionary<SoundEffect, AudioClip> SoundEffects { get; private set; }

        public AudioClip ReelSpinLoop { get; private set; }

        public AudioClip AnticipationLoop { get; private set; }

        public TextStyles Text { get; private set; }

        public static GameArt Load()
        {
            var art = new GameArt
            {
                Background = LoadSprite($"{ArtFolder}/Background/Background.png"),
                Cabinet = LoadSprite($"{ArtFolder}/Machine/MachineCabinet.png"),
                ReelWindows = LoadSprite($"{ArtFolder}/Machine/MachineReelWindows.png"),
                LeverUp = LoadSprite($"{ArtFolder}/Machine/LeverUp.png"),
                LeverDown = LoadSprite($"{ArtFolder}/Machine/LeverDown.png"),
                ReelShade = LoadSprite($"{ArtFolder}/Effects/ReelShade.png"),
                Glow = LoadSprite($"{ArtFolder}/Effects/Glow.png"),
                Coin = LoadSprite($"{ArtFolder}/Effects/Coin.png"),
                Panel = LoadSprite($"{UiFolder}/Panel.png"),
                DisplayBox = LoadSprite($"{UiFolder}/DisplayBox.png"),
                CloseButton = LoadButton("Close", hasDisabledState: true),
                ArrowLeftButton = LoadButton("ArrowLeft", hasDisabledState: true),
                ArrowRightButton = LoadButton("ArrowRight", hasDisabledState: true),
                YesButton = LoadButton("Yes", hasDisabledState: false),
                NoButton = LoadButton("No", hasDisabledState: false),
                ReelSpinLoop = LoadClip("reel_spin_loop.wav"),
                AnticipationLoop = LoadClip("anticipation_loop.wav"),
            };

            art.Symbols = new Sprite[ClassicMachineLayout.SymbolCount];
            for (int id = 0; id < art.Symbols.Length; id++)
            {
                art.Symbols[id] = LoadSprite($"{ArtFolder}/Symbols/{ClassicMachineLayout.SymbolNames[id]}.png");
            }

            art.SoundEffects = new Dictionary<SoundEffect, AudioClip>
            {
                [SoundEffect.ButtonClick] = LoadClip("ui_click.wav"),
                [SoundEffect.LeverPull] = LoadClip("lever_pull.wav"),
                [SoundEffect.ReelStop] = LoadClip("reel_stop.wav"),
                [SoundEffect.WinSmall] = LoadClip("win_small.wav"),
                [SoundEffect.WinBig] = LoadClip("win_big.wav"),
                [SoundEffect.Jackpot] = LoadClip("jackpot.wav"),
                [SoundEffect.FreeSpins] = LoadClip("free_spins.wav"),
                [SoundEffect.CoinTick] = LoadClip("coin_tick.wav"),
            };

            art.Text = CreateTextStyles();
            return art;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new FileNotFoundException($"Sprite not found or not imported as a Sprite: {path}");
            }

            return sprite;
        }

        private static ButtonSprites LoadButton(string name, bool hasDisabledState)
        {
            string prefix = $"{UiFolder}/Buttons/{name}_";
            return new ButtonSprites(
                LoadSprite(prefix + "Normal.png"),
                LoadSprite(prefix + "Highlighted.png"),
                LoadSprite(prefix + "Pressed.png"),
                hasDisabledState ? LoadSprite(prefix + "Disabled.png") : null);
        }

        private static AudioClip LoadClip(string fileName)
        {
            string path = $"{SoundFolder}/{fileName}";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                throw new FileNotFoundException($"Audio clip not found: {path}. Run 'node Tools/generate_sfx.js'.");
            }

            return clip;
        }

        private static TextStyles CreateTextStyles()
        {
            TMP_FontAsset font = FindDefaultFont();
            AssetFolders.Ensure(FontMaterialFolder);

            Material outlined = CreateFontMaterial(font, "Outline", new Color(0.09f, 0.04f, 0.2f), 0.22f, false);
            Material title = CreateFontMaterial(font, "Title", new Color(0.35f, 0.12f, 0.02f), 0.3f, true);
            return new TextStyles(font, outlined, title);
        }

        private static TMP_FontAsset FindDefaultFont()
        {
            foreach (string guid in AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == "LiberationSans SDF")
                {
                    return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                }
            }

            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            throw new FileNotFoundException(
                "TextMesh Pro essentials are missing. Run 'Tools > Slot Game > 1. Import TextMesh Pro Essentials' first.");
        }

        /// <summary>
        /// Creates (or refreshes) a material preset for the font. The name starts with the font
        /// name so TMP lists it in the text component's "Material Preset" dropdown.
        /// </summary>
        private static Material CreateFontMaterial(TMP_FontAsset font, string presetName, Color outlineColour, float outlineWidth, bool dropShadow)
        {
            string path = $"{FontMaterialFolder}/{font.name} - {presetName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = font.material.shader;
                material.CopyPropertiesFromMaterial(font.material);
            }

            // Property names of TMP's signed-distance-field shaders.
            material.SetFloat("_FaceDilate", 0.12f);
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", outlineColour);
            material.SetFloat("_OutlineWidth", outlineWidth);

            if (dropShadow)
            {
                material.EnableKeyword("UNDERLAY_ON");
                material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
                material.SetFloat("_UnderlayOffsetX", 0.6f);
                material.SetFloat("_UnderlayOffsetY", -0.7f);
                material.SetFloat("_UnderlaySoftness", 0.25f);
            }

            // Recompute the shader's padding ratios so the outline isn't clipped.
            ShaderUtilities.UpdateShaderRatios(material);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
