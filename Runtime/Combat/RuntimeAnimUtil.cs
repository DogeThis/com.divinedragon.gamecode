using UnityEngine;

namespace Combat
{
	// Return the reason alongside the answer. A Ready cue needs the same
	// animator sample that decided it, before the next Play changes it.
	internal readonly struct IdleCheck
	{
		internal enum Status { Unknown, NoAnimator, Starting, Running, Idle, Recovering, Recovered }
		internal readonly Status Result;
		internal readonly int Motion;
		internal readonly float Progress, Threshold;
		internal bool Available => Result == Status.Idle || Result == Status.Recovered || Result == Status.NoAnimator;

		internal IdleCheck(Status result, float progress = 0, float threshold = 0, int motion = 0)
		{
			Result = result;
			Motion = motion;
			Progress = progress;
			Threshold = threshold;
		}
	}

	internal static class RuntimeAnimUtil
	{
		public static bool IsAttack(int hash)
		{
			return hash == -0x530f334a || hash == -0x30a4276 || hash == 1 || hash == -0x740d72e4 || hash == 0x159618bf || hash == 0x2f234971 || hash == 0x62912829 || hash == 0x12fbdca6;
		}

		public static bool IsDamage(int hash)
		{
			return hash == -0x622edd34 || hash == 2 || hash == 0xd16b2c9 || hash == 0x347fb12b || hash == 0x5a9948eb;
		}

		public static bool IsGuard(int hash)
		{
			return hash == -0x14608cb6;
		}

		public static bool IsParry(int hash)
		{
			return hash == -0x809805c || hash == 5 || hash == 0xdf942c7;
		}

		public static bool IsEvasion(int hash)
		{
			return hash == -0x6249a1f3 || hash == 4 || hash == 0x67b9636e || hash == 0x7a0e730a;
		}

		public static bool IsDie(int hash)
		{
			return hash == -0x395bea4f || hash == -0x24ecfa2b || hash == 3 || hash == 0x3cab28d2;
		}

		public static bool IsDamageSideAll(int hash)
		{
			return (uint)(hash - 2) < 4u;
		}

		public static bool IsIdle(this AnimatorStateInfo state, float backwardCancelNT = 1f)
			=> CheckIdle(state, backwardCancelNT).Available;

		internal static IdleCheck CheckIdle(AnimatorStateInfo state, float backwardCancelNT)
		{
			int fullPathHash = state.fullPathHash;
			if (fullPathHash == Hash.RunStart || fullPathHash == Hash.RunLoop)
			{
				return new IdleCheck(IdleCheck.Status.Running, motion: fullPathHash);
			}

			// On an override controller the idle clip can loop while the
			// template state reports loop=false. It is already idle, not a
			// second recovery window for the preceding attack or dodge.
			if (state.loop || fullPathHash == Hash.Idle || fullPathHash == Hash.RelaxLoop)
			{
				return new IdleCheck(IdleCheck.Status.Idle, motion: fullPathHash);
			}

			float progress = state.normalizedTime;
			return new IdleCheck(progress >= backwardCancelNT ? IdleCheck.Status.Recovered : IdleCheck.Status.Recovering,
				progress, backwardCancelNT, fullPathHash);
		}
	}
}
