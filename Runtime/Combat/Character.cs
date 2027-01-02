using System;
using System.Runtime.InteropServices;
using RootMotion.FinalIK;
using UniRx;
using UnityEngine;

namespace Combat
{
	[RequireComponent(typeof(CharacterProportion))]
	[RequireComponent(typeof(CharacterJoint))]
	[RequireComponent(typeof(CharacterBuilder))]
	[DisallowMultipleComponent]
	public sealed class Character : MonoBehaviour
	{
		public int Side { get; private set; }
		public int ChainId { get; private set; }
		public PrefetchedSignalStore Prefetched { get; private set; }
		public CharacterEffect Effect { get; private set; }

		private CharacterObservable _observable;
		public CharacterIdleSMB IdleSMB { get; set; }

		public FSM FSM = new FSM();
		private GrandewBrain m_Brain;
		private CharacterGameStatus _gs;
		public bool IsSetupDone { get; private set; }

		private LookAtIK _headLookAtIK;
		private LookAtIK _bodyLookAtIK;
		private int m_EnemySide = -1;
		public float GroundLevel { get; set; } = -100f;
		public Vector3 WorldHitDir { get; set; }

		private FXZ rushDir;
		public IDisposable CombatStartFadeDisposable { get; private set; }

		private Animator _bodyAnimator;
		private Animator _rideAnimator;
		private Animator _faceAnimator;
		private int Play直後Idle誤判断防止フレーム数;
		private float 同じアニメ再生時の前回の再生時刻;
		public bool ConstantSpeedPlayback { get; private set; }
		public int PlayingHash { get; private set; }
		public PrefetchedSignal PlayingStore { get; private set; }
		public AnimationEvent PlayingEvent { get; set; }

		private FXZ m_PlayEndWorldPos;
		private Iron19CharacterFader _DitherFade;
		private bool cached_DitherFade;
		private Iron19CharacterSuperEngage _MaterialEngage;
		private bool cached_MaterialEngage;
		private CharacterSignal _Signal;
		private CharacterLying _Lying;
		private CharacterJoint _Joint;
		private bool cached_Joint;
		private CharacterProportion _Proportion;
		private bool cached_Proportion;
		private CharacterConfig _Config;
		private bool cached_Config;
		private CharacterMove _Move;
		private bool cached_Move;
		private CharacterTurn _Turn;
		private bool cached_Turn;
		private CharacterTimespace _Timespace;
		private bool cached_Timespace;
		private CharacterHUD _HUD;
		private bool cached_HUD;
		private CharacterSound _Sound;
		private bool cached_Sound;
		private CharacterBuilder _Builder;
		private bool cached_Builder;
		private CharacterAura _Aura;
		private bool cached_Aura;
		private CharacterIllusion _Illusion;
		private bool cached_Illusion;
		private CharacterIKFoot _IKFoot;
		private bool cached_IKFoot;
		private CharacterIKLookAt _IKLookAt;
		private bool cached_IKLookAt;
		private CharacterIKAim _IKAim;
		private bool cached_IKAim;
		private CharacterWeapon _Weapon;
		private bool cached_Weapon;
		private CharacterSignalObserver _SignalObserver;
		private bool cached_SignalObserver;
		public LaunchBehaviour Launcher
		{
			get
			{
				if (!cached_Builder)
				{
					cached_Builder = true;
					_Builder = GetComponent<CharacterBuilder>();
				}

				return _Builder.Magic;
			}
		}

		public Magic Magic
		{
			get
			{
				return Builder.Magic as Magic;
			}
		}

		public Throwing Throwing
		{
			get
			{
				if (!cached_Builder)
				{
					cached_Builder = true;
					_Builder = GetComponent<CharacterBuilder>();
				}

				return _Builder.Magic as Throwing;
			}
		}

		public CharacterObservable Observable
		{
			get
			{
				if (_observable != null)
				{
					return _observable;
				}

				_observable = new CharacterObservable(this);
				return _observable;
			}
		}

		public CombatWorld World
		{
			get
			{
				return CombatWorld.Instance;
			}
		}

		public CombatRecord Record
		{
			get
			{
				CombatRecord record = null;
				if (CombatWorld.Instance)
				{
					record = CombatWorld.Instance.Record;
				}

				return record;
			}
		}

		public Phase Phase
		{
			get
			{
				CombatRecord record = null;
				if (CombatWorld.Instance)
				{
					record = CombatWorld.Instance.Record;
				}

				if (record)
				{
					return record.CurrentPhase;
				}

				return Phase.Null;
			}
		}

		public CharacterGameStatus GameStatus
		{
			get
			{
				if (_gs == null)
				{
					if (CombatWorld.Instance)
					{
						CombatRecord record = CombatWorld.Instance.Record;
						if (record == null)
						{
							return null;
						}

						if (Combat.Side.IsChainAtk(Side))
						{
							return record.GameStatusChainAtk[ChainId];
						}

						return record.GameStatus[Side];
					}

					return null;
				}

				return _gs;
			}

			set
			{
				_gs = value;
			}
		}

		public bool IsVisible
		{
			get
			{
				if (!cached_Builder)
				{
					cached_Builder = true;
					_Builder = GetComponent<CharacterBuilder>();
				}

				return _Builder.IsVisible;
			}

			set
			{
				Builder.IsVisible = value;
			}
		}

		public LookAtIK LookAtIK_Head
		{
			get
			{
				if (_headLookAtIK == null)
				{
					CharacterJoint joint = Joint;
					if (joint)
					{
						UnityEngine.Transform head = joint.c_head_loc;
						if (head)
						{
							_headLookAtIK = head.GetComponentInChildren<LookAtIK>(true);
						}
					}
				}

				return _headLookAtIK;
			}
		}

