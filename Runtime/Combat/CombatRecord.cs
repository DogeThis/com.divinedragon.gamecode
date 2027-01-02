using System.Runtime.InteropServices;
using App;

namespace Combat
{
	public sealed class CombatRecord
	{
		public bool IsEnemyAttack { get; private set; }
		public CombatStyle CombatStyle { get; set; }
		public BattleCalculator Calculator { get; private set; }
		public BattleCalculator SimCalculator { get; private set; }
		public CharacterGameStatus[] GameStatus { get; private set; }
		public CharacterGameStatus[] GameStatusChainAtk { get; private set; }
		public CharacterGameStatus[] GameStatusDragonize { get; private set; }
		public BaseCombatLocation Location { get; private set; }
		public SkillStack PassiveSkills { get; private set; }
		public PhaseArray PhaseArray { get; private set; }
		public int MapDistance { get; private set; }
		public int ChainAttackCount { get; private set; }

		private FinishStyle finishStyle;
		public Phase CurrentPhase
		{
			get
			{
				return PhaseArray.Current;
			}
		}

		public Phase LastPhase
		{
			get
			{
				return PhaseArray.Last;
			}
		}

		public int AttackRight
		{
			get
			{
				return PhaseArray.AttackRight;
			}
		}

		public bool HasCounter
		{
			get
			{
				return PhaseArray.HasCounter;
			}
		}

		public int MapDistance1or2
		{
			get
			{
				return UnityEngine.Mathf.Clamp(MapDistance, 1, 2);
			}
		}

		public FinishStyle FinishStyle
		{
			get
			{
				FinishStyle cached = finishStyle;
				if (cached != 0)
				{
					return cached;
				}

				Phase last = PhaseArray.Last;
				int side = 0;
				if (last != null)
				{
					side = last.FindDieSide();
					if (side < 0)
					{
						finishStyle = (FinishStyle)1;
						return finishStyle;
					}

					bool isPlayer = Side.IsPlayerSide(side);
					CombatStyle style = CombatStyle;
					if (((int)style & 16) != 0 || isPlayer || ((int)style & 0x200000) == 0)
					{
						if (((int)style & 2) == 0)
						{
							side = 3;
							if (isPlayer)
							{
								side = 1;
							}

							finishStyle = (FinishStyle)side;
							return finishStyle;
						}

						side = 2;
						if (!isPlayer)
						{
							side = 4;
						}

						finishStyle = (FinishStyle)side;
						return finishStyle;
					}

					side = 5;
				}

				finishStyle = (FinishStyle)side;
				return finishStyle;
			}
		}

		public static implicit operator bool (CombatRecord a)
		{
			return a != null;
		}

		public void UpdateAttackRight()
		{
			if (Preview != null) Preview.HitPassed = true;
			PhaseArray.UpdateAttackRight();
		}

		public CombatRecord()
		{
			MapDistance = 1;
			PhaseArray = new PhaseArray();
			GameStatus = new CharacterGameStatus[14];
			for (int i = 0; i < 14; i++)
			{
				GameStatus[i] = new CharacterGameStatus();
			}

			GameStatusChainAtk = new CharacterGameStatus[24];
			for (int j = 0; j < 24; j++)
			{
				GameStatusChainAtk[j] = new CharacterGameStatus();
			}

			GameStatusDragonize = new CharacterGameStatus[4];
			GameStatusDragonize[0] = new CharacterGameStatus();
			GameStatusDragonize[1] = new CharacterGameStatus();
			GameStatusDragonize[2] = new CharacterGameStatus();
			GameStatusDragonize[3] = new CharacterGameStatus();
		}

