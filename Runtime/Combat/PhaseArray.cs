using System.Collections.Generic;
using Pool = Combat.ViewerTrace.Pool;
using Deflect = Combat.ViewerTrace.Deflect;

namespace Combat
{
	public sealed class PhaseArray : List<Phase>
	{
		private int m_CurrentIndex;
		public int AttackRight { get; private set; }

		public Phase Current
		{
			get
			{
				if (Count < 1)
				{
					return Phase.Null;
				}

				int index = UnityEngine.Mathf.Clamp(m_CurrentIndex, 0, Count - 1);
				return this[index] != null ? this[index] : Phase.Null;
			}
		}

		public Phase Last
		{
			get
			{
				if (Count >= 1)
				{
					Phase last = this[Count - 1];
					if (last != null)
					{
						return last;
					}
				}

				return Phase.Null;
			}
		}

		public bool HasCounter
		{
			get
			{
				bool hasLeft = false;
				bool hasRight = false;
				foreach (Phase phase in this)
				{
					if (phase.AttackSide == 0)
					{
						hasLeft = true;
					}
					else if (phase.AttackSide == 1)
					{
						hasRight = true;
					}
				}

				return hasRight & hasLeft;
			}
		}

		public new void Add(Phase phase)
		{
			phase.MakePair(Count >= 1 ? this[Count - 1] : null);
			base.Add(phase);
		}

		public void Next()
		{
			m_CurrentIndex = m_CurrentIndex + 1;
			CombatWorld.Instance?.Observable.OnPhaseAdvanced.OnNext(Current);
		}

		public void SetCurrentToLast()
		{
			if (Count > 0)
			{
				m_CurrentIndex = Count - 1;
			}
		}

		public PhaseArray()
		{
			Clear();
			m_CurrentIndex = -1;
		}

		public new void Clear()
		{
			base.Clear();
			m_CurrentIndex = -1;
		}

		public void UpdateAttackRight()
		{
			int index = m_CurrentIndex;
			if (Count <= index && CombatWorld.Instance?.Skip?.IsSkipped == true)
			{
				return;
			}

			int oldAttackRight = AttackRight;
			for (index = index + 1; index < Count; index++)
			{
				if ((int)this[index].kind == 1)
				{
					AttackRight = this[index].AttackSide;
					break;
				}
			}

			if (oldAttackRight != AttackRight)
			{
				CombatWorld.Instance?.Observable.OnAttackRightChanged.OnNext(this);
			}
		}

		public void PostProcess(CombatStyle style, CharacterGameStatus[] gameStatus, CharacterGameStatus[] gsChainAtk, CharacterGameStatus[] gsDragonic, int? nextViewerSide = null)
			=> PostProcess(style, gameStatus, gsChainAtk, gsDragonic, nextViewerSide, null);

		internal void PostProcess(CombatStyle style, CharacterGameStatus[] gameStatus, CharacterGameStatus[] gsChainAtk, CharacterGameStatus[] gsDragonic, int? nextViewerSide, ViewerTrace trace)
		{
			DecideAnimationHash(style, gameStatus, gsChainAtk, nextViewerSide, trace);
			MarkUseAnims(gameStatus, gsChainAtk, gsDragonic);
		}

		public void MarkFirstAndLastAttack()
		{
			foreach (Phase phase in this)
			{
				if (phase.kind == Phase.Kind.Attack)
				{
					phase.detail |= Phase.Detail.FirstAttack;
					AttackRight = phase.AttackSide;
					break;
				}
			}

			for (int i = Count - 1; i >= 0; i--)
			{
				Phase phase = this[i];
				if (phase.kind == Phase.Kind.Attack)
				{
					phase.detail |= Phase.Detail.LastAttack;
					return;
				}
			}
		}

		// Keep the original short-circuit order. In particular the 30% roll is
		// after the paired Emblem check and before the class check.
		private static Deflect CheckDeflection(CharacterGameStatus[] gameStatus, int attackSide, int defendSide)
		{
			if (defendSide != 0) return Deflect.Enemy;
			if (gameStatus[0].WeaponStyle != WeaponStyle.Hit) return Deflect.Weapon;
			if (!gameStatus[0].IsHPMax) return Deflect.Health;
			if (gameStatus[Side.ToGrandew(attackSide)].IsValid()) return Deflect.Paired;
			if (!App.Random.Combat.IsProbability100(30f)) return Deflect.Chance;
			if (gameStatus[0].Appearance.IsHighClass || gameStatus[0].IsEngaging) return Deflect.Allowed;
			return Deflect.Class;
		}

