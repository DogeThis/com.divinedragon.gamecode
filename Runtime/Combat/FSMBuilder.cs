using System;

namespace Combat
{
	public abstract class FSMBuilder
	{
		protected static CombatWorld world
		{
			get
			{
				return CombatWorld.Instance;
			}
		}

		protected static CombatRecord record
		{
			get
			{
				CombatWorld instance = CombatWorld.Instance;
				return instance?.Record;
			}
		}

		protected static Character[] chrs
		{
			get
			{
				CombatWorld instance = CombatWorld.Instance;
				return instance?.Characters;
			}
		}

		protected static CameraManager cam
		{
			get
			{
				return App.SingletonMonoBehaviour<CameraManager>.Instance;
			}
		}

		protected static CombatStyle style
		{
			get
			{
				CombatWorld instance = CombatWorld.Instance;
				if (instance is null)
				{
					return (CombatStyle)0;
				}

				CombatRecord combatRecord = instance.Record;
				if (combatRecord == null)
				{
					return (CombatStyle)0;
				}

				return combatRecord.CombatStyle;
			}
		}

		protected static Character anyone
		{
			get
			{
				CombatWorld exists = CombatWorld.Instance;
				if (exists)
				{
					CombatRecord a = exists.Record;
					if (a)
					{
						return exists.Characters[a.IsEnemyAttack ? 1 : 0];
					}
				}

				return null;
			}
		}

		protected static Phase FirstAttackPhase
		{
			get
			{
				PhaseArray phaseArray = CombatWorld.Instance?.Record?.PhaseArray;
				if (phaseArray == null)
				{
					return null;
				}

				foreach (Phase phase in phaseArray)
				{
					if (Combat.ExMethods.Any(phase.detail, Phase.Detail.FirstAttack))
					{
						return phase;
					}
				}

				return null;
			}
		}

		public static void PreLoad()
		{
			bool engageAttack = CombatWorld.Instance.Record.CombatStyle.Any(CombatStyle.EngageAttack);
			CombatWorld combatWorld = CombatWorld.Instance;
			if (engageAttack)
			{
				if (!(combatWorld?.Record?.CombatStyle ?? default(CombatStyle)).Any(CombatStyle.PreTalk | CombatStyle.DragonChange))
				{
					Kaneko.DoLater(0.2f, delegate
					{
						App.Fade.FadeOut(App.Fade.Layer.Combat, 0.5f);
					});
				}
			}
			else if (combatWorld.Record.CombatStyle.Any(CombatStyle.Cannon))
			{
				Kaneko.Coroutine(FSMBuilderCannon.Rotate);
			}
		}

		public static FSMBuilder CreateAndRun()
		{
			CombatStyle combatStyle = style;
			FSMBuilder fSMBuilder;
			if (combatStyle.Any(CombatStyle.EngageAttack))
			{
				fSMBuilder = new FSMBuilderEngAttack();
			}
			else if (combatStyle.Any(CombatStyle.Rod))
			{
				fSMBuilder = new FSMBuilderRod();
			}
			else if (combatStyle.Any(CombatStyle.Cannon))
			{
				fSMBuilder = new FSMBuilderCannon();
			}
			else if (combatStyle.Any(CombatStyle.FullBullet))
			{
				fSMBuilder = new FSMBuilderFullBullet();
			}
			else if (combatStyle.Any(CombatStyle.JobIntro))
			{
				fSMBuilder = new FSMBuilderJobIntro();
			}
			else
			{
				fSMBuilder = new FSMBuilderStandard();
			}

			fSMBuilder.Build();
			return fSMBuilder;
		}

		protected virtual void Build()
		{
			BuildStart();
			BuildMain();
			BuildEnd();
		}

		protected virtual void BuildStart()
		{
		}

		protected virtual void BuildMain()
		{
		}

		protected virtual void BuildEnd()
		{
		}