		private void PostProcess()
		{
			絆神竜破();
			スターラッシュ();
			神竜破();
			流星群();
			ツインストライク();
			テトラトリック();
			if (PassiveSkills.Has("SID_ルキナエンゲージ技"))
			{
				Phase last = PhaseArray.Last;
				if (last != null && last.hitType.Any((Phase.HitType)4))
				{
					last.hitType.Change((Phase.HitType)4, (Phase.HitType)8);
				}
			}

			三級長();
			三級長協力();
			ギガサンダーソード();
			FixForSelfHeal();
			FixForDance();
			PhaseArray.MarkFirstAndLastAttack();
			PhaseArray.PostProcess(CombatStyle, GameStatus, GameStatusChainAtk, GameStatusDragonize);
			CombatStyle |= CombatStyleFuncs.MakeStyle2nd(this);
			Location = BaseCombatLocation.CreateLocator(this);
			Location.Calculate(null);
		}

		public void PreloadPassiveSkillsEffects()
		{
			if (PassiveSkills != null)
			{
				PassiveSkills.PreloadForAssetLoader();
			}
		}

		public void MakeDecorators()
		{
			CombatWorld world = CombatWorld.Instance;
			DecoratorArgs decoratorArgs = new DecoratorArgs();
			foreach (Phase phase in PhaseArray)
			{
				decoratorArgs.Set(phase);
				phase.Decorators = DecoratorFactory.CreateDecorators(decoratorArgs);
			}
		}

		private void FixForSelfHeal()
		{
			int attacker = IsEnemyAttack ? 1 : 0;
			int defender = Side.ToEnemy(attacker);
			if (GameStatus[attacker] == null || GameStatus[defender] == null || GameStatus[attacker].Unit != GameStatus[defender].Unit)
			{
				return;
			}

			for (int i = 0; i < PhaseArray.Count; i++)
			{
				Phase phase = PhaseArray[i];
				phase.Damage[attacker] = phase.Damage[defender];
				phase.HP[attacker] = phase.HP[defender];
			}

			GameStatus[defender].Clear();
		}

		private void FixForDance()
		{
			if ((CombatStyle & CombatStyle.Dance) == 0)
			{
				return;
			}

			GameStatus[2].Clear();
			GameStatus[3].Clear();
		}

		private void スターラッシュ()
		{
			if (!PassiveSkills.Has("SID_マルスエンゲージ技"))
			{
				return;
			}

			GameStatus[0].StarRushComboCount789 = 0;
			GameStatus[1].StarRushComboCount789 = 0;
			foreach (Phase phase in PhaseArray)
			{
				if (phase.detail.Any(Phase.Detail.Rush))
				{
					GameStatus[phase.AttackSide].StarRushComboCount789++;
				}
			}
		}

		private void 絆神竜破()
		{
			CharacterGameStatus gameStatus = GameStatusChainAtk[0];
			if (!gameStatus.IsValid() || !PassiveSkills.Has("SID_リュールエンゲージ技共同_"))
			{
				return;
			}

			int count = 0;
			foreach (Phase phase in PhaseArray)
			{
				if (count < 3)
				{
					phase.detail |= Phase.Detail.Rush;
					phase.AttackSide = 0;
				}

				count++;
			}

			GameStatus[2] = gameStatus;
			GameStatus[2].SetEngageStyleAsEngAttackPairedGrandew();
			foreach (Phase phase in PhaseArray)
			{
				if (phase.Skills != null)
				{
					foreach (SkillStack.Packet packet in phase.Skills)
					{
						if (packet != null)
						{
							packet.ChangeSideFromTo_For絆神竜破(4, 2);
						}
					}
				}
			}

			GameStatusChainAtk[0] = new CharacterGameStatus();
			ChainAttackCount = 0;
		}

		private void 神竜破()
		{
			if (PassiveSkills.Has("SID_リュールエンゲージ技"))
			{
				foreach (Phase phase in PhaseArray)
				{
					phase.detail |= (Phase.Detail)4;
				}
			}
		}

		private void 流星群()
		{
			if (PassiveSkills.Has("SID_リンエンゲージ技"))
			{
				foreach (Phase phase in PhaseArray)
				{
					phase.detail |= (Phase.Detail)4;
				}
			}
		}

