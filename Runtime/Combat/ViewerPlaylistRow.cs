using System;
using System.Collections.Generic;
using Combat.CombatViewerExMethods;
using UnityEngine;

namespace Combat
{
	// A cue either follows the fighter's current AnimSet or pins one particular
	// clip. Keep this distinction even if Unity loses the reference to a file.
	[Serializable]
	internal struct ViewerCue
	{
		public string Action;
		public bool Grandew;
		public bool Pinned;
		public AnimationClip Clip;
		public string Take;
		public string[] Skills;

		internal bool Automatic => string.IsNullOrEmpty(Action);
		internal string Slot(int side) => Grandew ? (side == 0 ? "PGrandew" : "EGrandew") : Side.ToName(side);
		internal string[] SkillIds => Skills ?? Array.Empty<string>();
		internal bool Attack => !Automatic && ActS2I.IsAttack(Action);
		internal bool Reaction => !Automatic && ActS2I.IsDamageGroup(Action);
		internal int HashCode
		{
			get
			{
				if (Automatic) return 0;
				switch (Action)
				{
					case "IdleNormal": case "IdleDying": return Hash.Idle;
					case "HoveringLoop": return Hash.HoveringLoop;
				}
				return Action.ToTableIndex() >= 0 ? Action.ToHash() : Hash.ToHash(Action);
			}
		}

		internal ViewerCue With(string action, AnimationClip clip = null, string take = null, bool grandew = false)
		{
			return new ViewerCue { Action = action, Pinned = clip, Clip = clip, Take = take,
				Grandew = grandew, Skills = Skills };
		}
	}

	[Serializable]
	internal sealed partial class ViewerAction
	{
		[SerializeField] private ViewerCue player, enemy;
		[SerializeField] private int actorSide;
		[SerializeField] private bool chain;
		[SerializeField] private bool runIn;
		[SerializeField] private int startingGap;

		internal const int RunInGap = 12;
		internal bool IsRun => Cue(actorSide).Pinned && (Action == "RunStart" || Action == "RunLoop");
		internal bool RunIn => runIn && IsRun;
		internal int StartingGap => startingGap;

		// A run is still pinned to its movement slot. Stage the attack separately
		// so that combat controls travel, timing and the opponent's response.
		internal void SetRunIn(bool enabled)
		{
			if (!IsRun || !Partner.Automatic || HasSkills)
				throw new InvalidOperationException("Choose a run with an automatic partner.");
			runIn = enabled;
			Exchange = enabled;
			startingGap = enabled ? RunInGap : 0;
		}

		internal void SetStartingGap(int units)
		{
			if (units < 0 || units > 20 || (units > 0 && (Solo || RequiresScript)))
				throw new ArgumentException("Choose a starting distance for a standard exchange.");
			startingGap = units;
		}

		public int ActorSide => actorSide;
		public int AttackSide => Cue(actorSide).Reaction ? 1 - actorSide : actorSide;
		public string Slot => SlotFor(ActorSide);
		public string Action => Cue(ActorSide).Action;
		public AnimationClip Clip => Cue(ActorSide).Clip;
		public string Take => Cue(ActorSide).Take;
		internal string SlotFor(int side) => Cue(side).Slot(side);
		internal ViewerCue Cue(int side) => side == 0 ? player : enemy;
		private ViewerCue Partner => Cue(1 - actorSide);
		private int hash => Cue(actorSide).HashCode;
		internal int PartnerOverride => Partner.HashCode;
		internal bool Chain => chain;
		internal bool HasSkills => player.SkillIds.Length + enemy.SkillIds.Length > 0;
		internal bool LandsHit
		{
			get
			{
				string response = Cue(1 - AttackSide).Action ?? "";
				return CanChoosePartner && !response.IsEvade() && !response.IsGuard() && !response.IsParry();
			}
		}
		internal bool RequiresScript => chain || (!player.Pinned && !enemy.Pinned && Cue(AttackSide).Action == "Special1");
		internal bool HasBreak => (Cue(AttackSide).Action.AttackDetails() & Phase.Detail.Break) != 0;
		// ActionDamage also runs for a dodge, guard or parry. Those reactions
		// must not disarm the defender or start a Smash jump.
		internal Phase.Detail AttackDetails => LandsHit ? Cue(AttackSide).Action.AttackDetails() : 0;

		private void Set(int side, ViewerCue cue)
		{
			if (side == 0) player = cue;
			else enemy = cue;
		}

		private ViewerAction() { }