		public LookAtIK LookAtIK_Body
		{
			get
			{
				if (_bodyLookAtIK == null)
				{
					_bodyLookAtIK = GetComponentInChildren<LookAtIK>(true);
				}

				return _bodyLookAtIK;
			}
		}

		public Character Grandew
		{
			get
			{
				return Combat.Side.ToGrandewChr(this.Side);
			}
		}

		public Character Master
		{
			get
			{
				return Combat.Side.ToMasterChr(Side);
			}
		}

		public Character EnemyGrandew
		{
			get
			{
				return Combat.Side.ToEnemyGrandewChr(Side);
			}
		}

		public Character Enemy
		{
			get
			{
				if (-1 < m_EnemySide)
				{
					CombatWorld world = CombatWorld.Instance;
					if (world == null)
					{
						return null;
					}

					return world.Characters[m_EnemySide];
				}

				return Combat.Side.ToEnemyChr(Side);
			}
		}

		public FXZ Pos2D
		{
			get
			{
				return new FXZ(transform.position);
			}
		}

		public Vector3 Pos3D
		{
			get
			{
				UnityEngine.Vector3 position = transform.position;
				UnityEngine.Vector3 xhz = FXZEx.ToXHZ(position);
				return new UnityEngine.Vector3(xhz.x, UnityEngine.Mathf.Max(xhz.y, GroundLevel), xhz.z);
			}
		}

		public FXZ Dir2D
		{
			get
			{
				return new FXZ(transform.forward).normalized;
			}
		}

		public FXZ DirToEnemy2D
		{
			get
			{
				Character enemy = Enemy;
				if (enemy)
				{
					return FXZ.AtoB(new FXZ(transform.position), new FXZ(enemy.transform.position));
				}

				return new FXZ(transform.forward).normalized;
			}
		}

		public float SqDistToEnemy2D
		{
			get
			{
				Character enemy = Enemy;
				if (enemy == null)
				{
					return 0f;
				}

				FXZ self = transform.position;
				FXZ other = enemy.transform.position;
				return FXZ.SqrDistance(self, other);
			}
		}

		public float SqDistToPartner2D
		{
			get
			{
				Character partner = Combat.Side.IsMaster(Side) ? Combat.Side.ToGrandewChr(Side) : Combat.Side.ToMasterChr(Side);
				if (partner == null)
				{
					return 0f;
				}

				return FXZ.SqrDistance(Pos2D, partner.Pos2D);
			}
		}

		public float DistToEnemy2D
		{
			get
			{
				return UnityEngine.Mathf.Sqrt(SqDistToEnemy2D);
			}
		}

		public FXZ AttackBeatenDir
		{
			get
			{
				if (rushDir.isZero)
				{
					return new FXZ(transform.forward).normalized;
				}

				return rushDir;
			}

			set
			{
				rushDir.x = value.x;
				rushDir.z = value.z;
			}
		}

		public bool IsLeftInScreenSpace
		{
			get
			{
				Character x = Enemy;
				if (x == null)
				{
					return true;
				}

				CameraManager cameraManager = CameraManager.Instance;
				bool crossed = cameraManager?.IsPositionCrossed ?? false;
				return crossed ^ (Combat.Side.ToMaster(Side) == 0);
			}
		}

		public Animator BodyAnimator
		{
			get
			{
				if (_bodyAnimator == null)
				{
					if (Joint.c_ride_loc)
					{
						Animator exists = Joint.c_ride_loc.GetComponentInChildren<Animator>();
						if (exists)
						{
							_bodyAnimator = exists;
							_rideAnimator = GetComponent<Animator>();
						}
					}

					if (_bodyAnimator == null)
					{
						_bodyAnimator = GetComponent<Animator>();
					}
				}

				return _bodyAnimator;
			}
		}

		public Animator RideAnimator
		{
			get
			{
				if (_rideAnimator == null)
				{
					if (Kaneko.IsDestroyed(_rideAnimator))
					{
						if (Joint.c_trans_ride)
						{
							_rideAnimator = GetComponent<Animator>();
						}
					}
					else
					{
						Animator body = BodyAnimator;
					}
				}

				return _rideAnimator;
			}
		}

		public Animator FaceAnimator
		{
			get
			{
				if (_faceAnimator == null)
				{
					UnityEngine.Transform head = Joint.c_head_jnt;
					if (head)
					{
						_faceAnimator = head.GetComponentInChildren<Animator>();
					}
				}

				return _faceAnimator;
			}
		}

		public FXZ PlayEndWorldPos
		{
			get
			{
				if (!m_PlayEndWorldPos.isZero && !IsIdle)
				{
					return m_PlayEndWorldPos;
				}

				m_PlayEndWorldPos = FXZ.Zero;
				return new FXZ(transform.position);
			}
		}

		public WeaponStyle WeaponStyle
		{
			get
			{
				if (PlayingStore.IsNotNull() && PlayingStore.WeaponStyle != 0)
				{
					return PlayingStore.WeaponStyle;
				}

				return GameStatus.WeaponStyle;
			}
		}

		public bool IsIdle
		{
			get
			{
				if (BodyAnimator == null || !BodyAnimator.enabled)
				{
					return true;
				}

				if (Play直後Idle誤判断防止フレーム数 > 0)
				{
					return false;
				}

				PrefetchedSignal a = PlayingStore;
				float ratio;
				if (a.IsNotNull())
				{
					ratio = a.BackwardCancelNT(Config.BackwardCancelRatio);
				}
				else
				{
					ratio = 1f;
				}

				return RuntimeAnimUtil.IsIdle(GetAnimatorStateInfo(), ratio);
			}
		}

