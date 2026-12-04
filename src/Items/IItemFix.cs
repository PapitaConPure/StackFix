using RoR2;
using StackFix.Settings;

namespace StackFix.Items {
	internal interface IItemFix: ISettingsRegistrar {
		ItemDef ItemDef { get; }
		bool Initialized { get; }
		void Initialize();
		void Cleanup();
	}
}
