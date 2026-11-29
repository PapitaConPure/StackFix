using BepInEx;
using BepInEx.Configuration;
using R2API.Utils;
using RoR2;
using StackFix.Compat;
using StackFix.Exceptions;
using StackFix.Items;
using StackFix.Items.Impl;
using StackFix.Settings;
using StackFix.Utils;
using System;
using System.Diagnostics;

namespace StackFix {
	[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
	[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.EveryoneNeedSameModVersion)]
	[BepInDependency(RiskOfOptionsCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	[BepInDependency(LookingGlassCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	[BepInDependency(ItemQualitiesCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	public sealed class Plugin: BaseUnityPlugin {
		internal static ConfigEntry<bool> Enabled;
		internal static ConfigEntry<bool> ShowStackingType;
		internal static ConfigEntry<string> StackingFormat;
		internal static ConfigEntry<ModSettings.Megu> Megumin;

		private static Plugin instance;
		public static Plugin Instance => instance;

		internal static BepInEx.Logging.ManualLogSource Logging => instance.Logger;

		private readonly IItemFix[] ItemFixes = [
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

		public void Awake() {
			SingletonHelper.Assign(ref instance, this);

			Stopwatch stopwatch = Stopwatch.StartNew();

			this.MeasureAction("Register Settings", this.RegisterSettings);
			this.ListenToExtraEvents();

			this.TryRegisterRiskOfOptionsOnAwake();

			ItemCatalog.availability.CallWhenAvailable(this.OnItemAvailability);

			stopwatch.Stop();
			this.Logger.LogInfo($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} loaded in {stopwatch.ElapsedMilliseconds}ms.");
		}

		private void OnItemAvailability() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			this.MeasureAction("Apply Item Fixes", this.TryInitializeItemFixes);

			this.TryRegisterRiskOfOptionsOnItemCatalogAvailable();
			this.TryRegisterLookingGlass();

			stopwatch.Stop();
			this.Logger.LogInfo($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} applied fixes and compatibility in {stopwatch.ElapsedMilliseconds}ms.");
		}

		public void OnDestroy() {
			this.TryUnregisterLookingGlass();
			this.MeasureAction("Unapply Item Fixes", this.TryCleanupItemFixes);

			ModSettings.OnDestroy();

			SingletonHelper.Unassign(ref instance, this);
		}

		private void RegisterSettings() {
			ModSettings.Awake();

			Enabled          = ModSettings.Enabled.RegisterFor(this);
			ShowStackingType = ModSettings.ShowStackingType.RegisterFor(this);
			StackingFormat   = ModSettings.StackingFormat.RegisterFor(this);

			foreach(IItemFix itemFix in this.ItemFixes)
				itemFix.RegisterSettings(this);

			Megumin = ModSettings.Megumin.RegisterFor(this);
		}

		private void TryInitializeItemFixes() {
			foreach(IItemFix itemFix in this.ItemFixes)
				try {
					itemFix.Initialize();
				} catch(ILSeekException ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Item fix '{itemFix}' was skipped because of an unresolved IL mismatch.");
				} catch(MissingMethodException ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Item fix '{itemFix}' was skipped because of a missing IL method.");
				} catch(Exception ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Failed to initialize item fix '{itemFix}'.");
				}
		}

		private void TryCleanupItemFixes() {
			foreach(IItemFix itemFix in this.ItemFixes)
				try {
					itemFix.Cleanup();

					if(itemFix is IDisposable toBeDisposed)
						toBeDisposed.Dispose();
				} catch(ILSeekException ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Item fix '{itemFix}' couldn't be unapplied because of an unresolved IL mismatch. It is highly recommended to restart the game.");
				} catch(MissingMethodException ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Item fix '{itemFix}' couldn't be unapplied because of a missing IL method. It is highly recommended to restart the game.");
				} catch(Exception ex) {
					this.Logger.LogError(ex);
					this.Logger.LogWarning($"Failed to unapply item fix '{itemFix}' due to an unexpected, unknown error. It is highly recommended to restart the game.");
				}
		}

		private void TryRegisterRiskOfOptionsOnAwake() {
			if(!RiskOfOptionsCompat.Installed)
				return;

#if DEBUG
			this.Logger.LogDebug("Risk Of Options is installed. Trying to initialize support...");
#endif

			try {
				RiskOfOptionsCompat.SetModDescription(
					"Balances the initial effect and stacking of a few items to reduce upfront power spikes and incentivize stacking.");
				RiskOfOptionsCompat.SetModIcon(ModIcon.Load());

				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.Enabled);
				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.ShowStackingType);
				RiskOfOptionsCompat.AddTextInputOption(ModSettings.StackingFormat);

#if DEBUG
				this.Logger.LogDebug("Risk Of Options support partially initialized! Awaiting item catalog availability for the rest...");
#endif
			} catch(Exception ex) {
				this.Logger.LogError(ex);
				this.Logger.LogWarning($"Could not register Risk Of Options settings.");
			}
		}

		private void TryRegisterRiskOfOptionsOnItemCatalogAvailable() {
			if(!RiskOfOptionsCompat.Installed)
				return;

#if DEBUG
			this.Logger.LogDebug("Risk Of Options is installed. Trying to add remaining settings now that the item catalog is available...");
#endif

			try {
				foreach(IItemFix itemFix in this.ItemFixes)
					if(itemFix.Initialized)
						itemFix.RegisterRiskOfOptionsSettings();

				RiskOfOptionsCompat.AddChoiceOption(ModSettings.Megumin);

#if DEBUG
				this.Logger.LogDebug("Risk Of Options support fully initialized!");
#endif
			} catch(Exception ex) {
				this.Logger.LogError(ex);
				this.Logger.LogWarning($"Could not register remaining Risk Of Options settings.");
			}
		}

		private void TryRegisterLookingGlass() {
			if(!LookingGlassCompat.Installed)
				return;

#if DEBUG
			this.Logger.LogDebug("LookingGlass is installed. Trying to initialize support...");
#endif

			try {
				foreach(IItemFix itemFix in this.ItemFixes)
					if(itemFix.Applied)
						itemFix.RegisterLookingGlassStats();

#if DEBUG
				this.Logger.LogDebug("LookingGlass support initialized!");
#endif
			} catch(Exception ex) {
				this.Logger.LogError(ex);
				this.Logger.LogWarning($"Could not initialize LookingGlass support.");
			}
		}

		private void TryUnregisterLookingGlass() {
			if(!LookingGlassCompat.Installed)
				return;

#if DEBUG
			this.Logger.LogDebug("LookingGlass is installed. Trying to terminate LookingGlass support...");
#endif

			try {
				foreach(IItemFix itemFix in this.ItemFixes)
					if(itemFix.Applied)
						itemFix.UnregisterLookingGlassStats();

#if DEBUG
				this.Logger.LogDebug("LookingGlass support terminated.");
#endif
			} catch(Exception ex) {
				this.Logger.LogError(ex);
				this.Logger.LogWarning($"Could not terminate LookingGlass support. It is highly recommended to restart the game.");
			}
		}

		private void ListenToExtraEvents() {
			Enabled.SettingChanged += this.Enabled_SettingChanged;
		}

		private void Enabled_SettingChanged(object sender, EventArgs e) {
			if(Run.instance)
				PickupDropTable.RegenerateAll(Run.instance);
		}

		private void MeasureAction(string name, Action action) {
#if DEBUG
			Stopwatch actionTime = Stopwatch.StartNew();
			action();
			actionTime.Stop();

			this.Logger.LogInfo($"Completed action: '{name}', in {actionTime.ElapsedMilliseconds}ms.");
#else
			action();
#endif
		}
	}
}