		public bool IsPhysicalAttacking
		{
			get
			{
				return 0.0 < PlayingStore.HitTime;
			}
		}

		public Iron19CharacterFader DitherFade
		{
			get
			{
				if (!cached_DitherFade)
				{
					cached_DitherFade = true;
					_DitherFade = GetComponent<Iron19CharacterFader>();
					if (_DitherFade)
					{
						_DitherFade.m_Distance = 10000f;
					}
				}

				return _DitherFade;
			}
		}

		public Iron19CharacterSuperEngage MaterialEngage
		{
			get
			{
				if (cached_MaterialEngage)
				{
					return _MaterialEngage;
				}

				cached_MaterialEngage = true;
				_MaterialEngage = GetComponent<Iron19CharacterSuperEngage>();
				return _MaterialEngage;
			}
		}

		public CharacterSignal Signal
		{
			get
			{
				if (_Signal == null)
				{
					_Signal = GetComponentInChildren<CharacterSignal>();
				}

				return _Signal;
			}
		}

		public CharacterLying Lying
		{
			get
			{
				if (_Lying == null)
				{
					_Lying = GetComponentInChildren<CharacterLying>();
				}

				return _Lying;
			}
		}

		public CharacterJoint Joint
		{
			get
			{
				if (cached_Joint)
				{
					return _Joint;
				}

				cached_Joint = true;
				_Joint = GetComponent<CharacterJoint>();
				return _Joint;
			}
		}

		public CharacterProportion Proportion
		{
			get
			{
				if (cached_Proportion)
				{
					return _Proportion;
				}

				cached_Proportion = true;
				_Proportion = GetComponent<CharacterProportion>();
				return _Proportion;
			}
		}

		public CharacterConfig Config
		{
			get
			{
				if (cached_Config)
				{
					return _Config;
				}

				cached_Config = true;
				_Config = GetComponent<CharacterConfig>();
				return _Config;
			}
		}

		public CharacterMove Move
		{
			get
			{
				if (cached_Move)
				{
					return _Move;
				}

				cached_Move = true;
				_Move = GetComponent<CharacterMove>();
				return _Move;
			}
		}

		public CharacterTurn Turn
		{
			get
			{
				if (cached_Turn)
				{
					return _Turn;
				}

				cached_Turn = true;
				_Turn = GetComponent<CharacterTurn>();
				return _Turn;
			}
		}

		public CharacterTimespace Timespace
		{
			get
			{
				if (cached_Timespace)
				{
					return _Timespace;
				}

				cached_Timespace = true;
				_Timespace = GetComponent<CharacterTimespace>();
				return _Timespace;
			}
		}

		public CharacterHUD HUD
		{
			get
			{
				if (cached_HUD)
				{
					return _HUD;
				}

				cached_HUD = true;
				_HUD = GetComponent<CharacterHUD>();
				return _HUD;
			}
		}

		public CharacterSound Sound
		{
			get
			{
				if (cached_Sound)
				{
					return _Sound;
				}

				cached_Sound = true;
				_Sound = GetComponent<CharacterSound>();
				return _Sound;
			}
		}

		public CharacterBuilder Builder
		{
			get
			{
				if (cached_Builder)
				{
					return _Builder;
				}

				cached_Builder = true;
				_Builder = GetComponent<CharacterBuilder>();
				return _Builder;
			}
		}

		public CharacterAura Aura
		{
			get
			{
				if (cached_Aura)
				{
					return _Aura;
				}

				cached_Aura = true;
				_Aura = GetComponent<CharacterAura>();
				return _Aura;
			}
		}

		public CharacterIllusion Illusion
		{
			get
			{
				if (cached_Illusion)
				{
					return _Illusion;
				}

				cached_Illusion = true;
				_Illusion = GetComponent<CharacterIllusion>();
				return _Illusion;
			}
		}

		public CharacterIKFoot IKFoot
		{
			get
			{
				if (cached_IKFoot)
				{
					return _IKFoot;
				}

				cached_IKFoot = true;
				_IKFoot = GetComponent<CharacterIKFoot>();
				return _IKFoot;
			}
		}

		public CharacterIKLookAt IKLookAt
		{
			get
			{
				if (cached_IKLookAt)
				{
					return _IKLookAt;
				}

				cached_IKLookAt = true;
				_IKLookAt = GetComponent<CharacterIKLookAt>();
				return _IKLookAt;
			}
		}

		public CharacterIKAim IKAim
		{
			get
			{
				if (cached_IKAim)
				{
					return _IKAim;
				}

				cached_IKAim = true;
				_IKAim = GetComponent<CharacterIKAim>();
				return _IKAim;
			}
		}

		public CharacterWeapon Weapon
		{
			get
			{
				if (cached_Weapon)
				{
					return _Weapon;
				}

				cached_Weapon = true;
				_Weapon = GetComponent<CharacterWeapon>();
				return _Weapon;
			}
		}

		public CharacterSignalObserver SignalObserver
		{
			get
			{
				if (cached_SignalObserver)
				{
					return _SignalObserver;
				}

				cached_SignalObserver = true;
				_SignalObserver = GetComponent<CharacterSignalObserver>();
				return _SignalObserver;
			}
		}

		public void StartGrandewBrain()
		{
			m_Brain = new GrandewBrain(this);
		}

		public void DisposeGrandewBrain()
		{
			if (m_Brain != null)
			{
				m_Brain.Dispose();
				m_Brain = null;
			}
		}

