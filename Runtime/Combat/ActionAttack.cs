using System;
using System.Runtime.InteropServices;
using UniRx;
using UnityEngine;

namespace Combat
{
	internal sealed class ActionAttack : ActionObservable
	{
		private enum Stage
		{
			None,
			Approach,
			Attack,
			End
		}

		private float m_ChainAttackTimeout;
		private float m_ChainSpeedRate = 1f;
		private Stage m_Stage;
		private float m_WorldArrivalTime;
		private float m_FarAttackRangeSq;
		private Character m_ChainGuard;
		private bool m_bHitPassed;
		private float m_TimeToNext;
		private bool m_IsNotRepelled;
		private bool m_再生ジャンプPassed;
		public override string Name
		{
			get
			{
				return "Attack";
			}
		}

		public override bool AbortByInterrupt
		{
			get
			{
				return true;
			}
		}

		public ActionAttack(Character chr, Phase phase, float timeToChainAttack = 999f) : base(chr, phase)
		{
			m_ChainAttackTimeout = timeToChainAttack;
		}

		private void NextStage()
		{
			switch (m_Stage++)
			{
				case Stage.None:
					EnterApproach();
					break;
				case Stage.Approach:
					EnterAttack();
					break;
				case Stage.Attack:
					Exit();
					break;
			}
		}

		public override void OnEnter()
		{
			base.OnEnter();
			CP.Signal.InitOnAttackState();
			Stage stage = m_Stage;
			m_Stage = stage + 1;
			if (stage == Stage.Attack)
			{
				Exit();
				return;
			}

			if (stage == Stage.Approach)
			{
				EnterAttack();
				return;
			}

			if (stage == Stage.None)
			{
				EnterApproach();
			}
		}

		public override void OnUpdate()
		{
			if (CP.Timespace.DeltaTime != 0f)
			{
				base.OnUpdate();
				if (m_Stage == Stage.Attack)
				{
					UpdateAttack();
				}
				else if (m_Stage == Stage.Approach)
				{
					UpdateApproach();
				}

				m_ChainAttackTimeout -= CombatTimespace.SmoothDeltaTime;
				if (m_ChainAttackTimeout < 0f && m_bHitPassed)
				{
					Exit();
					return;
				}
			}
		}

		public override void OnExit()
		{
			base.OnExit();
			if (m_ChainSpeedRate != 1f && 0f < m_ChainSpeedRate)
			{
				CombatWorld.Instance.Timespace.MultiplyToWorldTimeScale(1f / m_ChainSpeedRate);
			}

			CP.Timespace.ResetPerPlay();
		}

