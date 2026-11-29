using BepInEx;
using BepInEx.Configuration;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RoR2;
using RoR2.Items;
using StackFix.Compat;
using StackFix.Exceptions;
using StackFix.Settings;
using StackFix.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static StackFix.Utils.EnumUtils;

namespace StackFix.Items.Impl {
	internal sealed class FaradaySpur: ItemFix {
		private const float VANILLA_MAX_CHARGE_MOVE_SPEED_BASE = 1.6f;
		private const float VANILLA_MAX_CHARGE_JUMP_HEIGHT_BASE = 2f;
		private const float VANILLA_DISCHARGE_DAMAGE_BASE = 4f;
		private const float VANILLA_DISCHARGE_DAMAGE_STACK = 2.8f;
		private const float VANILLA_THRESHOLD_CHARGE_DISCHARGE_DISTANCE_BASE = 5f;
		private const float VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_BASE = 32.3f;
		private const float VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_STACK = 7.5f;
		private const float VANILLA_CHARGE_THRESHOLD_BASE = 0.25f;
		private const float VANILLA_AURA_RADIUS_START_SIZE = 5f;
		private const ItemTag VANILLA_CATEGORY = ItemTag.Damage;

		private ConfigEntry<float> moveSpeedBase;
		private ConfigEntry<float> moveSpeedStack;
		private ConfigEntry<float> jumpHeightBase;
		private ConfigEntry<float> jumpHeightStack;
		private ConfigEntry<float> damageBase;
		private ConfigEntry<float> damageStack;
		private ConfigEntry<float> distanceBase;
		private ConfigEntry<float> distanceStack;
		private ConfigEntry<ModSettings.FaradaySpurCategory> category;

		public override ItemDef ItemDef => DLC3Content.Items.JumpDamageStrike;

		public FaradaySpur() {
			this.AddExtraFix(
				() => {
					this.FixEnabled.SettingChanged += this.OnItemCategoryChanged;
					this.category.SettingChanged += this.OnItemCategoryChanged;
					ItemCatalog.availability.CallWhenAvailable(this.ApplyItemCategory);
				},
				() => {
					this.FixEnabled.SettingChanged -= this.OnItemCategoryChanged;
					this.category.SettingChanged -= this.OnItemCategoryChanged;
				});
		}

		private void OnItemCategoryChanged(object sender, EventArgs e)
			=> this.ApplyItemCategory();

		private void ApplyItemCategory() {
			static ItemTag toItemTag(ModSettings.FaradaySpurCategory v)
				=> EnumToEnum<ModSettings.FaradaySpurCategory, ItemTag>(v);

			IEnumerable<ItemTag> possibleTags
				= GetEnumValues<ModSettings.FaradaySpurCategory>()
					.Select(toItemTag);

			ItemTag newTag = this.FixEnabled.Value
				? toItemTag(this.category.Value)
				: VANILLA_CATEGORY;

			ItemTag[] tags = this.ItemDef.tags;
			for(int i = 0; i < tags.Length; i++) {
				if(possibleTags.Contains(tags[i])) {
					tags[i] = newTag;
					break;
				}
			}

			if(Run.instance)
				PickupDropTable.RegenerateAll(Run.instance);
		}

		public override void RegisterSettings(BaseUnityPlugin plugin) {
			this.FixEnabled      = this.RegisterSetting(plugin, ModSettings.FaradaySpurFixEnabled);
			this.moveSpeedBase   = this.RegisterSetting(plugin, ModSettings.FaradaySpurMoveSpeedBase);
			this.moveSpeedStack  = this.RegisterSetting(plugin, ModSettings.FaradaySpurMoveSpeedStack);
			this.jumpHeightBase  = this.RegisterSetting(plugin, ModSettings.FaradaySpurJumpHeightBase);
			this.jumpHeightStack = this.RegisterSetting(plugin, ModSettings.FaradaySpurJumpHeightStack);
			this.damageBase      = this.RegisterSetting(plugin, ModSettings.FaradaySpurDamageBase);
			this.damageStack     = this.RegisterSetting(plugin, ModSettings.FaradaySpurDamageStack);
			this.distanceBase    = this.RegisterSetting(plugin, ModSettings.FaradaySpurDistanceBase);
			this.distanceStack   = this.RegisterSetting(plugin, ModSettings.FaradaySpurDistanceStack);
			this.category        = this.RegisterSetting(plugin, ModSettings.FaradaySpurSelectedCategory);
		}