		private void DecideAnimationHash(CombatStyle style, CharacterGameStatus[] gameStatus, CharacterGameStatus[] gsChainAtk, int? nextViewerSide, ViewerTrace trace)
		{
			CharacterAnimset[] animsets = new CharacterAnimset[4];
			if (gameStatus[0].IsValid())
			{
				animsets[0] = gameStatus[0].Appearance?.AnimSet;
			}

			if (gameStatus[1].IsValid())
			{
				animsets[1] = gameStatus[1].Appearance?.AnimSet;
			}

			if (gameStatus[2].IsValid())
			{
				animsets[2] = gameStatus[2].Appearance?.AnimSet;
			}

			if (gameStatus[3].IsValid())
			{
				animsets[3] = gameStatus[3].Appearance?.AnimSet;
			}

			int chainIndex = 0;
			foreach (Phase phase in this)
			{
				if (phase.kind != Phase.Kind.Attack)
				{
					continue;
				}

				int attackSide = phase.AttackSide;
				int defendSide = Side.ToEnemy(attackSide);
				if (phase.detail.Any(Phase.Detail.ChainAtk))
				{
					CharacterAnimset chainAnimset = gsChainAtk[chainIndex].Appearance.AnimSet;
					phase.AttackHash = chainAnimset.SelectRandomAttack12345(phase.detail.Any(Phase.Detail.ChainAtk2) ? phase.Prev.AttackHash : 0);
					int chainDamageHash;
					if (phase.hitType.Any(Phase.HitType.Miss))
					{
						// Blob <PrivateImplementationDetails>.3A9CC650 from global-metadata.dat (decomp printed { -0x6249a1f3, 0x67b9636e, 0 })
						chainDamageHash = animsets[defendSide].SelectRandom(0, new int[3] { 0x7a0e730a, -0x6249a1f3, 0x67b9636e });
					}
					else if (phase.hitType.Any(Phase.HitType.Guard))
					{
						chainDamageHash = -0x14608cb6;
					}
					else
					{
						chainDamageHash = 2;
						if (style.NoneOf(CombatStyle.EngageAttack))
						{
							for (int i = 0; i < phase.HP.Length; i++)
							{
								if (phase.HP[i] < 1 && phase.MaxHP[i] > 0)
								{
									chainDamageHash = 3;
									break;
								}
							}
						}
					}

					phase.DamageHash = chainDamageHash;
					if (phase.Next == null || !phase.Next.detail.Any(Phase.Detail.ChainAtk2))
					{
						chainIndex++;
					}

					continue;
				}

				int Roll(int side, int last, Pool pool, int[] candidates)
				{
					trace?.Choices(side == attackSide, animsets[side], last, candidates, pool);
					return animsets[side].SelectRandom(last, candidates);
				}

				if (gameStatus[attackSide].IsValid() && phase.AttackHash == 0)
				{
					int attackHash;
					if (style.Any(CombatStyle.EngageAttack))
					{
						// Blob <PrivateImplementationDetails>.236C1A42 from global-metadata.dat (decomp printed { -0x530f334a, 0x12fbdca6, 0 })
						attackHash = animsets[attackSide].SelectInOrder(new int[3] { -0x56203bfa, 0x12fbdca6, -0x740d72e4 });
					}
					else if (phase.hitType.Any(Phase.HitType.Critical))
					{
						attackHash = animsets[attackSide].SelectInOrder(new int[2] { -0x530f334a, 0x12fbdca6 });
					}
					else
					{
						var pool = Pool.Normal;
						if (!style.NoneOf(CombatStyle.DieTalk)) pool = Pool.DeathTalk;
						else if (!phase.detail.NoneOf(Phase.Detail.StandingDie)) pool = Pool.Standing;
						else
						{
							int enemySide = Side.ToEnemy(phase.AttackSide);
							if (phase.HP[enemySide] < 1 && phase.MaxHP[enemySide] > 0)
							{
								pool = Pool.Finisher;
							}
						}

						Phase prev = phase.Prev;
						int lastHash = (prev == null || phase.AttackSide != prev.AttackSide) ? 0 : prev.AttackHash;
						if (pool == Pool.Finisher)
						{
							// Blob <PrivateImplementationDetails>.45F73898 from global-metadata.dat (decomp printed { 1, 2, 3, 4, 5, 6, 7 })
							attackHash = Roll(attackSide, lastHash, pool, new int[7] { 0x12fbdca6, -0x740d72e4, -0x30a4276, 0x62912829, 0x159618bf, 0x2f234971, 0x2f234971 });
						}
						else
						{
							// Blob <PrivateImplementationDetails>.4719C034 from global-metadata.dat (decomp printed { 1, 2, 3, 4, 5 })
							attackHash = Roll(attackSide, lastHash, pool, new int[5] { 0x12fbdca6, -0x740d72e4, -0x30a4276, 0x62912829, 0x159618bf });
						}
					}

					phase.AttackHash = attackHash;
				}

				if (!gameStatus[defendSide].IsValid() || phase.DamageHash != 0)
				{
					continue;
				}

				if (phase.hitType.Any(Phase.HitType.Hit))
				{
					int damageHash;
					if (phase.detail.Any(Phase.Detail.Rush) && phase.detail.NoneOf(Phase.Detail.LastAttack))
					{
						damageHash = -0x622edd34;
					}
					else
					{
						damageHash = 0;
						bool decided = false;
						for (int i = 0; i < phase.HP.Length; i++)
						{
							if (phase.HP[i] < 1 && phase.MaxHP[i] > 0)
							{
								int side = phase.AttackSide;
								if (phase.MaxHP[side] > 0 && phase.HP[side] < 1)
								{
									break;
								}

								damageHash = 3;
								decided = true;
								break;
							}
						}

						if (!decided)
						{
							if (phase.IsDamageHigh)
							{
								damageHash = animsets[defendSide].SelectInOrder(new int[2] { 0x5a9948eb, -0x622edd34 });
							}
							else
							{
								damageHash = 2;
							}
						}
					}

					phase.DamageHash = damageHash;
				}

				if (phase.hitType.Any(Phase.HitType.Guard))
				{
					// Blob <PrivateImplementationDetails>.F22ABE2D from global-metadata.dat (decomp printed { -0x14608cb6, 0x5a9948eb, 0 })
					phase.DamageHash = animsets[defendSide].SelectInOrder(new int[3] { -0x14608cb6, 0x6c18e529, 0x55694079 });
				}

				if (phase.hitType.Any(Phase.HitType.ChainGuard))
				{
					phase.DamageHash = -0x14608cb6;
					int guardSide = phase.GetGuardSide();
					if (guardSide >= 0 && guardSide < gameStatus.Length)
					{
						CharacterAppearance appearance = gameStatus[guardSide].Appearance;
						CharacterAnimset guardAnimset = appearance == null ? null : appearance.AnimSet;
						if (guardAnimset)
						{
							// Blob <PrivateImplementationDetails>.F22ABE2D from global-metadata.dat (decomp printed { -0x14608cb6, 0x5a9948eb, 0 })
							phase.DamageHash = guardAnimset.SelectInOrder(new int[3] { -0x14608cb6, 0x6c18e529, 0x55694079 });
						}
					}
				}

				if (phase.hitType.Any(Phase.HitType.Miss))
				{
					int weaponStyle = (int)gameStatus[attackSide].WeaponStyle;
					if (weaponStyle == 1)
					{
						int missHash;
						Phase next = phase.Next;
						// In a live playlist the next row is still editable. Only
						// its attacking side is needed to choose a counter parry.
						int? following = next != null && next != Phase.Null ? next.AttackSide : nextViewerSide;
						var pool = !following.HasValue || following.Value == phase.AttackSide ? Pool.NoCounter :
							!animsets[defendSide].Has(Hash.ParryL) ? Pool.MissingParry :
							style.Any(CombatStyle.LastBoss) ? Pool.LastBoss : Pool.Parry;
						if (pool == Pool.Parry)
						{
							phase.hitType.Change(Phase.HitType.Miss, Phase.HitType.Parry);
							missHash = Roll(defendSide, 0, pool, new int[2] { 0xdf942c7, -0x809805c });
						}
						else
						{
							Phase prev = phase.Prev;
							int lastHash = (prev == null || phase.AttackSide != prev.AttackSide) ? 0 : prev.DamageHash;
							// Blob <PrivateImplementationDetails>.3A9CC650 from global-metadata.dat (decomp printed { -0x6249a1f3, 0x67b9636e, 0 })
							missHash = Roll(defendSide, lastHash, pool, new int[3] { 0x7a0e730a, -0x6249a1f3, 0x67b9636e });
						}

						phase.DamageHash = missHash;
					}
					else if (weaponStyle == 2)
					{
						var deflection = CheckDeflection(gameStatus, attackSide, defendSide);
						if (trace != null) trace.Shot = deflection;
						if (deflection == Deflect.Allowed)
						{
							phase.hitType.Change(Phase.HitType.Miss, Phase.HitType.Knockoff);
						}
						else
						{
							Phase prev = phase.Prev;
							int lastHash = (prev == null || phase.AttackSide != prev.AttackSide) ? 0 : prev.DamageHash;
							phase.DamageHash = Roll(defendSide, lastHash, Pool.Ranged, new int[2] { -0x6249a1f3, 0x67b9636e });
						}
					}
					else
					{
						Phase prev = phase.Prev;
						int lastHash = (prev == null || phase.AttackSide != prev.AttackSide) ? 0 : prev.DamageHash;
						var pool = weaponStyle == (int)WeaponStyle.Magic ? Pool.Magic : Pool.Sideways;
						phase.DamageHash = Roll(defendSide, lastHash, pool, new int[2] { -0x6249a1f3, 0x67b9636e });
					}
				}

				if (phase.hitType.Any(Phase.HitType.Knockoff))
				{
					phase.DamageHash = 1;
				}

				if (style.Any(CombatStyle.LastBoss) && (phase.DamageHash == 0x67b9636e || phase.DamageHash == -0x6249a1f3))
				{
					phase.DamageHash = 0x7a0e730a;
				}
			}
		}