		private void EnterApproach()
		{
			m_FarAttackRangeSq = 0f;
			CombatWorld world = CombatWorld.Instance;
			bool predicted = false;
			if (world == null)
			{
				NextStage();
			}
			else if (CP.Enemy == null)
			{
				NextStage();
			}
			else
			{
				CombatRecord record = world.Record;
				var run = record.Preview?.RunIn == true && record.CurrentPhase == m_Phase ? record.Preview : null;
				if (run != null) run.RunIssue = "The attack did not use an approach.";
				if (m_Phase.AttackHash == -0x56203bfa && record.GameStatus[Side.ToMaster(m_Phase.AttackSide)].EmblemIdentifier != "Luc")
				{
					NextStage();
				}
				else if (Side.IsChainAtk(m_Phase.AttackSide) && (!m_Phase.Attacker.Builder.IsBrawl || m_Phase.detail.Any(Phase.Detail.ChainAtk2)))
				{
					NextStage();
				}
				else
				{
					if (m_Phase.AttackHash == 0)
					{
						m_Phase.AttackHash = 0x12fbdca6;
					}

					Phase prev = m_Phase.Prev;
					bool chainGuard = prev != null && prev.detail.Any(Phase.Detail.ChainGrd);
					CameraManager.Instance.UpdateSituation(CameraSituation.EnterApproach, chainGuard);
					if (chainGuard)
					{
						Character guarder = CombatWorld.Instance.Characters[prev.GetGuardSide()];
						guarder.DitherFade.SetFadeAlpha(0f);
						record.Location.RelocateAfterChainGuard(CombatWorld.Instance.Characters, guarder);
					}

					if (prev != null && prev.DamageSide == CP.Side && prev.hitType.Any(Phase.HitType.Parry) && m_Phase.AttackHash != -0x530f334a && !m_Phase.detail.Any(Phase.Detail.ChainGrd))
					{
						CP.FSM.Trace?.Record(ViewerTrace.Kind.AfterParry, this);
						NextStage();
					}
					else
					{
						PrefetchedSignal signal = CP.Prefetched[m_Phase.AttackHash];
						bool hasRange = signal.IsAttackRangeValid;
						if (hasRange && !record.CombatStyle.Any(CombatStyle.Crosscut))
						{
							float distance = FXZ.Distance(CP.Pos2D, CP.Enemy.Pos2D);
							float farRange = signal.AttackFarRange;
							float nearRange = signal.AttackNearRange;
							if (record.CombatStyle.Any(CombatStyle.Training))
							{
								nearRange = Mathf.Min(nearRange, 5f);
								farRange = Mathf.Min(farRange, 10f);
							}

							CP.FSM.Trace?.Range(this, distance, nearRange, farRange);
							if (run != null && distance <= farRange)
								run.RunIssue = "No run needed for this attack. Try a larger starting distance.";
							if (!(distance <= farRange && nearRange <= distance))
							{
								if (!(distance < nearRange))
								{
									if (farRange < distance)
									{
										float target = farRange + 1f > distance ? distance - 1f : farRange;
										bool fromMaxSpeed = Side.IsChainAtk(CP.Side) || (CP.Record.CombatStyle.Any(CombatStyle.RunStart) && m_Phase.detail.Any(Phase.Detail.FirstAttack));
										float wallDistance;
										float blockDistance;
										if (record.CombatStyle.All(CombatStyle.Brawl))
										{
											wallDistance = 15f;
											blockDistance = 15f;
										}
										else
										{
											wallDistance = 15f;
											UnityEngine.RaycastHit wallHit;
											if (Physics.Raycast(CP.transform.position + Vector3.up * CP.GetTall(), CP.transform.forward, out wallHit, 15f, Layer.Mask.Border))
											{
												wallDistance = wallHit.distance;
											}

											blockDistance = 15f;
											UnityEngine.RaycastHit blockHit;
											if (Physics.Raycast(CP.transform.position + Vector3.up * CP.GetTall(), CP.transform.forward, out blockHit, 15f, Layer.Mask.Camera))
											{
												blockDistance = blockHit.distance;
											}
										}

										float runDistance = Mathf.Min(distance - target, wallDistance - (CP.Builder.Appearance.GetBodySize() + 0.8f), blockDistance - (CP.Builder.Appearance.GetBodySize() + 2.5f));
										if (1f <= runDistance)
										{
											// Only choose the entry animation after combat has decided
											// to move. Match the speed used by the arrival prediction.
											if (run != null)
											{
												fromMaxSpeed = run.Action == "RunLoop";
												run.RunIssue = null;
											}
											CP.Turn.TurnToEnemy();
											CP.Move.RunTo(CP.Enemy.Pos2D, fromMaxSpeed);
											CP.FSM.Trace?.Record(ViewerTrace.Kind.Run, this);
											float arriveTime = CP.Move.CalcTimeToArrive(runDistance, fromMaxSpeed);
											m_WorldArrivalTime = arriveTime + CombatTimespace.Time;
											m_FarAttackRangeSq = target * target;
											CP.Observable.OnArrivalTimePredicted.OnNext((m_WorldArrivalTime, -0x73d05908));
											CP.Turn.TurnToEnemy();
											predicted = true;
										}
										else
										{
											CP.FSM.Trace?.RunLimited(this, runDistance);
											if (run != null) run.RunIssue = "The approach was blocked.";
											m_WorldArrivalTime = 0f;
										}
									}
								}
								else if (!RuntimeAnimUtil.IsEvasion(CP.Enemy.PlayingHash))
								{
									float playTime = CP.Play(0x7a0e730a, 0, -1f, -1f);
									CP.FSM.Trace?.Record(ViewerTrace.Kind.Retreat, this, Hash.EvasionB);
									float cancel = CP.PlayingStore.BackwardCancel(CP.Config.BackwardCancelRatio);
									float span = CP.Timespace.CalcTimespanInRealtime(playTime, cancel);
									m_WorldArrivalTime = span + CombatTimespace.Time;
									CP.Observable.OnArrivalTimePredicted.OnNext((m_WorldArrivalTime, 0x7a0e730a));
									CP.Turn.TurnToEnemy();
									predicted = true;
								}
								else
								{
									CP.FSM.Trace?.Record(ViewerTrace.Kind.AlreadyEvading, this, CP.Enemy.PlayingHash);
								}
							}
							else
							{
								m_WorldArrivalTime = 0f;
							}
						}
						else
						{
							CP.FSM.Trace?.Record(hasRange ? ViewerTrace.Kind.Crosscut : ViewerTrace.Kind.InvalidRange, this);
						}
					}
				}
			}

			if (!predicted)
			{
				CP.Observable.OnArrivalTimePredicted.OnNext((0f, 0x55694079));
			}

			if (m_Phase.detail.Any(Phase.Detail.ChainGrd))
			{
				ChainGuardPresentation();
			}
		}

