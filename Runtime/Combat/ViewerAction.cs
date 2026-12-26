using System;
using System.Collections.Generic;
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
		internal int PartnerOverride { get; private set; }
		internal bool Finisher => Victory || RuntimeAnimUtil.IsDie(hash) || (!Receiving &&
			(PartnerOverride == 0 ? hash == Hash.AttackT : RuntimeAnimUtil.IsDie(PartnerOverride)));
		internal bool Solo => !NeedsAttack && !RuntimeAnimUtil.IsAttack(hash) && hash != Hash.Special1;
		internal string PartnerAction => PartnerOverride != 0 ? Hash.ToName(PartnerOverride) :
			!Exchange ? "Idle" : hash == Hash.Repelled ? "Guard" :
			Receiving ? "Attack" : Finisher ? "Defeat" : "Take hit";
		internal bool Playing => restore != null;
		private System.Action restore;
		private PrefetchedSignal original;

		private readonly int hash;
		private bool Victory => hash == Hash.Win || hash == Hash.WinLoop;
		private bool Receiving => AttackSide != ActorSide;
		private bool NeedsAttack => Receiving || Victory || hash == Hash.Repelled;
		private static readonly int[] Attacks = {
			Hash.Attack1, Hash.Attack2, Hash.Attack3, Hash.Attack4, Hash.Attack5, Hash.AttackC, Hash.AttackT
		};

		private static readonly int[] Reactions = {
			Hash.EvasionL, Hash.EvasionR, Hash.EvasionB, Hash.Guard, Hash.ParryL, Hash.ParryR,
			Hash.DamageMidB, Hash.DamageMidDU, Hash.DamageMidUD, Hash.DamageHigh, Hash.DieB, Hash.DieL, Hash.DieR
		};

		// A pose has no partner action. Repelled and victory have fixed outcomes.
		internal bool CanChoosePartner => Receiving || RuntimeAnimUtil.IsAttack(hash) || hash == Hash.Special1;
		private int[] PartnerActions => Receiving ? Attacks : Reactions;
		private static bool NeedsAvoid(int reaction) =>
			RuntimeAnimUtil.IsEvasion(reaction) || RuntimeAnimUtil.IsParry(reaction);

		internal void SetPartner(int choice)
		{
			if (choice != 0 && (!CanChoosePartner || Array.IndexOf(PartnerActions, choice) < 0))
				throw new ArgumentException("Choose a compatible partner action.");
			PartnerOverride = choice;
		}

		// Called when opening the picker. Use the chosen take for the attack and
		// the partner's normal clips, even if a different take is currently playing.
		internal IEnumerable<int> PartnerChoices(CombatViewer viewer)
		{
			if (!CanChoosePartner || !Clip) yield break;
			int side = Side.ToEnemy(ActorSide);
			var set = viewer.Record?.GameStatus[side].Appearance?.AnimSet;
			var world = CombatWorld.Instance;
			var actors = world ? world.Characters : null;
			var partner = actors?[side];
			var attacker = actors?[AttackSide];
			var current = viewer.ActiveAction;
			// After a defeat there may be no live stage. An Emblem preview can
			// also have a different lead in one of the two positions.
			if (!partner || !attacker || partner.Prefetched == null || set == null ||
				(current?.SlotFor(side) ?? Side.ToName(side)) != SlotFor(side) ||
				(current?.SlotFor(AttackSide) ?? Side.ToName(AttackSide)) != SlotFor(AttackSide))
			{
				var slot = viewer.transform.Find(SlotFor(side))?.GetComponent<CharacterBuilder>();
				if (slot?.Appearance?.AnimsetNames == null) yield break;
				var style = slot.Appearance.CalcWeaponStyle(viewer.Settings.MapDistance + 1);
				var custom = slot.ResolveViewerAnimations(style);
				var names = ViewerAnimSet.WithLastRow(slot.Appearance.AnimsetNames, custom?.Row);
				using (var next = new CharacterAnimset(names, style, custom))
					foreach (int choice in PartnerActions)
						if (next.Has(choice)) yield return choice;
				yield break;
			}

			var signal = Receiving ? null : new PrefetchedSignal(Action, hash, attacker.gameObject, Clip, null, null);
			foreach (int choice in PartnerActions)
			{
				if (!set.Has(choice)) continue;
				var other = current != null && current.Playing && current.ActorSide == side && current.hash == choice
					? current.original : partner.Prefetched[choice];
				if (other == null || other.isInternalNull || !other.Clip) continue;
				if (CanConnect(Receiving ? other : signal, attacker.Magic, attacker.Throwing,
					NeedsAvoid(Receiving ? hash : choice))) yield return choice;
			}
		}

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
			Exchange = !Solo;
		}

		// The playlist holds unbound templates. Only a playback snapshot touches
		// the live controller, so edits to a playing row apply on the next pass.
		internal ViewerAction Snapshot() => (ViewerAction)MemberwiseClone();

		internal string SlotFor(int side) => side == ActorSide ? Slot : Side.ToName(side);

		internal Phase Prepare(CharacterGameStatus[] fighters)
		{
			if (!CanPlay(Clip)) throw new InvalidOperationException("The queued clip is no longer available.");
			if (fighters[0].Appearance?.AnimSet == null || fighters[1].Appearance?.AnimSet == null)
				throw new InvalidOperationException("Choose both fighters in Combat Viewer.");
			Exchange = !Solo;
			var attacker = fighters[AttackSide].Appearance.AnimSet;
			var defender = fighters[Side.ToEnemy(AttackSide)].Appearance.AnimSet;
			// Equipment or fighters can change between editing a row and starting it.
			if (PartnerOverride != 0 && !(Receiving ? attacker : defender).Has(PartnerOverride))
				throw new InvalidOperationException("The partner no longer has " + PartnerAction + ".");
			int attack = Receiving ? PartnerOverride : hash;
			int reaction = Receiving ? hash : PartnerOverride;
			if (NeedsAttack && PartnerOverride == 0)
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
				// Each rehearsal starts at full health. Looping a normal attack cannot turn it into a kill.
				phase.HP[side] = fighters[side].MaxHP;
			}
			if ((phase.hitType & Phase.HitType.Hit) != 0)
			{
				int side = phase.DamageSide;
				phase.Damage[side] = Finisher ? phase.HP[side] : 3;
				phase.HP[side] -= phase.Damage[side];
			}
			return phase;
		}

		// Only the live fighter's private override controller changes. PrefetchedSignal
		// holds timing and contact events, so it must change with the clip and be restored too.
		internal void Bind(Character actor)
		{
			if (!CanPlay(Clip)) throw new InvalidOperationException("The queued clip is no longer available.");
			var animator = actor.BodyAnimator;
			var controller = animator.runtimeAnimatorController as AnimatorOverrideController;
			if (!controller || !actor.Builder.Appearance.AnimSet.Owns(controller))
				throw new InvalidOperationException("This fighter has no runtime animation controller.");
			var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(controller.overridesCount);
			controller.GetOverrides(clips);
			var slot = clips.Find(p => p.Key && p.Key.name.EndsWith("_" + Action, StringComparison.Ordinal));
			if (!slot.Key) throw new InvalidOperationException("No controller slot for " + Action + ".");
			var signals = actor.Prefetched;
			original = signals[hash];
			var next = new PrefetchedSignal("Base Layer." + Action, hash, animator.gameObject, Clip, null, null);
			controller[slot.Key] = Clip;
			signals[hash] = next;
			restore = () =>
			{
				if (controller) controller[slot.Key] = slot.Value;
				signals[hash] = original;
			};
		}

		internal void Restore()
		{
			restore?.Invoke();
			restore = null;
			original = null;
		}

		internal bool Pair(Character attacker, Phase phase)
		{
			if (!Exchange) return false;
			bool CanAttack(int candidate)
			{
				var signal = attacker.Prefetched[candidate];
				if (hash == Hash.Repelled && signal.WeaponStyle != WeaponStyle.Hit) return false;
				return CanConnect(signal, attacker.Magic, attacker.Throwing, NeedsAvoid(phase.DamageHash));
			}

			if (CanAttack(phase.AttackHash)) return true;
			if (NeedsAttack && PartnerOverride == 0)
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
			bool running = hash == Hash.RunStart || hash == Hash.RunLoop;
			actor.FSM.Add(new ActionInvoke(() =>
			{
				// Re-entering the idle blend tree runs OnStateExit and resets the
				// dying parameter. Use the normal blend controls for both idle slots.
				if (hash != Hash.Idle) actor.PlayInstant(hash);
				else if (Action == "IdleDying") actor.PlayDyingInstant();
				else actor.PlayIdleNormalInstant();
				// CharacterMove normally holds this flag while a unit runs. Without it
				// the controller blends back to idle on the first frame of RunLoop.
				if (running) actor.SetAnimatorParameter(Hash.IsRunning, true);
			}));
			actor.FSM.Add(new ActionWaitTime(actor, Clip.length));
			if (running)
				actor.FSM.Add(new ActionInvoke(() => actor.SetAnimatorParameter(Hash.IsRunning, false)));
		}
	}
}
