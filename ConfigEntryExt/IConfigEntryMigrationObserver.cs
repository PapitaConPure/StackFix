namespace ConfigEntryExt {
	public delegate void SettingMigratedEventHandler(
		object sender,
		SectionKeyPair previous,
		SectionKeyPair current);

	public interface IConfigEntryMigrationObserver {
		void ObserveConfigEntryMigrated(SettingMigratedEventHandler handler);
		void UnobserveConfigEntryMigrated(SettingMigratedEventHandler handler);
	}
}
