using System;
using System.Runtime.InteropServices;
using UniRx;

namespace Combat
{
	internal class FSMBuilderStandard : FSMBuilder
	{
		private SyncToken[] chainSync;
		private const float ChainAttackTime = 1f;

		protected override void Build()
		{
			if (record.Preview == null)
			{
				base.Build();
				return;
			}

			AppendPreview(true);
		}

		internal static void AppendPreview(bool opening)
		{
			var preview = record.Preview;
			if (opening)
			{
				// The viewer starts with map physics disabled. Let its camera
				// reach the combat layer before a strike can cut the transition.
				FSMAdd_WaitForTransitionCamera(0.85f);
				if (preview.Exchange && CombatViewer.Instance.ResumePlacement == null)
					AppendStartAnim(record.CombatStyle.Any(CombatStyle.RunStart), world.Config.StartAnimeStartTime);
			}
			var actor = chrs[preview.ActorSide];
			var owner = preview.Exchange ? chrs[preview.AttackSide] : actor;
			owner.FSM.Add(new ActionInvoke(() =>
			{
				try { preview.Bind(actor); }
				catch (System.Exception error)
				{
					UnityEngine.Debug.LogWarning("[CombatViewer] Skipping " + preview.Action + ". " + error.Message);
					return;
				}

				var phase = record.CurrentPhase;
				int requested = phase.AttackHash;
				if (preview.Pair(chrs[phase.AttackSide], phase))
				{
					preview.StageExercise(chrs[phase.AttackSide], phase);
					// The defender's opening starts a little later than the attacker's.
					// Wait until it and any staged pose have had time to play.
					if (preview.StagingReady) FSMAdd_SyncEveryone();
					BuildStandardPhase(phase);
				}
				owner.FSM.Trace?.Record(ViewerTrace.Kind.Pair, owner.FSM.CurrentState,
					preview.Exchange ? phase.AttackHash : 0, requested);
				preview.AppendPose(actor);
				// The game's standard phases share two queues. A counter can
				// begin while the first attacker is still recovering.
				preview.Continuous = CombatViewer.Instance.Playback.FollowUp != null;
				if (preview.Exchange && !preview.Continuous)
				{
					// Wait on the attacker. The other fighter can still be idle when
					// the phase starts, before the hit has scheduled its reaction.
					var attacker = chrs[phase.AttackSide];
					attacker.FSM.Add(new ActionWaitFunc(attacker, c =>
						!c.IsIdle || !c.Enemy.IsIdle || preview.ChangingActiveSlot(chrs, true)));
				}
				if (!preview.Continuous) FSMAdd_SyncEveryone();
				preview.Trace?.Schedule(chrs);
			}));
		}

		protected override void BuildEnd()
		{
			Character chr = anyone;
			FSMAdd_SyncEveryone(false);
			if (CombatWorld.Instance.Record.CombatStyle.Any(CombatStyle.Training))
			{
				chr.FSM.Add(new ActionWaitFunc(chr, c => App.GameSound.IsEventPlaying("V_Arena_Lose")));
				FSMAdd_SyncEveryone(false);
			}

			chr.FSM.Add(new ActionDisableSkip());
			if (CombatWorld.Instance.ChainAttackers != null)
			{
				chr.FSM.Add(new ActionInvoke(() =>
				{
					foreach (Character attacker in world.ChainAttackers)
					{
						if (attacker)
						{
							attacker.SkipCombat();
						}
					}
				}) { Role = ActionInvoke.Purpose.EndChain });
			}

			int finishStyle = (int)CombatWorld.Instance.Record.FinishStyle;
			if (finishStyle == 3)
			{
				BuildEnd_EnemyKilled();
			}
			else if (finishStyle == 2)
			{
				BuildEnd_PlayerKilled();
			}
			else if (finishStyle == 1)
			{
				BuildEnd_BothAlive();
			}

			FSMAdd_SyncEveryone(false);
		}

