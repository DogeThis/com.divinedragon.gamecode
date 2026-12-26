using System;
using UnityEngine;

namespace Combat
{
	/// <summary>A single AnimSet Assist request. Capture the clip at click time, even if the user switches tabs or takes.</summary>
	internal sealed class ViewerAction
	{
		public string Slot { get; }
		public string Action { get; }
		public AnimationClip Clip { get; }
		public string Take { get; }
		public int ActorSide { get; }
		public int AttackSide { get; }
		public bool Exchange { get; private set; }

		private readonly int hash;
		private bool Victory => hash == Hash.Win || hash == Hash.WinLoop;
		private bool Receiving => AttackSide != ActorSide;
		private bool NeedsAttack => Receiving || Victory || hash == Hash.Repelled;
		private static readonly int[] Attacks = {
			Hash.Attack1, Hash.Attack2, Hash.Attack3, Hash.Attack4, Hash.Attack5, Hash.AttackC, Hash.AttackT
		};

		public static bool CanPlay(AnimationClip clip) => clip && !clip.empty && !clip.legacy && clip.length > 0f;

		public ViewerAction(string slot, string action, AnimationClip clip, string take = null)
		{
			if (!CanPlay(clip))
				throw new ArgumentException("Choose a playable animation clip.");
			switch (slot)
			{
				case "Player": case "PGrandew": ActorSide = 0; break;
				case "Enemy": case "EGrandew": ActorSide = 1; break;
				default: throw new ArgumentException("Choose a Combat Viewer fighter.");
			}

			Slot = slot;
			Action = action;
			Clip = clip;
			Take = take;
			// Both idle clips share a blend tree. The game's HoveringLoop state has a trailing space.
			switch (action)
			{
				case "IdleNormal": case "IdleDying": hash = Hash.Idle; break;
				case "HoveringLoop": hash = Hash.HoveringLoop; break;
				default:
					hash = Hash.ToHash(action);
					if (hash == Hash.Idle || Hash.ToName(hash) != action)
						throw new ArgumentException("Unknown animation action " + action);
					break;
			}

			bool receiving = RuntimeAnimUtil.IsDamage(hash) || RuntimeAnimUtil.IsDie(hash) ||
				RuntimeAnimUtil.IsEvasion(hash) || RuntimeAnimUtil.IsGuard(hash) || RuntimeAnimUtil.IsParry(hash);
			AttackSide = receiving ? Side.ToEnemy(ActorSide) : ActorSide;
			Exchange = NeedsAttack || RuntimeAnimUtil.IsAttack(hash) || hash == Hash.Special1;
		}

		internal string SlotFor(int side) => side == ActorSide ? Slot : Side.ToName(side);

