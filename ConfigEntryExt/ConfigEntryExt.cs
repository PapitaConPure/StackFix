using BepInEx;
using BepInEx.Configuration;
using System;

namespace ConfigEntryExt {
	public class ConfigEntryExt<TValue>(
		string section,
		string name,
		string description,
		TValue defaultValue,
		SectionKeyPair? previousName = null)
		: IConfigEntryObserver
		where TValue : IComparable {
		internal event SettingMigratedEventHandler SettingMigrated;

		public string Section => this.FullName.Section;

		public string Name => this.FullName.Key;

		public string Description { get; } = description;

		public string ModifiedDescription => DescriptionModifiers.Apply(this.Description);

		public TValue Default { get; } = defaultValue;

		public SectionKeyPair FullName { get; } = new(section, name);

		public SectionKeyPair? PreviousName { get; } = previousName;

		public ConfigEntry<TValue> ConfigEntry { get; private set; }

		public ConfigEntry<TValue> RegisterFor(BaseUnityPlugin plugin) {
			if(plugin.Config.ContainsKey(new ConfigDefinition(this.Section, this.Name)))
				throw new InvalidOperationException($"Key '{this.Name}' in section '{this.Section}' already exists.");

			bool migratedEntry = this.PreviousName.HasValue
				&& this.TryMigrate(plugin.Config);

			this.ConfigEntry = this.MaterializeAndBind(plugin);

			if(migratedEntry)
				this.OnSettingMigrated(this.PreviousName.Value);

			return this.ConfigEntry;
		}

		private bool TryMigrate(ConfigFile configFile) {
			SectionKeyPair previousName = this.PreviousName.Value;

			bool hasCurrentOrphanedEntry = ConfigMigrationHelper.HasOrphanedEntry(configFile, this.FullName);

			bool migratedEntry = !hasCurrentOrphanedEntry
				&& ConfigMigrationHelper.TryMigrate(configFile, previousName, this.FullName);

			bool removedPreviousEntry = hasCurrentOrphanedEntry
				&& ConfigMigrationHelper.TryRemoveOrphanedEntry(configFile, previousName);

			if(migratedEntry || removedPreviousEntry)
				configFile.Save();

			return migratedEntry;
		}

		protected virtual ConfigEntry<TValue> MaterializeAndBind(BaseUnityPlugin plugin)
			=> plugin.Config.Bind(
				this.Section, this.Name, this.Default,
				new ConfigDescription(this.ModifiedDescription, null));

		public void ObserveConfigEntryChanged(EventHandler handler) {
			this.ConfigEntry.SettingChanged += handler;
		}

		public void UnobserveConfigEntryChanged(EventHandler handler) {
			this.ConfigEntry.SettingChanged -= handler;
		}

		public void ObserveConfigEntryMigrated(SettingMigratedEventHandler handler) {
			this.SettingMigrated += handler;
		}

		public void UnobserveConfigEntryMigrated(SettingMigratedEventHandler handler) {
			this.SettingMigrated -= handler;
		}

		private void OnSettingMigrated(SectionKeyPair previous) {
			this.SettingMigrated?.Invoke(this, previous, this.FullName);
		}
	}
}
