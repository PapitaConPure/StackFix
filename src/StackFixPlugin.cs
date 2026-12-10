using BepInEx;
using BepInEx.Configuration;
using R2API.Utils;
using RoR2;
using StackFix.Compat;
using StackFix.Items;
using StackFix.Settings;
using StackFix.Utils;
using System.Diagnostics;

namespace StackFix {
	[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
	[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.EveryoneNeedSameModVersion)]
	[BepInDependency("com.papitaconpure.bepinextypedconfig", BepInDependency.DependencyFlags.HardDependency)]
	[BepInDependency(RiskOfOptionsCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	[BepInDependency(LookingGlassCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	[BepInDependency(ItemQualitiesCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
	public sealed class StackFixPlugin: BaseUnityPlugin {
		internal static ConfigEntry<bool> Enabled;
		internal static ConfigEntry<bool> ShowStackingType;
		internal static ConfigEntry<string> StackingFormat;
		internal static ConfigEntry<bool> DebugLogIL;
		internal static ConfigEntry<ModSettings.Megu> Megumin;

		private static StackFixPlugin instance;

		public static StackFixPlugin Instance => instance;

		public void Awake() {
			SingletonHelper.Assign(ref instance, this);

			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.Initialize(this.Logger);
			Log.MeasureActionIfDebug("Initialize Settings", ModSettingsManager.Initialize);
			ModSettingsManager.TryInitializeRiskOfOptions();

			ItemCatalog.availability.CallWhenAvailable(this.OnItemAvailability);

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} loaded in {stopwatch.ElapsedMilliseconds}ms.");
		}

		private void OnItemAvailability() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.MeasureActionIfDebug("Apply Item Fixes", ItemFixManager.TryInitializeItemFixes);

			ModSettingsManager.TryRegisterRiskOfOptionsItemSettings();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} applied fixes and compatibility in {stopwatch.ElapsedMilliseconds}ms.");
		}

		public void OnDestroy() {
			Stopwatch stopwatch = Stopwatch.StartNew();

			Log.MeasureActionIfDebug("Unapply Item Fixes", ItemFixManager.TryCleanupItemFixes);

			ModSettingsManager.Cleanup();

			stopwatch.Stop();
			Log.Info($"{PluginInfo.PLUGIN_NAME} {PluginInfo.PLUGIN_VERSION} cleaned up in {stopwatch.ElapsedMilliseconds}ms.");

			SingletonHelper.Unassign(ref instance, this);
		}
	}
}