		private void ChainGuardPresentation()
		{
			Character guard = CombatWorld.Instance.Characters[m_Phase.GetGuardSide()];
			FXZ battleDir = default(FXZ);
			m_ChainGuard = guard;
			guard.DitherFade.SetFadeAlpha(0f);
			if (m_WorldArrivalTime < CombatTimespace.Time + 0.2f)
			{
				float played = CP.Play(0x7a0e730a);
				float arrival = CP.PlayingStore.BackwardCancel(CP.Config.BackwardCancelRatio);
				m_WorldArrivalTime = (arrival - played) + CombatTimespace.Time;
				CP.Observable.OnArrivalTimePredicted.OnNext(new ValueTuple<float, int>(m_WorldArrivalTime, 0x7a0e730a));
			}

			float maxSpeed = guard.Move.MaxRunSpeed;
			float time = (m_WorldArrivalTime - CombatTimespace.Time) + -0.2f;
			FXZ toEnemy = CP.Enemy.Pos2D - CP.Pos2D;
			battleDir = toEnemy.normalized;
			Vector3 dir = Quaternion.Euler(0f, 90f, 0f) * (Vector3)battleDir;
			if (Side.IsEnemySide(CP.Side))
			{
				dir = -dir;
			}

			float dist = time * maxSpeed;
			guard.Turn.SetDir((FXZ)dir);
			Vector3 start = CP.Enemy.Pos3D - dist * dir;
			guard.Move.WarpTo((FXZ)start);
			guard.Move.RunTo(CP.Enemy.Pos2D, true);
			DisposableExtensions.AddTo(Kaneko.DoLater(time + -0.05f, () =>
			{
				guard.Sound.PlayVoice("V_C_Guard");
				Vector3 diff = CP.Enemy.Pos3D - guard.Pos3D;
				if (0.25f < diff.sqrMagnitude)
				{
					guard.Move.WarpTo(CP.Enemy.Pos3D);
				}

				CP.Enemy.Play(Side.IsEnemySide(CP.Enemy.Side) ? -0x6249a1f3 : 0x67b9636e);
				CP.SetEnemyForChainGuard(guard);
			}), m_ActionDisposer);
			DisposableExtensions.AddTo(Kaneko.DoLater(time, () =>
			{
				guard.Move.Stop();
				guard.Turn.TurnToDir(-battleDir);
				guard.Play(-0x14608cb6);
			}), m_ActionDisposer);
			DisposableExtensions.AddTo(Kaneko.DoLater(time + 0.2f + -0.1f, () =>
			{
				CombatWorld.Instance.Timespace.MultiplyToWorldTimeScale(0.25f);
			}), m_ActionDisposer);
			DisposableExtensions.AddTo(Kaneko.DoLater(time + 0.2f + 0.1f, () =>
			{
				CombatWorld.Instance.Timespace.MultiplyToWorldTimeScale(4f);
			}), m_ActionDisposer);
		}

		private void UpdateApproach()
		{
			if (m_ChainGuard != null)
			{
				float alpha = m_ChainGuard.DitherFade.GetAlpha();
				m_ChainGuard.DitherFade.SetFadeAlpha(Mathf.Clamp01(alpha + Time.deltaTime * 4f));
			}

			float time = CombatTimespace.Time;
			if (m_WorldArrivalTime < time || CP.SqDistToEnemy2D < m_FarAttackRangeSq)
			{
				CP.Move.Brake();
				Stage stage = m_Stage;
				m_Stage = stage + 1;
				switch (stage)
				{
					case Stage.None:
						EnterApproach();
						break;
					case Stage.Approach:
						EnterAttack();
						break;
					case Stage.Attack:
						Exit();
						break;
				}
			}
		}

