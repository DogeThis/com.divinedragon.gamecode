using UniRx;
using UnityEngine;

namespace Combat
{
	internal sealed class ActionDamage : ActionBase
	{
		private Character m_Attacker;
		private Character m_Damager;
		private AnimationEvent m_HitEv;
		public override string Name
		{
			get
			{
				return "Damage";
			}
		}

		public override bool AbortByInterrupt
		{
			get
			{
				return true;
			}
		}

		public ActionDamage(Character attacker, Character damager, Phase phase, AnimationEvent ev, ActionAttack attack) : base(damager, phase)
		{
			m_Attacker = attacker;
			m_Damager = damager;
			m_HitEv = ev;
			int damageHash = m_Phase.DamageHash;
			if (m_HitEv.HitIsDummy() || RuntimeAnimUtil.IsDamageSideAll(m_Phase.DamageHash))
			{
				m_Phase.DamageHash = ResolveAll(m_Phase, m_HitEv);
			}

			m_Damager.Observable.OnActionDamage.OnNext(m_HitEv);
			if (IsNotDummy())
			{
				if (m_Phase.detail.All(Phase.Detail.EngageAttack | Phase.Detail.LastAttack))
				{
					if (m_Phase.Damage[m_Phase.DamageSide] == 0)
					{
						m_Phase.hitType.Change(Phase.HitType.Hit, Phase.HitType.Guard);
					}
				}

				Observable.NextFrame(FrameCountType.Update).Subscribe(_ => HUDPopupGroup.DamagePopup(m_Phase)).AddToWorldDisposer(null);
				if (m_Phase.detail.Any(Phase.Detail.Break))
				{
					m_Damager.Effect.CreateBreak();
					m_Damager.GameStatus.Stun();
					CombatWorld.Instance.Observable.OnHitstopEnd.FirstOrDefault().Subscribe(_ => WeaponTossUtility.Toss(m_Damager, 8f, false)).AddToWorldDisposer(m_Damager.gameObject);
				}

				if (m_Phase.detail.Any(Phase.Detail.Smash))
				{
					m_Damager.Effect.CreateSmash();
					if (m_Phase.DamageHash == 0x5a9948eb)
					{
						if (m_Damager.Builder.Appearance.AnimSet.CanBeSmashed)
						{
							PrefetchedSignal signal = m_Damager.Prefetched[0x5a9948eb];
							if (signal.IsNotNull())
							{
								AnimationEvent groundEv = RuntimeAnimationEventUtility.FindByName(signal.Clip.events, "地面パーティクル");
								float duration;
								if (groundEv == null)
								{
									duration = 0.35f;
								}
								else
								{
									duration = groundEv.time;
								}

								Vector3 pos = m_Damager.transform.position;
								Vector3 target = m_Damager.ToXHZ(pos + m_Attacker.DirToEnemy2D * 8f);
								m_Damager.Move.JumpTo(target, duration, true);
							}
						}
					}
				}

				if (RuntimeAnimUtil.IsEvasion(m_Phase.DamageHash))
				{
					CombatWorld.Instance?.Timespace.EvasionSpeed.Start();
				}
			}

			if (!(CombatWorld.Instance?.Record?.CombatStyle.Any(CombatStyle.LastBoss) == true))
			{
				PrefetchedSignal damageSignal = m_Damager.Prefetched[m_Phase.DamageHash];
				if (damageSignal.TransitionDuration == 0f)
				{
					int attackHash = m_Phase.AttackHash;
					CharacterTurn turn = m_Damager.Turn;
					FXZ targetDir;
					if (attackHash == 0x2f234971)
					{
						targetDir = m_Attacker.AttackBeatenDir;
					}
					else
					{
						targetDir = FXZ.AtoB(m_Damager.Pos2D, m_Attacker.Joint.c_hip_jnt_position);
					}

					turn.SetDir(targetDir);
				}
				else
				{
					m_Damager.Turn.TurnToEnemy();
				}
			}

			m_Damager.FSM.Trace?.Reaction(this, attack, damageHash, m_Phase, m_HitEv);
			m_Damager.Play(m_Phase.DamageHash, 0, -1f, -1f);
			DamageSound.Play(m_Attacker, m_Damager, m_Phase, m_HitEv);
			m_Phase.DamageHash = damageHash;

			bool IsNotDummy()
			{
				if (m_HitEv.HitIsDummy())
				{
					return m_Phase.detail.Any(Phase.Detail.Rush);
				}

				return true;
			}
		}

		public void RunLyingWhenDie()
		{
			if (!m_HitEv.HitIsDummy() && m_Phase.IsDeadDamager())
			{
				CP.Sound.OnDie();
				int damageHash = m_Phase.DamageHash;
				if (RuntimeAnimUtil.IsDie(damageHash))
				{
					CP.IKFoot.SetActive(false);
					CP.Lying.Run(damageHash);
					Character grandew = CP.Grandew;
					if (grandew)
					{
						grandew.IKFoot.SetActive(false);
						grandew.Lying.Run(damageHash);
					}
				}
			}
		}

		private static int ResolveAll(Phase phase, AnimationEvent ev)
		{
			int damageHash = phase.DamageHash;
			if (ev.HitIsDummy())
			{
				CharacterBuilder builder = phase.Damager?.Builder;
				if (builder != null)
				{
					CharacterAppearance appearance = builder.Appearance;
					CharacterAnimset animSet = appearance?.AnimSet;
					if (animSet)
					{
						int[] candidates;
						if (RuntimeAnimUtil.IsDamage(damageHash) || RuntimeAnimUtil.IsDie(damageHash))
						{
							candidates = new int[]
							{
								Hash.DamageMidB,
								Hash.DamageMidDU,
								Hash.DamageMidUD
							};
						}
						else
						{
							if (!RuntimeAnimUtil.IsEvasion(damageHash))
							{
								return damageHash;
							}

							candidates = new int[]
							{
								Hash.Guard,
								Hash.EvasionB,
								Hash.EvasionL,
								Hash.EvasionR
							};
						}

						return animSet.SelectInOrder(candidates);
					}
				}

				return damageHash;
			}

			if (phase.DamageHash == 2)
			{
				return MotionSelect.SuggestDamage(phase, ev);
			}

			return -0x622edd34;
		}

		public override void OnUpdate()
		{
			if (!CP.IsIdle && !App.Fade.IsFadeOut())
			{
				return;
			}

			Exit();
		}
	}
}
