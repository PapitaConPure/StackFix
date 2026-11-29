using BepInEx;
using BepInEx.Configuration;
using ConfigEntryExt;
using R2API;
using RoR2;
using StackFix.Compat;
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

				doFix?.Invoke();
				return this.Applied = true;
			}

			public bool Unapply() {
				if(!this.Applied)
					return false;

				undoFix?.Invoke();
				return this.Applied = false;
			}
		}

		private readonly List<ExtraFix> extraFixes = [];
		private readonly List<IConfigEntryChangeObserver> itemFixConfigEntries = [];
		private readonly List<LanguageAPI.LanguageOverlay> descriptionOverlays = [];

		public abstract ItemDef ItemDef { get; }

		public ConfigEntry<bool> FixEnabled { get; protected set; }

		public bool Enabled => Plugin.Enabled.Value && this.FixEnabled.Value;

		public bool Initialized { get; private set; }

		public bool Applied { get; private set; }

		public void Initialize() {
			if(this.Initialized)
				return;

#if DEBUG
			string name = this.GetType().Name;
			Plugin.Logging.LogDebug($"Listening to general Plugin events from fix '{name}'...");
#endif
			Plugin.Enabled.SettingChanged          += this.ConfigEntry_SettingChanged;
			Plugin.ShowStackingType.SettingChanged += this.ConfigEntry_SettingChanged;
			Plugin.StackingFormat.SettingChanged   += this.ConfigEntry_SettingChanged;

#if DEBUG
			Plugin.Logging.LogDebug($"Registering fix '{name}' config entries...");
#endif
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

			this.Initialized = false;

#if DEBUG
			string name = this.GetType().Name;
			Plugin.Logging.LogDebug($"Unsubscribing fix '{name}' from general Plugin events...");
#endif
			Plugin.Enabled.SettingChanged          -= this.ConfigEntry_SettingChanged;
			Plugin.ShowStackingType.SettingChanged -= this.ConfigEntry_SettingChanged;
			Plugin.StackingFormat.SettingChanged   -= this.ConfigEntry_SettingChanged;

#if DEBUG
			Plugin.Logging.LogDebug($"Unregistering fix '{name}' config entries...");
#endif
			foreach(IConfigEntryChangeObserver configEntry in this.itemFixConfigEntries)
				configEntry.UnobserveConfigEntryChanged(this.ConfigEntry_SettingChanged);

			this.UnapplyFix();
		}

		public abstract void RegisterSettings(BaseUnityPlugin plugin);

		protected ConfigEntry<T> RegisterSetting<T>(BaseUnityPlugin plugin, ConfigEntryExt<T> configEntry) where T : IComparable {
			ConfigEntry<T> registeredEntry = configEntry.RegisterFor(plugin);
			this.itemFixConfigEntries.Add(configEntry);
			return registeredEntry;
		}

		public void ApplyFix() {
			if(this.Applied)
				return;

			try {
#if DEBUG
				string name = this.GetType().Name;
				Plugin.Logging.LogDebug($"Applying fix '{name}' hooks...");
#endif
				this.ApplyHooks();

#if DEBUG
				Plugin.Logging.LogDebug($"Applying fix '{name}' description overlays...");
#endif
				this.ApplyDescriptionOverlays();

#if DEBUG
				Plugin.Logging.LogDebug($"Applying fix '{name}' extras...");
#endif
				this.ApplyExtras();

				if(LookingGlassCompat.Installed) {
#if DEBUG
					Plugin.Logging.LogDebug($"Registering LookingGlass stats for '{name}', as it is installed...");
#endif
					this.RegisterLookingGlassStats();
				}

#if DEBUG
				Plugin.Logging.LogDebug($"Fix '{name}' has been applied.");
#endif
				this.Applied = true;
			} catch {
				try {
					this.InnerUnapplyFix();
				} catch(Exception ex) {
					Plugin.Logging.LogError(ex);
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
#if DEBUG
			string name = this.GetType().Name;
#endif

			if(LookingGlassCompat.Installed) {
#if DEBUG
				Plugin.Logging.LogDebug($"Unregistering LookingGlass stats for fix '{name}', as it is installed...");
#endif
				this.UnregisterLookingGlassStats();
			}

#if DEBUG
			Plugin.Logging.LogDebug($"Unapplying fix '{name}' extras...");
#endif
			this.TryUnapplyExtras();

#if DEBUG
			Plugin.Logging.LogDebug($"Unapplying fix '{name}' description overlays...");
#endif
			this.UnapplyDescriptionOverlays();

#if DEBUG
			Plugin.Logging.LogDebug($"Unapplying fix '{name}' hooks...");
#endif
			this.UnapplyHooks();

#if DEBUG
			Plugin.Logging.LogDebug($"Fix '{name}' has been unapplied.");
#endif
			this.Applied = false;
		}

		private void ApplyExtras() {
			foreach(ExtraFix extraFix in this.extraFixes)
				extraFix.Apply();
		}

		private void TryUnapplyExtras() {
			foreach(ExtraFix extraFix in this.extraFixes.AsEnumerable().Reverse())
				try {
					extraFix.Unapply();
				} catch(Exception ex) {
					Plugin.Logging.LogError(ex);
				}
		}

		protected void AddExtraFix(Action doFix, Action undoFix = null) {
			this.extraFixes.Add(new(doFix, undoFix));
		}

		private void ConfigEntry_SettingChanged(object sender, EventArgs e) => this.UpdateApplied();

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
	}
}