		private void ツインストライク()
		{
			if (0 < PhaseArray.Count && PassiveSkills.Has("SID_エイリークエンゲージ技"))
			{
				CharacterGameStatus status = GameStatus[Side.ToGrandew(PhaseArray[0].AttackSide)];
				status.ImportEmpty();
				status.Appearance = CharacterAppearance.CreateFromPreset("エンゲ技/【エイリーク】ツインストリーム/エフラム");
				status.SetEngageStyleAsEngAttackPairedGrandew();
				foreach (Phase phase in PhaseArray)
				{
					phase.detail |= Phase.Detail.Rush;
				}
			}
		}

		private void テトラトリック()
		{
			if (PassiveSkills.Has("SID_リーフエンゲージ技"))
			{
				foreach (Phase phase in PhaseArray)
				{
					Phase.HitType hitType = phase.hitType;
					phase.detail |= Phase.Detail.Rush;
					if (hitType.Any(Phase.HitType.Guard) && phase.detail.NoneOf(Phase.Detail.LastAttack))
					{
						phase.DamageHash = unchecked((int)0x9dd122cc);
					}
				}
			}
		}

		private void 三級長()
		{
			if (PassiveSkills.Has("SID_三級長エンゲージ技") && !PassiveSkills.Has("SID_三級長エンゲージ技＋"))
			{
				foreach (Phase phase in PhaseArray)
				{
					phase.detail |= (Phase.Detail)4;
				}
			}
		}

		private void 三級長協力()
		{
			if (!PassiveSkills.Has("SID_三級長エンゲージ技＋"))
			{
				return;
			}

			Phase phase = PhaseArray[0];
			bool isEnemy = Side.IsEnemySide(phase.AttackSide);
			void import(int index, string gid)
			{
				CharacterGameStatus status = GameStatus[(isEnemy ? 1 : 0) + index];
				if (status.Appearance == null)
				{
					status.ImportEmpty();
					AssetTable.Result result = new AssetTable.Result();
					GodData godData = StructData<GodData>.Get(gid);
					result = result.Setup(AssetTable.Modes.Combat, godData, false, new string[] { "協力エンゲージ技" });
					status.Appearance = CharacterAppearance.CreateFromResult(result, 1);
				}

				status.SetEngageStyleAsEngAttackPairedGrandew();
			}

			if (CombatViewer.Instance == null)
			{
				CharacterGameStatus gameStatus = GameStatus[phase.AttackSide];
				gameStatus.Appearance = CharacterAppearance.CreateFromGameStatus(gameStatus, 1, new string[] { "協力エンゲージ技" });
			}

			import(6, "GID_ベレト");
			import(8, "GID_エーデルガルト");
			import(10, "GID_ディミトリ");
			import(12, "GID_クロード");
			PhaseArray[0].detail |= (Phase.Detail)4;
			PhaseArray[1].detail |= (Phase.Detail)4;
		}

		private void ギガサンダーソード()
		{
			if (0 < PhaseArray.Count && (PassiveSkills.Has("SID_クロムエンゲージ技") || PassiveSkills.Has("SID_クロムエンゲージ技＋")))
			{
				Phase phase = PhaseArray[0];
				CharacterGameStatus status = GameStatus[Side.ToGrandew(Side.ToMaster(phase.AttackSide))];
				if (status.Appearance == null)
				{
					status.ImportEmpty();
					Unit unit = GameStatus[Side.ToMaster(phase.AttackSide)].Unit;
					string pid = "PID_ルフレ";
					if (unit != null)
					{
						GodUnit god = unit.GodUnit;
						if (god != null)
						{
							bool? isDark = god.IsDarkness || god.Data.Flag.Test(GodData.Flags.GaugeDarkness);
							if (isDark == true)
							{
								pid = "PID_闇ルフレ";
							}
						}
					}

					PersonData person = StructData<PersonData>.Get(pid);
					string[] conditions = new string[]
					{
						"エンゲージ技"
					};
					status.Appearance = CharacterAppearance.CreateFromResult(new AssetTable.Result().Setup(AssetTable.Modes.Combat, person, conditions), 1);
				}

				status.SetEngageStyleAsEngAttackPairedGrandew();
			}
		}

		internal ViewerAction Preview { get; private set; }

