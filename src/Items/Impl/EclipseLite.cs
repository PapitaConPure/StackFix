using BepInEx;
using BepInEx.Configuration;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using StackFix.Compat;
using StackFix.Exceptions;
using StackFix.Settings;
using StackFix.Utils;
using System.Collections.Generic;

namespace StackFix.Items.Impl {
	internal sealed class EclipseLite: ItemFix {
		private const float VANILLA_BARRIER_BASE = 0.01f;
		private const float VANILLA_BARRIER_STACK = 0.0025f;

		private ConfigEntry<float> barrierBase;
		private ConfigEntry<float> barrierStack;
		private ConfigEntry<ModSettings.EclipseLiteBarrierStacking> barrierStackType;

		public override ItemDef ItemDef => DLC3Content.Items.BarrierOnCooldown;

		public override void RegisterSettings(BaseUnityPlugin plugin) {
			this.FixEnabled       = this.RegisterSetting(plugin, ModSettings.EclipseLiteFixEnabled);
			this.barrierBase      = this.RegisterSetting(plugin, ModSettings.EclipseLiteBarrierBase);
			this.barrierStack     = this.RegisterSetting(plugin, ModSettings.EclipseLiteBarrierStack);
			this.barrierStackType = this.RegisterSetting(plugin, ModSettings.EclipseLiteBarrierStackType);
		}

		public override void RegisterRiskOfOptionsSettings() {
			RiskOfOptionsCompat.AddCheckboxOption(ModSettings.EclipseLiteFixEnabled);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.EclipseLiteBarrierBase, new(Suffix: "%"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.EclipseLiteBarrierStack, new(Prefix: "+", Suffix: "%"));
			RiskOfOptionsCompat.AddChoiceOption(ModSettings.EclipseLiteBarrierStackType);
		}

		protected override void RegisterLookingGlassStats() {
			float barrierBase() => this.Enabled ? this.barrierBase.Value * 0.01f : VANILLA_BARRIER_BASE;
			float barrierStack() => this.Enabled ? this.barrierStack.Value * 0.01f : VANILLA_BARRIER_STACK;
			ModSettings.EclipseLiteBarrierStacking barrierStackType()
				=> this.Enabled ? this.barrierStackType.Value : ModSettings.EclipseLiteBarrierStacking.Linear;

			LookingGlassCompat.AddItem(this.ItemDef, [
				new("Barrier per Cooldown Second",
					LookingGlassCompat.StatType.Healing,
					LookingGlassCompat.StatUnits.PercentHealth,
					itemCount => barrierStackType() switch {
						ModSettings.EclipseLiteBarrierStacking.Linear
							=> ItemStacking.Linear(barrierBase(), barrierStack(), itemCount),

						ModSettings.EclipseLiteBarrierStacking.Hyperbolic
							=> ItemStacking.Hyperbolic(barrierBase(), barrierStack(), itemCount),

						_ => barrierBase(),
					}),
			]);
		}

		protected override List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays() {
			bool enabled = this.Enabled;
			float barrierBasePercent           = enabled ? this.barrierBase.Value : VANILLA_BARRIER_BASE * 100f;
			float barrierStackPercent          = enabled ? this.barrierStack.Value : VANILLA_BARRIER_STACK * 100f;
			ItemStacking.Type barrierStackType = enabled ? ItemStacking.FromEnum(this.barrierStackType.Value) : ItemStacking.Type.Linear;

			string description =
				$"When a skill comes off cooldown, gain a {ItD.Damage("temporary barrier")} for {ItD.Healing($"{ItD.V(barrierBasePercent)}%")}" +
				$"{ItD.Stack(barrierStackPercent, barrierStackType, "{0:+0.##;-0.##}%", ItemStacking.Type.Linear)} " +
				"of your maximum health per second of the skill's base cooldown.";

			LanguageAPI.LanguageOverlay baseDescriptionOverlay = LanguageAPI.AddOverlay(this.ItemDef.descriptionToken, description);

			if(ItemQualitiesCompat.Installed)
				return [baseDescriptionOverlay, .. ItemQualitiesCompat.ApplyQualityDescriptionOverlays(this.ItemDef, description)];

			return [baseDescriptionOverlay];
		}

		protected override void ApplyHooks() {
			IL.RoR2.CharacterBody.OnSkillCooldown += this.CharacterBody_OnSkillCooldown;
		}

		protected override void UnapplyHooks() {
			IL.RoR2.CharacterBody.OnSkillCooldown -= this.CharacterBody_OnSkillCooldown;
		}

		private void CharacterBody_OnSkillCooldown(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After,
				instr => instr.MatchLdsfld(typeof(DLC3Content.Items), nameof(DLC3Content.Items.BarrierOnCooldown)),
				instr => instr.MatchCallOrCallvirt<Inventory>(nameof(Inventory.GetItemCountEffective))))
				throw new ILSeekException(il, "Eclipse Lite item count", nameof(CharacterBody.OnSkillCooldown));

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_BARRIER_BASE)))
				throw new ILSeekException(il, "base barrier", nameof(CharacterBody.OnSkillCooldown));

			Instruction baseBarrierInstr = cursor.Prev;

			cursor.Index = 0;
			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_BARRIER_STACK)))
				throw new ILSeekException(il, "stack barrier", nameof(CharacterBody.OnSkillCooldown));

			cursor.EmitDelegate(this.NullifyVanillaStackBarrierFactor);

			cursor.Goto(baseBarrierInstr, MoveType.After);
			cursor.Emit(OpCodes.Ldarg_0);
			cursor.EmitDelegate(this.ModifyBaseBarrierFactor);
		}

		private float ModifyBaseBarrierFactor(float baseBarrierFactor, CharacterBody body) {
			if(!this.Enabled)
				return baseBarrierFactor;

			if(body == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody was null when trying to modify Eclipse Lite initial barrier factor.");
#endif

				return baseBarrierFactor;
			}

			if(body.inventory == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody inventory was null when trying to modify Eclipse Lite initial barrier factor.");
#endif

				return baseBarrierFactor;
			}

			int itemCount = body.inventory.GetItemCountEffective(DLC3Content.Items.BarrierOnCooldown);

			if(itemCount <= 0)
				return baseBarrierFactor;

			float initial = this.barrierBase.Value * 0.01f;
			float perStack = this.barrierStack.Value * 0.01f;

			return this.barrierStackType.Value switch {
				ModSettings.EclipseLiteBarrierStacking.Linear
					=> ItemStacking.Linear(initial, perStack, itemCount),

				ModSettings.EclipseLiteBarrierStacking.Hyperbolic
					=> ItemStacking.Hyperbolic(initial, perStack, itemCount),

				_ => baseBarrierFactor,
			};
		}

		private float NullifyVanillaStackBarrierFactor(float stackBarrierFactor)
			=> this.Enabled ? 0f : stackBarrierFactor;
	}
}
