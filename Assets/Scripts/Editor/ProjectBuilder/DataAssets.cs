using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Data;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Creates the ScriptableObject data in Assets/Data from <see cref="ClassicMachineLayout"/>,
    /// the single source of truth for the default machine maths. Existing assets are updated
    /// in place so their GUIDs stay stable.
    /// </summary>
    internal static class DataAssets
    {
        private const string Folder = "Assets/Data";
        private const string SymbolFolder = Folder + "/Symbols";

        /// <summary>Asset path of the machine configuration the scene is wired to.</summary>
        public const string ConfigPath = Folder + "/SlotMachineConfig.asset";

        public static SlotMachineConfig Create(GameArt art)
        {
            AssetFolders.Ensure(SymbolFolder);
            SymbolDefinition[] symbols = CreateSymbols(art);

            var config = LoadOrCreate<SlotMachineConfig>(ConfigPath);
            SerializedFields.Edit(config, so =>
            {
                SerializedFields.SetReferences(so, "symbols", symbols);

                SerializedProperty strips = SerializedFields.Find(so, "reelStrips");
                strips.arraySize = ClassicMachineLayout.ReelCount;
                for (int reel = 0; reel < ClassicMachineLayout.ReelCount; reel++)
                {
                    IReadOnlyList<int> symbolIds = ClassicMachineLayout.GetStripSymbols(reel);
                    SerializedProperty stops = SerializedFields.FindRelative(strips.GetArrayElementAtIndex(reel), "stops");
                    stops.arraySize = symbolIds.Count;
                    for (int stop = 0; stop < symbolIds.Count; stop++)
                    {
                        stops.GetArrayElementAtIndex(stop).objectReferenceValue = symbols[symbolIds[stop]];
                    }
                }

                SerializedProperty bets = SerializedFields.Find(so, "betOptions");
                bets.arraySize = ClassicMachineLayout.BetOptions.Length;
                for (int i = 0; i < ClassicMachineLayout.BetOptions.Length; i++)
                {
                    bets.GetArrayElementAtIndex(i).intValue = ClassicMachineLayout.BetOptions[i];
                }

                SerializedFields.Find(so, "defaultBetIndex").intValue = 0;
                SerializedFields.Find(so, "startingCredits").intValue = ClassicMachineLayout.StartingCredits;
                SerializedFields.Find(so, "jackpotSeed").intValue = ClassicMachineLayout.JackpotSeed;
                SerializedFields.Find(so, "jackpotContributionRate").floatValue = (float)ClassicMachineLayout.JackpotContributionRate;
            });

            return config;
        }

        private static SymbolDefinition[] CreateSymbols(GameArt art)
        {
            Paytable paytable = ClassicMachineLayout.CreatePaytable();
            var symbols = new SymbolDefinition[ClassicMachineLayout.SymbolCount];
            for (int id = 0; id < symbols.Length; id++)
            {
                string symbolName = ClassicMachineLayout.SymbolNames[id];
                paytable.TryGetRule(id, out PayRule rule);

                var symbol = LoadOrCreate<SymbolDefinition>($"{SymbolFolder}/{symbolName}.asset");
                SerializedFields.Edit(symbol, so =>
                {
                    SerializedFields.Find(so, "displayName").stringValue = symbolName;
                    SerializedFields.SetReference(so, "sprite", art.Symbols[id]);
                    SerializedFields.Find(so, "payoutMultiplier").intValue = rule.Multiplier;
                    SerializedFields.Find(so, "freeSpinsAwarded").intValue = rule.FreeSpins;
                    SerializedFields.Find(so, "awardsProgressiveJackpot").boolValue = rule.AwardsJackpot;
                });
                symbols[id] = symbol;
            }

            return symbols;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }
    }
}
