using System.Collections.Generic;
using UnityEngine;

namespace Combat
{
	// Only playback snapshots in the editor have a trace. Both queues write to
	// the same buffer. Clip History drains it after the animators have evaluated.
	internal sealed class ViewerTrace
	{
		internal enum Kind
		{
			Queued, Enter, Finish, Interrupt, Remove,
			Pair, Range, Run, Retreat, Strike, Reaction, Recoil, Backstep, Ready, Guard,
			RunLimited, AlreadyEvading, AfterParry, InvalidRange, Crosscut
		}

		internal enum StepReason { Distance, Combo, Parry, Engage, Finish, PhaseChanged, FollowUp }
		internal enum GuardReason { Unknown, ExtraHit, Nonphysical, Engage, Recoil }
		// The check which established the pool, before missing clips and repeats
		// are removed. A one-motion pool still explains excluded alternatives.
		internal enum Pool { Unknown, Normal, Finisher, DeathTalk, Standing, Ranged, NoCounter, MissingParry, LastBoss, Parry, Magic, Sideways }
		internal enum Deflect { Unknown, Enemy, Weapon, Health, Paired, Chance, Class, Allowed }

		// State is an identity, never consulted for its (mutable) progress later.
		// Save the actual choices before the game can restore the phase's hashes.
		internal struct Fact
		{
			internal Kind Kind;
			internal State State, Source;
			internal int Side;
			internal int Requested, Motion, ChainAttack;
			internal float Distance, Near, Far;
			internal Phase.HitType Hit;
			internal StepReason Reason;
			internal IdleCheck Idle;
			internal GuardReason Guard;
			internal string Signal;
			internal bool Dummy;
		}

		internal readonly List<Fact> Pending = new List<Fact>();

		// SelectRandom shuffles its input in place. Capture the distinct choices
		// before that shuffle, using the same availability and no-repeat rules.
		// No second roll, even when viewing a graph long after the fight.
		internal int[] AttackOptions, ReactionOptions;
		internal Pool AttackPool, ReactionPool;
		internal Deflect Shot;
		internal int PreviousAttack, PreviousReaction;
		internal void Choices(bool attack, CharacterAnimset set, int last, int[] candidates, Pool pool = Pool.Unknown)
		{
			var choices = new List<int>(candidates.Length);
			foreach (int hash in candidates)
				if (hash != last && !choices.Contains(hash) && set.Has(hash)) choices.Add(hash);
			var options = choices.Count > 0 ? choices.ToArray() : null;
			if (attack)
			{
				AttackOptions = options;
				AttackPool = pool;
				PreviousAttack = last;
			}
			else
			{
				ReactionOptions = options;
				ReactionPool = pool;
				PreviousReaction = last;
			}
		}

		// A counter can start before the previous attack exits. Do not
		// schedule the tail of that attack as a second strike in this row.
		private HashSet<State> carried;

		internal void Attach(Character[] actors, bool continuing = false)
		{
			for (int side = 0; side < 2; side++)
			{
				if (!actors[side]) continue;
				var fsm = actors[side].FSM;
				if (continuing && fsm.StateList.Count > 0)
					(carried ??= new HashSet<State>()).UnionWith(fsm.StateList);
				fsm.Trace = new Lane(this, side);
			}
			if (!continuing) Schedule(actors);
		}

		private void Add(Fact fact)
		{
			if (carried?.Contains(fact.State) != true) Pending.Add(fact);
		}

		// Standard fights append most of the queue inside the binding action.
		// Scripted fights build both lists up front.
		internal void Schedule(Character[] actors)
		{
			for (int side = 0; side < 2; side++)
				if (actors[side])
					foreach (var state in actors[side].FSM.StateList)
						actors[side].FSM.Trace?.Record(Kind.Queued, state);
		}

		internal sealed class Lane
		{
			private readonly ViewerTrace trace;
			private readonly int side;

			internal Lane(ViewerTrace trace, int side)
			{
				this.trace = trace;
				this.side = side;
			}

			internal void Record(Kind kind, State state, int motion = 0, int requested = 0, State source = null)
				=> trace.Add(new Fact { Side = side, State = state, Kind = kind,
					Motion = motion, Requested = requested, Source = source });

			internal void Range(State state, float distance, float near, float far)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.Range,
					Distance = distance, Near = near, Far = far });

			internal void RunLimited(State state, float distance)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.RunLimited, Distance = distance });

			internal void Ready(State state, IdleCheck idle, int current)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.Ready,
					Idle = idle, Motion = idle.Available ? Hash.Ready : 0,
					Requested = idle.Motion != 0 ? idle.Motion : current });

			internal void Guard(State state, bool dummy, bool physical, bool recoil)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.Guard,
					Motion = recoil ? Hash.Repelled : 0,
					Guard = dummy ? GuardReason.ExtraHit : !physical ? GuardReason.Nonphysical :
						recoil ? GuardReason.Recoil : GuardReason.Engage });

			internal void Reaction(State state, State attack, int requested, Phase phase, AnimationEvent signal)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.Reaction,
					Source = attack, Requested = requested, Motion = phase.DamageHash, Hit = phase.hitType,
					ChainAttack = Side.IsChainAtk(phase.AttackSide) ? phase.AttackHash : 0,
					Signal = signal?.functionName, Dummy = signal != null && signal.HitIsDummy() });

			internal void Backstep(State state, StepReason reason, float squaredDistance = 0, bool played = false)
				=> trace.Add(new Fact { Side = side, State = state, Kind = Kind.Backstep, Reason = reason,
					Distance = Mathf.Sqrt(squaredDistance), Motion = played ? Hash.EvasionB : 0 });
		}
	}
}
