namespace Combat.CombatViewerExMethods
{
	internal static class ActS2I
	{
		public static string[] items = new string[]
		{
			"--",
			"Attack*",
			"Attack1",
			"Attack2",
			"Attack3",
			"Attack4",
			"Attack5",
			"AttackC",
			"AttackT",
			"Attack* + 特攻",
			"Attack* + Break",
			"Attack* + Smash",
			"Attack* + BreakSmash",
			"AttackC + BreakSmash",
			"Special1",
			"",
			"Damage*",
			"DamageMidUD",
			"DamageMidDU",
			"DamageMidB",
			"DamageHigh",
			"Die*",
			"DieB",
			"DieL",
			"DieR",
			"",
			"ChainAttack",
			"",
			"Evasion*",
			"EvasionB",
			"EvasionL",
			"EvasionR",
			"Guard",
			"Parry*",
			"ParryL",
			"ParryR",
			"",
			"Skill/見切り",
			"Skill/カウンター",
			"Skill/退魔１",
			"Skill/魔刃１"
		};
		private static int[] hashes = new int[]
		{
			0,
			0,
			Hash.Attack1,
			Hash.Attack2,
			Hash.Attack3,
			Hash.Attack4,
			Hash.Attack5,
			Hash.AttackC,
			Hash.AttackT,
			0,
			0,
			0,
			0,
			Hash.AttackC,
			Hash.Special1,
			0,
			0,
			Hash.DamageMidUD,
			Hash.DamageMidDU,
			Hash.DamageMidB,
			Hash.DamageHigh,
			0,
			Hash.DieB,
			Hash.DieL,
			Hash.DieR,
			0,
			0,
			0,
			0,
			Hash.EvasionB,
			Hash.EvasionL,
			Hash.EvasionR,
			Hash.Guard,
			0,
			Hash.ParryL,
			Hash.ParryR,
			0,
			0,
			0
		};

		public static int ToTableIndex(this string name)
		{
			for (int i = 0; i < items.Length; i++)
			{
				if (name == items[i])
				{
					return i;
				}
			}

			return -1;
		}

		public static int ToHash(this string name)
		{
			int index = name.ToTableIndex();
			if (index >= 0)
			{
				return hashes[index];
			}

			return 0;
		}

		public static bool IsChainAttack(this string s)
		{
			return s == "ChainAttack";
		}

		// Break, Smash and effectiveness are flags on a normal attack.
		// Use the same flags for a scripted demo and a live playlist row.
		internal static Phase.Detail AttackDetails(this string action)
		{
			Phase.Detail details = 0;
			if (action == null) return details;
			if (action.Contains("Break")) details |= Phase.Detail.Break;
			if (action.Contains("Smash")) details |= Phase.Detail.Smash;
			if (action.Contains("特攻")) details |= Phase.Detail.Efficacy;
			return details;
		}

		public static bool IsAttack(this string s)
		{
			bool attack = s.Contains("Attack");
			bool special = s.Contains("Special");
			return attack || special;
		}

		public static bool IsEvade(this string s)
		{
			return s.StartsWith("Evasion");
		}

		public static bool IsGuard(this string s)
		{
			return s.StartsWith("Guard");
		}

		public static bool IsParry(this string s)
		{
			return s.StartsWith("Parry");
		}

		public static bool IsDie(this string s)
		{
			return s.StartsWith("Die");
		}

		public static bool IsSkill(this string s)
		{
			return s.StartsWith("Skill");
		}

		public static string SkillName(this string s)
		{
			return s.Replace("Skill/", "SID_");
		}

		public static bool IsDamageGroup(this string s)
		{
			return s.StartsWith("Damage") || s.StartsWith("Die") || s.StartsWith("Evasion") || s.StartsWith("Guard") || s.StartsWith("Parry");
		}
	}
}
