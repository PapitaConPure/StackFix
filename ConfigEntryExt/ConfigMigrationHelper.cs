using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace ConfigEntryExt {
	internal static class ConfigMigrationHelper {
		//private Dictionary<ConfigDefinition, string> OrphanedEntries { get; } = ...
		private static readonly PropertyInfo OrphanedEntriesProperty =
			typeof(ConfigFile).GetProperty("OrphanedEntries",
				BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new MissingMemberException(typeof(ConfigFile).FullName, "OrphanedEntries");

		public static bool HasOrphanedEntry(ConfigFile configFile, SectionKeyPair name)
			=> GetOrphanedEntriesFrom(configFile).ContainsKey(name.ToConfigDefinition());

		public static bool TryMigrate(ConfigFile configFile, SectionKeyPair previousName, SectionKeyPair currentName) {
			IDictionary<ConfigDefinition, string> orphanedEntries = GetOrphanedEntriesFrom(configFile);

			ConfigDefinition previousDefinition = previousName.ToConfigDefinition();
			if(!orphanedEntries.TryGetValue(previousDefinition, out string previousValue))
				return false;

			ConfigDefinition currentDefinition = currentName.ToConfigDefinition();
			if(orphanedEntries.ContainsKey(currentDefinition))
				return false;

			orphanedEntries.Remove(previousDefinition);
			orphanedEntries.Add(currentDefinition, previousValue);

			return true;
		}

		public static bool TryRemoveOrphanedEntry(ConfigFile configFile, SectionKeyPair orphanedName) {
			ConfigDefinition orphanedDefinition = orphanedName.ToConfigDefinition();
			if(!GetOrphanedEntriesFrom(configFile).Remove(orphanedDefinition))
				return false;

			configFile.Save();

			return true;
		}

		private static IDictionary<ConfigDefinition, string> GetOrphanedEntriesFrom(ConfigFile configFile)
			=> (IDictionary<ConfigDefinition, string>)OrphanedEntriesProperty.GetValue(configFile);
	}
}
