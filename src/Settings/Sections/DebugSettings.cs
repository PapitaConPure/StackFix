using ConfigEntryExt;

namespace StackFix.Settings {
	internal static partial class ModSettings {
		public static readonly ConfigEntryExt<bool> DebugLogIL = new(
			section: "Debug",
			name: "Log IL on Mismatch Error",
			description: Paragraph(
				"Logs the hooked method's IL when an IL mismatch occurs during the hooking process.",
				NoVanilla()),
			defaultValue: false);
	}
}