		internal static ViewerAction Attack(int side = 0, string action = "Attack*")
		{
			var row = new ViewerAction();
			row.Choose(side, action);
			return row;
		}

		// Whichever side supplies the action, the other can be automatic.
		// Selecting a second attack changes who attacks instead of constructing
		// an impossible two-attacker phase.
		internal void Choose(int side, string action, AnimationClip clip = null, string take = null, bool grandew = false)
		{
			var cue = Cue(side).With(action, clip, take, grandew);
			var other = Cue(1 - side);
			if (cue.Automatic)
			{
				if (other.Automatic) throw new ArgumentException("Choose an action for one fighter.");
				actorSide = 1 - side;
			}
			else
			{
				if (cue.Pinned && (!CanPlay(clip) || cue.HashCode == 0))
					throw new ArgumentException("Choose a specific action for this clip.");
				if (!cue.Pinned && !cue.Attack && !cue.Reaction)
					throw new ArgumentException("Queue this action from AnimSet Assist.");
				// A pinned response to a run-in still leaves the runner in charge.
				bool respondingToRun = RunIn && side != actorSide && cue.Reaction;
				if (!(cue.Attack && other.Reaction || cue.Reaction && other.Attack || respondingToRun))
				{
					Set(1 - side, other.With(null));
					actorSide = side;
				}
				else if (!respondingToRun && (cue.Pinned || !other.Pinned))
					actorSide = cue.Pinned ? side : cue.Attack ? side : 1 - side;
			}
			Set(side, cue);
			if (runIn && !IsRun)
			{
				runIn = false;
				startingGap = 0;
			}
			Exchange = !Solo;
			if (!CanChain) chain = false;
			if (Solo || RequiresScript) startingGap = 0;
		}

		internal bool CanChain => !player.Pinned && !enemy.Pinned && Cue(AttackSide).Attack;
		internal void SetChain(bool enabled)
		{
			if (enabled && !CanChain) throw new ArgumentException("Chain attacks need a scripted attack.");
			chain = enabled;
			if (enabled) startingGap = 0;
		}

		internal void Swap()
		{
			(player, enemy) = (enemy, player);
			actorSide = 1 - actorSide;
		}

		internal void SetSkill(int side, string id, bool enabled)
		{
			if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Choose a skill.");
			var cue = Cue(side);
			// Copy on write keeps the current exchange and duplicated rows independent.
			var ids = new List<string>(cue.SkillIds);
			if (enabled && !ids.Contains(id)) ids.Add(id);
			if (!enabled) ids.Remove(id);
			cue.Skills = ids.ToArray();
			Set(side, cue);
		}

		internal string Issue()
		{
			for (int side = 0; side < 2; side++)
			{
				var cue = Cue(side);
				if (cue.Pinned && !CanPlay(cue.Clip)) return cue.Slot(side) + " is missing its " + cue.Action + " clip.";
			}
			if (player.Automatic && enemy.Automatic) return "Choose an action.";
			if (Solo && HasSkills) return "Skills need an attack.";
			return null;
		}

		internal IEnumerable<CombatViewerSettings.ViewerPhase> Script()
		{
			string For(int side) => Cue(side).Automatic ? (side == AttackSide ? "Attack*" : "Damage*") : Cue(side).Action;
			if (chain)
				yield return new CombatViewerSettings.ViewerPhase { [AttackSide] = "ChainAttack" };
			yield return new CombatViewerSettings.ViewerPhase { [0] = For(0), [1] = For(1) };
		}

		// The original Inspector encoded skills and a chain as instructions
		// preceding their attack. Group them with it so reordering is atomic.
		internal static IEnumerable<ViewerAction> Import(IEnumerable<CombatViewerSettings.ViewerPhase> phases)
		{
			if (phases == null) yield break;
			var row = new ViewerAction();
			int chainSide = -1;
			foreach (var phase in phases)
			{
				if (phase == null || phase.IsEnd) yield break;
				int attack = -1;
				for (int side = 0; side < 2; side++)
				{
					string action = phase[side] ?? "";
					if (action.IsSkill()) row.SetSkill(side, action.SkillName(), true);
					else if (action.IsChainAttack()) chainSide = side;
					else if (action.IsAttack()) attack = side;
				}
				if (attack < 0) continue;
				row.Choose(attack, phase[attack]);
				string response = phase[1 - attack];
				if (!string.IsNullOrEmpty(response) && response.IsDamageGroup()) row.Choose(1 - attack, response);
				row.SetChain(attack == chainSide);
				yield return row;
				chainSide = -1;
				row = new ViewerAction();
			}
		}
	}
}