		private void EnterAttack()
		{
			Character enemy = CP.Enemy;
			OnEnterAttack();
			LaunchBehaviour launcher = CP.Launcher;
			if (launcher)
			{
				launcher.OnEnterAttack();
			}

			Character grandew = CP.Grandew;
			if (grandew)
			{
				LaunchBehaviour grandewLauncher = grandew.Launcher;
				if (grandewLauncher)
				{
					grandewLauncher.OnEnterAttack();
				}
			}

			CameraManager.Instance.UpdateSituation(CameraSituation.EnterAttack, false);
			int hash = m_Phase.AttackHash;
			PrefetchedSignal signal = CP.Prefetched[hash];
			if (signal.IsNull())
			{
				hash = 0x12fbdca6;
				signal = CP.Prefetched[hash];
			}

			CP.Turn.TurnToEnemy();
			if (enemy)
			{
				CP.AttackBeatenDir = FXZ.AtoB((FXZ)CP.Joint.c_hip_jnt_position, enemy.Pos2D);
			}

			float startTime = -1f;
			if (Side.IsChainAtk(CP.Side))
			{
				if (!CP.Builder.IsBrawl)
				{
					CP.SetPlayingHashAndStore(hash);
					float localHitTime = HitPredictor.CalcLocalHitTimeFromAttackStart(CP, null, 0f);
					startTime = UnityEngine.Mathf.Max(0f, localHitTime - 0.8f);
					if (CP.Magic != null && 0.8f < CP.Magic.FlyingTime)
					{
						m_ChainSpeedRate = 2f;
						CombatWorld.Instance.Timespace.MultiplyToWorldTimeScale(m_ChainSpeedRate);
						m_ChainAttackTimeout = m_ChainAttackTimeout * m_ChainSpeedRate;
						startTime = localHitTime + m_ChainSpeedRate * -0.8f;
					}
				}
			}

			CP.FSM.Trace?.Record(ViewerTrace.Kind.Strike, this, hash, m_Phase.AttackHash);
			float playTime = CP.Play(hash, (PlayFlags)0, -1f, startTime);
			if (!m_Phase.hitType.Any(Phase.HitType.Miss | Phase.HitType.Parry))
			{
				CP.Timespace.SetImpactAdjust(true);
			}

			if (hash == -0x56203bfa)
			{
				if (enemy)
				{
					enemy.transform.position = (CP.Pos2D + CP.DirToEnemy2D * signal.AttackFarRange).ToXHZ();
					enemy.Turn.SetToEnemy();
				}

				Character grandewTarget = CP.Grandew;
				if (grandewTarget)
				{
					grandewTarget.Play(-0x56203bfa, (PlayFlags)0, -1f, -1f);
				}

				Character[] characters = CombatWorld.Instance.Characters;
				for (int i = 6; i < 14; i++)
				{
					if (!(characters[i] == null))
					{
						characters[i].Builder.IsVisible = true;
						characters[i].DitherFade.SetFadeAlpha(1f);
						characters[i].Play(-0x56203bfa, (PlayFlags)0, -1f, -1f);
					}
				}
			}
			else
			{
				float hitTime = HitPredictor.CalcLocalHitTimeFromAttackStart(CP, m_Phase.Skills, playTime);
				hitTime = hitTime + CombatTimespace.Time;
				if (m_Phase.hitType.Any(Phase.HitType.Knockoff))
				{
					if (enemy && enemy.Prefetched.HasKnockoffAttack)
					{
						enemy.FSM.AddFirst(new ActionKnockoff(enemy, m_Phase, hitTime));
					}
				}

				CP.Observable.OnHitTimePredicted.OnNext(new System.ValueTuple<float, WeaponStyle>(hitTime, CP.WeaponStyle));
				if (CP.Launcher)
				{
					CP.Launcher?.OnHitTimePredicted(hitTime);
					CharacterIKAim ikAim = CP.IKAim;
					if (ikAim)
					{
						ikAim.AimOn();
					}
				}
			}

			CP.Signal.Subscribeジャンプ(true).AddTo(m_ActionDisposer);
			CP.Signal.Subject再生ジャンプ.Subscribe(chr =>
			{
				if (!m_再生ジャンプPassed)
				{
					int parameter = chr.PlayingEvent.intParameter;
					if (parameter == CP.GameStatus.StarRushComboCount789)
					{
						UnityEngine.AnimationEvent[] events = chr.PlayingStore.Clip.events;
						for (int i = events.Length - 1; i >= 0; i--)
						{
							UnityEngine.AnimationEvent animationEvent = events[i];
							if (animationEvent.functionName == "再生着地")
							{
								CP.SetPlayingAnimationTime(animationEvent.time);
								m_再生ジャンプPassed = true;
								return;
							}
						}
					}
				}
			}).AddTo(m_ActionDisposer);
			CP.Signal.Subject相手回避.Subscribe(chr =>
			{
				Character target = chr?.Enemy;
				if (!(target == null) && m_Phase.hitType.Any(Phase.HitType.Miss | Phase.HitType.Parry))
				{
					UnityEngine.AnimationEvent ev = chr.PlayingEvent;
					Character attacked = CP.Enemy;
					attacked.FSM.AddFirst(new ActionDamage(CP, attacked, m_Phase, ev, this));
				}
			}).AddTo(m_ActionDisposer);
			CP.Signal.Subject命中.Subscribe(chr =>
			{
				UnityEngine.AnimationEvent ev = chr.PlayingEvent;
				if (SignalArgsReaderWriter_Hit.HitIsDummy(ev))
				{
					if (m_再生ジャンプPassed)
					{
						return;
					}
				}
				else
				{
					OnHitPassed(ev);
				}

				Phase.HitType hitType = m_Phase.hitType;
				if (hitType.Any(Phase.HitType.Hit))
				{
					Hit(ev);
				}
				else if (hitType.Any(Phase.HitType.Guard系))
				{
					Guard(ev);
				}
				else if (hitType.Any(Phase.HitType.Parry))
				{
					CP.Enemy.Effect.CreateParry();
				}
				else if (hitType.Any(Phase.HitType.Knockoff))
				{
					HUDPopupGroup.DamagePopup(m_Phase);
				}

				マルスエンゲージ技_連撃Phase進行(chr);
				if (!SignalArgsReaderWriter_Hit.HitIsDummy(ev) && m_Phase.IsSelfDamage())
				{
					SelfHit(ev);
				}
			}).AddTo(m_ActionDisposer);
			void マルスエンゲージ技_連撃Phase進行(Character chr)
			{
				if (SignalArgsReaderWriter_Hit.HitIsDummy(chr.PlayingEvent))
				{
					if (!chr.Phase.detail.NoneOf(Phase.Detail.Rush))
					{
						CombatWorld world = CombatWorld.Instance;
						world.Observable.OnHitPassed.OnNext(chr.PlayingEvent);
						world.Record.PhaseArray.Next();
						SetPhaseForRush(chr.Phase);
						base.OnEnter();
						base.OnEnterAttack();
					}
				}
			}

			CP.Signal.Subject命中直後.Subscribe(chr =>
			{
				if (m_Phase.hitType.Any(Phase.HitType.ChainGuard))
				{
					Observable.NextFrame().Subscribe(_ => chr.SetEnemyToDefault()).AddTo(m_ActionDisposer);
				}
				else
				{
					chr.SetEnemyToDefault();
				}

				if (m_bHitPassed)
				{
					return;
				}

				m_bHitPassed = true;
				chr.Record.UpdateAttackRight();
			}).AddTo(m_ActionDisposer);
			CP.Signal.Subject命中最後.Subscribe(chr =>
			{
				CombatWorld world = CombatWorld.Instance;
				if (world)
				{
					world.Observable.OnHitPassed.OnNext(chr.PlayingEvent);
				}
			}).AddTo(m_ActionDisposer);
			CP.Observable.OnAnimChanged.Subscribe(animHash =>
			{
				if (animHash != -0x24ecfa2b && animHash != 0x5a9948eb && animHash != 0x790d6c2a)
				{
					m_IsNotRepelled = true;
				}
			}).AddTo(m_ActionDisposer);
			if (CP.WeaponStyle == WeaponStyle.Hit)
			{
				CP.Signal.Subject相手動作.Subscribe(chr =>
				{
					string parameter = chr.PlayingEvent?.stringParameter;
					if (parameter == "Ready")
					{
						chr.Observable.OnFocusEnemy.OnNext(UniRx.Unit.Default);
					}
				}).AddTo(m_ActionDisposer);
			}
			else
			{
				CP.Signal.Subject前キャンセル.Subscribe(chr =>
				{
					chr.Observable.OnFocusPlayer.OnNext(UniRx.Unit.Default);
				}).AddTo(m_ActionDisposer);
				CP.Signal.Subject発射.Subscribe(chr =>
				{
					Kaneko.DoLater(0.11666667f, () => chr.Observable.OnFocusEnemy.OnNext(UniRx.Unit.Default)).AddTo(m_ActionDisposer);
				}).AddTo(m_ActionDisposer);
			}

			if (CP.Record.CombatStyle.Any(CombatStyle.Crosscut) && (m_Phase.IsComboToNext || m_Phase.detail.Any(Phase.Detail.LastAttack)))
			{
				m_TimeToNext = 0.5f;
			}
		}

