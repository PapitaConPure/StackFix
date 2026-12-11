using BepInEx;
using BepInEx.Configuration;
using ConfigEntryExt;
using MonoMod.Cil;
using R2API;
using RoR2;
using StackFix.Compat;
using StackFix.Settings;
using StackFix.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StackFix.Items {
	internal abstract class ItemFix: IItemFix, IDisposable {
		private sealed class ExtraFix(Action doFix, Action undoFix) {
			public bool Applied { get; private set; }

			public bool Apply() {
				if(this.Applied)
					return false;

				try {
					doFix?.Invoke();
					this.Applied = true;
					return true;
				} catch(Exception ex) {
					Log.Error($"Failed to apply extra fix: {ex}");
					return false;
				}
			}

			public bool Unapply() {
				if(!this.Applied)
					return false;

				try {
					undoFix?.Invoke();
					this.Applied = false;
					return true;
				} catch(Exception ex) {
					Log.Error($"Failed to unapply extra fix: {ex}");
					return false;
				}
			}
		}

		private readonly List<ExtraFix> extraFixes = [];
		private readonly List<IConfigEntryObserver> itemFixConfigEntries = [];
		private readonly List<LanguageAPI.LanguageOverlay> descriptionOverlays = [];
		private bool hookingFailed;

		public string Name => this.GetType().Name;

		public abstract ItemDef ItemDef { get; }

		public ConfigEntry<bool> FixEnabled { get; protected set; }

		public bool Enabled => StackFixPlugin.Enabled.Value && this.FixEnabled.Value;

		public bool Initialized { get; private set; }

		public bool Applied { get; private set; }

		public void Initialize() {
			if(this.Initialized)
				return;

			Log.Debug($"Listening to general Plugin events from fix \"{this.Name}\"...");
			StackFixPlugin.Enabled.SettingChanged          += this.ConfigEntry_SettingChanged;
			StackFixPlugin.ShowStackingType.SettingChanged += this.ConfigEntry_SettingChanged;
			StackFixPlugin.StackingFormat.SettingChanged   += this.ConfigEntry_SettingChanged;

			Log.Debug($"Listening to particular item config entry changes from fix \"{this.Name}\"...");
			foreach(IConfigEntryChangeObserver configEntry in this.itemFixConfigEntries)
				configEntry.ObserveConfigEntryChanged(this.ConfigEntry_SettingChanged);

			this.Initialized = true;

			try {
				this.UpdateApplied();
			} catch {
				this.Cleanup();
				throw;
			}
		}

		public void Cleanup() {
			if(!this.Initialized)
				return;

			this.UnapplyFix();

			Log.Debug($"Unsubscribing fix \"{this.Name}\" from particular item config entry changes...");
			foreach(IConfigEntryObserver configEntry in this.itemFixConfigEntries) {
				configEntry.UnobserveConfigEntryChanged(this.ConfigEntry_SettingChanged);
				configEntry.UnobserveConfigEntryMigrated(ModSettingsManager.ConfigEntryExt_SettingMigrated);
			}

			Log.Debug($"Unsubscribing fix \"{this.Name}\" from general Plugin events...");
			StackFixPlugin.StackingFormat.SettingChanged   -= this.ConfigEntry_SettingChanged;
			StackFixPlugin.ShowStackingType.SettingChanged -= this.ConfigEntry_SettingChanged;
			StackFixPlugin.Enabled.SettingChanged          -= this.ConfigEntry_SettingChanged;

			this.Initialized = false;
		}

		public abstract void RegisterSettings(BaseUnityPlugin plugin);

		protected ConfigEntry<TValue> RegisterSetting<TValue>(BaseUnityPlugin plugin, ConfigEntryExt<TValue> configEntry)
			where TValue : IComparable {
			configEntry.ObserveConfigEntryMigrated(ModSettingsManager.ConfigEntryExt_SettingMigrated);
			ConfigEntry<TValue> registeredEntry = configEntry.RegisterFor(plugin);
			this.itemFixConfigEntries.Add(configEntry);
			return registeredEntry;
		}

		public void ApplyFix() {
			if(this.Applied)
				return;

			try {
				Log.Debug($"Applying fix \"{this.Name}\" hooks...");
				this.hookingFailed = false;
				this.ApplyHooks();

				if(this.hookingFailed) {
					this.hookingFailed = false;
					Log.Debug($"Failed to apply hooks for fix \"{this.Name}\"...");
					this.UnapplyHooks();
					return;
				}

				Log.Debug($"Applying fix \"{this.Name}\" description overlays...");
				this.ApplyDescriptionOverlays();

				Log.Debug($"Applying fix \"{this.Name}\" extras...");
				this.ApplyExtras();

				if(LookingGlassCompat.Installed) {
					Log.Debug($"Registering LookingGlass stats for \"{this.Name}\", as it is installed...");
					this.RegisterLookingGlassStats();
				}

				Log.Debug($"Fix \"{this.Name}\" has been applied.");
				this.Applied = true;
			} catch {
				try {
					this.InnerUnapplyFix();
				} catch(Exception ex) {
					Log.Error(ex);
				}
				throw;
			}
		}

		public void UnapplyFix() {
			if(!this.Applied)
				return;

			this.InnerUnapplyFix();
		}

		private void InnerUnapplyFix() {
			if(LookingGlassCompat.Installed) {
				Log.Debug($"Unregistering LookingGlass stats for fix \"{this.Name}\", as it is installed...");
				this.UnregisterLookingGlassStats();
			}

			Log.Debug($"Unapplying fix \"{this.Name}\" extras...");
			this.UnapplyExtras();

			Log.Debug($"Unapplying fix \"{this.Name}\" description overlays...");
			this.UnapplyDescriptionOverlays();

			Log.Debug($"Unapplying fix \"{this.Name}\" hooks...");
			this.UnapplyHooks();
			this.hookingFailed = false;

			Log.Debug($"Fix \"{this.Name}\" has been unapplied.");
			this.Applied = false;
		}

		private void ApplyExtras() {
			bool allApplied = true;

			foreach(ExtraFix extraFix in this.extraFixes)
				allApplied &= extraFix.Apply();

			if(!allApplied)
				Log.Warning("Some extra fixes were not applied.");
		}

		private void UnapplyExtras() {
			bool allUnapplied = true;

			foreach(ExtraFix extraFix in this.extraFixes.AsEnumerable().Reverse())
				allUnapplied &= extraFix.Unapply();

			if(!allUnapplied)
				Log.Warning("Some extra fixes were not unapplied.");
		}

		protected void AddExtraFix(Action doFix, Action undoFix = null) {
			if(this.Applied) {
				Log.Error("Cannot add extra sub-fixes while the item fix is applied.");
				return;
			}

			this.extraFixes.Add(new(doFix, undoFix));
		}

		private void ConfigEntry_SettingChanged(object sender, EventArgs e) {
			try {
				this.UpdateApplied();
			} catch(Exception ex) {
				Log.Error($"Failed to update item fix \"{this.Name}\" after setting change: {ex}");
			}
		}

		private void UpdateApplied() {
			if(this.Enabled) {
				if(!this.Applied)
					this.ApplyFix();
				else
					this.ApplyDescriptionOverlays();
			} else if(this.Applied) {
				this.UnapplyFix();
			}
		}

		private void ApplyDescriptionOverlays() {
			this.UnapplyDescriptionOverlays();
			this.descriptionOverlays.AddRange(this.GetDescriptionOverlays());
		}

		private void UnapplyDescriptionOverlays() {
			if(this.descriptionOverlays.Count == 0)
				return;

			foreach(LanguageAPI.LanguageOverlay descToken in this.descriptionOverlays)
				descToken?.Remove();

			this.descriptionOverlays.Clear();
		}

		protected abstract List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays();

		protected abstract void ApplyHooks();

		protected abstract void UnapplyHooks();

		public abstract void RegisterRiskOfOptionsSettings();

		protected abstract void RegisterLookingGlassStats();

		private void UnregisterLookingGlassStats() {
			LookingGlassCompat.RemoveItem(this.ItemDef);
		}

		public void Dispose() {
			this.Cleanup();
		}

		protected void OnILMismatch(ILContext il, string expectedDescription, string methodName) {
			this.hookingFailed = true;

			string message = $"Item fix \"{this.Name}\" will be skipped because it failed to match {expectedDescription} IL in {methodName}.";

			if(StackFixPlugin.DebugLogIL.Value)
				message +=
					$"\n===" +
					$"\n{il}" +
					$"\n===";

			Log.Error(message);
		}
	}
}
