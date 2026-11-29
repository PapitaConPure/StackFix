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

			StackFixPlugin instance = StackFixPlugin.Instance;

			StackFixPlugin.Enabled          = ModSettings.Enabled.RegisterFor(instance);
			StackFixPlugin.ShowStackingType = ModSettings.ShowStackingType.RegisterFor(instance);
			StackFixPlugin.StackingFormat   = ModSettings.StackingFormat.RegisterFor(instance);

			foreach(IItemFix itemFix in ItemFixManager.ItemFixes)
				itemFix.RegisterSettings(instance);

			StackFixPlugin.Megumin = ModSettings.Megumin.RegisterFor(instance);

			StackFixPlugin.Enabled.SettingChanged += Enabled_SettingChanged;
		}

		internal static void Cleanup() {
			StackFixPlugin.Enabled.SettingChanged -= Enabled_SettingChanged;

			DescriptionModifiers.Clear();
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
					"Fully configure the initial effect and stacking of a some items! There's also a few other somethings.");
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
