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
	internal sealed class ChanceDoll: ItemFix {
		private const int VANILLA_CHANCE_BASE_PERCENT = 40;
		private const int VANILLA_CHANCE_STACK_PERCENT = 10;
		private const float VANILLA_CHANCE_BASE = VANILLA_CHANCE_BASE_PERCENT * 0.01f;
		private const float VANILLA_CHANCE_STACK = VANILLA_CHANCE_STACK_PERCENT * 0.01f;
		private const ModSettings.ChanceDollChanceStacking VANILLA_CHANCE_STACK_TYPE
			= ModSettings.ChanceDollChanceStacking.Linear;

		private ConfigEntry<float> chanceBase;
		private ConfigEntry<float> chanceStack;
		private ConfigEntry<ModSettings.ChanceDollChanceStacking> chanceStackType;

		public override ItemDef ItemDef => DLC2Content.Items.ExtraShrineItem;

		public override void RegisterSettings(BaseUnityPlugin plugin) {
			this.FixEnabled      = this.RegisterSetting(plugin, ModSettings.ChanceDollFixEnabled);
			this.chanceBase      = this.RegisterSetting(plugin, ModSettings.ChanceDollChanceBase);
			this.chanceStack     = this.RegisterSetting(plugin, ModSettings.ChanceDollChanceStack);
			this.chanceStackType = this.RegisterSetting(plugin, ModSettings.ChanceDollChanceStackType);
		}

		public override void RegisterRiskOfOptionsSettings() {
			RiskOfOptionsCompat.AddCheckboxOption(ModSettings.ChanceDollFixEnabled);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChanceDollChanceBase, new(Suffix: "%"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.ChanceDollChanceStack, new(Prefix: "+", Suffix: "%"));
			RiskOfOptionsCompat.AddChoiceOption(ModSettings.ChanceDollChanceStackType);
		}

		protected override void RegisterLookingGlassStats() {
			float chanceBase() => this.chanceBase.Value * 0.01f;
			float chanceStack() => this.chanceStack.Value * 0.01f;
			ModSettings.ChanceDollChanceStacking chanceStackType()
				=> this.chanceStackType.Value;

			LookingGlassCompat.AddProcChanceItem(this.ItemDef, [
				new("Chance",
					LookingGlassCompat.StatType.Utility,
					LookingGlassCompat.StatUnits.Percentage,
					(luck, itemCount) => RoR2Utils.LuckChance(luck,
						chanceStackType() switch {
							ModSettings.ChanceDollChanceStacking.Linear
								=> ItemStacking.Linear(chanceBase(), chanceStack(), itemCount),

							ModSettings.ChanceDollChanceStacking.Hyperbolic
								=> ItemStacking.Hyperbolic(chanceBase(), chanceStack(), itemCount),

							_ => chanceBase(),
						})),
			]);
		}

		protected override List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays() {
			float chanceBasePercent           = this.chanceBase.Value;
			float chanceStackPercent          = this.chanceStack.Value;
			ItemStacking.Type chanceStackType = ItemStacking.FromEnum(this.chanceStackType.Value);

			string description =
				$"On Shrine of Chance success, {ItD.Utility($"{ItD.V(chanceBasePercent)}%")}" +
				$"{ItD.Stack<ModSettings.ChanceDollChanceStacking>(chanceStackPercent, chanceStackType, VANILLA_CHANCE_STACK_TYPE)} chance " +
				"to get higher rarity items.";

			LanguageAPI.LanguageOverlay baseDescriptionOverlay = LanguageAPI.AddOverlay(this.ItemDef.descriptionToken, description);

			if(ItemQualitiesCompat.Installed)
				return [baseDescriptionOverlay, .. ItemQualitiesCompat.ApplyQualityDescriptionOverlays(this.ItemDef, description)];

			return [baseDescriptionOverlay];
		}

		protected override void ApplyHooks() {
			IL.RoR2.ShrineChanceBehavior.AddShrineStack += this.ShrineChanceBehavior_AddShrineStack;
		}

		protected override void UnapplyHooks() {
			IL.RoR2.ShrineChanceBehavior.AddShrineStack -= this.ShrineChanceBehavior_AddShrineStack;
		}

		private void ShrineChanceBehavior_AddShrineStack(ILContext il) {
			ILCursor cursor = new(il);

			int itemCountEffectiveLocalIndex = default;
			if(!cursor.TryGotoNext(MoveType.After,
				instr => instr.MatchLdsfld(typeof(DLC2Content.Items), nameof(DLC2Content.Items.ExtraShrineItem)),
				instr => instr.MatchCallOrCallvirt<Inventory>(nameof(Inventory.GetItemCountEffective)),
				instr => instr.MatchStloc(out itemCountEffectiveLocalIndex))) {
				this.LogILMismatch(il, "itemCountEffective assignment", nameof(ShrineChanceBehavior.AddShrineStack));
				return;
			}

			if(!cursor.TryGotoNext(MoveType.Before,
				instr => instr.MatchLdloc(out _),
				instr => instr.MatchCallOrCallvirt(typeof(CharacterBody), "get_master"),
				instr => instr.MatchCallOrCallvirt(typeof(Util).FullName, nameof(Util.CheckRoll)))) {
				this.LogILMismatch(il, "CheckRoll call", nameof(ShrineChanceBehavior.AddShrineStack));
				return;
			}

			if(!cursor.TryGotoPrev(MoveType.After, instr => instr.MatchConvR4())) {
				this.LogILMismatch(il, "jackpot chance f32 conversion", nameof(ShrineChanceBehavior.AddShrineStack));
				return;
			}

			cursor.Emit(OpCodes.Ldloc, itemCountEffectiveLocalIndex);
			cursor.EmitDelegate(this.ModifyJackpotChancePercent);
		}

		private float ModifyJackpotChancePercent(float jackpotChancePercent, int itemCount) {
			if(!this.Enabled || itemCount <= 0)
				return jackpotChancePercent;

			float initialPercent = this.chanceBase.Value;
			float perStackPercent = this.chanceStack.Value;

			return this.chanceStackType.Value switch {
				ModSettings.ChanceDollChanceStacking.Linear
					=> ItemStacking.Linear(initialPercent, perStackPercent, itemCount),

				ModSettings.ChanceDollChanceStacking.Hyperbolic
					=> ItemStacking.HyperbolicPercent(initialPercent, perStackPercent, itemCount),

				_ => initialPercent,
			};
		}
	}
}
