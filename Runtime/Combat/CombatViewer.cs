// Reconstruction of Combat.CombatViewer (decomp: Assembly-CSharp/Combat/CombatViewer.cs).
// The shipped build only kept the serialized fields, Instance and an empty Restart, the driving code was
// editor-only and got stripped. The flow below is rebuilt from what survived around it:
// - Chara.CharacterViewer.Initialize (same boot order: ResourceManager, Database, PublicObject, AssetTable)
// - App.JobIntroSequence.Begin (CombatWorld.CreateInstance, new CombatRecord, Run, CameraManager.BeginCamera)
// - CombatRecord.ImportFromViewer and CombatLocationViewer, which read the Player/Enemy/PGrandew/EGrandew
//   children of this object and Settings.
// Serialized fields and their order are unchanged so the CombatViewer prefab extracted from the game binds.
using System;
using System.Collections;
using System.Collections.Generic;
using App;
using UnityEngine;

namespace Combat
{
	[ExecuteInEditMode]
	public sealed class CombatViewer : MonoBehaviour
	{
		public static CombatViewer Instance { get; private set; }

		[HideInInspector]
		public CombatViewerSettings Settings;
		[HideInInspector]
		public bool PlayAll;
		[HideInInspector]
		public int PlayAllIdx;

		/// <summary>GameData tables behind ViewerDatabaseTypes (StructData.Load paths).</summary>
		public static readonly string[] ViewerGameDataFiles = new string[]
		{
			"Params", "Skill", "Item", "Person", "Job", "Terrain", "Effect", "AssetTable", "AnimSet", "Reliance", "God",
			"Ring", "Range", "Calculator",
		};

		/// <summary>Data tables the viewer path reads. Database.Load would load all 134, most of them unrelated.</summary>
		public static readonly string[] ViewerDatabaseTypes = new string[]
		{
			"GameParam", "SkillData", "ItemData", "PersonData", "JobData", "BattleStyle", "ItemRefineData", "ItemEvolveData",
			"AccessoryData", "TerrainData", "EffectData", "EffectSequence", "AssetTable", "AnimSetDB", "RelianceData",
			"RelianceExpData", "GodData", "GodGrowthData", "GodLevelData", "RingData", "RangeData", "CalculatorData",
		};

		public enum State
		{
			Idle,
			Booting,
			Loading,
			Playing,
			Finished,
			Failed,
		}

		public State CurrentState { get; private set; }
		public string StatusMessage { get; private set; }
		public CombatRecord Record { get; private set; }

		private static bool s_DatabaseLoaded;
		private Coroutine m_Routine;
		internal static bool AssistOpen { get; set; }
		// The editor supplies a working copy before Start. Projects without a
		// playlist continue to use the original settings and demo options.
		internal static Func<CombatViewer, bool> PreparePlaylist;
		internal bool UsingPlaylist { get; private set; }
		internal bool KeepStage => AssistOpen || UsingPlaylist;
		internal ViewerQueue Playback { get; } = new ViewerQueue();
		internal ViewerAction ActiveAction => Playback.Current;
		internal int QueuedActions => Playback.Remaining;
		internal ViewerAction NextAction => Playback.Next;
		// The original settings store a zero-based index. CombatRecord and
		// CalcWeaponStyle both expect the actual distance in tiles.
		internal int DefaultRange => Settings ? Mathf.Max(1, Settings.MapDistance + 1) : 1;
		internal int CombatRange => Playback.CombatRange(DefaultRange);
		internal ViewerStage.Placement ResumePlacement { get; private set; }
		internal bool PreloadViewerActions => KeepStage || ActiveAction != null || (Settings && Settings.EternalCombat);

		// A combat world needs both sides. In Solo an empty opposing slot
		// can use a separate runtime copy without editing the scene or draft.
		internal string PreviewSlot(ViewerAction row, int side)
		{
			string name = row.SlotFor(side);
			int solo = Playback.SoloSide;
			if (solo < 0 || solo == side) return name;
			var other = transform.Find(name)?.GetComponent<CharacterBuilder>();
			return other && other.HasViewerSelection && other.Appearance?.AnimsetNames?.Count > 0
				? name : row.SlotFor(solo);
		}

