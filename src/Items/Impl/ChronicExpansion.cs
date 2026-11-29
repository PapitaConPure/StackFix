using BepInEx;
using BepInEx.Configuration;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using StackFix.Compat;
using StackFix.Settings;
using StackFix.Utils;
using System.Collections.Generic;

namespace StackFix.Items.Impl {
	internal sealed class ChronicExpansion: ItemFix {
		private const float VANILLA_DAMAGE_BASE = 0.035f;
		private const float VANILLA_DAMAGE_STACK = 0.01f;
		private const int VANILLA_COMBO_MAX_BASE = 10;
		private const int VANILLA_COMBO_MAX_STACK = 5;
		private const float VANILLA_DURATION_BASE = 7;

		private ConfigEntry<float> damageBase;
		private ConfigEntry<float> damageStack;
		private ConfigEntry<int> comboMaxBase;
		private ConfigEntry<int> comboMaxStack;

		public override ItemDef ItemDef => DLC2Content.Items.IncreaseDamageOnMultiKill;

		public override void RegisterSettings(BaseUnityPlugin plugin) {
			this.FixEnabled  = this.RegisterSetting(plugin, ModSettings.ChronicExpansionFixEnabled);
			this.damageBase  = this.RegisterSetting(plugin, ModSettings.ChronicExpansionDamageBase);
			this.damageStack = this.RegisterSetting(plugin, ModSettings.ChronicExpansionDamageStack);
			this.comboMaxBase  = this.RegisterSetting(plugin, ModSettings.ChronicExpansionComboMaxBase);
			this.comboMaxStack = this.RegisterSetting(plugin, ModSettings.ChronicExpansionComboMaxStack);
		}

		public override void RegisterRiskOfOptionsSettings() {
			RiskOfOptionsCompat.AddCheckboxOption(ModSettings.ChronicExpansionFixEnabled);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChronicExpansionDamageBase, new(FormatString: "{0:0.##}%"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChronicExpansionDamageStack, new(FormatString: "+{0:0.##}%"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChronicExpansionComboMaxBase);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChronicExpansionComboMaxStack, new(Prefix: "+"));
		}

		protected override void RegisterLookingGlassStats() {
			float damageBase() => this.damageBase.Value * 0.01f;
			float damageStack() => this.damageStack.Value * 0.01f;

			int comboMaxBase() => this.comboMaxBase.Value;
			int comboMaxStack() => this.comboMaxStack.Value;

			LookingGlassCompat.AddItem(this.ItemDef, [
				new("Damage per Kill",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(damageBase(), damageStack(), itemCount)),
				new("Max Damage Increase",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(damageBase(), damageStack(), itemCount)
							   * ItemStacking.Linear(comboMaxBase(), comboMaxStack(), itemCount)),
				new("Max Combo",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Number,
					itemCount => ItemStacking.Linear(comboMaxBase(), comboMaxStack(), itemCount)),
			]);
		}