		// A phase can hand off after contact while its recovery still plays.
		// Outgoing actions retain their phase. Keep only the live turn here.
		internal void SetPreview(ViewerAction action, bool first = true)
		{
			var phase = action.Prepare(GameStatus);
			var previous = !first && Preview?.Exchange == true && action.Exchange ? PhaseArray.Current : null;
			var next = CombatViewer.Instance?.Playback.NextExchange;
			Preview = action;
			IsEnemyAttack = action.AttackSide == Side.Enemy;
			finishStyle = default;
			CombatStyle = default;
			PhaseArray.Clear();
			PhaseArray.Add(phase);
			// Keep one previous turn for the normal no-repeat and parry
			// rules. Cut the older link so loops cannot retain every phase.
			if (previous != null)
			{
				previous.MakePair(null);
				phase.MakePair(previous);
			}
			PhaseArray.MarkFirstAndLastAttack();
			// Only the opener can use RunStart to enter at full speed.
			if (!first) phase.detail &= ~Phase.Detail.FirstAttack;
			if (next != null) phase.detail &= ~Phase.Detail.LastAttack;
			PhaseArray.PostProcess(CombatStyle, GameStatus, GameStatusChainAtk, GameStatusDragonize, next?.AttackSide, action.Trace);
			if (action.Exchange && phase.AttackHash == 0)
				throw new System.InvalidOperationException(action.SlotFor(action.AttackSide) + " has no available normal attacks.");
			CombatStyle |= CombatStyleFuncs.MakeStyle2nd(this);
		}

