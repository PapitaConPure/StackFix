using BepInEx.Logging;
using System.Diagnostics;

namespace StackFix.Utils {
	internal static class Log {
		private static ManualLogSource LogSource;

		public static void Initialize(ManualLogSource source) {
			LogSource = source;
		}

		[Conditional("DEBUG")]
		public static void Debug(object data) {
#if DEBUG
			LogSource.LogDebug(data);
#endif
		}

		public static void Info(object data) {
			LogSource.LogInfo(data);
		}

		public static void Warning(object data) {
			LogSource.LogWarning(data);
		}

		[Conditional("DEBUG")]
		public static void WarningIfDebug(object data) {
#if DEBUG
			LogSource.LogWarning(data);
#endif
		}

		public static void Error(object data) {
			LogSource.LogError(data);
		}

		public static void Fatal(object data) {
			LogSource.LogFatal(data);
		}
	}
}
