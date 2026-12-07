using BepInEx.Configuration;
using System;

namespace ConfigEntryExt {
	public interface IEntryConstraint<TValue> where TValue : IComparable {
		AcceptableValueBase AcceptableValue { get; }
		TValue Clamp(TValue value);
		bool IsValid(object value);
	}
}