		private void MarkUseAnims(CharacterGameStatus[] gameStatus, CharacterGameStatus[] gsChainAtk, CharacterGameStatus[] gsDragonic)
		{
			int chainIndex = 0;
			PreloadAnims[] anims = new PreloadAnims[gsChainAtk.Length + 14];
			foreach (Phase phase in this)
			{
				int attacker = phase.AttackSide;
				if (Side.IsChainAtk(attacker))
				{
					attacker = chainIndex + 14;
					if (phase.Next == null || !phase.Next.detail.Any((Phase.Detail)0x2000))
					{
						chainIndex++;
					}
				}

				int defender = Side.ToEnemy(phase.AttackSide);
				if (phase.detail.Any(Phase.Detail.ChainGrd1 | Phase.Detail.ChainGrd2 | Phase.Detail.ChainGrd3 | Phase.Detail.ChainGrd4))
				{
					defender = phase.GetGuardSide();
				}

				int grandewAttacker = Side.ToGrandew(attacker);
				int grandewDefender = Side.ToGrandew(defender);
				if (phase.DamageHash == 3)
				{
					var die = MotionSelect.SelectDie(gameStatus[defender].Appearance, phase);
					phase.DamageHash = die.Item1;
					anims[defender] |= die.Item2;
				}

				if (phase.detail.Any((Phase.Detail)0x10))
				{
					if (Side.IsMaster(attacker))
					{
						if (gameStatus[attacker].EmblemIdentifier == "Luc")
						{
							anims[attacker] |= (PreloadAnims)0xc0000020UL;
						}
					}
				}

				anims[attacker] |= PreloadAnimsEx.HashToBit(phase.AttackHash);
				anims[defender] |= PreloadAnimsEx.HashToBit(phase.DamageHash);
				if (phase.detail.Any(Phase.Detail.ChainGrd1 | Phase.Detail.ChainGrd2 | Phase.Detail.ChainGrd3 | Phase.Detail.ChainGrd4))
				{
					if (Side.IsPlayerSide(phase.AttackSide))
					{
						anims[Side.ToEnemy(phase.AttackSide)] |= (PreloadAnims)0x80000UL;
						anims[Side.ToGrandew(Side.ToEnemy(phase.AttackSide))] |= (PreloadAnims)0x80000UL;
					}
					else
					{
						anims[Side.ToEnemy(phase.AttackSide)] |= (PreloadAnims)0x100000UL;
						anims[Side.ToGrandew(Side.ToEnemy(phase.AttackSide))] |= (PreloadAnims)0x100000UL;
					}

					anims[6] = (PreloadAnims)0xc0200000UL;
					anims[7] = (PreloadAnims)0xc0200000UL;
					anims[8] = (PreloadAnims)0xc0200000UL;
					anims[9] = (PreloadAnims)0xc0200000UL;
					anims[10] = (PreloadAnims)0xc0200000UL;
					anims[11] = (PreloadAnims)0xc0200000UL;
					anims[12] = (PreloadAnims)0xc0200000UL;
					anims[13] = (PreloadAnims)0xc0200000UL;
				}

				if (phase.detail.Any((Phase.Detail)0x10))
				{
					anims[6] = (PreloadAnims)0x100000000UL;
					anims[7] = (PreloadAnims)0x100000000UL;
					anims[8] = (PreloadAnims)0x100000000UL;
					anims[9] = (PreloadAnims)0x100000000UL;
					anims[10] = (PreloadAnims)0x100000000UL;
					anims[11] = (PreloadAnims)0x100000000UL;
					anims[12] = (PreloadAnims)0x100000000UL;
					anims[13] = (PreloadAnims)0x100000000UL;
				}

				if (grandewAttacker >= 0)
				{
					if (phase.detail.Any((Phase.Detail)0x10))
					{
						anims[grandewAttacker] |= (PreloadAnims)0x100000000UL;
					}
					else
					{
						anims[grandewAttacker] |= (PreloadAnims)0x1fUL;
					}
				}

				if (grandewDefender >= 0)
				{
					if (phase.hitType.NoneOf((Phase.HitType)2))
					{
						anims[grandewDefender] |= anims[defender] & (PreloadAnims)0x8203f80UL;
					}
				}

				if (phase.hitType.Any((Phase.HitType)0x104))
				{
					anims[attacker] |= (PreloadAnims)0x20000000UL;
					if (grandewAttacker >= 0)
					{
						anims[grandewAttacker] |= (PreloadAnims)0x20000000UL;
					}
				}
				else if (phase.hitType.Any((Phase.HitType)0x40))
				{
					anims[defender] |= (PreloadAnims)0x80000UL;
				}
			}

			anims[2] |= (PreloadAnims)0xc01c0000UL;
			anims[3] |= (PreloadAnims)0xc01c0000UL;
#if UNITY_EDITOR || !UNITY_SWITCH
			// Eternal Combat and the live queue can request actions beyond the initial script.
			// Masked slots would keep the Nul0AM template clips, with no contact events.
			if (CombatViewer.Instance != null && CombatViewer.Instance.PreloadViewerActions)
			{
				anims[0] = (PreloadAnims)long.MaxValue;
				anims[1] = (PreloadAnims)long.MaxValue;
			}
#endif

			for (int i = 0; i < 14; i++)
			{
				RegisterPreloadAnim(anims[i], gameStatus[i]);
			}

			for (int i = 0; i < gsChainAtk.Length; i++)
			{
				RegisterPreloadAnim(anims[14 + i], gsChainAtk[i]);
			}

			for (int i = 0; i < 4; i++)
			{
				RegisterPreloadAnim((PreloadAnims)0x4000, gsDragonic[i]);
			}
		}

		private static void RegisterPreloadAnim(PreloadAnims use, CharacterGameStatus gs)
		{
			if (gs.IsValid())
			{
				PreloadAnims preload = use;
				if (use.has((PreloadAnims)0x3880))
				{
					preload = use | (PreloadAnims)0x100;
				}

				if (gs.Appearance && gs.Appearance.AnimSet)
				{
					gs.Appearance.AnimSet.PreloadAnims = preload;
				}
			}
		}

		public int GetBrokenSide()
		{
			for (int i = Count - 1; i >= 0; i--)
			{
				if (this[i].detail.Any(Phase.Detail.Break))
				{
					return Side.ToEnemy(this[i].AttackSide);
				}
			}

			return -1;
		}
	}
}