		public void SetEnemyForChainGuard(Character c)
		{
			m_EnemySide = c.Side;
			Character grandew = global::Combat.Side.ToGrandewChr(Side);
			if (grandew)
			{
				grandew.m_EnemySide = m_EnemySide;
			}
		}

		public void SetEnemyToDefault()
		{
			m_EnemySide = -1;
			Character grandew = Combat.Side.ToGrandewChr(Side);
			if (grandew)
			{
				grandew.m_EnemySide = -1;
			}
		}

		public void AdjustGroundLevelTo(int targetSide)
		{
			Character master;
			if (targetSide == 0)
			{
				master = Combat.Side.ToMasterChr(Side);
			}
			else
			{
				master = Enemy;
			}

			if (master)
			{
				GroundLevel = LocationParams.GetEmblemGroundLevel(master, this);
			}
		}

		public Vector3 ToXHZ(Vector3 pos)
		{
			Vector3 result = FXZEx.ToXHZ(pos);
			result.y = UnityEngine.Mathf.Max(result.y, GroundLevel);
			return result;
		}

		public Vector4 ToABCD(Vector3 pos)
		{
			float height = FXZEx.SampleHeight(pos);
			if (height < GroundLevel)
			{
				new Vector4(0f, 1f, 0f, height);
			}

			return FXZEx.ToWideABCD(pos);
		}

		public Vector3 TransformToWorld(Vector3 localOffset)
		{
			Vector3 result = FXZEx.ToXHZ(transform.TransformPoint(localOffset));
			result.y = UnityEngine.Mathf.Max(result.y, GroundLevel);
			return result;
		}

		// The rider's height alone is not enough for a flying preview.
		// Keep one mesh reference and read its scale after proportions apply.
		private SkinnedMeshRenderer viewerWing;
		internal float ViewerWingspan()
		{
			if (!viewerWing)
			{
				foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
					if (skin.sharedMesh && (!viewerWing || skin.sharedMesh.bounds.size.x > viewerWing.sharedMesh.bounds.size.x))
						viewerWing = skin;
			}
			float width = viewerWing ? viewerWing.sharedMesh.bounds.size.x * Mathf.Abs(viewerWing.transform.lossyScale.x) : 0;
			return Mathf.Max(width, Builder.Appearance.GetBodySize() * 3);
		}

		public float GetTall()
		{
			if (!cached_Builder)
			{
				cached_Builder = true;
				_Builder = GetComponent<CharacterBuilder>();
			}

			return _Builder.GetTall();
		}

		private void OnEnable()
		{
			if (Prefetched == null)
			{
				Prefetched = PrefetchedSignalStore.Null;
			}

			PlayingStore = PrefetchedSignal.Null;
		}

		private void OnDestroy()
		{
			if (HUD)
			{
				HUD.Out(0f);
			}

			if (m_Brain != null)
			{
				m_Brain.Dispose();
				m_Brain = null;
			}

			if (FSM != null)
			{
				FSM.Dispose();
				FSM = null;
			}

			if (_observable != null)
			{
				_observable.Dispose();
				_observable = null;
			}
		}

		private void Start()
		{
			Action myUpdate = delegate
			{
				if (Play直後Idle誤判断防止フレーム数 > 0)
				{
					Play直後Idle誤判断防止フレーム数--;
				}

				FSM.Update();
			};
			CallOnSetupDone(this, null, myUpdate, null);
		}

		public void MyUpdate()
		{
			if (Play直後Idle誤判断防止フレーム数 > 0)
			{
				Play直後Idle誤判断防止フレーム数--;
			}

			FSM.Update();
		}

		private bool IsAppearedFromBeginning()
		{
			if (ChainId >= 0)
			{
				return true;
			}

			if (CombatWorld.Instance)
			{
				CombatRecord record = CombatWorld.Instance.Record;
				if (record != null)
				{
					CombatStyle style = record.CombatStyle;
					if (Side != Phase.DamageSide || !style.Any((CombatStyle)0x1000000))
					{
						if (!record.GameStatusDragonize[Combat.Side.ToMaster(Side)].IsValid() || ChainId != -1)
						{
							if (!style.Any((CombatStyle)0x10000000))
							{
								return true;
							}

							if (style.Any((CombatStyle)0x400001))
							{
								return true;
							}
						}
					}
				}
			}

			return false;
		}

		public void ManualAwakeForCombat(int mySide, int chainId = -1)
		{
			Side = mySide;
			ChainId = chainId;
			DitherFade.SetFadeAlpha(0f);
			DitherFade.DisableAnimatorControl();
			if (IsAppearedFromBeginning())
			{
				CallOnSetupDone(() =>
				{
					CombatStartFadeDisposable = CombatWorldDisposer.AddToWorldDisposer(Kaneko.ManualTween(null, 0.5f, t =>
					{
						DitherFade.SetFadeAlpha(t);
						return true;
					}, null), gameObject);
				});
			}
		}

		public void SetupForCombat(int mySide = -1)
		{
			if (-1 < mySide)
			{
				Side = mySide;
			}

			Effect = new CharacterEffect(this);
			if (Builder.Magic)
			{
				Builder.Magic.OnCharacterSetup(this);
			}

			if (BodyAnimator)
			{
				Prefetched = new PrefetchedSignalStore(this, BodyAnimator, RideAnimator);
			}

			PrefetchedSignal signal = Prefetched[Hash.RunLoop];
			if (signal.IsNotNull() && signal.Clip.events != null)
			{
				AnimationEvent runSpeedEvent = signal.Clip.events.FindByName("Run速度");
				if (runSpeedEvent != null)
				{
					Move.SetMaxRunSpeed(runSpeedEvent.floatParameter);
				}
			}

			IKFoot.Setup(Builder.Appearance.Race);
			SetupByRace();
			if (Config)
			{
				Config.BackwardCancelRatio = Builder.Appearance.BackwardCancelPosition;
			}

			SetupForGrandew();
			AddAndGetRBAndCollider(transform);
			if (Combat.Side.IsChainAtk(Side))
			{
				IKFoot.SetActive(false);
			}

			Combat.Side.ToName(Side);
			IsSetupDone = true;
		}

