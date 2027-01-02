using System;
using System.Collections.Generic;
using UnityEngine;

namespace Combat
{
	// Playback state lives on a snapshot. Only the two stored cues and their
	// arrangement (ViewerPlaylistRow) belong to a saved playlist.
	internal sealed partial class ViewerAction
	{
		[NonSerialized] internal ViewerTrace Trace;
		private bool playAlone;
		public bool Exchange { get => !Solo && !playAlone; private set => playAlone = !value; }
		internal bool Finisher => Victory || RuntimeAnimUtil.IsDie(hash) || Cue(1 - AttackSide).Action == "Die*" ||
			(!Receiving && (Partner.Automatic ? hash == Hash.AttackT : RuntimeAnimUtil.IsDie(PartnerOverride)));
		internal bool Solo => !RunIn && !NeedsAttack && !Cue(actorSide).Attack;
		internal string RunIssue { get; set; }
		internal string PartnerAction => !Partner.Automatic ? Partner.Action :
			!Exchange ? "Idle" : hash == Hash.Repelled ? "Guard" :
			Receiving ? "Attack" : Finisher ? "Defeat" : "Take hit";
		internal bool Playing { get; private set; }
		internal bool CanOverlap => Exchange && !RunIn && !Finisher && !HasSkills && !RequiresScript && restore == null &&
			(AttackDetails & Phase.Detail.Break) == 0;
		internal bool Continuous, HitPassed;
		private System.Action restore;
		private int changedSlots;
		private PrefetchedSignal original;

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
		internal bool CanChoosePartner => RunIn || Receiving || Cue(actorSide).Attack;
		private int[] PartnerActions => Receiving ? Attacks : Reactions;
		private static bool NeedsAvoid(int reaction) =>
			RuntimeAnimUtil.IsEvasion(reaction) || RuntimeAnimUtil.IsParry(reaction);

		internal void SetPartner(int choice)
		{
			if (choice != 0 && (!CanChoosePartner || Array.IndexOf(PartnerActions, choice) < 0))
				throw new ArgumentException("Choose a compatible partner action.");
			Set(1 - actorSide, Partner.With(choice == 0 ? null : Hash.ToName(choice)));
		}