		private static void BuildEnd_BothAlive()
		{
			Character[] chrs = CombatWorld.Instance?.Characters;
			CombatRecord record = CombatWorld.Instance?.Record;
			FSM fsm = chrs[Side.ToMaster(record.LastPhase.AttackSide)].FSM;
			fsm.StateList.AddLast(new ActionInvoke(() =>
			{
				if (CombatWorld.Instance.Skip.IsSkipping)
				{
					return;
				}

				{
					Character emblem = FSMBuilder.chrs[2];
					if (emblem != null)
					{
						emblem.FSM.Clear();
						emblem.Turn.Stop();
						emblem.Move.Stop();
						GranUtility.CalcWaitPosition(emblem, 1.5f, 90f);
						emblem.Aura.Disappear(0f, false);
						float delay = App.Random.Combat.GetMinMax(0.4f, 0.8f);
						Action later = () =>
						{
							emblem.Record.Location.LocateEmblemAfterCombat(emblem);
							emblem.PlayInstant(-0x46e4d33a);
							emblem.Aura.Appear(true);
						};
						CombatWorldDisposer.AddToWorldDisposer(Kaneko.DoLater(delay, later), emblem.gameObject);
					}
				}

				{
					Character emblem = FSMBuilder.chrs[3];
					if (emblem != null)
					{
						emblem.FSM.Clear();
						emblem.Turn.Stop();
						emblem.Move.Stop();
						GranUtility.CalcWaitPosition(emblem, 1.5f, 90f);
						emblem.Aura.Disappear(0f, false);
						float delay = App.Random.Combat.GetMinMax(0.4f, 0.8f);
						Action later = () =>
						{
							emblem.Record.Location.LocateEmblemAfterCombat(emblem);
							emblem.PlayInstant(-0x46e4d33a);
							emblem.Aura.Appear(true);
						};
						CombatWorldDisposer.AddToWorldDisposer(Kaneko.DoLater(delay, later), emblem.gameObject);
					}
				}

				CameraManager camera = App.SingletonMonoBehaviour<CameraManager>.Instance;
				camera?.UpdateSituation((CameraSituation)0x4000000, false);
			}) { Role = ActionInvoke.Purpose.ResetCamera });
		}

		private static void BuildEnd_PlayerKilled()
		{
			Character eg;
			Character chr = chrs[Side.ToMaster(record.LastPhase.AttackSide)];
			eg = chrs[3];
			if (eg)
			{
				chr.FSM.Add(new ActionInvoke(() =>
				{
					if (eg)
					{
						eg.Aura.Disappear(0f, false);
					}
				}));
			}

			if (!record.LastPhase.detail.Any((Phase.Detail)0x80))
			{
				return;
			}

			chr.FSM.Add(new ActionDisableFootIK(false, true));
		}

		private static void BuildEnd_EnemyKilled()
		{
			Character chr = chrs[0];
			chr.FSM.StateList.AddLast(new ActionDisableFootIK(true, false));
			chr.FSM.StateList.AddLast(new ActionInvoke2<Character>(chr, pl =>
			{
				Character g;
				if (CombatWorld.Instance.Skip.IsSkipping)
				{
					return;
				}

				pl.IKLookAt?.SetFixedLookTargetHeight(true);
				pl.Sound.PlayWinVoice();
				CombatWorld.Instance.Record.Location.LocateForWin(chrs);
				if (chrs[2])
				{
					chrs[2].transform.position = UnityEngine.Vector3.one * -100f;
				}

				if (chrs[3])
				{
					chrs[3].transform.position = UnityEngine.Vector3.one * -100f;
				}

				CameraManager.Instance?.UpdateSituation((CameraSituation)0x4000000, false);
				if (pl.GameStatus.IsDying)
				{
					pl.PlayDyingInstant();
				}
				else
				{
					pl.PlayInstant(0x2e14b7ef);
				}

				g = pl.Grandew;
				if (g)
				{
					g.Aura.Disappear(0f, true);
					Kaneko.DoLater(0.5f, () =>
					{
						g.Record.Location.LocateEmblemAfterCombat(g);
						g.Aura.Appear(true);
					}).AddToWorldDisposer(g.gameObject);
					bool isRide = g.Builder.Appearance.IsRide;
					g.DitherFade.m_Radius = isRide ? 1.3f : 0.5f;
				}

				UniRx.Observable.NextFrame().Subscribe(_ =>
				{
					if (chrs[2])
					{
						chrs[2].PlayInstant(-0x46e4d33a);
					}

					if (chrs[3])
					{
						chrs[3].PlayInstant(-0x46e4d33a);
					}

					CombatWorld.Instance.Record.Location.Locate(chrs, (LocationParams.LocateStyle)1);
				});
			}));
			chr.WillPlay(0x2e14b7ef);
		}