		private void SetupByRace()
		{
			AnimName.Race race = Builder.Appearance.Race;
			if (Builder.Ride) ReinsController.Connect(Joint["hand_cns"]);
			if (AnimName.IsHuman(race))
			{
				Builder.Body.AddComponent<CharacterLyingHuman>();
			}
			else if (AnimName.Is4Legged(race))
			{
				Builder.Body.AddComponent<CharacterLyingHorse>();
			}
			else if (AnimName.IsFlying(race))
			{
				Builder.Body.AddComponent<CharacterLyingPegasus>();
				IKFoot.SetActive(false);
			}
		}

		private void SetCollisionOffset(string name, float moveOffset, float sizeOffset)
		{
			App.CharacterCollision collision = null;
			UnityEngine.Transform child = transform.Find(name);
			if (child != null && child.TryGetComponent<App.CharacterCollision>(out collision))
			{
				collision.SetOffset(moveOffset, sizeOffset);
			}
		}

		private void SetCollisionOffset(float scale, float moveOffset, float sizeOffset)
		{
			SetCollisionOffset("DestructionCollision", scale * moveOffset, scale * sizeOffset);
			SetCollisionOffset("TransparentCollision", scale * moveOffset, scale * sizeOffset);
		}

		private void AddAndGetRBAndCollider(Transform t)
		{
			GameObject go = t.gameObject;
			go.layer = Layer.Shift.Character;
			Rigidbody rigidbody = go.AddComponent<Rigidbody>();
			rigidbody.useGravity = false;
			rigidbody.isKinematic = false;
			rigidbody.interpolation = RigidbodyInterpolation.None;
			rigidbody.collisionDetectionMode = Combat.Side.IsMaster(Side) ? CollisionDetectionMode.Continuous : CollisionDetectionMode.Discrete;
			rigidbody.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
			rigidbody.velocity = Vector3.zero;
			rigidbody.angularVelocity = Vector3.zero;
			rigidbody.Sleep();
			CharacterBuilder builder = Builder;
			if (builder != null)
			{
				CharacterAppearance appearance = builder.Appearance;
				if (appearance != null)
				{
					float scale = appearance.Proportion.ScaleAll;
					float moveOffset;
					if (appearance[0].Name == "uRig_Sdk1AT")
					{
						scale = scale * 20f;
						SetCollisionOffset("DestructionCollision", scale, scale);
						moveOffset = scale;
					}
					else
					{
						if (!appearance.IsBigDragon && !appearance.IsWyrm)
						{
							SphereCollider small = go.AddComponent<SphereCollider>();
							small.center = new Vector3(0f, 1.5f, 0f);
							small.radius = 1f;
							return;
						}

						SphereCollider big = go.AddComponent<SphereCollider>();
						big.center = new Vector3(0f, 3f, -0.5f);
						big.radius = 2f;
						SetCollisionOffset("DestructionCollision", 0.5f, 2f);
						moveOffset = 0.5f;
						scale = 2f;
					}

					SetCollisionOffset("TransparentCollision", moveOffset, scale);
				}
			}
		}

		private void SetupForGrandew()
		{
			void SetBackwardCancelPositionHigh()
			{
				if (Config != null)
				{
					Config.BackwardCancelRatio = 0.5f;
					CombatWorld world = CombatWorld.Instance;
					if (world != null)
					{
						CombatConfig combatConfig = world.Config;
						if (combatConfig != null)
						{
							Config.BackwardCancelRatio = combatConfig.BackwardCancelPosition_High;
						}
					}
				}
			}

			CharacterGameStatus gs = GameStatus;
			if (gs.IsValid())
			{
				if (Combat.Side.IsPairedGrandew(Side))
				{
					IKFoot.SetActive(false);
					SetBackwardCancelPositionHigh();
					if (Side == 3)
					{
						Sound.VoiceCancelTimes = int.MaxValue;
					}
				}

				if (gs.EngageStyle != EngageStyle.None)
				{
					string pid = gs.Unit?.Pid ?? "";
					if (pid != "PID_E001_Boss" && pid != "PID_E006_Hide8")
					{
						gameObject.AddComponent<Iron19CharacterSuperEngage>();
						IKFoot.SetActive(false);
						Aura.SetAppear(false);
						SetBackwardCancelPositionHigh();
					}
				}

				App.Unit unit = gs.Unit;
				if (unit.IsHeroEngaging() || (unit.CheckStatus(App.Unit.Status.Summon) && !string.IsNullOrEmpty(unit.Person.SummonGod)))
				{
					HideWholeShadow();
				}
			}
		}

		private void HideWholeShadow()
		{
			UnityEngine.Renderer[] renderers = GetComponentsInChildren<UnityEngine.Renderer>();
			foreach (UnityEngine.Renderer renderer in renderers)
			{
				if (renderer.name.StartsWith("Shadow"))
				{
					Kaneko.DestroyComponent(renderer);
				}
			}
		}

		public void TeardownForCombat()
		{
			float currentAlpha = DitherFade.GetAlpha();
			Kaneko.ManualTween(this, 0.3f, (float t) =>
			{
				DitherFade.SetFadeAlpha(UnityEngine.Mathf.Lerp(currentAlpha, 0f, t));
				return true;
			}, null);
		}