		// Between exchanges keep accepting clicks while the next world loads.
		internal bool CanQueue => Application.isPlaying && Instance == this && isActiveAndEnabled &&
			(CurrentState == State.Playing || CurrentState == State.Finished ||
			 (CurrentState == State.Loading && ActiveAction != null));

		internal void QueueAction(ViewerAction action)
		{
			if (action == null) throw new ArgumentNullException(nameof(action));
			if (!CanQueue) throw new InvalidOperationException("Start a fight first.");

			UsePlaylist();
			Playback.Add(action);
			EnsurePlayback();
		}

		internal void ReplayQueue()
		{
			if (!CanQueue || !Playback.CanReplay) return;
			Playback.Replay();
			EnsurePlayback();
		}

		internal void UsePlaylist()
		{
			UsingPlaylist = true;
			// Settings is the runtime clone, never the settings asset.
			Settings.EternalCombat = Settings.RepeatDemo = false;
		}

		internal void EnsurePlayback()
		{
			// A completed non-repeating demo has no running coroutine left to drain the queue.
			if (m_Routine == null) m_Routine = StartCoroutine(ResumeQueue());
		}

		private IEnumerator ResumeQueue()
		{
			// StartCoroutine runs immediately, even from a paused editor. Leave the
			// first row editable until the simulation advances.
			yield return null;
			if (NextAction != null) yield return RunFights();
			else m_Routine = null;
		}

		private void OnEnable()
		{
			Instance = this;
		}

		private void OnDisable()
		{
			ActiveAction?.Restore();
			Playback.Rewind();
			if (Instance == this)
			{
				Instance = null;
			}
		}

		private void Start()
		{
			if (!Application.isPlaying)
			{
				return;
			}

			if (Settings == null)
			{
				Settings = CreateDefaultSettings();
			}
			else
			{
				// Work on a copy so changes made while playing (camera buttons, fallbacks below) never touch the asset.
				Settings = Instantiate(Settings);
			}

			// Without scripted phases the viewer runs the endless dice fight driven by the CharacterConfig sliders.
			if (PreparePlaylist?.Invoke(this) == true) UsePlaylist();
			else if (Settings.ViewerPhaseArray == null || Settings.ViewerPhaseArray.Count == 0)
			{
				Settings.EternalCombat = true;
			}

			m_Routine = StartCoroutine(Run());
		}

		public void Restart()
		{
			if (!Application.isPlaying)
			{
				return;
			}

			ActiveAction?.Restore();
			Playback.Rewind();
			if (m_Routine != null)
			{
				StopCoroutine(m_Routine);
			}

			Teardown();
			m_Routine = StartCoroutine(Run());
		}

		public static CombatViewerSettings CreateDefaultSettings()
		{
			CombatViewerSettings settings = ScriptableObject.CreateInstance<CombatViewerSettings>();
			settings.name = "CombatViewerSettings (default)";
			settings.ClearPhaseArray();
			CombatViewerSettings.ViewerPhase first = new CombatViewerSettings.ViewerPhase();
			first[0] = "Attack*";
			first[1] = "Damage*";
			CombatViewerSettings.ViewerPhase second = new CombatViewerSettings.ViewerPhase();
			second[0] = "Evasion*";
			second[1] = "Attack*";
			settings.ViewerPhaseArray.Add(first);
			settings.ViewerPhaseArray.Add(second);
			settings.ViewerPhaseArray.Add(new CombatViewerSettings.ViewerPhase());
			settings.AttendanceEnemy = true;
			settings.MapDistance = 0;
			// NoSpecific: ConvertViewer opens on SideNear (the enum default 0 is the Transition rig itself, which would
			// make the opening transition target itself and never hand over).
			settings.StartCamera = CameraPosition.NoSpecific;
			return settings;
		}

		private void SetState(State state, string message)
		{
			CurrentState = state;
			StatusMessage = message;
			if (state == State.Failed)
			{
				Debug.LogError("[CombatViewer] " + message, this);
			}
			else
			{
				Debug.Log("[CombatViewer] " + message, this);
			}
		}