		protected override void BuildMain()
		{
			Character chr = anyone;
			if (CombatWorld.Instance.Record.PassiveSkills.IsNotNull())
			{
				chr.FSM.Add(new ActionWaitTime(chr, 0.016666668f));
				FSMAdd_SyncEveryone(false);
			}

			chr.FSM.Add(new ActionInvoke(() =>
			{
				world.Observable.OnAttackRightChanged.OnNext(record.PhaseArray);
			}) { Role = ActionInvoke.Purpose.AnnounceTurn });
			int chainNum = 0;
			foreach (Phase phase in CombatWorld.Instance.Record.PhaseArray)
			{
				if (Side.IsChain(phase.AttackSide))
				{
					if (chainNum == 0)
					{
						FSMAdd_SyncEveryone(false);
					}

					if (!phase.detail.Any(Phase.Detail.ChainAtk2))
					{
						BuildChainAttackPhase(phase, chainNum);
						chainNum++;
					}
				}
				else
				{
					BuildStandardPhase(phase);
				}
			}
		}

		private static void BuildStandardPhase(Phase phase)
		{
			Character chr = chrs[phase.AttackSide];
			chr.FSM.StateList.AddLast(new ActionWaitAttackRight(chr, phase));
			chr.FSM.StateList.AddLast(new ActionAttack(chr, phase, 999f));
			chr.FSM.StateList.AddLast(new ActionPostAttackBackstep(chr, phase));
			if (phase.IsSelfDamage())
			{
				FSMAdd_SyncEveryone(false);
			}
		}

		protected override void BuildStart()
		{
			if ((record?.CombatStyle ?? 0).Any(CombatStyle.Training))
			{
				Start_Training();
				return;
			}

			for (int i = 0; i < 4; i++)
			{
				Character chr = chrs[i];
				if (chr)
				{
					if (chr.GameStatus.IsDying)
					{
						chr.FSM.Add(new ActionInvoke2<Character>(chr, x => x.PlayDyingInstant()));
					}
				}
			}

			if ((record?.CombatStyle ?? 0).Any(CombatStyle.LastBoss))
			{
				if (chrs[0] == null)
				{
					chrs[1].FSM.Add(new ActionPlay(chrs[1], 0x6c18e529, false, -1f));
					chrs[1].FSM.Add(ActionWairForTransitionCamera(0.5f));
					chrs[1].FSM.Add(new ActionEnableSkip());
					return;
				}
			}

			if ((record?.CombatStyle ?? 0).Any(CombatStyle.PreTalk))
			{
				Start_Talk();
				return;
			}

			if ((record?.CombatStyle ?? 0).Any(CombatStyle.Dive))
			{
				Start_WithDive();
				return;
			}

			Start_Default();
		}

		private static void Start_Training()
		{
			float startRate = 0.048076924f;
			AddFsm(0, 0f);
			AddFsm(1, 0.5f);
			FSMAdd_WaitForTransitionCamera(1f);
			AppendDragonStone();
			CombatWorld.Instance.Characters[0].FSM.StateList.AddLast(new ActionEnableSkip());
			void AddFsm(int side, float start)
			{
				Character chr = CombatWorld.Instance.Characters[side];
				Character dragonic = CombatWorld.Instance.CharaDragonic[side];
				Character actor = chr;
				if ((object)dragonic != null)
				{
					actor = dragonic;
				}

				chr.FSM.StateList.AddLast(ActionWairForTransitionCamera(start + startRate));
				chr.FSM.StateList.AddLast(new ActionPlay(actor, -0x240bcaf7, false, -1f));
				chr.FSM.StateList.AddLast(new ActionVoice(actor, "V_Arena_Name"));
				chr.FSM.StateList.AddLast(new ActionWaitFunc(chr, c => App.GameSound.IsEventPlaying("V_Arena_Name")));
				float time = 0f;
				chr.FSM.StateList.AddLast(new ActionWaitFunc(chr, c =>
				{
					time += App.GameTime.UnscaledDeltaTime;
					if (time >= 0.3f)
					{
						return false;
					}

					return cam.TransitionProgress < start + 0.5f;
				}));
				chr.FSM.StateList.AddLast(new ActionInvoke(() =>
				{
					if (cam.TransitionProgress < start + 0.5f)
					{
						cam.TransitionProgress = start + 0.5f;
					}
				}));
			}
		}

