using BepInEx.Configuration;
using System;

namespace ConfigEntryExt {
	public readonly record struct SectionKeyPair(string Section, string Key) {
		public static SectionKeyPair From(ConfigDefinition definition)
			=> new(definition.Section, definition.Key);

		public static SectionKeyPair From<TValue>(ConfigEntry<TValue> entry)
			=> From(entry.Definition);

		public static SectionKeyPair From<TValue>(ConfigEntryExt<TValue> entry) where TValue : IComparable
			=> From(entry.ConfigEntry.Definition);

		internal ConfigDefinition ToConfigDefinition()
			=> new(this.Section, this.Key);

		public override string ToString() => $"{this.Section} -> {this.Key}";
	}
}
