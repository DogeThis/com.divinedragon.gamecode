using UnityEngine;

namespace Combat
{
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
		{
			int fullPathHash = state.fullPathHash;
			if (fullPathHash == -0x73d05908 || fullPathHash == -0x64cbc30a)
			{
				return false;
			}

			// On an override controller the idle clip can loop while the
			// template state reports loop=false. It is already idle, not a
			// second recovery window for the preceding attack or dodge.
			if (state.loop || fullPathHash == Hash.Idle || fullPathHash == Hash.RelaxLoop)
			{
				return true;
			}

			return state.normalizedTime >= backwardCancelNT;
		}
	}
}
