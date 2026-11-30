using RoR2;
using StackFix.Settings;

namespace StackFix.Items {
	internal interface IItemFix: ISettingsRegistrar {
		ItemDef ItemDef { get; }
		bool Initialized { get; }
		bool Applied { get; }
		void Initialize();
		void Cleanup();
		void ApplyFix();
		void UnapplyFix();
	}
}