		public void ImportFromViewer(CombatViewer viewer)
		{
			PhaseArray.Clear();
			CombatViewerSettings settings = viewer.Settings;
			MapDistance = viewer.CombatRange;
			bool isEngageAttack = false;
			void makechr(int side, string objName, int chainId, EngageStyle engageStyle)
			{
				var objTransform = viewer.transform.Find(objName);
				CharacterAssetForm assetForm = objTransform?.GetComponent<CharacterAssetForm>();
				CharacterProportion proportion = objTransform?.GetComponent<CharacterProportion>();
				if (assetForm == null)
				{
					return;
				}

				if (proportion == null)
				{
					return;
				}

				assetForm.Appearance.Proportion.CopyFrom(proportion.ProportionParameters);
				if (assetForm.Appearance == null)
				{
					return;
				}

				var weaponStyle = assetForm.Appearance.CalcWeaponStyle(MapDistance);
				var appearance = new CharacterAppearance(assetForm.Appearance, weaponStyle, assetForm.ResolveViewerAnimations(weaponStyle));
				if (viewer.ActiveAction != null && viewer.Playback.ExerciseClips != null)
					foreach (var entry in viewer.Playback.ExerciseClips)
						if (entry.ActorSide == side && entry.Slot == objName) appearance.AnimSet?.ApplyExercise(entry);
				CharacterGameStatus status;
				if (Side.IsChainAtk(side))
				{
					status = GameStatusChainAtk[chainId];
				}
				else
				{
					status = GameStatus[side];
				}

				status.InitForViewer(side, appearance, engageStyle);
				status.WorldPos = Side.IsMaster(side) && viewer.ResumePlacement != null
					? viewer.ResumePlacement.Last[side] : (FXZ)objTransform.position.ToXHZ();
				if ((uint)side > 1u)
				{
					return;
				}

				if (!isEngageAttack)
				{
					return;
				}

				var bodyAsset = assetForm.Appearance[AssetType.BodyAnim];
				string engageName = string.Empty;
				string prefix = bodyAsset.Name.Substring(0, 4);
				switch (prefix)
				{
					case "Cla1":
					case "Ede1":
					case "Dim1":
						engageName = "三級長";
						break;
					case "Ver1":
					case "Ver2":
						engageName = "ヴェロニカ";
						break;
					case "Ike1":
						engageName = "アイク";
						break;
					case "Mar1":
						engageName = "マルス";
						break;
					case "Sor1":
						engageName = "セネリオ";
						break;
					case "Lei1":
						engageName = "リーフ";
						break;
					case "Mic1":
						engageName = "ミカヤ";
						break;
					case "Lyn1":
						engageName = "リン";
						break;
					case "Thr2":
						engageName = "三級長＋";
						break;
					case "Cel1":
						engageName = "セリカ";
						break;
					case "Eir1":
						engageName = "エイリーク";
						break;
					case "Byl1":
						engageName = "ベレト";
						break;
					case "Luc1":
						engageName = "ルキナ";
						break;
					case "Cor1":
						engageName = "カムイ";
						break;
					case "Tik1":
						engageName = "チキ";
						break;
					case "Car1":
						engageName = "カミラ";
						break;
					case "Chr1":
						engageName = "クロム";
						break;
					case "Sig1":
						engageName = "シグルド";
						break;
					case "Roy1":
						engageName = "ロイ";
						break;
					case "Hec1":
						engageName = "ヘクトル";
						break;
				}

				if (PassiveSkills == null)
				{
					PassiveSkills = new SkillStack();
				}

				string skillId;
				if (engageName == "三級長＋")
				{
					skillId = "SID_三級長エンゲージ技＋";
				}
				else
				{
					if (string.IsNullOrEmpty(engageName))
					{
						return;
					}

					skillId = "SID_" + engageName + "エンゲージ技";
				}

				SkillData skillData = StructData<SkillData>.Get(skillId);
				int toSide = Side.ToEnemy(side);
				PassiveSkills.PushSkill(skillData, side, toSide, 0, 0);
			}

			var row = viewer.ActiveAction;
			if (row != null && !row.RequiresScript)
			{
				makechr(0, viewer.PreviewSlot(row, 0), 0, EngageStyle.None);
				makechr(1, viewer.PreviewSlot(row, 1), 0, EngageStyle.None);
				SetPreview(viewer.ActiveAction, viewer.ResumePlacement == null);
				Location = BaseCombatLocation.CreateLocator(this);
				Location.Calculate(null);
				return;
			}

			// Engage choreography and chains need their own cast, camera and
			// phase builder. Feed only this exchange to the game's script path.
			var phases = row == null ? settings.ViewerPhaseArray :
				new System.Collections.Generic.List<CombatViewerSettings.ViewerPhase>(row.Script());
			if (row != null && row.Chain)
			{
				int count = row.AttackSide == 0 ? settings.AttendancePChain : settings.AttendanceEChain;
				if (count < 1 || count > GameStatusChainAtk.Length)
					throw new System.InvalidOperationException("Set chain attendance for the attacker in Options.");
				for (int n = 0; n < count; n++)
					if (!viewer.transform.Find((row.AttackSide == 0 ? "PChain" : "EChain") + n))
						throw new System.InvalidOperationException("Configure the chain fighters before playback.");
			}
			bool chainFound = false;
			bool isPlayerFirst = false;
			foreach (CombatViewerSettings.ViewerPhase viewerPhase in phases)
			{
				if (CombatViewerExMethods.ActS2I.IsChainAttack(viewerPhase[0]))
				{
					chainFound = true;
					isPlayerFirst = true;
					break;
				}

				if (CombatViewerExMethods.ActS2I.IsChainAttack(viewerPhase[1]))
				{
					chainFound = true;
					isPlayerFirst = false;
					break;
				}

				isEngageAttack = isEngageAttack || viewerPhase[0].Contains("Special") || viewerPhase[1].Contains("Special");
			}

			if (!chainFound)
			{
				isPlayerFirst = settings.EternalCombat || phases.Count == 0 || phases[0][0].Contains("Attack") || phases[0][0] == "Special1";
			}

			IsEnemyAttack = !isPlayerFirst;
			makechr(0, "Player", 0, UnityEngine.PlayerPrefs.GetInt("Grandew:Player") != 0 ? EngageStyle.Engaging : EngageStyle.None);
			if (settings.AttendanceEnemy)
			{
				makechr(1, "Enemy", 0, UnityEngine.PlayerPrefs.GetInt("Grandew:Enemy") != 0 ? EngageStyle.Engaging : EngageStyle.None);
			}

			if (settings.AttendancePEmblem)
			{
				makechr(2, "PGrandew", 0, EngageStyle.None);
			}

			if (settings.AttendanceEEmblem)
			{
				makechr(3, "EGrandew", 0, EngageStyle.None);
			}

			if (!settings.EternalCombat)
			{
				ChainAttackCount = IsEnemyAttack ? settings.AttendanceEChain : settings.AttendancePChain;
				for (int n = 0; n < settings.AttendancePChain; n++)
				{
					makechr(IsEnemyAttack ? 6 + n * 2 : 4, string.Format("PChain{0}", n), n, EngageStyle.None);
				}

				for (int n = 0; n < settings.AttendanceEChain; n++)
				{
					makechr(IsEnemyAttack ? 5 : 7 + n * 2, string.Format("EChain{0}", n), n, EngageStyle.None);
				}
			}

			if (settings.ForceCrosscut)
			{
				CombatStyle |= CombatStyle.Crosscut;
			}
			else if (settings.ForceBulletCamera)
			{
				CombatStyle |= CombatStyle.ChaseArrow;
			}

			if (settings.EternalCombat)
			{
				CombatStyle |= CombatStyle.Eternal;
				Phase eternalPhase = new Phase();
				eternalPhase.kind = Phase.Kind.Attack;
				eternalPhase.hitType = Phase.HitType.Miss;
				eternalPhase.AttackHash = Hash.Attack1;
				PhaseArray.Add(eternalPhase);
				PhaseArray.Add(eternalPhase);
				CombatStyle |= CombatStyleFuncs.MakeStyle2nd(this);
				Location = BaseCombatLocation.CreateLocator(this);
				Location.Calculate(null);
				return;
			}

			int guardRemaining = isPlayerFirst ? settings.AttendanceEChain : settings.AttendancePChain;
			Phase phase = new Phase();
			SkillStack skillStack = new SkillStack();
			if (GameStatus[0].Appearance.HasRod)
			{
				CombatStyle |= CombatStyle.Rod;
			}

			int chainSide = isPlayerFirst ? 4 : 5;
			bool chainDone = false;
			foreach (CombatViewerSettings.ViewerPhase viewerPhase in phases)
			{
				if (viewerPhase.IsEnd)
				{
					break;
				}

				for (int side = 0; side < 2; side++)
				{
					void mywarn()
					{
						var asset = GameStatus[side].Appearance[AssetType.BodyAnim];
					}

					void enwarn()
					{
						var asset = GameStatus[Side.ToEnemy(side)].Appearance[AssetType.BodyAnim];
					}

					string action = viewerPhase[side];
					string reaction = viewerPhase[Side.ToEnemy(side)];
					CharacterAnimset myAnim = GameStatus[side].Appearance.AnimSet;
					CharacterAnimset enAnim = GameStatus[Side.ToEnemy(side)].Appearance.AnimSet;
					if (CombatViewerExMethods.ActS2I.IsSkill(action))
					{
						string skillName = CombatViewerExMethods.ActS2I.SkillName(action);
						if (Kaneko.IsNotNull(skillName))
						{
							SkillData skillData = StructData<SkillData>.Get(skillName);
							skillStack.PushSkill(skillData, side, Side.ToEnemy(side), 0, 0);
						}
					}

					if (CombatViewerExMethods.ActS2I.IsChainAttack(action))
					{
						if (side == 1 && isPlayerFirst)
						{
							break;
						}

						if (side == 1 || !IsEnemyAttack)
						{
							if (!chainDone)
							{
								int chainCount = isPlayerFirst ? settings.AttendancePChain : settings.AttendanceEChain;
								for (int n = 0; n < chainCount; n++)
								{
									Phase chainPhase = new Phase();
									chainPhase.kind = Phase.Kind.Attack;
									chainPhase.hitType = Phase.HitType.Hit;
									chainPhase.detail = Phase.Detail.ChainAtk;
									chainPhase.AttackSide = chainSide;
									if (guardRemaining > 0)
									{
										guardRemaining--;
										chainPhase.detail |= new Phase.Detail[]
										{
											Phase.Detail.ChainGrd1,
											Phase.Detail.ChainGrd2,
											Phase.Detail.ChainGrd3,
											Phase.Detail.ChainGrd4
										}[guardRemaining];
									}

									PhaseArray.Add(chainPhase);
								}
							}

							chainDone = true;
						}
					}
					else if (CombatViewerExMethods.ActS2I.IsAttack(action))
					{
						phase.kind = Phase.Kind.Attack;
						phase.AttackSide = side;
						phase.Skills = row == null ? skillStack.CloneAndClearIfNotNull() : ViewerSkills.For(row);
						if (action.StartsWith("Special"))
						{
							phase.detail |= Phase.Detail.EngageAttack;
							CombatStyle |= CombatStyle.EngageAttack;
						}

						phase.detail |= row?.AttackDetails ?? CombatViewerExMethods.ActS2I.AttackDetails(action);

						if (guardRemaining > 0)
						{
							guardRemaining--;
							phase.detail |= new Phase.Detail[]
							{
								Phase.Detail.ChainGrd1,
								Phase.Detail.ChainGrd2,
								Phase.Detail.ChainGrd3,
								Phase.Detail.ChainGrd4
							}[guardRemaining];
						}

						int attackHash = CombatViewerExMethods.ActS2I.ToHash(action);
						phase.AttackHash = attackHash;
						if (attackHash != 0 && !myAnim.Has(attackHash))
						{
							mywarn();
							phase.AttackHash = 0;
						}

						phase.DamageHash = CombatViewerExMethods.ActS2I.ToHash(reaction);
						phase.hitType = 0;
						if (CombatViewerExMethods.ActS2I.IsGuard(reaction))
						{
							phase.hitType = Phase.HitType.Guard;
							if (!enAnim.Has(Hash.Guard))
							{
								enwarn();
								phase.hitType = Phase.HitType.Miss;
							}
						}

						if (CombatViewerExMethods.ActS2I.IsParry(reaction))
						{
							phase.hitType = Phase.HitType.Parry;
							if (!enAnim.Has(Hash.ParryL))
							{
								enwarn();
								phase.hitType = Phase.HitType.Miss;
							}
						}

						if (CombatViewerExMethods.ActS2I.IsEvade(reaction))
						{
							phase.hitType = Phase.HitType.Miss;
						}

						if (CombatViewerExMethods.ActS2I.IsDie(reaction))
						{
							phase.Damage[phase.DamageSide] = 99;
							if (settings.FakeDead)
							{
								phase.detail |= Phase.Detail.StandingDie;
								CombatStyle |= CombatStyle.StandingDie;
							}
						}

						if (phase.hitType == 0)
						{
							phase.hitType = Phase.HitType.Hit;
						}

						if (action.Contains("AttackC"))
						{
							phase.hitType |= Phase.HitType.Critical;
						}

						PhaseArray.Add(phase);
						phase = new Phase();
					}
				}
			}

			int[] maxHp = new int[2]
			{
				GameStatus[0].MaxHP,
				GameStatus[1].MaxHP
			};
			int[] hp = new int[2]
			{
				GameStatus[0].HP,
				GameStatus[1].HP
			};
			int[] stun = new int[2]
			{
				GameStatus[0].StunValue,
				GameStatus[1].StunValue
			};
			foreach (Phase p in PhaseArray)
			{
				int damageSide = p.DamageSide;
				if (p.Damage[damageSide] == 99)
				{
					p.Damage[damageSide] = hp[damageSide];
					hp[damageSide] = 0;
				}
				else if (p.kind == Phase.Kind.Attack && p.hitType.Any(Phase.HitType.Hit))
				{
					p.Damage[damageSide] = (CombatStyle & CombatStyle.Rod) != 0 ? -3 : 3;
					hp[damageSide] -= p.Damage[damageSide];
				}

				p.MaxHP[0] = maxHp[0];
				p.HP[0] = hp[0];
				p.MaxHP[1] = maxHp[1];
				p.HP[1] = hp[1];
			}

			PostProcess();
		}
	}
}
