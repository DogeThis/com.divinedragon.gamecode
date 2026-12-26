using System.Collections.Generic;
using App;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Combat
{
	// SkillStack and Deco_Skill supply the game's timing, captions and effects.
	// No skill rolls or gameplay stat/damage calculations run in the viewer.
	internal static class ViewerSkills
	{
		// BattleCalculator checks the current attacker's and defender's actions
		// separately. HitBefore, HitAfter and HitAffect only run inside the hit
		// branch. In this viewer each row is an independent simulated exchange.
		internal readonly struct Rule
		{
			private readonly SkillData.Timings timing;
			private readonly SkillData.Actions action;
			private readonly SkillData.Stands stand;
			private readonly SkillData.Targets target;
			private readonly SkillData.Flags flags;

			internal Rule(SkillData.Timings timing, SkillData.Actions action,
				SkillData.Stands stand, SkillData.Targets target, SkillData.Flags flags)
			{
				this.timing = timing;
				this.action = action;
				this.stand = stand;
				this.target = target;
				this.flags = flags;
			}

			internal Rule(SkillData skill) : this(skill.Timing, skill.Action, skill.Stand, skill.Target, skill.Flag) { }

			// Internal helper effects, dance commands and Engage attacks don't
			// represent selectable skills for an ordinary combat exchange.
			private const SkillData.Flags Excluded = SkillData.Flags.Invisible | SkillData.Flags.ExclusiveDance |
				SkillData.Flags.EngageAttack | SkillData.Flags.IgnoreNoEngageAttacking;

			internal bool CombatEffect => timing >= SkillData.Timings.BattleInvoke &&
				timing <= SkillData.Timings.AttackEnd && (flags & Excluded) == 0 &&
				(target == SkillData.Targets.Target || target == SkillData.Targets.Enemy);

			internal bool Allows(ViewerAction row, int side)
			{
				if (!CombatEffect || !CanChoose(row, side)) return false;
				if (side != row.AttackSide)
					return action == SkillData.Actions.Defence && stand != SkillData.Stands.Offence;
				if (action == SkillData.Actions.Defence || stand == SkillData.Stands.Defence) return false;
				// A forced dodge must stay a miss, including when a branch skill
				// would turn that miss into a hit.
				return row.LandsHit || timing <= SkillData.Timings.AttackStart;
			}
		}

		internal static bool CanChoose(ViewerAction row, int side) =>
			row.CanChoosePartner && (side == row.AttackSide || (row.LandsHit && !row.Finisher));

		private static bool Available(string address)
		{
			if (string.IsNullOrEmpty(address)) return true;
			foreach (var locator in Addressables.ResourceLocators)
				if (locator.Locate(address, typeof(GameObject), out var matches) && matches.Count > 0) return true;
			return false;
		}

		// A later live edit can choose a skill that wasn't in the opening row.
		// Hundreds of skills share a handful of prefabs. Register each once,
		// before the normal world preload, never an unavailable address.
		internal static void Preload(AdhocAssetLoader loader)
		{
			var paths = new HashSet<string>();
			foreach (var skill in StructData<SkillData>.GetList())
			{
				if (skill == null || !new Rule(skill).CombatEffect) continue;
				paths.Add(skill.GetCombatActiveEffect());
				paths.Add(skill.GetCombatHitEffect());
			}
			foreach (string path in paths)
				if (!string.IsNullOrEmpty(path) && Available(path)) loader.Add(path);
		}

		internal static SkillStack For(ViewerAction row)
		{
			if (!row.HasSkills) return null;
			var stack = new SkillStack();
			for (int side = 0; side < 2; side++)
			foreach (var id in row.Cue(side).SkillIds)
			{
				var skill = StructData<SkillData>.TryGet(id);
				if (!skill.HasSkillEffect() || !new Rule(skill).Allows(row, side) ||
					!Available(skill.GetCombatActiveEffect()) || !Available(skill.GetCombatHitEffect())) continue;
				stack.PushSkill(skill, side, 1 - side);
			}
			return stack.list.Count == 0 ? null : stack;
		}
	}
}