		protected override List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays() {
			float damageBasePercent  = this.damageBase.Value;
			float damageStackPercent = this.damageStack.Value;
			int comboMaxBase         = this.comboMaxBase.Value;
			int comboMaxStack        = this.comboMaxStack.Value;
			float durationBase       = VANILLA_DURATION_BASE;

			LanguageAPI.LanguageOverlay baseDescriptionOverlay = LanguageAPI.AddOverlay(this.ItemDef.descriptionToken,
				$"Killing an enemy increases your damage by {ItD.Damage($"{ItD.V(damageBasePercent)}%")}" +
				$"{ItD.Stack(damageStackPercent, "+{0:0.##}%")}, up to {ItD.Utility(comboMaxBase)}{ItD.Stack(comboMaxStack)}, " +
				$"for {ItD.Utility($"{ItD.V(durationBase)}s")}. Dealing damage refreshes the timer.");

			if(ItemQualitiesCompat.Installed) {
				List<LanguageAPI.LanguageOverlay> qualityOverlays = ItemQualitiesCompat.ApplyQualityDescriptionOverlays(this.ItemDef, [
					new($"{ItD.Damage("3.5%")} {ItD.Stack("(+1% per stack)")}",
						$"{ItD.Damage($"{ItD.V(damageBasePercent)}%")}{ItD.Stack(damageStackPercent, "+{0:0.##}%")}"),
					new($"{ItD.Utility(10)} {ItD.Stack("(+5 per stack)")}",
						$"{ItD.Utility(comboMaxBase)}{ItD.Stack(comboMaxStack)}"),
				]);
				return [baseDescriptionOverlay, .. qualityOverlays];
			}

			return [baseDescriptionOverlay];
		}

		protected override void ApplyHooks() {
			IL.RoR2.CharacterBody.GetIncreasedDamageFromMultiKillBuffsForCharacter += this.CharacterBody_GetIncreasedDamageFromMultiKillBuffsForCharacter;
			IL.RoR2.CharacterBody.GetMaxIncreasedDamageMultiKillBuffsForCharacter += this.CharacterBody_GetMaxIncreasedDamageMultiKillBuffsForCharacter;
		}

		protected override void UnapplyHooks() {
			IL.RoR2.CharacterBody.GetMaxIncreasedDamageMultiKillBuffsForCharacter -= this.CharacterBody_GetMaxIncreasedDamageMultiKillBuffsForCharacter;
			IL.RoR2.CharacterBody.GetIncreasedDamageFromMultiKillBuffsForCharacter -= this.CharacterBody_GetIncreasedDamageFromMultiKillBuffsForCharacter;
		}

		private void CharacterBody_GetIncreasedDamageFromMultiKillBuffsForCharacter(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_DAMAGE_BASE))) {
				this.LogILMismatch(il, "base damage", nameof(CharacterBody.GetIncreasedDamageFromMultiKillBuffsForCharacter));
				return;
			}

			Instruction baseDamageInstr = cursor.Prev;

			cursor.Index = 0;
			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_DAMAGE_STACK))) {
				this.LogILMismatch(il, "stack damage", nameof(CharacterBody.GetIncreasedDamageFromMultiKillBuffsForCharacter));
				return;
			}

			cursor.EmitDelegate(this.ModifyStackDamage);

			cursor.Goto(baseDamageInstr, MoveType.After);
			cursor.EmitDelegate(this.ModifyBaseDamage);
		}

		private float ModifyBaseDamage(float baseDamage) {
			if(!this.Enabled)
				return baseDamage;

			return this.damageBase.Value * 0.01f;
		}

		private float ModifyStackDamage(float stackDamage) {
			if(!this.Enabled)
				return stackDamage;

			return this.damageStack.Value * 0.01f;
		}

		private void CharacterBody_GetMaxIncreasedDamageMultiKillBuffsForCharacter(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_COMBO_MAX_BASE))) {
				this.LogILMismatch(il, "base max combo", nameof(CharacterBody.GetMaxIncreasedDamageMultiKillBuffsForCharacter));
				return;
			}

			Instruction baseComboInstr = cursor.Prev;

			cursor.Index = 0;
			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_COMBO_MAX_STACK))) {
				this.LogILMismatch(il, "stack max combo", nameof(CharacterBody.GetMaxIncreasedDamageMultiKillBuffsForCharacter));
				return;
			}

			cursor.EmitDelegate(this.ModifyStackMaxCombo);

			cursor.Goto(baseComboInstr, MoveType.After);
			cursor.EmitDelegate(this.ModifyBaseMaxCombo);
		}

		private float ModifyBaseMaxCombo(float baseMaxCombo) {
			if(!this.Enabled)
				return baseMaxCombo;

			return this.comboMaxBase.Value;
		}

		private float ModifyStackMaxCombo(float stackMaxCombo) {
			if(!this.Enabled)
				return stackMaxCombo;

			return this.comboMaxStack.Value;
		}
	}
}