		internal Phase Prepare(CharacterGameStatus[] fighters)
		{
			if (!CanPlay(Clip)) throw new InvalidOperationException("The queued clip is no longer available.");
			if (fighters[0].Appearance?.AnimSet == null || fighters[1].Appearance?.AnimSet == null)
				throw new InvalidOperationException("Choose both fighters in Combat Viewer.");
			fighters[ActorSide].Appearance.AnimSet.BindViewerClip(Action, Clip);
			var attacker = fighters[AttackSide].Appearance.AnimSet;
			var defender = fighters[Side.ToEnemy(AttackSide)].Appearance.AnimSet;
			int attack = hash;
			int reaction = Receiving ? hash : 0;
			if (NeedsAttack)
			{
				int preferred = Victory || RuntimeAnimUtil.IsDie(hash) ? Hash.AttackT :
					hash == Hash.DamageHigh ? Hash.AttackC : 0;
				attack = preferred != 0 && attacker.Has(preferred) ? preferred : attacker.SelectInOrder(Attacks);
				if (attack == 0) Exchange = false;
			}
			if (hash == Hash.Repelled)
			{
				reaction = Hash.Guard;
				if (!defender.Has(Hash.Guard)) Exchange = false;
			}

			// Let PhaseArray pick the appropriate reaction to an attack. An explicit reaction
			// bypasses that selection so the requested direction is never rolled again.
			var hit = Phase.HitType.Hit;
			if (RuntimeAnimUtil.IsEvasion(reaction)) hit = Phase.HitType.Miss;
			else if (RuntimeAnimUtil.IsParry(reaction)) hit = Phase.HitType.Parry;
			else if (reaction == Hash.Guard) hit = Phase.HitType.Guard;
			else if (attack == Hash.AttackC) hit |= Phase.HitType.Critical;

			var phase = new Phase {
				kind = Phase.Kind.Attack, AttackSide = AttackSide,
				AttackHash = Exchange ? attack : Hash.Idle, DamageHash = Exchange ? reaction : Hash.Idle,
				hitType = Exchange ? hit : Phase.HitType.Miss
			};
			for (int side = 0; side < 2; side++)
			{
				phase.MaxHP[side] = fighters[side].MaxHP;
				phase.HP[side] = fighters[side].HP;
			}
			if ((phase.hitType & Phase.HitType.Hit) != 0)
			{
				bool lethal = hash == Hash.AttackT || RuntimeAnimUtil.IsDie(hash) || Victory;
				int side = phase.DamageSide;
				phase.Damage[side] = lethal ? phase.HP[side] : 3;
				phase.HP[side] -= phase.Damage[side];
			}
			return phase;
		}

		// The equipment and clip events are available only after the combatants finish loading.
		// Queue the selected action even when the other side has no usable attack.
		internal void Preload(Character[] fighters)
		{
			fighters[ActorSide].WillPlay(hash);
			if (Exchange && NeedsAttack)
				foreach (int candidate in Attacks) fighters[AttackSide].WillPlay(candidate);
		}

		internal bool Pair(Character attacker, Phase phase)
		{
			if (!Exchange) return false;
			bool CanAttack(int candidate)
			{
				var signal = attacker.Prefetched[candidate];
				if (hash == Hash.Repelled && signal.WeaponStyle != WeaponStyle.Hit) return false;
				return CanConnect(signal, attacker.Magic, attacker.Throwing,
					RuntimeAnimUtil.IsEvasion(hash) || RuntimeAnimUtil.IsParry(hash));
			}

			if (CanAttack(phase.AttackHash)) return true;
			if (NeedsAttack)
			{
				foreach (int candidate in Attacks)
				{
					if (!CanAttack(candidate)) continue;
					phase.AttackHash = candidate;
					return true;
				}
			}
			Exchange = false;
			return false;
		}

		// A slot like Attack1 can contain a support action. Only run ActionAttack when
		// the clip or the equipped launcher can deliver the signals that finish it.
		internal static bool CanConnect(PrefetchedSignal signal, Magic magic, bool throwing, bool needsAvoid)
		{
			if (signal == null || signal.isInternalNull || !signal.Clip) return false;
			if (signal.HitSignal != null)
				return !needsAvoid || Array.Exists(signal.Clip.events, e => e.functionName == "相手回避");
			if (signal.WeaponStyle == WeaponStyle.Shoot) return throwing && signal.ShootTime > 0;
			if (signal.WeaponStyle != WeaponStyle.Magic || !magic) return false;
			var (cue, launch) = HitPredictor.FindMagicSignalPair(signal, magic);
			return cue != null && launch != null;
		}

		// Poses, transitions and loops occupy one turn. A victory pose follows the winning blow.
		internal void AppendPose(Character actor)
		{
			if (Exchange && !Victory) return;
			actor.FSM.Add(new ActionInvoke(() =>
			{
				if (hash == Hash.Idle) actor.SetAnimatorParameter(Hash.Dying, Action == "IdleDying" ? 1f : 0f);
				actor.PlayInstant(hash);
			}));
			actor.FSM.Add(new ActionWaitTime(actor, Mathf.Max(Clip.length, 0.5f)));
		}
	}
}
