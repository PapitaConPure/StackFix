using ConfigEntryExt;
using RoR2;
using StackFix.Compat;
using StackFix.Items;
using StackFix.Utils;
using System;
using System.Text.RegularExpressions;

namespace StackFix.Settings {
	internal static class ModSettingsManager {
		private static readonly Regex descModifierRegex = new(@"</?style(?:=[^>]*)?>", RegexOptions.Compiled);

		internal static void Initialize() {
			DescriptionModifiers.Register(description => descModifierRegex.Replace(description, ""));

			StackFixPlugin plugin = StackFixPlugin.Instance;

			ModSettings.Enabled.ObserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.ShowStackingType.ObserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.StackingFormat.ObserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.DebugLogIL.ObserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);

			StackFixPlugin.Enabled          = ModSettings.Enabled.RegisterFor(plugin);
			StackFixPlugin.ShowStackingType = ModSettings.ShowStackingType.RegisterFor(plugin);
			StackFixPlugin.StackingFormat   = ModSettings.StackingFormat.RegisterFor(plugin);

			foreach(IItemFix itemFix in ItemFixManager.ItemFixes)
				itemFix.RegisterSettings(plugin);

			StackFixPlugin.DebugLogIL = ModSettings.DebugLogIL.RegisterFor(plugin);
			StackFixPlugin.Megumin = ModSettings.Megumin.RegisterFor(plugin);

			StackFixPlugin.Enabled.SettingChanged += Enabled_SettingChanged;
		}

		internal static void Cleanup() {
			StackFixPlugin.Enabled.SettingChanged -= Enabled_SettingChanged;

			ModSettings.DebugLogIL.UnobserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.StackingFormat.UnobserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.ShowStackingType.UnobserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);
			ModSettings.Enabled.UnobserveConfigEntryMigrated(ConfigEntryExt_SettingMigrated);

			DescriptionModifiers.Clear();
		}

		internal static void ConfigEntryExt_SettingMigrated(
			object sender,
			SectionKeyPair previous,
			SectionKeyPair current) {
			Log.Info($"Migrated setting from '{previous}' to '{current}'.");
		}

		private static void Enabled_SettingChanged(object sender, EventArgs e) {
			if(Run.instance)
				PickupDropTable.RegenerateAll(Run.instance);
		}

		public static bool TryInitializeRiskOfOptions() {
			if(!RiskOfOptionsCompat.Installed)
				return false;

			Log.Debug("Risk Of Options is installed. Trying to initialize support...");

			try {
				RiskOfOptionsCompat.SetModDescription(
					"Fully configure the initial effect and stacking of some items! There's also a few other somethings.");
				RiskOfOptionsCompat.SetModIcon(ModIcon.Load());

				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.Enabled);
				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.ShowStackingType);
				RiskOfOptionsCompat.AddTextInputOption(ModSettings.StackingFormat);

				Log.Debug("Risk Of Options support partially initialized! Awaiting item catalog availability for the rest...");
				return true;
			} catch(Exception ex) {
				Log.Error(ex);
				Log.Warning($"Could not register Risk Of Options settings.");
				return false;
			}
		}

		public static bool TryRegisterRiskOfOptionsItemSettings() {
			if(!RiskOfOptionsCompat.Installed)
				return false;

			Log.Debug("Risk Of Options is installed. Trying to add remaining settings now that the item catalog is available...");

			try {
				ItemFixManager.RegisterRiskOfOptionsSettings();

				RiskOfOptionsCompat.AddCheckboxOption(ModSettings.DebugLogIL);
				RiskOfOptionsCompat.AddChoiceOption(ModSettings.Megumin);

				Log.Debug("Risk Of Options support fully initialized!");
				return true;
			} catch(Exception ex) {
				Log.Error(ex);
				Log.Warning($"Could not register remaining Risk Of Options settings.");
				return false;
			}
		}
	}
}