		/// <summary>
		/// What the game has running before any debug viewer opens: the Framework, SoundManager, the dev UI resources,
		/// the data tables and PublicObject. Shared by this viewer and Chara.CharacterViewer, which waits for
		/// Database.IsCompleted. The viewers package builds the Framework and PublicObject (CreateFramework,
		/// CreatePublicObject); without it there is a bare Framework and no PublicObject.
		/// </summary>
		internal static IEnumerator BootFrameworkAndData()
		{
			if (SingletonMonoBehaviour<Framework>.Instance == null)
			{
#if UNITY_EDITOR || !UNITY_SWITCH
				if (CreateFramework != null)
				{
					CreateFramework();
				}
				else
#endif
				{
					new GameObject("Framework").AddComponent<Framework>();
				}
			}

			while (!ResourceManager.IsInitialized())
			{
				yield return null;
			}

			// Sound runs on the no-op Wwise layer, but combat code still calls into SoundManager, which needs Init.
			// SoundManager sits on the Framework prefab and is not bound yet when Framework.Awake runs.
#if UNITY_EDITOR || !UNITY_SWITCH
			SoundManager soundManager = SingletonMonoBehaviour<SoundManager>.Instance ?? FindObjectOfType<SoundManager>();
			if (soundManager != null && !soundManager.IsInitialized)
			{
				try
				{
					soundManager.Init();
				}
				catch (Exception e)
				{
					Debug.LogWarning("[CombatViewer] SoundManager.Init failed: " + e);
				}
			}
#endif

			// The viewer carries the game's SharedCanvas dev UI (CombatTimespace adds a time-scale slider to it).
			// UICreator needs its builtin resources first, which the stripped dev boot loaded.
			HC.UI.UICreator.PreloadResources();

			if (!s_DatabaseLoaded)
			{
				LoadViewerDatabase();
				s_DatabaseLoaded = true;
			}

			// Database.Completed would also run Completed on the ~110 tables the viewers never load.
			typeof(Database).GetField("s_Completed", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.SetValue(null, true);

#if UNITY_EDITOR || !UNITY_SWITCH
			if (SingletonMonoBehaviour<PublicObject>.Instance == null && CreatePublicObject != null)
			{
				CreatePublicObject();
			}
#endif
		}

		private IEnumerator Run()
		{
			SetState(State.Booting, "Booting framework");
			yield return BootFrameworkAndData();
			SetState(State.Loading, "Loading game data");
			if (SingletonMonoBehaviour<PublicObject>.Instance == null)
			{
				SetState(State.Failed, "PublicObject could not be created.");
				yield break;
			}

			if (SharedCanvas.Instance != null)
			{
				SharedCanvas.Instance.Show(true);
			}

			if (UsingPlaylist && NextAction == null)
			{
				SetState(State.Finished, "Ready");
				m_Routine = null;
				yield break;
			}
			yield return RunFights();
		}

		private IEnumerator RunFights()
		{
			do
			{
				Playback.Begin(DefaultRange);
				if (Playback.StartsPass || ActiveAction == null || ActiveAction.StartingGap > 0) ResumePlacement = null;
				yield return RunOnce();
				Playback.Finish(false);
				if (CurrentState == State.Failed) break;
			}
			while (QueuedActions > 0 || Settings.RepeatDemo || Settings.EternalCombat);
			m_Routine = null;
		}

		/// <summary>
		/// Combat places characters by raycasting down onto the map's height layers (FXZEx.ToXHZ, Layer.Mask.Ground).
		/// The viewer has no map, so without this the ray hits nothing and everyone lands at y = -100.
		/// </summary>
		private void EnsureGround()
		{
			int heightLayer = LayerMask.NameToLayer("Height_Detail");
			if (heightLayer < 0)
			{
				Debug.LogWarning("[CombatViewer] Layer 'Height_Detail' is missing from the TagManager, characters will fall to -100.");
				return;
			}

			Vector3 probe = transform.position;
			if (Physics.Raycast(new Vector3(probe.x, 520f, probe.z), Vector3.down, 600f, 1 << heightLayer))
			{
				return;
			}

			GameObject ground = new GameObject("CombatViewerGround");
			ground.layer = heightLayer;
			BoxCollider box = ground.AddComponent<BoxCollider>();
			box.size = new Vector3(400f, 1f, 400f);
			box.center = new Vector3(0f, -0.5f, 0f);

			GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
			floor.name = "Floor";
			Destroy(floor.GetComponent<Collider>());
			floor.transform.SetParent(ground.transform, false);
			floor.transform.localScale = new Vector3(10f, 1f, 10f);
		}

#if UNITY_EDITOR || !UNITY_SWITCH
		/// <summary>
		/// Editor extension points for the viewers package (com.divinedragon.viewers): BeforeRun runs at the start of every
		/// fight (map loading), ViewerUIBuilt after the dev UI is rebuilt (debug overlay, map picker). Canvas may be null.
		/// CreateFramework and CreatePublicObject build what BootFrameworkAndData needs instead of the game's prefabs.
		/// </summary>
		public static Func<CombatViewer, IEnumerator> BeforeRun;
		public static Action CreateFramework;
		public static Action CreatePublicObject;
		public static event Action<CombatViewer, Canvas> ViewerUIBuilt;
#endif

		private IEnumerator RunOnce()
		{
			float startTime = Time.unscaledTime;
#if UNITY_EDITOR || !UNITY_SWITCH
			if (BeforeRun != null)
			{
				yield return BeforeRun(this);
			}
#endif
			EnsureGround();
			// Widgets of the previous run (sliders bound to destroyed characters, camera grid) are rebuilt for each run.
			if (SharedCanvas.Instance != null && SharedCanvas.Canvas != null)
			{
				SharedCanvas.Instance.ClearCanvas();
			}

			SetState(State.Loading, "Creating combat world");
			CombatWorld.CreateInstance();
			while (CombatWorld.Instance == null)
			{
				yield return null;
			}

			CombatRecord record = new CombatRecord();
			try
			{
				record.ImportFromViewer(this);
			}
			catch (Exception e)
			{
				if (ActiveAction != null)
				{
					// A queued clip or its fighter may have been removed since the click.
					Debug.LogWarning("[CombatViewer] Skipping " + ActiveAction.Action + ". " + e.Message);
					Teardown();
					Playback.Finish(false, e.Message);
					SetState(State.Finished, "Preview skipped");
					yield break;
				}
				SetState(State.Failed, "ImportFromViewer failed: " + e);
				yield break;
			}

			Record = record;
			ViewMode.SetMode(ViewMode.Mode.Combat);
			CombatWorld.Instance.Run(record);
			while (!CombatWorld.IsRunning)
			{
				yield return null;
			}

			CameraManager cameraManager = SingletonMonoBehaviour<CameraManager>.Instance;
			if (cameraManager == null)
			{
				cameraManager = FindObjectOfType<CameraManager>();
			}

			if (cameraManager != null)
			{
				// Same path as the game: a transition into the start camera. CameraControllerTransition has a viewer
				// branch (GetSourceInfo) that starts it from a fixed overview, (0, 19, -27) looking at the origin.
				cameraManager.BeginCamera(record, true);
				Debug.Log("[CombatViewer] Camera started");
			}
			else
			{
				Debug.LogWarning("[CombatViewer] No CameraManager in the combat cameras, the view will not follow the fight.");
			}

			ShowMasters();
			if (Settings.EternalCombat && ActiveAction == null)
			{
				// Stripped editor hook: appends a dice-rolled attack (CharacterConfig.MakePhaseD) every time a phase ends.
				FSMBuilder.RunEternalCombatAppendObserver();
			}

			BuildViewerUI(cameraManager);
			yield return RunExchanges(CombatWorld.Instance);

			if (QueuedActions == 0) yield return new WaitForSeconds(1f);
			Teardown();
			// Keep the original delay between demos, but never add a delay between queued clips.
			float elapsed = Time.unscaledTime - startTime;
			if (QueuedActions == 0 && elapsed < 3f)
				yield return new WaitForSecondsRealtime(3f - elapsed);
			yield return null;
		}

		// A normal attack leaves a usable pair on stage. Keep both FSMs, the camera
		// and controls alive. Let the next attacker take over on their turn.
		private IEnumerator RunExchanges(CombatWorld world)
		{
			var stage = new ViewerStage(this, world);
			ResumePlacement = null;
			while (true)
			{
				if (CurrentState != State.Playing) SetState(State.Playing, "Playing");
				var request = ActiveAction;
				bool timedOut = false;
				float remaining = 30f;
				bool bound = false;
				while (stage.Waiting(request))
				{
					// A work-in-progress clip can stop sending events mid-attack.
					// Count combat time so pausing or slowing playback remains safe.
					if (request != null)
					{
						// Camera setup and the opening actions run before Bind. Their
						// duration must not consume the selected clip's timeout.
						if (!bound && request.Playing)
						{
							bound = true;
							remaining = request.Clip ? request.Clip.length + 15f : 30f;
						}
						remaining -= Time.deltaTime * world.Timespace.FinalTimeScale;
						if (remaining <= 0f)
						{
							Debug.LogWarning("[CombatViewer] Preview timed out for " + request.Action);
							timedOut = true;
							break;
						}
					}
					yield return null;
				}

				if (request == null && PlayAll) PlayAllIdx++;
				bool reuse = !timedOut && stage.Ready && request?.RequiresScript != true;
				if (request != null)
				{
					bool played = (request.Playing || request.RequiresScript) && !timedOut;
					request.Restore();
					if (reuse && (!request.Continuous || Playback.FollowUp == null))
						stage.Settle(played && (request.Exchange || request.HoldStance));
					// Give an ending pose the same hold as the end of a loop.
					if (played && (Playback.WillLoop || (stage.Ended && NextAction != null)))
						yield return new WaitForSeconds(0.5f);
					Playback.Finish(played && request.RunIssue == null, timedOut ? request.Action + " timed out." : request.RunIssue);
				}

				// One looping sequence is one fight. Only signal completion when
				// the stage is about to close or there is nothing left to play.
				if (!reuse && (timedOut || !stage.Ended)) break;
				if (NextAction == null)
				{
					if (request?.Finisher == true && !Playback.Loop) stage.HoldEnding();
					SetState(State.Finished, "Finished");
				}
				while (NextAction == null)
				{
					if (!KeepStage || Settings.RepeatDemo || Settings.EternalCombat) yield break;
					yield return null;
				}
				if (!reuse || NextAction.RequiresScript || !stage.Matches(NextAction)) break;
				Playback.Begin(DefaultRange);
				try { stage.Begin(ActiveAction); }
				catch (Exception error)
				{
					Debug.LogWarning("[CombatViewer] Skipping " + ActiveAction.Action + ". " + error.Message);
					Playback.Finish(false, error.Message);
					break;
				}
			}
			ResumePlacement = stage.SavePositions(NextAction);
			SetState(State.Finished, "Finished");
		}

		/// <summary>
		/// In the game the two masters come out of their map units during the transition camera, so
		/// Character.ManualAwakeForCombat leaves them at fade 0 (IsAppearedFromBeginning is false when the GameStatus has a Unit).
		/// The viewer has no map, so they are faded in here.
		/// </summary>
		private static void ShowMasters()
		{
			CombatWorld world = CombatWorld.Instance;
			if (world == null || world.Characters == null)
			{
				return;
			}

			foreach (Character chr in world.Characters)
			{
				if (chr == null || !Side.IsMaster(chr.Side) || chr.DitherFade == null)
				{
					continue;
				}

				chr.DitherFade.SetFadeAlpha(1f);
				// The fader only un-hides the meshes (Puppet -> Combat_Character layer) when its alpha changes, so set it directly.
				chr.IsVisible = true;

				HideUndrawableRenderers(chr.gameObject);
			}
		}

		/// <summary>
		/// DecalOcclusion volumes have no material: the game's CustomRP consumes them in a custom pass and never
		/// draws them. Here they (and anything else whose shader is missing) would draw as magenta boxes.
		/// Shared with Chara.CharacterViewer.
		/// </summary>
		internal static void HideUndrawableRenderers(GameObject root)
		{
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
			{
				Material material = renderer.sharedMaterial;
				bool broken = material == null || material.shader == null || !material.shader.isSupported
					|| string.IsNullOrEmpty(material.shader.name) || material.shader.name == "Hidden/InternalErrorShader";
				if ((broken || renderer.name == "DecalOcclusion") && !(renderer is ParticleSystemRenderer))
				{
					renderer.enabled = false;
				}
			}
		}

		/// <summary>
		/// Rebuilds the dev UI the stripped editor viewer put on SharedCanvas: the per-character CharacterConfig sliders
		/// (CharacterConfig.InternalGUI, which nothing in the shipped build calls) and a grid of camera buttons.
		/// CombatTimespace adds the Time slider by itself in its Start.
		/// </summary>
		private void BuildViewerUI(CameraManager cameraManager)
		{
			Canvas canvas = SharedCanvas.Canvas;
#if UNITY_EDITOR || !UNITY_SWITCH
			ViewerUIBuilt?.Invoke(this, canvas);
#endif
			if (canvas == null)
			{
				return;
			}

			CombatWorld world = CombatWorld.Instance;
			if (world != null && world.Characters != null)
			{
				foreach (Character chr in world.Characters)
				{
					if (chr != null && Side.IsMaster(chr.Side) && chr.Config != null)
					{
						chr.Config.InternalGUI();
					}
				}
			}

			if (cameraManager == null)
			{
				return;
			}

			List<CameraPosition> positions = new List<CameraPosition> { CameraPosition.NoSpecific };
			foreach (CameraPosition pos in (CameraPosition[])Enum.GetValues(typeof(CameraPosition)))
			{
				if (pos != CameraPosition.NoSpecific)
				{
					positions.Add(pos);
				}
			}

			const int columns = 8;
			const float margin = 16f;
			const float height = 26f;
			int rows = (positions.Count + columns - 1) / columns;
			float width = (Screen.width - margin * 2f) / columns;
			float left = -Screen.width * 0.5f + margin;
			float bottom = -Screen.height * 0.5f + margin;
			for (int i = 0; i < positions.Count; i++)
			{
				CameraPosition pos = positions[i];
				int row = i / columns;
				int column = i % columns;
				string label = i == 0 ? "Auto (game)" : pos.ToString();
				UnityEngine.UI.Button button = HC.UI.UICreator.CreateButton(canvas.gameObject, "Camera_" + label, label);
				RectTransform rect = button.GetComponent<RectTransform>();
				rect.sizeDelta = new Vector2(width - 2f, height - 2f);
				rect.localPosition = new Vector3(left + width * (column + 0.5f), bottom + height * (rows - row - 0.5f), 0f);
				bool auto = i == 0;
				button.onClick.AddListener(() =>
				{
					if (auto)
					{
						// Back to the battle system's camera direction (situation converters pick every shot).
						Settings.CameraStyle = CameraSituationConverter.CameraLocateStyle.Normal;
						return;
					}

					// Manual: ConvertViewer keeps this camera for every ordinary situation.
					Settings.CameraStyle = (CameraSituationConverter.CameraLocateStyle)0;
					Settings.StartCamera = pos;
					if (pos != CameraPosition.Transition)
					{
						cameraManager.SwitchCamera(pos);
					}
				});
			}
		}

		private void Teardown()
		{
			CombatWorld world = CombatWorld.Instance;
			if (world != null)
			{
				Destroy(world.gameObject);
			}

			EffectCatalog catalog = FindObjectOfType<EffectCatalog>();
			if (catalog != null)
			{
				Destroy(catalog.gameObject);
			}

			CameraManager cameraManager = SingletonMonoBehaviour<CameraManager>.Instance;
			if (cameraManager != null)
			{
				Destroy(cameraManager.gameObject);
			}

			Record = null;
		}

		/// <summary>Same reflection pattern as App.Database.StaticFunc, restricted to ViewerDatabaseTypes.</summary>
		public static void LoadViewerDatabase()
		{
			List<Type> types = new List<Type>();
			HashSet<string> wanted = new HashSet<string>(ViewerDatabaseTypes);
			foreach (Type type in Database.GetTypes())
			{
				if (wanted.Contains(type.Name))
				{
					types.Add(type);
				}
			}

			foreach (Type type in types)
			{
				InvokeStatic(type, "Load");
			}

			foreach (Type type in types)
			{
				InvokeStatic(type, "Completed");
			}
		}

		private static void InvokeStatic(Type type, string name)
		{
			Type current = type;
			while (current != null)
			{
				System.Reflection.MethodInfo method = current.GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.InvokeMethod);
				if (method != null)
				{
					try
					{
						method.Invoke(null, null);
					}
					catch (Exception e)
					{
						Debug.LogWarning("[CombatViewer] " + type.Name + "." + name + " failed: " + (e.InnerException ?? e));
					}

					return;
				}

				current = current.BaseType;
			}
		}

		public CombatViewer()
		{
		}

		static CombatViewer()
		{
		}
	}
}