		public void SetupForTalk()
		{
			PlayFacial(Hash.FacialNormal);
			IsSetupDone = true;
			Renderer[] renderers = GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in renderers)
			{
			}

			Grounder[] grounders = GetComponentsInChildren<Grounder>();
			foreach (Grounder grounder in grounders)
			{
				grounder.enabled = false;
			}

			FullBodyBipedIK[] iks = GetComponentsInChildren<FullBodyBipedIK>();
			foreach (FullBodyBipedIK ik in iks)
			{
				ik.enabled = false;
			}
		}

		public void SetupForHub()
		{
			PlayFacial(Hash.FacialNormal);
			IsSetupDone = true;
		}

		public void SetPlayingHashAndStore(int hash)
		{
			PlayingHash = hash;
			PlayingStore = Prefetched[hash];
		}

		public void SetAnimatorParameter(int parameterHash, float value)
		{
			Animator bodyAnimator = BodyAnimator;
			if (bodyAnimator)
			{
				bodyAnimator.SetFloat(parameterHash, value);
			}

			Animator rideAnimator = RideAnimator;
			if (rideAnimator)
			{
				rideAnimator.SetFloat(parameterHash, value);
			}
		}

		public void SetAnimatorParameter(int parameterHash, bool value)
		{
			Animator bodyAnimator = BodyAnimator;
			if (bodyAnimator)
			{
				bodyAnimator.SetBool(parameterHash, value);
			}

			Animator rideAnimator = RideAnimator;
			if (rideAnimator)
			{
				rideAnimator.SetBool(parameterHash, value);
			}
		}

		public void SetPlayingAnimationTime(float fixedTime)
		{
			float normalizedTime = fixedTime / PlayingStore.ClipLength;
			Animator bodyAnimator = BodyAnimator;
			if (bodyAnimator)
			{
				bodyAnimator.Play(0, 0, normalizedTime);
			}

			Animator rideAnimator = RideAnimator;
			if (rideAnimator)
			{
				rideAnimator.Play(0, 0, normalizedTime);
			}
		}

		public AnimatorStateInfo GetAnimatorStateInfo()
		{
			UnityEngine.AnimatorStateInfo stateInfo = default(UnityEngine.AnimatorStateInfo);
			stateInfo = BodyAnimator.GetNextAnimatorStateInfo(0);
			if (stateInfo.fullPathHash == 0 || stateInfo.fullPathHash == 0x55694079)
			{
				stateInfo = BodyAnimator.GetCurrentAnimatorStateInfo(0);
			}

			return stateInfo;
		}

		public float GetPlayingTime()
		{
			UnityEngine.AnimatorStateInfo stateInfo = GetAnimatorStateInfo();
			if (PlayingStore.IsNotNull())
			{
				return stateInfo.normalizedTime * PlayingStore.ClipLength;
			}

			return Kaneko.fixedTime(stateInfo);
		}

		public float GetPlaybackRate()
		{
			return BodyAnimator.speed;
		}

		public void SetPlaybackRate(float value)
		{
			Animator rideAnimator = RideAnimator;
			if (rideAnimator)
			{
				rideAnimator.speed = value;
			}

			BodyAnimator.speed = value;
		}

		public void WillPlay(int hash)
		{
			var animSet = Builder.Appearance.AnimSet;
			if (animSet != null)
			{
				animSet.PreloadAnims |= PreloadAnimsEx.HashToBit(hash);
			}
		}

		public void WillNotPlay(int hash)
		{
			var animSet = Builder.Appearance.AnimSet;
			if (animSet != null)
			{
				animSet.PreloadAnims = animSet.PreloadAnims & ~PreloadAnimsEx.HashToBit(hash);
			}
		}

		public void PlayDyingInstant()
		{
			UnityEngine.AnimatorStateInfo stateInfo = default(UnityEngine.AnimatorStateInfo);
			SetAnimatorParameter(Hash.Dying, 1f);
			PlayFacial(Hash.FacialPain, 0f);
			stateInfo = GetAnimatorStateInfo();
			int fullPathHash = stateInfo.fullPathHash;
			if (fullPathHash == 0x55694079 || fullPathHash == 0)
			{
				Timespace.PerAnimationPlaybackRate = 1f;
			}
			else
			{
				Play(0x55694079, (PlayFlags)0, 0f, 0f);
			}
		}

		public void PlayIdleNormalInstant()
		{
			SetAnimatorParameter(Hash.Dying, 0f);
			PlayFacial(Hash.FacialNormal, 0f);
			AnimatorStateInfo stateInfo = GetAnimatorStateInfo();
			int fullPathHash = stateInfo.fullPathHash;
			if (fullPathHash == 0x55694079 || fullPathHash == 0)
			{
				Timespace.PerAnimationPlaybackRate = 1f;
			}
			else
			{
				Play(0x55694079, 0, 0f, 0f);
			}
		}

		public float Play(string targetName, PlayFlags flags = (PlayFlags)0, float transitionDuration = -1f, float startTime = -1f)
		{
			int hash = UnityEngine.Animator.StringToHash(targetName);
			return Play(hash, flags, transitionDuration, startTime);
		}

		public void PlayInstant(int hash)
		{
			Play(hash, (PlayFlags)0, 0f, 0f);
		}

