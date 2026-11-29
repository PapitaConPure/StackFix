using StackFix.Settings;

namespace StackFix.Items {
	internal interface IItemFix: ISettingsRegistrar {
		bool Initialized { get; }
		bool Applied { get; }
		void Initialize();
		void Cleanup();
		void ApplyFix();
		void UnapplyFix();
		void RegisterLookingGlassStats();
		void UnregisterLookingGlassStats();
	}
}
