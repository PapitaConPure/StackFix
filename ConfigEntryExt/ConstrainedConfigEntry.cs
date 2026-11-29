using BepInEx;
using BepInEx.Configuration;
using System;

namespace ConfigEntryExt {
	public sealed class ConstrainedConfigEntry<TValue, TConstraint>(
		string section,
		string name,
		string description,
		TValue defaultValue,
		TConstraint constraint,
		SectionKeyPair? previousName = null
	): ConfigEntryExt<TValue>(section, name, description, defaultValue, previousName)
		where TValue : IComparable
		where TConstraint : IEntryConstraint<TValue> {
		public TConstraint Constraint { get; } = constraint;

		protected override ConfigEntry<TValue> MaterializeAndBind(BaseUnityPlugin plugin)
			=> plugin.Config.Bind(
				this.Section, this.Name, this.Default,
				new ConfigDescription(this.ModifiedDescription, this.Constraint.AcceptableValue));
	}
}