		private void UpdateAttack()
		{
			CombatWorld world = CombatWorld.Instance;
			if (m_TimeToNext < 0f)
			{
				if ((m_IsNotRepelled || CP.IsIdle || App.Fade.IsFadeOut()) && !world.Timespace.HitStop.IsRunning)
				{
					switch (m_Stage++)
					{
						case Stage.Attack:
							Exit();
							break;
						case Stage.Approach:
							EnterAttack();
							break;
						case Stage.None:
							EnterApproach();
							break;
					}
				}
			}

			if (m_bHitPassed)
			{
				m_TimeToNext -= CP.Timespace.DeltaTime;
			}
		}

		private void Hit(AnimationEvent ev)
		{
			CombatWorld world = CombatWorld.Instance;
			if (world == null)
			{
				return;
			}

			CombatRecord record = world.Record;
			if (record == null)
			{
				return;
			}

			Vector3 ForecastDropOffset(CombatWorld w)
			{
				if (!CombatStyleExMethods.Any(w.Record.CombatStyle, CombatStyle.EngageAttack))
				{
					Character damager = m_Phase.Damager;
					Vector3 fallPos = damager.PlayingStore.WorldDieFallPos(damager.transform, 1);
					Vector3 position = damager.transform.position;
					float[] table = ExpansionOffset2D.XY;
					for (int i = 0; i < table.Length; i += 2)
					{
						Vector3 candidate = new Vector3(fallPos.x + table[i], fallPos.y, fallPos.z + table[i + 1]);
						if (!Physics.CheckSphere(candidate, 1f, Layer.Mask.Border))
						{
							bool isFlat;
							FXZEx.ToWideABCD(candidate, out isFlat);
							if (isFlat)
							{
								float dx = candidate.x - fallPos.x;
								float dy = candidate.y - fallPos.y;
								float dz = candidate.z - fallPos.z;
								Vector3 check = new Vector3(position.x + dx, position.y + dy, position.z + dz);
								if (!Physics.CheckSphere(check, 0.7f, Layer.Mask.Border))
								{
									return new Vector3(dx, dy, dz);
								}
							}
						}
					}
				}

				return Vector3.zero;
			}

			void MoveAllCharacters(ref Vector3 offset)
			{
				if (Kaneko.IsZero(offset))
				{
					return;
				}

				Character damager = m_Phase.Damager;
				Vector3 before = damager.transform.position;
				foreach (Character chr in world.Characters)
				{
					if (chr)
					{
						Vector3 pos = chr.transform.position;
						chr.transform.position = chr.ToXHZ(new Vector3(pos.x + offset.x, pos.y + offset.y, pos.z + offset.z));
						chr.Move.Stabilize();
					}
				}

				offset.y = damager.transform.position.y - before.y;
			}

			Character enemy = CP.Enemy;
			Character target = CP;
			ActionDamage damage;
			if (enemy)
			{
				Phase phase = target.Phase;
				damage = new ActionDamage(target, enemy, phase, ev, this);
				enemy.FSM.AddFirst(damage);
				target = enemy;
			}
			else
			{
				HUDPopupGroup.DamagePopup(m_Phase);
				damage = null;
			}

			Vector3 offset = Vector3.zero;
			bool finished;
			if (SignalArgsReaderWriter_Hit.HitIsDummy(ev))
			{
				finished = false;
			}
			else if (!m_Phase.detail.Any(Phase.Detail.LastAttack) || !m_Phase.IsDeadSomeone())
			{
				finished = false;
			}
			else
			{
				FinishStyle finishStyle = record.FinishStyle;
				if (finishStyle == FinishStyle.EnemyBossKilled)
				{
					if (!m_Phase.IsStandingDie)
					{
						offset = ForecastDropOffset(world);
						MoveAllCharacters(ref offset);
					}

					App.SingletonMonoBehaviour<CameraManager>.Instance.UpdateSituation(CameraSituation.DeadBoss, false);
					finished = true;
				}
				else if (finishStyle == FinishStyle.PlayerKilled)
				{
					if (!m_Phase.IsStandingDie)
					{
						offset = ForecastDropOffset(world);
						MoveAllCharacters(ref offset);
					}

					App.SingletonMonoBehaviour<CameraManager>.Instance.UpdateSituation(CameraSituation.DeadPlayer, false);
					finished = true;
				}
				else
				{
					finished = false;
				}
			}

			if (damage != null)
			{
				damage.RunLyingWhenDie();
			}

			Vector3 slashDir = Vector3.zero;
			SlashType slashType;
			Magic magic = CP.Magic;
			if (magic == null || CP.WeaponStyle == WeaponStyle.Special)
			{
				if (ev == null)
				{
					slashDir = CP.WorldHitDir;
					slashType = SlashType.Sting;
				}
				else
				{
					slashDir = CP.transform.TransformDirection(SignalArgsReaderWriter_Hit.HitSlashDir(ev));
					if (Kaneko.IsZero(slashDir))
					{
						slashDir = Vector3.down;
					}

					slashType = SignalArgsReaderWriter_Hit.HitSlashType(ev, null);
				}
			}
			else
			{
				slashType = SlashType.Magic;
			}

			CharacterJoint joint = target.Joint;
			Vector3 hitPos = new Vector3(joint.lookAt_loc_position.x + offset.x, joint.lookAt_loc_position.y + offset.y, joint.lookAt_loc_position.z + offset.z);
			if (slashType == SlashType.Magic)
			{
				if (ev != null)
				{
					CP.Magic?.OnHitMagicSwordHit();
				}
			}
			else
			{
				TR tr = new TR(hitPos, slashDir);
				target.Effect.CreateHit(tr, slashType, m_Phase.DamageEffectLevel);
				if (!SignalArgsReaderWriter_Hit.HitIsDummy(ev))
				{
					Character grandew = CP.Grandew;
					if (grandew)
					{
						PrivateEffectCatalog catalog = grandew.Builder.PrivateEffectCatalog;
						if (catalog)
						{
							GameObject syncHit = catalog.SyncHitEffect;
							if (syncHit)
							{
								Vector4 wide = FXZEx.ToWideABCD(tr.position);
								float limit = tr.position.y - 2f;
								if (wide.w < limit)
								{
									wide = new Vector4(0f, 1f, 0f, limit);
								}

								tr.position.y = wide.w;
								Vector3 normal = wide;
								tr.rotation = Kaneko.QuaternionFromNormal(normal);
								target.Effect.CreatePairingHit(syncHit, tr);
							}
						}
					}
				}
			}

			if (SignalArgsReaderWriter_Hit.HitIsDummy(ev))
			{
				return;
			}

			if (m_Phase.detail.Any(Phase.Detail.Efficacy))
			{
				target.Effect.CreateEfficacyHit();
			}

			float hitStopTime = HitStopUtility.CalcHitStopBaseTime(m_Phase) * SignalArgsReaderWriter_Hit.HitstopScaleAsFloat(ev);
			bool toLast;
			if (CombatStyleExMethods.All(record.CombatStyle, CombatStyle.EngageAttack | CombatStyle.ChainAttack) && Side.ToGrandewChr(m_Phase.AttackSide) == null)
			{
				toLast = true;
			}
			else
			{
				toLast = record.FinishStyle == FinishStyle.LastBossKilled;
			}

			bool bossKilled = false;
			if (toLast)
			{
				if (m_Phase.IsLastAttack)
				{
					target.DoLater(0.25f, () => App.Fade.FadeOut(App.Fade.Layer.Combat, Color.white, 1.5f)).AddTo(m_ActionDisposer);
					m_ChainAttackTimeout = 10f;
					m_TimeToNext = 1.75f;
					bossKilled = true;
				}
				else if (finished)
				{
					bossKilled = true;
				}
			}
			else if (!m_Phase.IsDeadSomeone() && m_Phase.detail.Any(Phase.Detail.Smash))
			{
				if (!finished)
				{
					hitStopTime += hitStopTime;
				}
				else
				{
					bossKilled = true;
				}
			}
			else if (finished)
			{
				bossKilled = true;
			}

			if (bossKilled)
			{
				CombatTimespace timespace = CombatWorld.Instance.Timespace;
				timespace.MultiplyToWorldTimeScale(timespace.BossKilledTimeScale, timespace.BossKilledTimeScaleDuration);
				hitStopTime = timespace.BossKilledHitStopTime * timespace.BossKilledTimeScale;
			}

			if (!m_Phase.IsHeal())
			{
				Character damaged = world.Characters[m_Phase.DamageSide];
				if (damaged)
				{
					world.Timespace.HitStop.Start(hitStopTime);
					App.SingletonMonoBehaviour<CameraManager>.Instance.StartShake(1f, damaged.Pos3D, m_Phase.IsCritical);
				}
			}
		}

