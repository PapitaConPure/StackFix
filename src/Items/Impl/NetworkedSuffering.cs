using BepInEx;
using BepInEx.Configuration;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using RoR2.Items;
using StackFix.Compat;
using StackFix.Settings;
using StackFix.Utils;
using System.Collections.Generic;

namespace StackFix.Items.Impl {
	internal sealed class NetworkedSuffering: ItemFix {
		private const int VANILLA_VIRUS_SPREAD_COUNT_BASE = 4;
		private const int VANILLA_VIRUS_SPREAD_COUNT_STACK = 2;
		private const float VANILLA_VIRUS_DAMAGE_BASE = 0.45f;

		private ConfigEntry<int> spreadBase;
		private ConfigEntry<int> spreadStack;
		private ConfigEntry<float> damageBase;
		private ConfigEntry<float> damageStack;

		public override ItemDef ItemDef => DLC3Content.Items.SharedSuffering;

		public override void RegisterSettings(BaseUnityPlugin plugin) {
			this.FixEnabled  = this.RegisterSetting(plugin, ModSettings.NetworkedSufferingFixEnabled);
			this.spreadBase  = this.RegisterSetting(plugin, ModSettings.NetworkedSufferingSpreadBase);
			this.spreadStack = this.RegisterSetting(plugin, ModSettings.NetworkedSufferingSpreadStack);
			this.damageBase  = this.RegisterSetting(plugin, ModSettings.NetworkedSufferingDamageBase);
			this.damageStack = this.RegisterSetting(plugin, ModSettings.NetworkedSufferingDamageStack);
		}

		public override void RegisterRiskOfOptionsSettings() {
			RiskOfOptionsCompat.AddCheckboxOption(ModSettings.NetworkedSufferingFixEnabled);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.NetworkedSufferingSpreadBase);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.NetworkedSufferingSpreadStack, new(Prefix: "+"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.NetworkedSufferingDamageBase, new(FormatString: "{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.NetworkedSufferingDamageStack, new(Prefix: "+", Suffix: "%"));
		}

		protected override void RegisterLookingGlassStats() {
			int spreadBase() => this.spreadBase.Value;
			int spreadStack() => this.spreadStack.Value;

			float damageBase() => this.damageBase.Value * 0.01f;
			float damageStack() => this.damageStack.Value * 0.01f;

			LookingGlassCompat.AddItem(this.ItemDef, [
				new("Max Infected Enemies Count",
					LookingGlassCompat.StatType.Utility,
					LookingGlassCompat.StatUnits.Number,
					itemCount => ItemStacking.Linear(spreadBase(), spreadStack(), itemCount)),
				new("Damage Sent to Pool",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(damageBase(), damageStack(), itemCount)),
			]);
		}

		protected override List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays() {
			int spreadBase    = this.spreadBase.Value;
			int spreadStack   = this.spreadStack.Value;
			float damageBase  = this.damageBase.Value;
			float damageStack = this.damageStack.Value;

			string description =
				$"Infect up to {ItD.Utility(spreadBase)}{ItD.Stack(spreadStack)} enemies with a computer virus that " +
				$"duplicates {ItD.Damage($"{damageBase}%{ItD.Stack(damageStack, "+{0:0.##}%")} of all damage taken")} and sends it to a " +
				$"global damage pool. Every 3 seconds, ALL infected enemies suffer {ItD.Damage("100% pooled damage")}.";

			LanguageAPI.LanguageOverlay baseDescriptionOverlay = LanguageAPI.AddOverlay(this.ItemDef.descriptionToken, description);

			if(ItemQualitiesCompat.Installed)
				return [baseDescriptionOverlay, .. ItemQualitiesCompat.ApplyQualityDescriptionOverlays(this.ItemDef, description)];

			return [baseDescriptionOverlay];
		}

		protected override void ApplyHooks() {
			IL.RoR2.Items.SharedSufferingItemBehaviour.TryAdd += this.SharedSufferingItemBehaviour_TryAdd;
			IL.RoR2.Items.SharedSufferingItemBehaviour.UpdateStocks += this.SharedSufferingItemBehaviour_UpdateStocks;
			IL.RoR2.SharedSufferingManager.SendToDamagePool += this.SharedSufferingManager_SendToDamagePool;
		}

		protected override void UnapplyHooks() {
			IL.RoR2.SharedSufferingManager.SendToDamagePool -= this.SharedSufferingManager_SendToDamagePool;
			IL.RoR2.Items.SharedSufferingItemBehaviour.UpdateStocks -= this.SharedSufferingItemBehaviour_UpdateStocks;
			IL.RoR2.Items.SharedSufferingItemBehaviour.TryAdd -= this.SharedSufferingItemBehaviour_TryAdd;
		}

		private void SharedSufferingItemBehaviour_TryAdd(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchCall<SharedSufferingItemBehaviour>("get_currentMax"))) {
				this.LogILMismatch(il, "currentMax", nameof(SharedSufferingItemBehaviour.TryAdd));
				return;
			}

			cursor.Emit(OpCodes.Ldarg_0);
			cursor.EmitDelegate(this.ModifyCurrentMax);
		}

		private void SharedSufferingItemBehaviour_UpdateStocks(ILContext il) {
			ILCursor cursor = new(il);

			bool found = false;
			while(cursor.TryGotoNext(MoveType.After, instr => instr.MatchCall<SharedSufferingItemBehaviour>("get_currentMax"))) {
				cursor.Emit(OpCodes.Ldarg_0);
				cursor.EmitDelegate(this.ModifyCurrentMax);
				found = true;
			}

			if(!found)
				this.LogILMismatch(il, "currentMax", nameof(SharedSufferingItemBehaviour.UpdateStocks));
		}

		private int ModifyCurrentMax(int currentMax, SharedSufferingItemBehaviour self) {
			if(self == null) {
				Log.WarningIfDebug("ModifyCurrentMax was null when trying to modify Networked Suffering current max spread.");
				return currentMax;
			}

			int initial = this.spreadBase.Value;
			int perStack = this.spreadStack.Value;

			return ItemStacking.Linear(initial, perStack, self.stack);
		}

		private void SharedSufferingManager_SendToDamagePool(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdfld<SharedSufferingManager>("_damageSentToPool"))) {
				this.LogILMismatch(il, "_damageSentToPool", nameof(SharedSufferingManager.SendToDamagePool));
				return;
			}

			cursor.Emit(OpCodes.Ldarg_1);
			cursor.EmitDelegate(this.ModifyDamageFactor);
		}

		private float ModifyDamageFactor(float damageFactor, DamageReport damageReport) {
			if(!this.Enabled)
				return damageFactor;

			if(damageReport == null) {
				Log.WarningIfDebug("DamageReport was null when trying to modify Networked Suffering pooled damage factor.");
				return damageFactor;
			}

			CharacterBody victim = damageReport.victimBody;

			if(victim == null) {
				Log.WarningIfDebug("DamageReport victimBody was null when trying to modify Networked Suffering pooled damage factor.");
				return damageFactor;
			}

			SharedSufferingBuffController buffController = victim.GetComponent<SharedSufferingBuffController>();

			CharacterBody attacker = buffController?.attacker;

			int itemCount = attacker?.inventory?.GetItemCountEffective(DLC3Content.Items.SharedSuffering) ?? 0;

			if(itemCount <= 0)
				return damageFactor;

			float initial = this.damageBase.Value;
			float perStack = this.damageStack.Value;
			float totalPercent = ItemStacking.Linear(initial, perStack, itemCount);

			return totalPercent * 0.01f;
		}
	}
}