		private static void Start_Talk()
		{
			FSMAdd_WaitForTransitionCamera(0.7f);
			int attackRight = record.AttackRight;
			FSM fsm = chrs[attackRight].FSM;
			Character chr = chrs[attackRight];
			fsm.Add(new ActionTalk(chr, chrs[attackRight].Record.Calculator));
			FSMAdd_SyncEveryone(true);
			chrs[attackRight].FSM.Add(new ActionEnableSkip());
			if (style.Any(CombatStyle.EngageAttack))
			{
				return;
			}

			AppendStartAnim(false, -1f);
		}

		private static void Start_Default()
		{
			CombatRecord styleRecord = CombatWorld.Instance?.Record;
			CombatStyle style = default(CombatStyle);
			if (styleRecord != null)
			{
				style = styleRecord.CombatStyle;
			}

			float rate = 0.3f;
			if (!style.Any(CombatStyle.RunStart))
			{
				rate = 0.7f;
			}

			FSMAdd_WaitForTransitionCamera(rate);
			CombatRecord record = CombatWorld.Instance?.Record;
			int attackRight = record.AttackRight;
			Character[] characters = CombatWorld.Instance?.Characters;
			characters[attackRight].FSM.StateList.AddLast(new ActionEnableSkip());
			bool runStart = CombatWorld.Instance.Record.CombatStyle.Any(CombatStyle.RunStart);
			AppendStartAnim(runStart, CombatWorld.Instance.Config.StartAnimeStartTime);
		}

		private static void AppendStartAnim(bool runStart, float startTime)
		{
			CombatRecord combatRecord = record;
			CombatStyle style = 0;
			if (combatRecord != null)
			{
				style = combatRecord.CombatStyle;
			}

			if (style.Any(CombatStyle.DragonChange) && AppendDragonStone())
			{
				return;
			}

			float seconds = App.Random.Combat.GetMinMax(0.1f, 0.3f);
			for (int i = 0; i < 4; i++)
			{
				if (chrs[i] == null)
				{
					continue;
				}

				int attackMaster = Side.ToMaster(record.AttackRight);
				int master = Side.ToMaster(i);
				if (chrs[i].GameStatus.IsDying)
				{
					if (attackMaster != master)
					{
						continue;
					}

					chrs[i].FSM.Add(new ActionWaitTime(chrs[i], CombatWorld.Instance.Config.StartAnimeStartTime));
				}
				else if (runStart)
				{
					if (attackMaster == master)
					{
						continue;
					}

					chrs[i].FSM.Add(new ActionPlay(chrs[i], -0x240bcaf7, true, startTime));
				}
				else if (attackMaster == master)
				{
					chrs[i].FSM.Add(new ActionPlay(chrs[i], -0x240bcaf7, true, startTime));
				}
				else
				{
					chrs[i].FSM.Add(new ActionWaitTime(chrs[i], seconds));
					chrs[i].FSM.Add(new ActionPlay(chrs[i], -0x240bcaf7, true, -1f));
				}
			}
		}