		private void SelfHit(AnimationEvent ev)
		{
			if (m_Phase.IsSuicide())
			{
				CP.Sound.OnDie();
				if (!m_Phase.detail.Any(Phase.Detail.StandingDie))
				{
					CP.Play(-619510315, (PlayFlags)0, -1f, -1f);
					CP.IKFoot.SetActive(false);
					CP.Lying.Run(-619510315);
				}
				else
				{
					CP.Play(1519995115, (PlayFlags)0, -1f, -1f);
				}
			}
			else
			{
				CP.Play(1519995115, (PlayFlags)0, -1f, -1f);
			}

			if (m_Phase.IsCritical)
			{
				CameraManager.Instance.UpdateSituation((CameraSituation)0xa0, false);
			}

			var fsm = CP.FSM;
			var node = fsm.StateList.First.Next;
			if (node.Value is ActionPostAttackBackstep)
			{
				fsm.Trace?.Record(ViewerTrace.Kind.Remove, node.Value);
				fsm.StateList.Remove(node);
			}
		}

		private void Guard(AnimationEvent ev)
		{
			Character enemy = CP.Enemy;
			if (enemy == null)
			{
				return;
			}

			var guard = new ActionDamage(CP, enemy, m_Phase, ev, this);
			enemy.FSM.AddFirst(guard);
			CP.Enemy.Effect.CreateGuard();
			bool dummy = ev.HitIsDummy();
			bool physical = !dummy && CP.IsPhysicalAttacking;
			bool recoil = physical && m_Phase.detail.NoneOf(Phase.Detail.EngageAttack);
			enemy.FSM.Trace?.Guard(guard, dummy, physical, recoil);
			if (recoil)
			{
				CombatWorld.Instance.Observable.OnHitstopEnd.FirstOrDefault().Subscribe(delegate (Unit _)
				{
					CP.FSM.Trace?.Record(ViewerTrace.Kind.Recoil, this, Hash.Repelled, source: guard);
					CP.Play(0x790d6c2a, (PlayFlags)0, -1f, -1f);
					CP.Signal.Subject手綱.OnNext(null);
					Character grandew = CP.Grandew;
					if (grandew)
					{
						CharacterAnimset animSet = grandew.Builder.Appearance.AnimSet;
						if (animSet != null && animSet.Has(0x790d6c2a))
						{
							grandew.Play(0x790d6c2a, (PlayFlags)0, -1f, -1f);
							grandew.Signal.Subject手綱.OnNext(null);
						}
					}
				}).AddTo(m_ActionDisposer);
			}

			float baseTime = HitStopUtility.CalcHitStopBaseTime(m_Phase);
			CombatWorld.Instance.Timespace.HitStop.Start(baseTime * ev.HitstopScaleAsFloat());
		}
	}
}