		public override void RegisterRiskOfOptionsSettings() {
			RiskOfOptionsCompat.AddCheckboxOption(ModSettings.FaradaySpurFixEnabled);
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurMoveSpeedBase, new(FormatString: "{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurMoveSpeedStack, new(FormatString: "+{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurJumpHeightBase, new(FormatString: "{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurJumpHeightStack, new(FormatString: "+{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurDamageBase, new(FormatString: "{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurDamageStack, new(FormatString: "+{0:0.#}%", Step: 0.5f));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurDistanceBase, new(Suffix: "m"));
			RiskOfOptionsCompat.AddSliderOption(ModSettings.FaradaySpurDistanceStack, new(Prefix: "+", Suffix: "m"));
			RiskOfOptionsCompat.AddChoiceOption(ModSettings.FaradaySpurSelectedCategory);
		}

		public override void RegisterLookingGlassStats() {
			float moveSpeedBase() => this.Enabled ? this.moveSpeedBase.Value * 0.01f : VANILLA_MAX_CHARGE_MOVE_SPEED_BASE;
			float moveSpeedStack() => this.Enabled ? this.moveSpeedStack.Value * 0.01f : 0f;

			float jumpHeightBase() => this.Enabled ? this.jumpHeightBase.Value * 0.01f : VANILLA_MAX_CHARGE_JUMP_HEIGHT_BASE;
			float jumpHeightStack() => this.Enabled ? this.jumpHeightStack.Value * 0.01f : 0f;

			float damageBase() => this.Enabled ? this.damageBase.Value * 0.01f : VANILLA_DISCHARGE_DAMAGE_BASE;
			float damageStack() => this.Enabled ? this.damageStack.Value * 0.01f : VANILLA_DISCHARGE_DAMAGE_STACK;

			float maxDistanceBase() => this.Enabled ? this.distanceBase.Value : VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_BASE;
			float maxDistanceStack() => this.Enabled ? this.distanceStack.Value : VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_STACK;

			LookingGlassCompat.AddItem(this.ItemDef, [
				new("Max Movement Speed",
					LookingGlassCompat.StatType.Utility,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(moveSpeedBase(), moveSpeedStack(), itemCount)),
				new("Max Jump Height",
					LookingGlassCompat.StatType.Utility,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(jumpHeightBase(), jumpHeightStack(), itemCount)),
				new("Discharge Damage",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Percentage,
					itemCount => ItemStacking.Linear(damageBase(), damageStack(), itemCount)),
				new("Max Discharge Distance",
					LookingGlassCompat.StatType.Damage,
					LookingGlassCompat.StatUnits.Meters,
					itemCount => ItemStacking.Linear(maxDistanceBase(), maxDistanceStack(), itemCount)),
			]);
		}

		protected override List<LanguageAPI.LanguageOverlay> GetDescriptionOverlays() {
			bool enabled = this.Enabled;
			float moveSpeedBase      = enabled ? this.moveSpeedBase.Value : VANILLA_MAX_CHARGE_MOVE_SPEED_BASE * 100f;
			float moveSpeedStack     = enabled ? this.moveSpeedStack.Value : 0f;
			float jumpHeightBase     = enabled ? this.jumpHeightBase.Value : VANILLA_MAX_CHARGE_JUMP_HEIGHT_BASE * 100f;
			float jumpHeightStack    = enabled ? this.jumpHeightStack.Value : 0f;
			float damageBase         = enabled ? this.damageBase.Value : VANILLA_DISCHARGE_DAMAGE_BASE * 100f;
			float damageStack        = enabled ? this.damageStack.Value : VANILLA_DISCHARGE_DAMAGE_STACK * 100f;
			float thresDistanceBase  = VANILLA_THRESHOLD_CHARGE_DISCHARGE_DISTANCE_BASE;
			float maxDistanceBase    = enabled ? this.distanceBase.Value : VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_BASE;
			float maxDistanceStack   = enabled ? this.distanceStack.Value : VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_STACK;
			float thresBase          = VANILLA_CHARGE_THRESHOLD_BASE * 100f;
			float thresStack         = 0f;

			LanguageAPI.LanguageOverlay baseDescriptionOverlay = LanguageAPI.AddOverlay(this.ItemDef.descriptionToken,
				$"Moving around builds up {ItD.Utility("charge")}, granting up to " +
				$"{ItD.Utility($"+{ItD.V(moveSpeedBase)}%{ItD.Stack(moveSpeedStack, "+{0:0.##}%")} movement speed")} " +
				$"and {ItD.Utility($"+{ItD.V(jumpHeightBase)}%{ItD.Stack(jumpHeightStack, "+{0:0}%")} jump height")} at 100%. " +
				$"At {ItD.V(thresBase)}%{ItD.Stack(thresStack, "{0:+0.##;-0.##}%")} charge or higher, jumping triggers an " +
				$"{ItD.Damage("explosive discharge")} for {ItD.Damage($"{ItD.V(damageBase)}%{ItD.Stack(damageStack, "+{0:0.##}%")} damage")} " +
				$"in a {ItD.Damage($"{ItD.V(thresDistanceBase)}m")} to {ItD.Damage($"{ItD.V(maxDistanceBase)}m" +
				$"{ItD.Stack(maxDistanceStack, "+{0:0.#}m")}")} area.");

			if(ItemQualitiesCompat.Installed) {
				List<LanguageAPI.LanguageOverlay> qualityOverlays = ItemQualitiesCompat.ApplyQualityDescriptionOverlays(this.ItemDef, [
					new(ItD.Utility("+160% movement speed"),
						ItD.Utility("+{0}%{1} movement speed"),
						ItD.V(moveSpeedBase),
						ItD.Stack(moveSpeedStack, "+{0:0.##}%")),
					new(ItD.Utility("+200% jump height"),
						ItD.Utility("+{0}%{1} jump height"),
						ItD.V(jumpHeightBase),
						ItD.Stack(jumpHeightStack, "+{0:0.##}%")),
					new(ItD.Damage("400% <style=cStack>(+280% per stack)</style> damage"),
						ItD.Damage("{0}%{1} damage"),
						ItD.V(damageBase),
						ItD.Stack(damageStack, "+{0:0.##}%")),
					new("5m to 32.3m <style=cStack>(+7.5m per stack)</style>",
						"{0} to {1}{2}",
						ItD.Damage($"{ItD.V(thresDistanceBase)}m"),
						ItD.Damage($"{ItD.V(maxDistanceBase)}m"),
						ItD.Stack(maxDistanceStack, "+{0:0.#}m")),
				]);
				return [baseDescriptionOverlay, .. qualityOverlays];
			}

			return [baseDescriptionOverlay];
		}

		protected override void ApplyHooks() {
			IL.RoR2.CharacterBody.RecalculateStats += this.CharacterBody_RecalculateStats;
			IL.RoR2.Items.JumpDamageStrikeBodyBehavior.DischargeEffects += this.JumpDamageStrikeBodyBehavior_DischargeEffects;
			IL.RoR2.Items.JumpDamageStrikeBodyBehavior.GetRadius += this.JumpDamageStrikeBodyBehavior_GetRadius;

			Plugin.Enabled.SettingChanged += this.OnBaseDistanceChanged;
			this.FixEnabled.SettingChanged += this.OnBaseDistanceChanged;
			this.distanceBase.SettingChanged += this.OnBaseDistanceChanged;

			this.ApplyBaseDistance();
		}

		protected override void UnapplyHooks() {
			this.UnapplyBaseDistance();

			this.distanceBase.SettingChanged -= this.OnBaseDistanceChanged;
			this.FixEnabled.SettingChanged -= this.OnBaseDistanceChanged;
			Plugin.Enabled.SettingChanged -= this.OnBaseDistanceChanged;

			IL.RoR2.Items.JumpDamageStrikeBodyBehavior.GetRadius -= this.JumpDamageStrikeBodyBehavior_GetRadius;
			IL.RoR2.Items.JumpDamageStrikeBodyBehavior.DischargeEffects -= this.JumpDamageStrikeBodyBehavior_DischargeEffects;
			IL.RoR2.CharacterBody.RecalculateStats -= this.CharacterBody_RecalculateStats;
		}

		private void CharacterBody_RecalculateStats(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After,
				instr => instr.MatchLdsfld<JumpDamageStrikeBodyBehavior>(nameof(JumpDamageStrikeBodyBehavior.MoveSpeedVelocityPerCharge))))
				throw new ILSeekException(il, "MoveSpeedVelocityPerCharge", nameof(CharacterBody.RecalculateStats));

			cursor.Emit(OpCodes.Ldarg_0);
			cursor.EmitDelegate(this.ModifyMoveSpeedPerCharge);

			cursor.Index = 0;
			if(!cursor.TryGotoNext(MoveType.After,
				instr => instr.MatchLdsfld<JumpDamageStrikeBodyBehavior>(nameof(JumpDamageStrikeBodyBehavior.JumpVelocityPerCharge))))
				throw new ILSeekException(il, "JumpVelocityPerCharge", nameof(CharacterBody.RecalculateStats));

			cursor.Emit(OpCodes.Ldarg_0);
			cursor.EmitDelegate(this.ModifyJumpHeightPerCharge);
		}

		private float ModifyMoveSpeedPerCharge(float moveSpeedPerCharge, CharacterBody body) {
			if(!this.Enabled)
				return moveSpeedPerCharge;

			if(body == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody was null when trying to modify Faraday Spur movement speed per charge.");
#endif

				return moveSpeedPerCharge;
			}

			if(body.inventory == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody inventory was null when trying to modify Faraday Spur movement speed per charge.");
#endif

				return moveSpeedPerCharge;
			}

			int itemCount = body.inventory.GetItemCountEffective(DLC3Content.Items.JumpDamageStrike);

			if(itemCount <= 0)
				return moveSpeedPerCharge;

			float baseMaxChargeBuff = this.moveSpeedBase.Value;
			float stackMaxChargeBuff = this.moveSpeedStack.Value;
			float targetMaxChargeBuff = ItemStacking.Linear(baseMaxChargeBuff, stackMaxChargeBuff, itemCount);

			return targetMaxChargeBuff * 0.0001f; //charge is 0-100 too i guess, so divide by 100^2
		}

		private float ModifyJumpHeightPerCharge(float jumpHeightPerCharge, CharacterBody body) {
			if(!this.Enabled)
				return jumpHeightPerCharge;

			if(body == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody was null when trying to modify Faraday Spur jump height per charge.");
#endif

				return jumpHeightPerCharge;
			}

			if(body.inventory == null) {
#if DEBUG
				Plugin.Logging.LogWarning("CharacterBody inventory was null when trying to modify Faraday Spur jump height per charge.");
#endif

				return jumpHeightPerCharge;
			}

			int itemCount = body.inventory.GetItemCountEffective(DLC3Content.Items.JumpDamageStrike);

			if(itemCount <= 0)
				return jumpHeightPerCharge;

			float baseMaxChargeBuff = this.jumpHeightBase.Value;
			float stackMaxChargeBuff = this.jumpHeightStack.Value;
			float targetMaxChargeBuff = ItemStacking.Linear(baseMaxChargeBuff, stackMaxChargeBuff, itemCount);

			return targetMaxChargeBuff * 0.0001f; //charge is 0-100 too i guess, so divide by 100^2
		}

		private void JumpDamageStrikeBodyBehavior_DischargeEffects(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_DISCHARGE_DAMAGE_BASE)))
				throw new ILSeekException(il, "base damage", nameof(JumpDamageStrikeBodyBehavior.DischargeEffects));

			Instruction baseDamageInstr = cursor.Prev;

			cursor.Index = 0;
			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_DISCHARGE_DAMAGE_STACK)))
				throw new ILSeekException(il, "stack damage", nameof(JumpDamageStrikeBodyBehavior.DischargeEffects));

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

		private void JumpDamageStrikeBodyBehavior_GetRadius(ILContext il) {
			ILCursor cursor = new(il);

			if(!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_STACK)))
				throw new ILSeekException(il, "stack distance", nameof(JumpDamageStrikeBodyBehavior.GetRadius));

			cursor.EmitDelegate(this.ModifyStackDistance);
		}

		private float ModifyStackDistance(float stackDistance) {
			if(!this.Enabled)
				return stackDistance;

			return this.distanceStack.Value;
		}

		private void OnBaseDistanceChanged(object sender, EventArgs e)
			=> this.ApplyBaseDistance();

		private void ApplyBaseDistance() {
			if(!this.Enabled) {
				this.UnapplyBaseDistance();
				return;
			}

			//This may reach negative values, because the 32.3m max distance reported by the game is the result of
			//this whole equation: {auraRadiusPerCharge * (charge - 1f) + auraRadiusStartSize + stacks * 7.5f},
			//from which we're trying to solve {auraRadiusStartSize}
			JumpDamageStrikeBodyBehavior.auraRadiusStartSize = this.distanceBase.Value
				- VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_BASE
				+ VANILLA_MAX_CHARGE_DISCHARGE_DISTANCE_STACK //{stacks * 7.5f} | stacks = 1 initially
				+ VANILLA_AURA_RADIUS_START_SIZE;
		}

		private void UnapplyBaseDistance() {
			JumpDamageStrikeBodyBehavior.auraRadiusStartSize = VANILLA_AURA_RADIUS_START_SIZE;
		}
	}
}
