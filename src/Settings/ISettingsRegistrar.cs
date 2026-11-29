using BepInEx;

namespace StackFix.Settings {
	public interface ISettingsRegistrar {
		void RegisterSettings(BaseUnityPlugin plugin);
		void RegisterRiskOfOptionsSettings();
	}
}
