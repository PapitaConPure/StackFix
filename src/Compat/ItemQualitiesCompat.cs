using ItemQualities;
using R2API;
using RoR2;
using StackFix.Utils;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace StackFix.Compat {
	internal class ItemQualitiesCompat {
		public const string GUID = "com.Gorakh.ItemQualities";

		private static readonly Dictionary<string, string> vanillaDescriptions = [];

		public static bool Installed => BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(GUID);

		/// <summary>
		/// Applies the supplied <paramref name="patterns"/> to the description of every quality variant
		/// of the specified <paramref name="itemDef"/>.
		/// </summary>
		/// <remarks>The patterns are applied in order.</remarks>
		/// <param name="itemToken">Vanilla item token or internal item name with no spaces nor underscores.</param>
		/// <param name="patterns">Replacement patterns in the correct order.</param>
		[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
		public static List<LanguageAPI.LanguageOverlay> ApplyQualityDescriptionOverlays(ItemDef itemDef, ReplacementPattern[] patterns) {
#if DEBUG
			Plugin.Logging.LogDebug($"Applying pattern-based ItemQualities descriptions for item: {itemDef.name}");
#endif

			string itemDefName = itemDef.name.ToUpper();
			List<LanguageAPI.LanguageOverlay> overlays = [];

			for(QualityTier qualityTier = 0; qualityTier < QualityTier.Count; qualityTier++) {
				string qualityTierName = qualityTier.ToString().ToUpper();
				string qualityToken = $"ITEM_{itemDefName}_{qualityTierName}_DESC";
				string qualityDescription = SaveOrRestoreVanillaDescription(qualityToken);

#if DEBUG
				Plugin.Logging.LogDebug($"qualityDescription = {qualityDescription}");
#endif

				string finalDescription = ReplacementPattern.ApplyOrdered(qualityDescription, patterns);

#if DEBUG
				Plugin.Logging.LogDebug($"finalDescription = {finalDescription}");
#endif

				overlays.Add(LanguageAPI.AddOverlay(qualityToken, finalDescription));
			}

			return overlays;
		}

		/// <summary>
		/// Applies the supplied <paramref name="zeroFormatReplacementDescription"/> to the "{0}" format replacement indicator
		/// within the description of every quality variant of the specified <paramref name="itemToken"/>.
		/// </summary>
		/// <remarks>Only use this for Quality items that use the "{0}" format replacement indicator.</remarks>
		/// <param name="itemToken">Vanilla item token or internal item name with no spaces nor underscores.</param>
		/// <param name="patterns">Replacement patterns in the correct order.</param>
		[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
		public static List<LanguageAPI.LanguageOverlay> ApplyQualityDescriptionOverlays(ItemDef itemDef, string zeroFormatReplacementDescription) {
			string strippedItemToken = itemDef.name.ToUpper();
			List<LanguageAPI.LanguageOverlay> overlays = [];

			for(QualityTier qualityTier = 0; qualityTier < QualityTier.Count; qualityTier++) {
				string qualityTierName = qualityTier.ToString().ToUpper();
				string qualityToken = $"ITEM_{strippedItemToken}_{qualityTierName}_DESC";
				string qualityDescription = SaveOrRestoreVanillaDescription(qualityToken);

				if(!qualityDescription.Contains("{0}"))
					throw new InvalidOperationException(
						$"Cannot replace zeroth format replacement indicator (\"{{0}}\") for ItemQualities description token: '{qualityToken}' " +
						$"for item: '{strippedItemToken}', quality: '{qualityTierName}'\nDescription was:\n\"{qualityDescription}\"");

				string finalDescription = string.Format(qualityDescription, zeroFormatReplacementDescription);

				overlays.Add(LanguageAPI.AddOverlay(qualityToken, finalDescription));
			}

			return overlays;
		}

		[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
		private static string SaveOrRestoreVanillaDescription(string qualityToken) {
			bool descriptionExists = vanillaDescriptions.TryGetValue(qualityToken, out string restoredDescription);

			if(descriptionExists) {
#if DEBUG
				Plugin.Logging.LogDebug($"Restored original ItemQualities description for token: {qualityToken}");
#endif

				return restoredDescription;
			}

			string vanillaDescription = Language.english.GetLocalizedStringByToken(qualityToken)
				?? throw new InvalidOperationException(
					$"Couldn't get original ItemQualities description for token: '{qualityToken}'");

			vanillaDescriptions.Add(qualityToken, vanillaDescription);

#if DEBUG
			Plugin.Logging.LogDebug($"Stored original ItemQualities description for token: '{qualityToken}'");
#endif

			return vanillaDescription;
		}
	}
}