		private static bool AppendDragonStone()
		{
			if (CombatViewer.Instance != null)
			{
				return false;
			}

			bool doPlayer = CharacterGameStatusEx.IsValid(CombatWorld.Instance.Record.GameStatusDragonize[0]);
			bool doEnemy = CharacterGameStatusEx.IsValid(CombatWorld.Instance.Record.GameStatusDragonize[1]);
			if (!doPlayer && !doEnemy)
			{
				return false;
			}

			for (int i = 0; i < 4; i++)
			{
				if (CombatWorld.Instance.Characters[i] == null)
				{
					continue;
				}

				CombatWorld.Instance.Characters[i].WillPlay(-0x240bcaf7);
				if ((!doPlayer && Side.IsPlayerSide(i)) || (!doEnemy && Side.IsEnemySide(i)))
				{
					if (!CombatWorld.Instance.Characters[i].GameStatus.IsDying)
					{
						CombatWorld.Instance.Characters[i].FSM.StateList.AddLast(new ActionPlay(CombatWorld.Instance.Characters[i], -0x240bcaf7, true, -1f));
					}
				}
			}

			CombatWorld.Instance.Characters[0].FSM.StateList.AddLast(new ActionTransform(doPlayer, doEnemy));
			FSMAdd_SyncEveryone(false);
			return true;
		}

		private static void Start_WithDive()
		{
			Character[] characters = CombatWorld.Instance?.Characters;
			CombatRecord record = CombatWorld.Instance?.Record;
			Character player = characters[record.AttackRight];
			Character enemy = player.Enemy;
			player.WillPlay(0x47b10ddc);
			player.FSM.StateList.AddLast(ActionWairForTransitionCamera(0.2f));
			player.FSM.StateList.AddLast(new ActionEnableSkip());
			player.FSM.StateList.AddLast(new ActionDive(player));
			enemy.FSM.StateList.AddLast(ActionWairForTransitionCamera(0.7f));
			enemy.FSM.StateList.AddLast(new ActionPlay(enemy, -0x240bcaf7, true, -1f));
		}

		private void AllocChainSync()
		{
			if (chainSync == null && CombatWorld.Instance.Record.ChainAttackCount > 0)
			{
				chainSync = new SyncToken[CombatWorld.Instance.Record.ChainAttackCount];
				for (int i = 0; i < chainSync.Length; i++)
				{
					chainSync[i] = new SyncToken();
					chainSync[i].Join(i + 4);
				}
			}
		}

		private void BuildChainAttackPhase(Phase phase, int chainNum)
		{
			AllocChainSync();
			Character attack = chrs[Side.ToMaster(phase.AttackSide)];
			Character defence = chrs[Side.ToEnemy(phase.AttackSide)];
			if (chainNum == 0)
			{
				Character first = chrs[phase.AttackSide];
				CombatWorld.Instance.ChainAttackers = new Character[CombatWorld.Instance.Record.ChainAttackCount];
				CombatWorld.Instance.ChainAttackers[chainNum] = first;
				SyncToken token = new SyncToken();
				attack.FSM.Add(new ActionSync(attack, token));
				first.FSM.Add(new ActionSync(attack, token));
				BuildChainFSM(phase, first, 0);
			}

			Phase nextPhase = phase.Next;
			int nextSide;
			if (nextPhase == null)
			{
				nextSide = -1;
			}
			else
			{
				if (nextPhase.detail.Any(Phase.Detail.ChainAtk2))
				{
					nextPhase = nextPhase.Next;
				}

				if (nextPhase == null)
				{
					nextSide = -1;
				}
				else
				{
					nextSide = nextPhase.AttackSide;
				}
			}

			if (Side.IsChain(nextSide))
			{
				Character chain = null;
				attack.FSM.Add(new ActionInvoke(() =>
				{
					chain = CharacterFactoryAsync.Create(record.GameStatusChainAtk[chainNum + 1].Appearance, null, true);
					chain.ManualAwakeForCombat(nextSide, chainNum + 1);
					chain.transform.position = UnityEngine.Vector3.one * -100f;
					CombatWorld.Instance.ChainAttackers[chainNum + 1] = chain;
				}));
				attack.FSM.Add(new ActionWaitFunc(null, c =>
				{
					if (chain.Builder.IsDone)
					{
						chain.Builder.Appearance.LoadAnimSetAsync();
						return false;
					}

					return true;
				}));
				attack.FSM.Add(new ActionWaitFunc(null, c =>
				{
					return chain.Builder.Appearance.AnimSet.IsLoading();
				}));
				attack.FSM.Add(new ActionInvoke(() =>
				{
					chain.Builder.SetupAnimatorWithDAOC();
					chain.SetupForCombat(-1);
					chain.FSM.Add(new ActionSync(chain, chainSync[chainNum]));
					chain.FSM.Add(new ActionInvoke(() =>
					{
						BuildChainFSM(nextPhase, chain, chainNum + 1);
					}));
				}));
				return;
			}

			SyncToken sync = chainSync[chainSync.Length - 1];
			attack.FSM.Add(new ActionSync(attack, sync));
			defence.FSM.Add(new ActionSync(defence, sync));
			if (phase.detail.Any(Phase.Detail.LastAttack))
			{
				return;
			}

			attack.FSM.Add(new ActionInvoke(() =>
			{
				attack.transform.forward = defence.Pos2D - attack.Pos2D;
			}) { Role = ActionInvoke.Purpose.FaceOpponent });
		}