		public float Play(int hash, PlayFlags flags = (PlayFlags)0, float transitionDuration = -1f, float startTime = -1f)
		{
			if (BodyAnimator == null)
			{
				return 0f;
			}

			Play直後Idle誤判断防止フレーム数 = 2;
			ConstantSpeedPlayback = flags.Any(PlayFlags.ConstantSpeedPlayback);
			AnimatorStateInfo stateInfo = BodyAnimator.GetCurrentAnimatorStateInfo(0);
			if (stateInfo.loop && stateInfo.fullPathHash == hash)
			{
				return Kaneko.fixedTime(stateInfo);
			}

			int currentHash = stateInfo.fullPathHash;
			PrefetchedSignal signal = Prefetched[hash];
			bool done = false;
			bool tryRush = flags.Any(PlayFlags.PlayFromRushForwardCancel);
			if (!tryRush && !flags.Any(PlayFlags.PlayFromForwardCancel))
			{
				if (!(startTime < 0f))
				{
					done = true;
				}
				else if (currentHash < -0x46e4d339)
				{
					if (currentHash == -0x73d05908 || currentHash == -0x64cbc30a)
					{
						tryRush = true;
					}
					else if (currentHash == -0x46e4d33a)
					{
						startTime = 0f;
						done = true;
					}
				}
				else
				{
					startTime = 0f;
					if (currentHash == -0x240bcaf7 || currentHash == 0x55694079)
					{
						done = true;
					}
					else if (currentHash == 0x1ff6f12c)
					{
						tryRush = true;
					}
				}
			}

			if (!done)
			{
				if (tryRush)
				{
					startTime = signal.RushForwardCancel;
					if (startTime != 0f)
					{
						done = true;
					}
				}

				if (!done)
				{
					startTime = signal.ForwardCancel;
				}
			}

			if (transitionDuration < 0f)
			{
				transitionDuration = signal.TransitionDuration;
			}

			Animator rideAnimator = RideAnimator;
			BodyAnimator.CrossFadeInFixedTime(hash, transitionDuration, 0, startTime);
			if (rideAnimator)
			{
				rideAnimator.CrossFadeInFixedTime(hash, transitionDuration, 0, startTime);
			}

			PlayingHash = hash;
			PlayingStore = signal;
			Vector3 rootMoved = signal.WorldRootMoved(transform);
			m_PlayEndWorldPos = rootMoved;
			CharacterTimespace timespace = Timespace;
			if (timespace)
			{
				timespace.PerAnimationPlaybackRate = 1f;
			}

			CharacterProportion proportion = Proportion;
			if (proportion)
			{
				proportion.Reset();
			}

			Observable.OnAnimChanged.OnNext(hash);
			return startTime;
		}

		public void PlayFacial(string stateName)
		{
			int stateHash = Animator.StringToHash(stateName);
			PlayFacial(stateHash);
		}

		public void PlayFacial(int stateHash, float fixedTransitionDuration = -1f)
		{
			float duration = fixedTransitionDuration;
			if (fixedTransitionDuration < 0f)
			{
				duration = 0.2f;
			}

			UnityEngine.Animator faceAnimator = FaceAnimator;
			if (faceAnimator && faceAnimator.isActiveAndEnabled)
			{
				if (faceAnimator.runtimeAnimatorController != null)
				{
					int layer = faceAnimator.GetLayerIndex("Base Layer");
					faceAnimator.CrossFadeInFixedTime(stateHash, duration, layer, 0f);
				}
			}
		}

