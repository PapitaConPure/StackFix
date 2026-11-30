using StackFix.Compat;
using StackFix.Items.Impl;
using StackFix.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StackFix.Items {
	internal static class ItemFixManager {
		private static readonly IItemFix[] itemFixes = [
			//White
			new BolsteringLantern(),
			new ChronicExpansion(),
			new EclipseLite(),
			new WarpedEcho(),
			//Green
			new BoxOfDynamite(),
			new BreachingFin(),
			new ChanceDoll(),
			new FaradaySpur(),
			new LuminousShot(),
			new PrayerBeads(),
			//Red
			new NetworkedSuffering(),
			new SonorousWhispers(),
		];

		public static IReadOnlyList<IItemFix> ItemFixes { get; } = Array.AsReadOnly(itemFixes);

		public static void TryInitializeItemFixes() {
			TryStoreOriginalQualityItemDescriptions();

			foreach(IItemFix itemFix in itemFixes)
				try {
					itemFix.Initialize();
				} catch(MissingMethodException ex) {
					Log.Error(ex);
					Log.Warning($"Item fix '{itemFix}' was skipped because of a missing IL method.");
				} catch(Exception ex) {
					Log.Error(ex);
					Log.Warning($"Failed to initialize item fix '{itemFix}' due to an unexpected error.");
				}
		}

		public static void TryCleanupItemFixes() {
			foreach(IItemFix itemFix in itemFixes.AsEnumerable().Reverse())
				try {
					itemFix.Cleanup();
				} catch(Exception ex) {
					Log.Error(ex);
					Log.Warning($"Failed to unapply item fix '{itemFix}' due to an unexpected error. It is highly recommended to restart the game.");
				}
		}

		internal static void RegisterRiskOfOptionsSettings() {
			foreach(IItemFix itemFix in itemFixes)
				if(itemFix.Initialized)
					itemFix.RegisterRiskOfOptionsSettings();
		}

		/// <summary>
		/// Should be called after item catalog availability, before item fixes are applied for the first time.
		/// </summary>
		private static void TryStoreOriginalQualityItemDescriptions() {
			if(!ItemQualitiesCompat.Installed)
				return;

			foreach(IItemFix itemFix in itemFixes)
				ItemQualitiesCompat.StoreOriginalQualityDescriptions(itemFix.ItemDef);
		}
	}
}
