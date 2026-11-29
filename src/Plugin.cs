using BepInEx;
using BepInEx.Configuration;
using R2API.Utils;
using RoR2;
using StackFix.Compat;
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

			Log.Initialize(this.Logger);
			this.MeasureActionIfDebug("Register Settings", this.RegisterSettings);
			this.ListenToExtraEvents();

			this.TryRegisterRiskOfOptionsOnAwake();

			ItemCatalog.availability.CallWhenAvailable(this.OnItemAvailability);

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} loaded in {stopwatch.ElapsedMilliseconds}ms.");
		}

		private void OnItemAvailability() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			this.MeasureActionIfDebug("Apply Item Fixes", this.TryInitializeItemFixes);

			this.TryRegisterRiskOfOptionsOnItemCatalogAvailable();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} applied fixes and compatibility in {stopwatch.ElapsedMilliseconds}ms.");
		}

		public void OnDestroy() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			this.MeasureActionIfDebug("Unapply Item Fixes", this.TryCleanupItemFixes);

			ModSettings.OnDestroy();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} cleaned up fixes and compatibility in {stopwatch.ElapsedMilliseconds}ms.");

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
				} catch(MissingMethodException ex) {
					Log.Error(ex);
					Log.Warning($"Item fix '{itemFix}' was skipped because of a missing IL method.");
				} catch(Exception ex) {
					Log.Error(ex);
					Log.Warning($"Failed to initialize item fix '{itemFix}'.");
				}
		}

		private void TryCleanupItemFixes() {
			foreach(IItemFix itemFix in this.ItemFixes)
				try {
					itemFix.Cleanup();
				} catch(MissingMethodException ex) {
					Log.Error(ex);
					Log.Warning($"Item fix '{itemFix}' couldn't be unapplied because of a missing IL method. It is highly recommended to restart the game.");
				} catch(Exception ex) {
					Log.Error(ex);
					Log.Warning($"Failed to unapply item fix '{itemFix}' due to an unexpected, unknown error. It is highly recommended to restart the game.");
				}
		}

		private void TryRegisterRiskOfOptionsOnAwake() {
			if(!RiskOfOptionsCompat.Installed)
				return;

			Log.Debug("Risk Of Options is installed. Trying to initialize support...");

			try {
				RiskOfOptionsCompat.SetModDescription(
					"Balances the initial effect and stacking of a few items to reduce upfront power spikes and incentivize stacking.");
				RiskOfOptionsCompat.SetModIcon(ModIcon.Load());

				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.Enabled);
				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.ShowStackingType);
				RiskOfOptionsCompat.AddTextInputOption(ModSettings.StackingFormat);

				Log.Debug("Risk Of Options support partially initialized! Awaiting item catalog availability for the rest...");
			} catch(Exception ex) {
				Log.Error(ex);
				Log.Warning($"Could not register Risk Of Options settings.");
			}
		}

		private void TryRegisterRiskOfOptionsOnItemCatalogAvailable() {
			if(!RiskOfOptionsCompat.Installed)
				return;

			Log.Debug("Risk Of Options is installed. Trying to add remaining settings now that the item catalog is available...");

			try {
				foreach(IItemFix itemFix in this.ItemFixes)
					if(itemFix.Initialized)
						itemFix.RegisterRiskOfOptionsSettings();

				RiskOfOptionsCompat.AddChoiceOption(ModSettings.Megumin);

				Log.Debug("Risk Of Options support fully initialized!");
			} catch(Exception ex) {
				Log.Error(ex);
				Log.Warning($"Could not register remaining Risk Of Options settings.");
			}
		}

		private void ListenToExtraEvents() {
			Enabled.SettingChanged += this.Enabled_SettingChanged;
		}

		private void Enabled_SettingChanged(object sender, EventArgs e) {
			if(Run.instance)
				PickupDropTable.RegenerateAll(Run.instance);
		}

		private void MeasureActionIfDebug(string name, Action action) {
#if DEBUG
			Stopwatch actionTime = Stopwatch.StartNew();
			action();
			actionTime.Stop();

			Log.Info($"Completed action: '{name}', in {actionTime.ElapsedMilliseconds}ms.");
#else
			action();
#endif
		}
	}
}
