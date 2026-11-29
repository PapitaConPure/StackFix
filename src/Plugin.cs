using BepInEx;
using BepInEx.Configuration;
using R2API.Utils;
using RoR2;
using StackFix.Compat;
using StackFix.Items;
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

		public void Awake() {
			SingletonHelper.Assign(ref instance, this);

			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.Initialize(this.Logger);
			Log.MeasureActionIfDebug("Initialize Settings", ModSettings.Initialize);
			this.ListenToExtraEvents();

			this.TryRegisterRiskOfOptionsOnAwake();

			ItemCatalog.availability.CallWhenAvailable(this.OnItemAvailability);

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} loaded in {stopwatch.ElapsedMilliseconds}ms.");
		}

		private void OnItemAvailability() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.MeasureActionIfDebug("Apply Item Fixes", ItemFixManager.TryInitializeItemFixes);

			this.TryRegisterRiskOfOptionsOnItemCatalogAvailable();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} applied fixes and compatibility in {stopwatch.ElapsedMilliseconds}ms.");
		}

		public void OnDestroy() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.MeasureActionIfDebug("Unapply Item Fixes", ItemFixManager.TryCleanupItemFixes);

			ModSettings.Cleanup();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} cleaned up in {stopwatch.ElapsedMilliseconds}ms.");

			SingletonHelper.Unassign(ref instance, this);
		}

		private void ListenToExtraEvents() {
			Enabled.SettingChanged += delegate {
				if(Run.instance)
					PickupDropTable.RegenerateAll(Run.instance);
			};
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
				foreach(IItemFix itemFix in ItemFixManager.ItemFixes)
					if(itemFix.Initialized)
						itemFix.RegisterRiskOfOptionsSettings();

				RiskOfOptionsCompat.AddChoiceOption(ModSettings.Megumin);

				Log.Debug("Risk Of Options support fully initialized!");
			} catch(Exception ex) {
				Log.Error(ex);
				Log.Warning($"Could not register remaining Risk Of Options settings.");
			}
		}
	}
}
