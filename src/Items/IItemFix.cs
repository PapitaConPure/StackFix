using RoR2;
using StackFix.Settings;

namespace StackFix.Items {
	internal interface IItemFix: ISettingsRegistrar {
		bool Applied { get; }
		void ApplyFix();
		void UnapplyFix();
		void RegisterLookingGlassStats();
		void UnregisterLookingGlassStats();
	}
}
