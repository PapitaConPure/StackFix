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

		private static readonly Dictionary<string, string> originalDescriptions = [];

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
			Log.Debug($"Applying pattern-based ItemQualities descriptions for item: {itemDef.name}");

			string itemDefName = itemDef.name.ToUpper();
			List<LanguageAPI.LanguageOverlay> overlays = [];

			for(QualityTier qualityTier = 0; qualityTier < QualityTier.Count; qualityTier++) {
				string qualityTierName = qualityTier.ToString().ToUpper();
				string qualityToken = $"ITEM_{itemDefName}_{qualityTierName}_DESC";

				if(!TryRestoreOriginalQualityDescription(qualityToken, out string originalDescription))
					break;

				Log.Debug($"originalDescription = {originalDescription}");

				string finalDescription = ReplacementPattern.ApplyOrdered(originalDescription, patterns);
				Log.Debug($"finalDescription = {finalDescription}");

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

				if(!TryRestoreOriginalQualityDescription(qualityToken, out string originalDescription))
					break;

				if(!originalDescription.Contains("{0}")) {
					Log.Error(
						$"Cannot replace zeroth format replacement indicator (\"{{0}}\") for ItemQualities description token: '{qualityToken}' " +
						$"for item: '{strippedItemToken}', quality: '{qualityTierName}'\nDescription was:\n\"{originalDescription}\"");
					break;
				}

				string finalDescription = string.Format(originalDescription, zeroFormatReplacementDescription);

				overlays.Add(LanguageAPI.AddOverlay(qualityToken, finalDescription));
			}

			return overlays;
		}

		/// <summary>
		/// Must be called before ItemQualities processes descriptions.
		/// </summary>
		/// <param name="itemDef"></param>
		/// <exception cref="InvalidOperationException"></exception>
		[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
		public static bool StoreOriginalQualityDescriptions(ItemDef itemDef) {
			string strippedItemToken = itemDef.name.ToUpper();

			for(QualityTier qualityTier = 0; qualityTier < QualityTier.Count; qualityTier++) {
				string qualityTierName = qualityTier.ToString().ToUpper();
				string qualityToken = $"ITEM_{strippedItemToken}_{qualityTierName}_DESC";

				string originalDescription = Language.english.GetLocalizedStringByToken(qualityToken);

				if(string.IsNullOrWhiteSpace(originalDescription)) {
					Log.Warning($"Couldn't get original ItemQualities description for token: '{qualityToken}'");
					return false;
				}

				originalDescriptions.Add(qualityToken, originalDescription);
				Log.Debug($"Stored original ItemQualities description for token: '{qualityToken}'");
			}

			return true;
		}

		[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
		private static bool TryRestoreOriginalQualityDescription(string qualityToken, out string originalDescription) {
			bool descriptionExists = originalDescriptions.TryGetValue(qualityToken, out originalDescription);

			if(descriptionExists)
				Log.Debug($"Restored original ItemQualities description for token: {qualityToken}");
			else
				Log.Warning($"Failed to find a previously stored original ItemQualities description for token: {qualityToken}.");

			return descriptionExists;
		}
	}
}