		private void BuildChainFSM(Phase phase, Character chain, int chainNum)
		{
			chain.FSM.StateList.AddLast(new ActionWaitAttackRight(chain, phase));
			chain.FSM.StateList.AddLast(new ActionInvoke(() =>
			{
				record.Location.LocateForChainAttack(chain, CombatWorld.Instance.Characters, phase.AttackHash, 1f);
				chain.Builder.SetVisibleForced(false);
			}));
			chain.FSM.StateList.AddLast(new ActionVoice(chain, chainNum != 0 ? "V_C_Attack2" : "V_C_Attack1"));
			chain.FSM.StateList.AddLast(new ActionInvoke(() =>
			{
				if (chainNum == 0 && record.CombatStyle.Any(CombatStyle.EngageAttack))
				{
					App.Fade.FadeIn(App.Fade.Layer.Combat, 0.125f);
				}

				Character previous = (chainNum > 0) ? chrs[phase.AttackSide] : null;
				CombatWorld.Instance.Characters[phase.AttackSide] = chain;
				CombatWorld.Instance.Staging.Attach(phase.AttackSide, chain);
				CameraManager.Instance.UpdateSituation(CameraSituation.ChainAttack, true);
				Observable.NextFrame().Subscribe(_ =>
				{
					chain.Builder.SetVisibleForced(true);
					if (previous != null)
					{
						previous?.Builder?.SetVisibleForced(false);
						previous.transform.position = UnityEngine.Vector3.one * -1000f;
					}
				});
			}));
			chain.FSM.StateList.AddLast(new ActionAttack(chain, phase, 1f));
			if (phase.Next != null && phase.Next.detail.Any(Phase.Detail.ChainAtk2))
			{
				chain.FSM.StateList.AddLast(new ActionWaitAttackRight(chain, phase.Next));
				if (!chain.Builder.IsBrawl)
				{
					chain.FSM.StateList.AddLast(new ActionCamera(CameraSituation.ChainAttack, false));
				}

				chain.FSM.StateList.AddLast(new ActionAttack(chain, phase.Next, 999f));
			}

			chain.FSM.StateList.AddLast(new ActionSync(chain, chainSync[chainNum]));
			Phase next = phase.Next;
			if (next != null && (!next.detail.Any(Phase.Detail.ChainAtk2) || (next = next.Next) != null) && !Side.IsChain(next.AttackSide))
			{
				chain.FSM.StateList.AddLast(new ActionInvoke(() =>
				{
					if (Side.IsChain(record.AttackRight))
					{
						record.UpdateAttackRight();
					}

					if (record.CombatStyle.Any(CombatStyle.EngageAttack))
					{
						CombatWorld.Instance.Record.Location.RelocateToSpace(true);
					}
				}));
				chain.FSM.StateList.AddLast(new ActionCamera(CameraSituation.CombatBegin, true));
				chain.FSM.StateList.AddLast(new ActionInvoke(() =>
				{
					Observable.NextFrame().Subscribe(_ =>
					{
						CombatWorld.Instance.Characters[phase.AttackSide] = null;
						chain.Builder.SetVisibleForced(false);
					});
				}));
			}
		}

		public FSMBuilderStandard()
		{
		}
	}
}