		// Called when opening the picker. Use the chosen take for the attack and
		// the partner's normal clips, even if a different take is currently playing.
		internal IEnumerable<int> PartnerChoices(CombatViewer viewer)
		{
			if (!CanChoosePartner) yield break;
			int side = Side.ToEnemy(ActorSide);
			var set = viewer.Record?.GameStatus[side].Appearance?.AnimSet;
			var world = CombatWorld.Instance;
			var actors = world ? world.Characters : null;
			var partner = actors?[side];
			var attacker = actors?[AttackSide];
			var current = viewer.ActiveAction;
			// After a defeat there may be no live stage. An Emblem preview can
			// also have a different lead in one of the two positions.
			if (RunIn || !Clip || !partner || !attacker || partner.Prefetched == null || set == null ||
				viewer.Record.MapDistance != viewer.CombatRange ||
				(current?.SlotFor(side) ?? Side.ToName(side)) != SlotFor(side) ||
				(current?.SlotFor(AttackSide) ?? Side.ToName(AttackSide)) != SlotFor(AttackSide))
			{
				var slot = viewer.transform.Find(SlotFor(side))?.GetComponent<CharacterBuilder>();
				if (slot?.Appearance?.AnimsetNames == null) yield break;
				var style = slot.Appearance.CalcWeaponStyle(viewer.CombatRange);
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
				var other = current != null && current.Playing && current.Clip && current.ActorSide == side && current.hash == choice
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
			if (slot != "Player" && slot != "PGrandew" && slot != "Enemy" && slot != "EGrandew")
				throw new ArgumentException("Choose a Combat Viewer fighter.");
			if (string.IsNullOrEmpty(action) || (action != "IdleNormal" && action != "IdleDying" &&
				action != "HoveringLoop" && (action == "Idle" || Hash.ToName(Hash.ToHash(action)) != action)))
				throw new ArgumentException("Unknown animation action " + action);
			actorSide = slot == "Player" || slot == "PGrandew" ? 0 : 1;
			Set(actorSide, new ViewerCue().With(action, clip, take, slot.EndsWith("Grandew", StringComparison.Ordinal)));
			Exchange = !Solo;
		}

		// The playlist holds unbound templates. Only a playback snapshot touches
		// the live controller, so edits to a playing row apply on the next pass.
		internal ViewerAction Snapshot() => new ViewerAction
		{
			player = player, enemy = enemy, actorSide = actorSide, chain = chain,
			runIn = runIn, startingGap = startingGap
		};

		internal Phase Prepare(CharacterGameStatus[] fighters)
		{
			string issue = Issue();
			if (issue != null) throw new InvalidOperationException(issue);
			if (fighters[0].Appearance?.AnimSet == null || fighters[1].Appearance?.AnimSet == null)
				throw new InvalidOperationException("Choose both fighters in Combat Viewer.");
			Exchange = !Solo;
			var attacker = fighters[AttackSide].Appearance.AnimSet;
			var defender = fighters[Side.ToEnemy(AttackSide)].Appearance.AnimSet;
			// Equipment or fighters can change between editing a row and starting it.
			if (!Partner.Pinned && PartnerOverride != 0 && !(Receiving ? attacker : defender).Has(PartnerOverride))
				throw new InvalidOperationException("The partner no longer has " + PartnerAction + ".");
			if (!Cue(actorSide).Pinned && hash != 0 && !(Receiving ? defender : attacker).Has(hash))
				throw new InvalidOperationException(Slot + " has no " + Action + ".");
			// Zero lets PhaseArray select a regular attack just like an Auto row.
			int attack = RunIn ? 0 : Receiving ? PartnerOverride : hash;
			int reaction = Receiving ? hash : PartnerOverride;
			if (StagingReady && Action == "Attack*" && !Array.Exists(Attacks, candidate => candidate != Hash.AttackC && candidate != Hash.AttackT && attacker.Has(candidate)))
			{
				attack = attacker.SelectInOrder(Attacks);
				if (attack == 0) Exchange = false;
			}
			if (NeedsAttack && Partner.Automatic)
			{
				int preferred = Victory || RuntimeAnimUtil.IsDie(hash) ? Hash.AttackT :
					hash == Hash.DamageHigh ? Hash.AttackC : 0;
				attack = preferred != 0 && attacker.Has(preferred) ? preferred : attacker.SelectInOrder(Attacks);
				if (attack == 0)
				{
					if (!Clip) throw new InvalidOperationException(SlotFor(AttackSide) + " has no available attacks.");
					Exchange = false;
				}
			}
			if (hash == Hash.Repelled)
			{
				reaction = Hash.Guard;
				if (!defender.Has(Hash.Guard)) Exchange = false;
			}

			// Let PhaseArray pick the appropriate reaction to an attack. An explicit reaction
			// bypasses that selection so the requested direction is never rolled again.
			var hit = Phase.HitType.Hit;
			string response = Cue(1 - AttackSide).Action;
			if (response == "Evasion*" || RuntimeAnimUtil.IsEvasion(reaction)) hit = Phase.HitType.Miss;
			else if (response == "Parry*" || RuntimeAnimUtil.IsParry(reaction)) hit = Phase.HitType.Parry;
			else if (reaction == Hash.Guard) hit = Phase.HitType.Guard;
			else if (attack == Hash.AttackC) hit |= Phase.HitType.Critical;

			var phase = new Phase {
				kind = Phase.Kind.Attack, AttackSide = AttackSide,
				detail = AttackDetails,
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
			if (Exchange) phase.Skills = ViewerSkills.For(this);
			return phase;
		}

		// Only the live fighter's private override controller changes. PrefetchedSignal
		// holds timing and contact events, so it must change with the clip and be restored too.
		internal void Bind(Character actor)
		{
			try
			{
				if (Cue(actorSide).Pinned) BindClip(actor, Cue(actorSide));
				if (Partner.Pinned) BindClip(actor.Enemy, Partner);
				Playing = true;
			}
			catch
			{
				Restore();
				throw;
			}
		}

		private void BindClip(Character actor, ViewerCue cue)
		{
			if (!CanPlay(cue.Clip)) throw new InvalidOperationException("The queued clip is no longer available.");
			var animator = actor.BodyAnimator;
			var controller = animator.runtimeAnimatorController as AnimatorOverrideController;
			if (!controller || !actor.Builder.Appearance.AnimSet.Owns(controller))
				throw new InvalidOperationException("This fighter has no runtime animation controller.");
			var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(controller.overridesCount);
			controller.GetOverrides(clips);
			var slot = clips.Find(p => p.Key && p.Key.name.EndsWith("_" + cue.Action, StringComparison.Ordinal));
			if (!slot.Key) throw new InvalidOperationException("No controller slot for " + cue.Action + ".");
			var signals = actor.Prefetched;
			int key = cue.HashCode;
			var previous = signals[key];
			if (key == hash) original = previous;
			if (slot.Value == cue.Clip && previous?.Clip == cue.Clip) return;
			var next = new PrefetchedSignal("Base Layer." + cue.Action, key, animator.gameObject, cue.Clip, null, null);
			restore += () =>
			{
				if (controller) controller[slot.Key] = slot.Value;
				signals[key] = previous;
			};
			controller[slot.Key] = cue.Clip;
			signals[key] = next;
			changedSlots |= 1 << actor.Side;
		}

		// IsIdle opens the cancel window before a clip stops contributing.
		// Replacing the same controller slot there swaps the outgoing pose.
		internal bool ChangingActiveSlot(Character[] actors, bool restoring)
		{
			if (restoring && changedSlots == 0) return false;
			for (int side = 0; side < 2; side++)
			{
				var cue = Cue(side);
				if (!cue.Pinned) continue;
				var actor = actors[side];
				int hash = cue.HashCode;
				if (restoring ? (changedSlots & (1 << side)) == 0 : actor.Prefetched[hash]?.Clip == cue.Clip)
					continue;
				var animator = actor.BodyAnimator;
				if (animator && animator.isActiveAndEnabled &&
					(animator.GetCurrentAnimatorStateInfo(0).fullPathHash == hash ||
					 animator.GetNextAnimatorStateInfo(0).fullPathHash == hash)) return true;
			}
			return false;
		}

		internal void Restore()
		{
			restore?.Invoke();
			restore = null;
			changedSlots = 0;
			original = null;
			Playing = false;
		}

		// This information belongs to a single live pass. Snapshot deliberately
		// leaves it behind when the user adds the exchange to a playlist.
		[NonSerialized] private ViewerAction exercise;
		internal string ForcedReason { get; private set; }
		internal bool StagingReady => exercise?.Action == "Ready";
		internal bool HoldStance => exercise != null && (Action == "IdleNormal" || Action == "IdleDying" || Action == "RelaxLoop");
		internal bool RunOnly => exercise != null && IsRun && !RunIn;

		internal void SetExercise(ViewerAction target)
		{
			int side = target.ActorSide;
			if (SlotFor(side) != target.Slot || !target.Clip || RequiresScript) return;
			var cue = Cue(side);
			if ((cue.Action == target.Action && cue.Clip == target.Clip) ||
				(side != AttackSide && cue.Automatic && target.Action == "Ready"))
				exercise = target;
			// Leave both fighters fully in frame with the default side camera.
			if (RunOnly) startingGap = 9;
		}

		// A cue on the contact frame cannot demonstrate the pose. Allow a
		// short blend before the first hit (even a dummy hit) or projectile.
		internal static bool HasReadyWindow(AnimationClip attack)
		{
			float cue = float.PositiveInfinity;
			foreach (var ev in attack.events)
			{
				if (ev.functionName == "相手動作" && ev.stringParameter == "Ready") cue = Mathf.Min(cue, ev.time);
				if (ev.functionName == "命中" || ev.functionName == "発射") return ev.time - cue >= .15f;
			}
			return false;
		}

		// Keep an explicitly chosen opponent attack. For automatic partners,
		// prefer a real Ready cue or the matching slash direction when possible.
		private bool PreferAttack(PrefetchedSignal signal, Phase phase)
		{
			if (StagingReady) return HasReadyWindow(signal.Clip);
			return signal.HitSignal != null && MotionSelect.SuggestDamage(phase, signal.HitSignal) == hash;
		}

		private void StageReady(Character defender, float seconds, string reason)
		{
			ForcedReason = reason;
			defender.FSM.Add(new ActionPlay(defender, Hash.Ready, waitIdle: false, startTime: 0f));
			defender.FSM.Add(new ActionWaitTime(defender, seconds));
		}

		internal void StageExercise(Character attacker, Phase phase)
		{
			if (exercise == null) return;
			if (StagingReady)
			{
				if (HasReadyWindow(attacker.Prefetched[phase.AttackHash].Clip)) return;
				StageReady(attacker.Enemy, Mathf.Min(.45f, exercise.Clip.length),
					"The attack lacks an early Ready cue. The viewer plays the pose before the strike.");
			}
			else if (Finisher) ForcedReason = "The viewer makes this strike lethal.";
			else if (hash == Hash.Repelled) ForcedReason = "The viewer makes the opponent block.";
			else if (Receiving) ForcedReason = "The viewer sets the defender’s response to the selected animation.";
			else if (Cue(actorSide).Attack && !RunIn && Cue(actorSide).Pinned) ForcedReason = "The viewer selects this attack for the fighter.";
		}

		internal bool Pair(Character attacker, Phase phase)
		{
			if (!Exchange) return false;
			bool CanAttack(int candidate)
			{
				var signal = attacker.Prefetched[candidate];
				if (hash == Hash.Repelled && (signal == null || signal.WeaponStyle != WeaponStyle.Hit)) return false;
				return CanConnect(signal, attacker.Magic, attacker.Throwing, NeedsAvoid(phase.DamageHash));
			}

			bool autoReady = StagingReady && Action == "Attack*";
			bool slash = exercise != null && Partner.Automatic &&
				(hash == Hash.DamageMidDU || hash == Hash.DamageMidUD || hash == Hash.DamageMidB);
			if (autoReady || slash)
			{
				// Do not turn a regular hit into a critical or a finisher.
				if (CanAttack(phase.AttackHash) && PreferAttack(attacker.Prefetched[phase.AttackHash], phase)) return true;
				foreach (int candidate in Attacks)
				{
					if (candidate == Hash.AttackC || candidate == Hash.AttackT || !CanAttack(candidate)) continue;
					if (!PreferAttack(attacker.Prefetched[candidate], phase)) continue;
					phase.AttackHash = candidate;
					return true;
				}
			}
			if (CanAttack(phase.AttackHash)) return true;
			if (RunIn)
			{
				foreach (int candidate in Attacks)
				{
					if (candidate == Hash.AttackC || candidate == Hash.AttackT || !CanAttack(candidate)) continue;
					phase.AttackHash = candidate;
					return true;
				}
				RunIssue = "No compatible regular attack for this run.";
				Playing = false;
				Exchange = false;
				return false;
			}
			if ((NeedsAttack || autoReady) && Partner.Automatic)
			{
				foreach (int candidate in Attacks)
				{
					if (!CanAttack(candidate)) continue;
					phase.AttackHash = candidate;
					return true;
				}
			}
			// A pinned clip can still play on its own. A row with no such
			// clip must report a failed pairing instead of silently succeeding.
			if (!Clip && !StagingReady) Playing = false;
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
			if (StagingReady && !Exchange)
			{
				StageReady(actor.Enemy, exercise.Clip.length, "No attack could connect. The defender plays Ready while the opponent waits.");
				return;
			}
			if (!Clip || RunIn || (Exchange && !Victory)) return;
			if (RunOnly)
			{
				// Let the game's movement controller accelerate and brake. Leave room for
				// deceleration and both fighters instead of queuing a strike to stop it.
				const float stopGap = 3f;
				actor.FSM.Add(new ActionInvoke(() =>
				{
					actor.Turn.SetToEnemy();
					actor.Move.RunTo(actor.Enemy.Pos2D, hash == Hash.RunLoop);
				}));
				actor.FSM.Add(new ActionWaitFunc(actor, c => c.SqDistToEnemy2D > stopGap * stopGap));
				actor.FSM.Add(new ActionInvoke(actor.Move.Brake));
				actor.FSM.Add(new ActionWaitTime(actor, actor.Move.TimeToZero));
				return;
			}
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