		public virtual void BuildSkipover()
		{
			Character character = chrs[0];
			FinishStyle finishStyle = record.FinishStyle;
			if (finishStyle == FinishStyle.EnemyBossKilled || finishStyle == FinishStyle.LastBossKilled)
			{
				CharacterIKLookAt iKLookAt = character.IKLookAt;
				if ((object)iKLookAt != null)
				{
					iKLookAt.SetFixedLookTargetHeight(true);
				}

				return;
			}

			if (finishStyle == FinishStyle.EnemyKilled)
			{
				CharacterIKLookAt iKLookAt2 = character.IKLookAt;
				if ((object)iKLookAt2 != null)
				{
					iKLookAt2.SetFixedLookTargetHeight(true);
				}

				character.Play(character.GameStatus.IsDying ? 1432961145 : -1122446927, (PlayFlags)0, 0f, 0f);
				character.Sound.PlayWinVoice();
			}
		}

		public static void RunEternalCombatAppendObserver()
		{
			UniRx.ObservableExtensions.Subscribe<Phase>(CombatWorld.Instance.Observable.OnPhaseAdvanced, delegate (Phase phase)
			{
				// Finish the already scheduled exchanges before running the viewer's queued action.
				if (record.Preview != null || (CombatViewer.Instance != null && CombatViewer.Instance.QueuedActions > 0)) return;
				int attackSide = chrs[1].Config.GetAttackSideByDice();
				Character character = chrs[attackSide];
				Phase attackPhase = character.Config.MakePhaseD();
				record.PhaseArray.Add(attackPhase);
				character.FSM.Add(new ActionWaitAttackRight(character, attackPhase));
				character.FSM.Add(new ActionAttack(character, attackPhase, 999f));
				character.FSM.Add(new ActionPostAttackBackstep(character, attackPhase));
			});
		}

		protected static void FSMAdd_WaitForTransitionCamera(float rate)
		{
			Character[] array = chrs;
			for (int i = 0; i < array.Length; i++)
			{
				Character character = array[i];
				if (character)
				{
					character.FSM.StateList.AddLast(new ActionWaitTime(character, 1f / 15f));
					character.FSM.StateList.AddLast(ActionWairForTransitionCamera(rate));
				}
			}
		}

		protected static ActionBase ActionWairForTransitionCamera(float rate)
		{
			return new ActionWaitFunc(null, (Character chr) => cam.TransitionProgress < rate) { CameraThreshold = rate };
		}

		protected static void FSMAdd_SyncEveryone(bool includeGrandew = false)
		{
			SyncToken token = new SyncToken();
			if (includeGrandew)
			{
				add(0, token);
				add(1, token);
				add(2, token);
				add(3, token);
				add(4, token);
				add(5, token);
				add(6, token);
				add(7, token);
				add(8, token);
				add(9, token);
				add(10, token);
				add(11, token);
				add(12, token);
				add(13, token);
			}
			else
			{
				if (!Side.IsPairedGrandew(0))
				{
					add(0, token);
				}

				if (!Side.IsPairedGrandew(1))
				{
					add(1, token);
				}

				if (!Side.IsPairedGrandew(2))
				{
					add(2, token);
				}

				if (!Side.IsPairedGrandew(3))
				{
					add(3, token);
				}

				if (!Side.IsPairedGrandew(4))
				{
					add(4, token);
				}

				if (!Side.IsPairedGrandew(5))
				{
					add(5, token);
				}

				if (!Side.IsPairedGrandew(6))
				{
					add(6, token);
				}

				if (!Side.IsPairedGrandew(7))
				{
					add(7, token);
				}

				if (!Side.IsPairedGrandew(8))
				{
					add(8, token);
				}

				if (!Side.IsPairedGrandew(9))
				{
					add(9, token);
				}

				if (!Side.IsPairedGrandew(10))
				{
					add(10, token);
				}

				if (!Side.IsPairedGrandew(11))
				{
					add(11, token);
				}

				if (!Side.IsPairedGrandew(12))
				{
					add(12, token);
				}

				if (!Side.IsPairedGrandew(13))
				{
					add(13, token);
				}
			}

			static void add(int side, SyncToken syncToken)
			{
				Character character = chrs[side];
				if (character)
				{
					character.FSM.StateList.AddLast(new ActionSync(character, syncToken));
				}
			}
		}

		protected FSMBuilder()
		{
		}
	}
}