		public bool SkipCombat()
		{
			Phase phase = Phase;
			if (phase == null)
			{
				phase = new Phase();
			}

			int playingHash = PlayingHash;
			bool isSpecialPlay = playingHash == -0x530f334a || playingHash == 0x2f234971 || playingHash == -0x56203bfa;
			FSM.Clear();
			Move.Stop();
			Turn.Stop();
			GameStatus.SyncParams(phase);
			LaunchBehaviour launcher = Launcher;
			if (launcher)
			{
				launcher.Stop();
			}

			CharacterWeapon weapon = Weapon;
			if (weapon)
			{
				weapon.Stop();
			}

			CharacterIKLookAt ikLookAt = IKLookAt;
			if (ikLookAt)
			{
				ikLookAt.Skip();
			}

			CharacterIKAim ikAim = IKAim;
			if (ikAim)
			{
				ikAim.Skip();
			}

			CharacterIllusion illusion = Illusion;
			if (illusion)
			{
				illusion.Stop();
			}

			Rigidbody body = GetComponent<Rigidbody>();
			if (body)
			{
				body.velocity = Vector3.zero;
			}

			GameObject mainWeapon = Builder.MainWeapon;
			if (mainWeapon)
			{
				if (!mainWeapon.activeSelf)
				{
					mainWeapon.SetActive(true);
				}
			}

			CharacterIKFoot ikFoot = IKFoot;
			if (ikFoot)
			{
				ikFoot.SetActive(true);
				bool footWorld = CombatWorld.Instance;
				if (CombatWorld.Instance.Record.CombatStyle.Any(CombatStyle.EngageAttack))
				{
					ikFoot.SetActive(false);
				}
				else
				{
					ikFoot.DeactivateIfHorse();
				}
			}

			CharacterProportion proportion = Proportion;
			if (proportion)
			{
				proportion.Reset();
			}

			CharacterTimespace timespace = Timespace;
			if (timespace)
			{
				timespace.ResetPerPlay();
			}

			Animator bodyAnimator = BodyAnimator;
			if (bodyAnimator)
			{
				bodyAnimator.Play(0x55694079);
			}

			Animator rideAnimator = RideAnimator;
			if (rideAnimator)
			{
				rideAnimator.Play(0x55694079);
			}

			CharacterConfig config = Config;
			if (config)
			{
				Config.DebugPlaybackRate = 1f;
			}

			Iron19CharacterFader fader = DitherFade;
			if (fader)
			{
				float mergeAlpha = fader.GetAlpha();
				if (0f < mergeAlpha && mergeAlpha < 1f)
				{
					fader.SetFadeAlpha(1f);
				}
			}

			if (Combat.Side.IsPairedGrandew(Side))
			{
				Character master = Combat.Side.ToMasterChr(Side);
				if (master)
				{
					if (master.GameStatus.IsDead)
					{
						Hide();
						return false;
					}
				}

				Play(-0x46e4d33a, 0, 0f, 0f);
				CharacterAura aura = Aura;
				if (aura)
				{
					Aura.SetAppear(true);
				}

				bool isRide = Builder.Appearance.IsRide;
				Iron19CharacterFader radiusFader = DitherFade;
				if (isRide)
				{
					radiusFader.m_Radius = 1.3f;
					return false;
				}

				radiusFader.m_Radius = 0.5f;
				return false;
			}

			if (Combat.Side.IsChain(Side))
			{
				GameObject chainObject = gameObject;
				if (Kaneko.IsDestroyed(chainObject))
				{
					return false;
				}

				Kaneko.Destroy(gameObject);
				return false;
			}

			if (!GameStatus.IsDead)
			{
				bool tossed;
				if (!GameStatus.IsStun)
				{
					if (Side == phase.DamageSide)
					{
						bool playIdle = false;
						if (phase.Damage[Side] >= 0)
						{
							bool danceWorld = CombatWorld.Instance;
							playIdle = !CombatWorld.Instance.Record.CombatStyle.Any(CombatStyle.Dance);
						}

						if (playIdle)
						{
							if (GameStatus.IsDying)
							{
								PlayDyingInstant();
							}
							else
							{
								PlayIdleNormalInstant();
							}
						}
						else if (Builder.Appearance.AnimSet.Has(Hash.WinLoop))
						{
							Play(-0x42e72e4f, 0, 0f, 0f);
						}
					}
					else
					{
						if (GameStatus.IsDying)
						{
							PlayDyingInstant();
						}
						else
						{
							PlayIdleNormalInstant();
						}
					}

					tossed = false;
				}
				else
				{
					PlayDyingInstant();
					tossed = true;
					WeaponTossUtility.Toss(this, 0f, true);
				}

				if (isSpecialPlay)
				{
					Builder.IsVisible = true;
				}

				if (!tossed)
				{
					return false;
				}

				WeaponTossUtility.Toss(this, 0f, true);
				return true;
			}

			var die = MotionSelect.SelectDie(Builder.Appearance, phase);
			if (die.Item1 == 0x2e14b7ef)
			{
				GameStatus.Stun();
				Play(-0x42e72e4f, 0, 0f, 0f);
				PlayFacial(Hash.FacialPain, 0f);
				return false;
			}

			if (die.Item1 == 0x5a9948eb)
			{
				GameStatus.Stun();
				PlayDyingInstant();
				PlayFacial(Hash.FacialPain, 0f);
				return false;
			}

			if (Lying)
			{
				Lying.MakeDeadPose();
			}

			PlayFacial(Hash.FacialDie, 0f);
			ReinsController reins = GetComponentInChildren<ReinsController>();
			if (reins)
			{
				reins.SetWeight(0f);
			}

			if (Builder.Appearance.Is異形)
			{
				Hide();
			}

			WeaponTossUtility.Toss(this, 0f, true);
			return true;
		}

		private void Hide()
		{
			CharacterAura aura = Aura;
			if (aura)
			{
				aura.Disappear(0f, true);
			}

			Iron19CharacterFader exists = DitherFade;
			if (exists)
			{
				exists.SetFadeAlpha(0f);
				exists.m_Distance = 0.0001f;
			}

			Builder.IsVisible = false;
		}

		public void CallOnSetupDone(Action func)
		{
			if (IsSetupDone)
			{
				func();
				return;
			}

			UniRx.Observable.FirstOrDefault(Observable.OnSetupDone).Subscribe(chr => func()).AddTo(gameObject);
		}

		public void CallOnSetupDone(MonoBehaviour component, Action myStart, [Optional] Action myUpdate, [Optional] Action myLateUpdate)
		{
			if (IsSetupDone)
			{
				registerRegularHanderOnSetupDone(component, myStart, myUpdate, myLateUpdate);
				return;
			}

			UniRx.DisposableExtensions.AddTo(UniRx.ObservableExtensions.Subscribe(UniRx.Observable.FirstOrDefault<Character>(this.Observable.OnSetupDone), character =>
			{
				registerRegularHanderOnSetupDone(component, myStart, myUpdate, myLateUpdate);
			}), component.gameObject);
		}

		private static void registerRegularHanderOnSetupDone(MonoBehaviour component, Action myStart, Action myUpdate, Action myLateUpdate)
		{
			if (myStart != null)
			{
				myStart();
			}

			if (myUpdate != null)
			{
				UniRx.DisposableExtensions.AddTo(UniRx.ObservableExtensions.Subscribe(UniRx.Triggers.ObservableTriggerExtensions.UpdateAsObservable(component), delegate (UniRx.Unit _)
				{
					myUpdate();
				}), component.gameObject);
			}

			if (myLateUpdate != null)
			{
				UniRx.DisposableExtensions.AddTo(UniRx.ObservableExtensions.Subscribe(UniRx.Triggers.ObservableTriggerExtensions.LateUpdateAsObservable(component), delegate (UniRx.Unit _)
				{
					myLateUpdate();
				}), component.gameObject);
			}
		}

		public Character()
		{
		}
	}
}
