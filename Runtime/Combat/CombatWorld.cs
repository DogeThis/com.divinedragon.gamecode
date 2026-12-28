using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Combat
{
	[RequireComponent(typeof(CombatTimespace))]
	[DisallowMultipleComponent]
	public sealed class CombatWorld : MonoBehaviour
	{
		private static CombatWorld s_this;
		private bool m_bRunning;
		private Character[] chrs;
		public Character[] ChainAttackers { get; set; }
		public Character[] CharaDragonic { get; set; }
		public CombatRecord Record { get; private set; }
		public EffectCatalog EffectCatalog { get; private set; }
		public FSMBuilder FSMBuilder { get; private set; }
		public float CombatTime { get; private set; }

		private CombatTimespace _Timespace;
		private CombatStaging _Staging;
		private CombatObservable _Observable;
		private CombatConfig _Config;
		private CombatSkip _Skip;
		private CombatInput _Input;
		private IDisposable m_InitProcess;
		public static CombatWorld Instance
		{
			get
			{
				if (s_this == null)
				{
					GameObject x = GameObject.FindGameObjectWithTag("CombatWorld");
					if (x != null)
					{
						s_this = x.GetComponent<CombatWorld>();
					}
				}

				return s_this;
			}
		}

		public static bool IsRunning
		{
			get
			{
				return Instance?.m_bRunning ?? false;
			}
		}

		public Character[] Characters
		{
			get
			{
				return chrs;
			}
		}

		public CombatTimespace Timespace
		{
			get
			{
				if (_Timespace == null)
				{
					_Timespace = GetComponent<CombatTimespace>();
				}

				return _Timespace;
			}
		}

		public CombatStaging Staging
		{
			get
			{
				if (_Staging == null)
				{
					_Staging = GetComponent<CombatStaging>();
				}

				return _Staging;
			}
		}

		public CombatObservable Observable
		{
			get
			{
				if (_Observable == null)
				{
					_Observable = GetComponent<CombatObservable>();
				}

				return _Observable;
			}
		}

		public CombatConfig Config
		{
			get
			{
				if (_Config == null)
				{
					_Config = GetComponent<CombatConfig>();
				}

				return _Config;
			}
		}

		public CombatSkip Skip
		{
			get
			{
				if (_Skip == null)
				{
					_Skip = GetComponent<CombatSkip>();
				}

				return _Skip;
			}
		}

		public CombatInput Input
		{
			get
			{
				if (_Input == null)
				{
					_Input = GetComponent<CombatInput>();
				}

				return _Input;
			}
		}

		private void Awake()
		{
			Kaneko.Startup();
			CombatWorldDisposer.CompositeDisposable = new UniRx.CompositeDisposable();
		}

		private void OnDestroy()
		{
			if (m_InitProcess != null)
			{
				m_InitProcess.Dispose();
			}

			for (int i = 0; i < 14; i++)
			{
				if (chrs[i] != null)
				{
					Kaneko.Destroy(chrs[i].gameObject);
					chrs[i] = null;
				}
			}

			foreach (UnityEngine.GameObject go in UnityEngine.GameObject.FindGameObjectsWithTag("CombatS"))
			{
				Kaneko.Destroy(go);
			}

			foreach (UnityEngine.GameObject go in UnityEngine.GameObject.FindGameObjectsWithTag("Combat"))
			{
				Kaneko.Destroy(go);
			}

			Kaneko.Destroy(s_this.gameObject);
			s_this = null;
			CustomRP.Settings.SetCustomEV((CustomRP.Settings.CustomEVType)0, 0f);
			Kaneko.Shutdown();
			CombatWorldDisposer.Shutdown();
		}

		public static bool IsFromGame()
		{
			return App.SingletonProcInst<CombatSequence>.Instance != null;
		}

		public void Run(CombatRecord record)
		{
			Record = record;
			App.GameTime.SetVsyncCount(1);
			RegisterHitObserver();
			m_InitProcess = Kaneko.Coroutine(InitializeAfterCreateChara);
		}

		private IEnumerator InitializeAfterCreateChara()
		{
			EffectCatalog = UnityEngine.Object.FindObjectOfType<EffectCatalog>();
			while (App.SingletonMonoBehaviour<CameraManager>.Instance == null)
			{
				yield return null;
			}

			FSMBuilder.PreLoad();
			CreateCharacters();
			while (!IsCharacterCreated())
			{
				yield return null;
			}

			Record.PreloadPassiveSkillsEffects();
			Record.MakeDecorators();
			FSMBuilder = FSMBuilder.CreateAndRun();
			if (CombatViewer.Instance) CombatViewer.Instance.ActiveAction?.Trace?.Attach(Characters);
			AdhocAssetLoader aaLoader = App.SingletonMonoBehaviour<AdhocAssetLoader>.Instance;
			if (CombatViewer.Instance && CombatViewer.Instance.PreloadViewerActions)
				ViewerSkills.Preload(aaLoader);
			aaLoader.Preload();
			LoadAnimset();
			while (IsAnimSetLoading() || !aaLoader.IsReady())
			{
				yield return null;
			}

			SetupCharacters();
			m_bRunning = true;
		}

		internal void ContinueViewerFight(ViewerAction action, bool first)
		{
			Record.SetPreview(action, first);
			if (action.HasSkills) Record.MakeDecorators();
			action.Trace?.Attach(Characters, true);
			FSMBuilderStandard.AppendPreview(first);
			action.Trace?.Schedule(Characters);
			if (first) CombatTime = 0f;
			m_bRunning = true;
		}

		public void RegisterHitObserver()
		{
			IDisposable d = UniRx.ObservableExtensions.Subscribe<AnimationEvent>(Observable.OnHitPassed, delegate (AnimationEvent _)
			{
				SyncParams();
			});
			CombatWorldDisposer.AddToWorldDisposer(d, gameObject);
		}

		public void SyncParams()
		{
			void sync(int side)
			{
				CharacterGameStatus gs = Record.GameStatus[side];
				if (gs.IsValid())
				{
					gs.SyncParams(Record.PhaseArray.Current);
				}
			}

			sync(0);
			sync(1);
		}

		private void CreateCharacters()
		{
			for (int i = 0; i < 4; i++)
			{
				if (CharacterGameStatusEx.IsValid(Record.GameStatusDragonize[i]))
				{
					CreateCharactersImpl(i, Record.GameStatusDragonize[i], -2);
					if (Side.IsMaster(i))
					{
						CharaDragonic[i] = chrs[i];
					}
					else
					{
						continue;
					}
				}

				if (CharacterGameStatusEx.IsValid(Record.GameStatus[i]))
				{
					CreateCharactersImpl(i, Record.GameStatus[i], -1);
				}
			}

			if (Record.ChainAttackCount > 0)
			{
				if (CharacterGameStatusEx.IsValid(Record.GameStatusChainAtk[0]))
				{
					CreateCharactersImpl(Record.IsEnemyAttack ? 5 : 4, Record.GameStatusChainAtk[0], 0);
				}
			}

			int chainId = 0;
			if (CharacterGameStatusEx.IsValid(Record.GameStatus[6]))
			{
				CreateCharactersImpl(6, Record.GameStatus[6], 0);
				chainId = 1;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[7]))
			{
				CreateCharactersImpl(7, Record.GameStatus[7], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[8]))
			{
				CreateCharactersImpl(8, Record.GameStatus[8], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[9]))
			{
				CreateCharactersImpl(9, Record.GameStatus[9], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[10]))
			{
				CreateCharactersImpl(10, Record.GameStatus[10], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[11]))
			{
				CreateCharactersImpl(11, Record.GameStatus[11], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[12]))
			{
				CreateCharactersImpl(12, Record.GameStatus[12], chainId);
				chainId++;
			}

			if (CharacterGameStatusEx.IsValid(Record.GameStatus[13]))
			{
				CreateCharactersImpl(13, Record.GameStatus[13], chainId);
			}

			Record.Location.Locate(chrs, default(LocationParams.LocateStyle));
			for (int i = 0; i < 4; i++)
			{
				if (CharaDragonic[Side.ToMaster(i)] == null)
				{
					continue;
				}

				if (Side.IsPairedGrandew(i))
				{
					CharaDragonic[i] = chrs[i];
					chrs[i] = null;
				}
				else
				{
					CharaDragonic[i].transform.position = chrs[i].transform.position;
					CharaDragonic[i].transform.forward = chrs[i].transform.forward;
				}
			}
		}

		private void CreateCharactersImpl(int side, CharacterGameStatus gs, int chainId = -1)
		{
			if (!Side.IsChain(side))
			{
				_ = Record.GameStatus[side].IsEmpty;
			}

			Character character = CharacterFactoryAsync.Create(gs.Appearance, null, true);
			chrs[side] = character;
			character.ManualAwakeForCombat(side, chainId);
			CombatStaging staging = Staging;
			Character chr = chrs[side];
			chr.name = Side.ToName(side);
			chr.transform.SetParent(staging.transform);
		}

		private bool IsCharacterCreated()
		{
			foreach (Character chr in chrs)
			{
				if (chr != null && !chr.Builder.IsDone)
				{
					return false;
				}
			}

			foreach (Character chr in CharaDragonic)
			{
				if (chr != null && !chr.Builder.IsDone)
				{
					return false;
				}
			}

			return true;
		}

		private void SetupCharacters()
		{
			for (int i = 0; i < 4; i++)
			{
				if (!(CharaDragonic[i] == null))
				{
					CharaDragonic[i].Builder.SetupAnimatorWithDAOC();
					CharaDragonic[i].SetupForCombat(-1);
				}
			}

			for (int i = 0; i < 14; i++)
			{
				if (chrs[i] != null)
				{
					chrs[i].Builder.SetupAnimatorWithDAOC();
					chrs[i].SetupForCombat(i);
				}
			}
		}

		private void LoadAnimset()
		{
			foreach (Character chr in chrs)
			{
				if (chr)
				{
					chr.Builder.Appearance.LoadAnimSetAsync();
				}
			}

			foreach (Character chr in CharaDragonic)
			{
				if (chr)
				{
					chr.Builder.Appearance.LoadAnimSetAsync();
				}
			}
		}

		private bool IsAnimSetLoading()
		{
			foreach (Character chr in chrs)
			{
				if (chr)
				{
					CharacterAnimset animSet = chr.Builder.Appearance.AnimSet;
					if (animSet != null && animSet.IsLoading())
					{
						return true;
					}
				}
			}

			foreach (Character chr in CharaDragonic)
			{
				if (chr)
				{
					CharacterAnimset animSet = chr.Builder.Appearance.AnimSet;
					if (animSet != null && animSet.IsLoading())
					{
						return true;
					}
				}
			}

			return false;
		}

		public void FadeInHUD()
		{
			if (chrs[0])
			{
				chrs[0].HUD.In();
			}

			if (chrs[1])
			{
				chrs[1].HUD.In();
			}
		}

		public void FadeOutHUD()
		{
			if (chrs[0])
			{
				chrs[0].HUD.Out(0f);
			}

			if (chrs[1])
			{
				chrs[1].HUD.Out(0f);
			}
		}

		public void InstantOutHUD()
		{
			if (chrs[0])
			{
				chrs[0].HUD.Out(1f);
			}

			if (chrs[1])
			{
				chrs[1].HUD.Out(1f);
			}
		}

		public void ForceEnd()
		{
			foreach (Character exists in chrs)
			{
				if (exists)
				{
					exists.FSM.Clear();
				}
			}
		}

		public void Update()
		{
			if (!m_bRunning)
			{
				return;
			}

			bool allIdle = true;
			bool talking = false;
			foreach (Character chr in chrs)
			{
				if (chr == null)
				{
					continue;
				}

				if (Side.IsMaster(chr.Side) && !IsIdle(chr))
				{
					allIdle = false;
				}

				talking |= chr.FSM.CurrentState is ActionTalk;
			}

			if (allIdle)
			{
				m_bRunning = false;
			}

			if (!talking)
			{
				CombatTime += Timespace.FinalTimeScale;
			}

			if (!(CombatViewer.Instance != null) && ((int)Record.CombatStyle & 0x60000000) == 0 && CombatTime > 1800f)
			{
				m_bRunning = false;
			}

			static bool IsIdle(Character chara)
			{
				if ((object)chara != null && chara.FSM != null)
				{
					return chara.FSM.CurrentState == null;
				}

				return true;
			}
		}

		public void FinalizeWhenTransCamera()
		{
			foreach (Character chr in chrs)
			{
				if (chr != null)
				{
					chr.TeardownForCombat();
				}
			}
		}

		public static void CreateInstance(CombatStyle style = (CombatStyle)0)
		{
			createInstance("CombatWorld");
			if (((uint)style >> 0x1e & 1) == 0)
			{
				createInstance("CombatEffect");
			}

			string cameras = (style & (CombatStyle)0x20000000) != 0 ? "IntroductionCameras" : "CombatCameras";
			if ((style & (CombatStyle)0x40000000) != 0)
			{
				cameras = "ArenaCameras";
			}

			if ((style & (CombatStyle)0x2000000) != 0)
			{
				cameras = "CannonCameras";
			}

			createInstance(cameras);
		}

		public static void DeleteInstance(CombatStyle style = (CombatStyle)0)
		{
			deleteInstance<CombatWorld>();
			deleteInstance<EffectCatalog>();
			deleteInstance<CameraManager>();
		}

		public static void CreateCombatEffectInstance仮()
		{
			createInstance("CombatEffect");
		}

		public static void DeleteCombatEffectInstance仮()
		{
			deleteInstance<EffectCatalog>();
		}

		private static void createInstance(string name)
		{
			UnityEngine.GameObject original = App.PublicObject.GetAsset<UnityEngine.GameObject>(name);
			UnityEngine.Object.Instantiate<UnityEngine.GameObject>(original);
		}

		private static void deleteInstance<T>()
			where T : Component
		{
			T val = UnityEngine.Object.FindObjectOfType<T>();
			if (val == null)
			{
				return;
			}

			Kaneko.Destroy(val.gameObject);
		}

		public static (Character, Phase) GetChrAndPhase()
		{
			CombatWorld x = Instance;
			Character chr = null;
			Phase phase = null;
			if (!(x == null) && x.Record != null)
			{
				phase = x.Record.PhaseArray.Current;
				if (phase != null && phase != Phase.Null)
				{
					chr = x.chrs[phase.AttackSide];
					return (chr, phase);
				}
			}

			chr = null;
			phase = null;
			return (chr, phase);
		}

		public CombatWorld()
		{
			chrs = new Character[14];
			CharaDragonic = new Character[4];
		}
	}
}
