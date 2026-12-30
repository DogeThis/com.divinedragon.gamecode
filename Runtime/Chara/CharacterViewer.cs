using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using App;
using Combat;
using RootMotion.FinalIK;
using UniRx;
using UnityEngine;
using Viewer;

namespace Chara
{
	public class CharacterViewer : MonoBehaviour
	{
		[HideInInspector]
		public CharacterViewerSettings EditorSetting;
		private CharacterViewerSettings m_RuntimeSettings;
		public static CharacterViewer Instance { get; private set; }

#if UNITY_EDITOR || !UNITY_SWITCH
		/// <summary>Editor hook (viewers package): the text shown for a preset name or one of its '/' categories. Null keeps the Japanese.</summary>
		public static Func<string, string> PresetLabel;
#endif
		public bool IsReloading { get; private set; }
		public int CharaViewWaitTime { get; set; }

		public int LeftWindowSize;
		public int RightWindowSize;
		public float PositionSlip;
		private bool HideEffect { get; set; }
		private bool TimeChanger { get; set; }
		private float WorldTime { get; set; }
		private float HeavinessFactor { get; set; }
		private float AgilityFactor { get; set; }

		private CharacterBuilder m_Builder;
		private Character[] m_Chara;
		private CameraManager m_CameraManager;
		private Transform m_LightSet;
		private IDisposable m_Coroutine;
		private CharacterProportion m_CharaProp;
		private LookAtIK m_LookAt;
		private ResourceHandle m_MapHandle;
		private CharacterViewerLookTarget m_LookTarget;
		private float[] m_CharacterPosition;
		private float m_CharacterRotate;
		private float AnimTime { get; set; }
		private string PlayingAnimName { get; set; }
		private Animator BodyAnimator { get; set; }
		private Animator RideAnimator { get; set; }
		private Animator FaceAnimator { get; set; }
		private bool IsStopping { get; set; }

		private int Selecting;
		private int AnimSelecting;
		private ViewerSetting[] m_Settings;
		private ViewerSetting[] m_AnimSetting;
		private CameraControllerUnitDetail m_UnitCam1;
		private CameraControllerUnitDetail m_UnitCam2;
		public Character Character
		{
			get
			{
				return m_Builder.GetComponent<Character>();
			}
		}

		public bool IsCheckModel
		{
			get
			{
				return EditorSetting.PresetName.Contains("体型調整");
			}
		}

		private void Start()
		{
#if UNITY_EDITOR || !UNITY_SWITCH
			// Viewer addition: in the game the Framework and the data tables are already up when this scene loads.
			StartCoroutine(BootThenInitialize());
#else
			StartCoroutine(Initialize());
#endif
			Instance = this;
		}

#if UNITY_EDITOR || !UNITY_SWITCH
		private IEnumerator BootThenInitialize()
		{
			yield return Combat.CombatViewer.BootFrameworkAndData();
			yield return Initialize();
		}
#endif

		private IEnumerator Initialize()
		{
			while (!App.ResourceManager.IsInitialized())
			{
				yield return null;
			}

			while (!App.Database.IsCompleted())
			{
				yield return null;
			}

#if UNITY_EDITOR || !UNITY_SWITCH
			// Viewer addition: BootFrameworkAndData already built a PublicObject holding only what the viewers use.
#else
			App.PublicObject.LoadAsync();
#endif
			while (App.ResourceManager.IsLoading())
			{
				yield return null;
			}

			App.AssetTable.Load();
			if (EditorSetting == null)
			{
				m_RuntimeSettings = ScriptableObject.CreateInstance<CharacterViewerSettings>();
				EditorSetting = m_RuntimeSettings;
				EditorSetting.Initialize();
			}

			EditorSetting.Validate();
			m_Builder = GetComponentInChildren<Combat.CharacterBuilder>();
			Viewer.ViewerSetting[] settings = new Viewer.ViewerSetting[2];
			settings[0] = CreateMainMenuElementList();
			List<Viewer.IMenuElement> menuItems = new List<Viewer.IMenuElement>();
			menuItems.Add(new Viewer.MenuFunction("アニメ", null, null));
			settings[1] = new Viewer.ViewerSetting((Viewer.IMenuElement.DisplayType)1, "Anim", menuItems);
			m_Settings = settings;
			Combat.FieldLoader fieldLoader = UnityEngine.Object.FindObjectOfType<Combat.FieldLoader>();
			if (fieldLoader != null)
			{
				foreach (UnityEngine.MonoBehaviour behaviour in fieldLoader.GetComponents<UnityEngine.MonoBehaviour>())
				{
					behaviour.enabled = false;
				}
			}

			if (Combat.SharedCanvas.Instance != null)
			{
				Combat.SharedCanvas.Instance.Show(true);
			}

			RotateChara(string.Empty, m_CharacterRotate);
			m_LightSet = UnityEngine.GameObject.Find("LightSet").transform;
			if (SingletonMonoBehaviour<CameraController>.IsBind())
			{
				SingletonMonoBehaviour<CameraController>.Unbind();
			}

			m_LightSet.Find("MainLight").gameObject.SetActive(true);
			m_LookTarget = GetComponentInChildren<CharacterViewerLookTarget>();
			m_Chara = new Combat.Character[14];
			ReloadCharacter();
			while (!m_Builder.IsDone)
			{
				yield return null;
			}

			UnityEngine.Object.Instantiate(App.PublicObject.GetAsset<UnityEngine.GameObject>("CharacterViewerCameras"));
			yield return null;
			SingletonMonoBehaviour<Combat.CameraManager>.Instance.BeginCamera(m_Chara, false);
			m_Coroutine = UniRx.Triggers.ObservableTriggerExtensions.UpdateAsObservable(this).Subscribe(_ => MyUpdate());
		}

		private ViewerSetting CreateMainMenuElementList()
		{
			List<string> sceneNames = FieldLoader.GetSceneNames();
			string[] maps = new string[sceneNames.Count + 1];
			maps[0] = "----";
			for (int i = 0; i < sceneNames.Count; i++)
			{
				maps[i + 1] = System.IO.Path.GetFileNameWithoutExtension(sceneNames[i]);
			}

			string[] dressNames = new string[CharacterViewerSettings.DressDict.Keys.Count];
			CharacterViewerSettings.DressDict.Keys.CopyTo(dressNames, 0);
			List<IMenuElement> menuItems = new List<IMenuElement>();
#if UNITY_EDITOR || !UNITY_SWITCH
			// Viewer addition: preset names drawn in English, as in the dumper's character picker.
			menuItems.Add(new MenuSelectBox("プリセット", AssetTable.PresetNames, LoadPreset).Translated(PresetLabel));
#else
			menuItems.Add(new MenuSelectBox("プリセット", AssetTable.PresetNames, LoadPreset));
#endif
			menuItems.Add(new MenuCheckBox("AOCタイプ", EditorSetting.AocType, i =>
			{
				EditorSetting.AocType = i;
				m_Settings[0] = CreateMainMenuElementList();
				ReloadCharacter();
			}, new string[3] { "コンバット", "デモ", "拠点" }));
			menuItems.Add(new MenuHeader("アクセサリ", false));
			menuItems.Add(new MenuSelectBox("武器", CharacterViewerSettings.WeaponList, SetWeapon));
			menuItems.Add(new MenuSelectBox("服装", dressNames, SetDress));
			int accessoryCount = 1;
			for (int i = 7; i >= 0; i--)
			{
				string accessoryName = EditorSetting.AccessoryNames[i];
				if (!string.IsNullOrEmpty(accessoryName) && accessoryName != "----")
				{
					accessoryCount = i + 2;
					break;
				}
			}

			accessoryCount = Math.Min(accessoryCount, 8);
			for (int i = 0; i < accessoryCount; i++)
			{
				menuItems.Add(new MenuSelectBox(string.Format("Accessory{0}", i + 1), CharacterViewerSettings.AccessoryList, SetAccessory(i)));
			}

			if (EditorSetting.AocType == 0)
			{
				List<IMenuElement> animItems = new List<IMenuElement>();
				animItems.Add(new MenuHeader("アニメセット", false));
				animItems.Add(new MenuSelectBox("AnimSet1", CharacterViewerSettings.AnimsetList, SetBodyAnim(0)));
				animItems.Add(new MenuSelectBox("AnimSet2", CharacterViewerSettings.AnimsetList, SetBodyAnim(1)));
				animItems.Add(new MenuSelectBox("AnimSet3", CharacterViewerSettings.AnimsetList, SetBodyAnim(2)));
				animItems.Add(new MenuSelectBox("AnimSet4", CharacterViewerSettings.AnimsetList, SetBodyAnim(3)));
				menuItems.AddRange(animItems);
			}

			List<IMenuElement> otherItems = new List<IMenuElement>();
			otherItems.Add(new MenuHeader("Colors", false));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[0], UpdateColor));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[1], UpdateColor));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[2], UpdateColor));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[3], UpdateColor));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[4], UpdateColor));
			otherItems.Add(new MenuColorPicker(CharacterViewerSettings.ColorNameList[5], UpdateColor));
			otherItems.Add(new MenuHeader("体型", false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[0], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[1], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[2], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[3], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[4], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[5], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[6], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[7], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[8], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[9], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[10], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[11], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[12], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuSlider(CharacterViewerSettings.ScaleNameList[13], 0.01f, 0.5f, 2f, UpdateScale, false));
			otherItems.Add(new MenuHeader("Other", false));
			otherItems.Add(new MenuCheckBox("エフェクト", HideEffect ? 0 : 1, i =>
			{
				HideEffect = i == 0;
				ReloadCharacter();
			}));
			otherItems.Add(new MenuCheckBox("必殺等でｽﾛｰ", TimeChanger ? 1 : 0, i =>
			{
				TimeChanger = i == 1;
			}));
			otherItems.Add(new MenuSelectBox("ｶﾒﾗのﾀｲﾌﾟ", CharacterViewerSettings.CameraTypeList, ChangeCameraType));
			otherItems.Add(new MenuSelectBox("マップ", maps, ChangeMap));
			otherItems.Add(new MenuAxisFloat("座標", MovePosition, new float[2], 0.1f));
			otherItems.Add(new MenuSlider("向き", 1f, 0f, 360f, RotateChara, true));
			otherItems.Add(new MenuSelectBox("目線", CharacterViewerSettings.LookTargetList, SetLookAt));
			otherItems.Add(new MenuButton("各キャラ表示", "実行中", StartCharaView));
			menuItems.AddRange(otherItems);
			return new ViewerSetting((IMenuElement.DisplayType)2, "Model", menuItems);
		}

		private void OnDestroy()
		{
			// Only the settings created for this viewer belong to it.
			if (m_RuntimeSettings != null)
			{
				Destroy(m_RuntimeSettings);
			}

			if (m_Coroutine != null)
			{
				m_Coroutine.Dispose();
			}

			if (CameraController.IsBind())
			{
				CameraController.Unbind();
			}
		}

		private void MyUpdate()
		{
			if (EditorSetting.NeedRefresh)
			{
				Refresh();
				EditorSetting.NeedRefresh = false;
				return;
			}

			GameTime.SetTimeScale(GameTime.Ch.Combat, EditorSetting.AnimSpeed * WorldTime * HeavinessFactor * AgilityFactor);
			if (!IsStopping)
			{
				AnimTime += Time.deltaTime;
			}

			if (BodyAnimator != null && !BodyAnimator.IsDestroyed())
			{
				BodyAnimator.PlayInFixedTime(PlayingAnimName, 0, AnimTime);
				AnimatorStateInfo? stateInfo = BodyAnimator?.GetCurrentAnimatorStateInfo(0);
				float length = stateInfo.Value.fixedLength();
				if (!stateInfo.Value.loop && length + 2f <= AnimTime)
				{
					AnimTime = 0f;
				}
			}

			if (RideAnimator != null && !RideAnimator.IsDestroyed())
			{
				RideAnimator.PlayInFixedTime(PlayingAnimName, 0, AnimTime);
			}

			if (SingletonMonoBehaviour<CameraController>.IsBind())
			{
				if (Pad.IsTrigger(Pad.StickL | Pad.StickR))
				{
					SingletonMonoBehaviour<CameraController>.Unbind();
				}

				return;
			}

			m_Settings[Selecting].Tick();
			if (Pad.IsTrigger(Pad.A))
			{
				m_Settings[Selecting].PushA();
			}

			if (Pad.IsTrigger(Pad.B))
			{
				m_Settings[Selecting].PushB();
			}

			if (Pad.IsButton(Pad.Down) && (m_Settings[Selecting].GetActiveMenuType() == typeof(MenuAxisFloat) || Pad.IsRepeat(Pad.Down)))
			{
				m_Settings[Selecting].Down();
			}

			if (Pad.IsButton(Pad.Up) && (m_Settings[Selecting].GetActiveMenuType() == typeof(MenuAxisFloat) || Pad.IsRepeat(Pad.Up)))
			{
				m_Settings[Selecting].Up();
			}

			if (Pad.IsButton(Pad.Right) && !m_Settings[Selecting].Right() && Pad.IsTrigger(Pad.Right))
			{
				if (Selecting == 0)
				{
					Selecting = 1;
				}
				else
				{
					AnimSelecting++;
					AnimSelecting %= m_AnimSetting.Length;
					m_Settings[1] = m_AnimSetting[AnimSelecting];
				}
			}

			if (Pad.IsButton(Pad.Left) && !m_Settings[Selecting].Left() && Pad.IsTrigger(Pad.Left))
			{
				Selecting = Selecting + m_Settings.Length - 1;
				Selecting %= m_Settings.Length;
			}

			if (Pad.IsTrigger(Pad.Plus))
			{
				SharedCanvas.Instance.Show(!SharedCanvas.IsShown);
			}

			if (Pad.IsButton(Pad.L))
			{
				EditorSetting.LightDegree += 5;
				if (EditorSetting.LightDegree > 359)
				{
					EditorSetting.LightDegree -= 360;
				}
			}

			if (Pad.IsButton(Pad.R))
			{
				EditorSetting.LightDegree -= 5;
				if (EditorSetting.LightDegree < 0)
				{
					EditorSetting.LightDegree += 360;
				}
			}

			m_LightSet.rotation = Quaternion.Euler(0f, EditorSetting.LightDegree, 0f);
			if (Pad.IsRepeat(Pad.L) && Pad.IsRepeat(Pad.R))
			{
				m_LightSet.rotation = Quaternion.identity;
			}

			if (Pad.IsTrigger(Pad.X))
			{
				SingletonMonoBehaviour<CameraController>.Bind();
			}

			if (Pad.IsTrigger(Pad.Y))
			{
				if (!IsStopping)
				{
					IsStopping = true;
				}
				else
				{
					AnimTime += 0.016666668f;
				}
			}

			if (Pad.IsRepeat(Pad.ZL))
			{
				IsStopping = false;
				EditorSetting.AnimSpeed -= 0.02f;
				if (EditorSetting.AnimSpeed < 0f)
				{
					EditorSetting.AnimSpeed = 0f;
				}
			}

			if (Pad.IsRepeat(Pad.ZR))
			{
				IsStopping = false;
				EditorSetting.AnimSpeed += 0.02f;
				if (EditorSetting.AnimSpeed > 3f)
				{
					EditorSetting.AnimSpeed = 3f;
				}
			}

			if (Pad.IsRepeat(Pad.ZL) && Pad.IsRepeat(Pad.ZR))
			{
				IsStopping = false;
				EditorSetting.AnimSpeed = 1f;
			}
		}

		private void OnGUI()
		{
			if (m_Builder == null || m_Builder.Appearance.IsLoading())
			{
				return;
			}

			if (m_UnitCam1 == null)
			{
				m_UnitCam1 = GameObject.Find("VCam_UnitDetail")?.GetComponent<CameraControllerUnitDetail>();
				m_UnitCam2 = GameObject.Find("VCam_UnitDetailRide")?.GetComponent<CameraControllerUnitDetail>();
			}
			else
			{
				float ratio = SharedCanvas.IsShown ? (float)(LeftWindowSize - RightWindowSize) / (float)Screen.height : 0f;
				m_UnitCam1.CameraPos[0].SideSlipSize = m_UnitCam2.CameraPos[0].SideSlipSize = ratio * 1.27f + PositionSlip;
				m_UnitCam1.CameraPos[1].SideSlipSize = m_UnitCam2.CameraPos[1].SideSlipSize = ratio * 0.73f + PositionSlip;
				m_UnitCam1.CameraPos[2].SideSlipSize = m_UnitCam2.CameraPos[2].SideSlipSize = ratio * 0.45f + PositionSlip;
			}

			if (!SharedCanvas.IsShown)
			{
				return;
			}

			m_Settings[0].Draw(0, Selecting == 0, LeftWindowSize);
			m_Settings[1].Draw(1, Selecting == 1, RightWindowSize);
			int left = LeftWindowSize;
			int width = Screen.width - left - RightWindowSize;
			if (width < 50)
			{
				return;
			}

			using (new GUILayout.AreaScope(new Rect(left + 30, 20f, width - 60, 130f)))
			{
				if (EditorSetting?.Comment != null)
				{
					GUIStyle titleStyle = new GUIStyle(GUI.skin.textField);
					titleStyle.fontSize = 10;
					GUILayout.Label("プリセットコメント", titleStyle);
					string comment = EditorSetting.Comment;
					GUIStyle commentStyle = new GUIStyle(GUI.skin.textField);
					commentStyle.fontSize = 24;
					GUILayout.Label(comment, commentStyle);
				}
			}

			using (new GUILayout.AreaScope(new Rect(left + 30, Screen.height - 150, width - 60, 130f)))
			{
				GUIStyle helpStyle = new GUIStyle(GUI.skin.textField);
				helpStyle.fontSize = 14;
				GUILayout.Label(string.Format("L/R: 光源回転 ({0:0.0}°)", m_LightSet.rotation.eulerAngles.y), helpStyle);
				GUILayout.Label(string.Format("ZL/ZR: アニメーション速度 ({0:0.00}倍)", EditorSetting.AnimSpeed), helpStyle);
				GUILayout.Label("X: フリーカメラ開始 (X押下中は低速、ｽﾃｨｯｸ押込で解除)", helpStyle);
				GUILayout.Label("Y: 一時停止、コマ送り (ZL/ZRで再生)", helpStyle);
				GUILayout.Label("+: UI非表示/表示", helpStyle);
			}

			if (m_MapHandle == null || !m_MapHandle.IsLoading())
			{
				return;
			}

			using (new GUILayout.AreaScope(new Rect(left + 60, Screen.height / 2, width - 120, 34f)))
			{
				GUIStyle loadingStyle = new GUIStyle(GUI.skin.textField);
				loadingStyle.fontSize = 30;
				GUILayout.Label(string.Format("マップをロード中...", m_LightSet.rotation.eulerAngles.y), loadingStyle);
			}
		}

		private void Refresh()
		{
			m_Settings[0].Apply("プリセット", EditorSetting.PresetName);
			UpdateAOC();
			UpdateWeaponAndAccessory();
			UpdateColor();
			UpdateScale();
			if (EditorSetting.HeavyEdit)
			{
				ReloadCharacter();
				EditorSetting.HeavyEdit = false;
			}
		}

		private void UpdateAOC()
		{
			for (int i = 0; i < EditorSetting.Animset.Length; i++)
			{
				string value;
				if (string.IsNullOrEmpty(EditorSetting.Animset[i]))
				{
					value = CharacterViewerSettings.AnimsetList[0];
				}
				else
				{
					value = EditorSetting.Animset[i];
				}

				m_Settings[0].Apply(string.Format("AnimSet{0}", i + 1), value);
			}
		}

		private void UpdateWeaponAndAccessory()
		{
			string weaponName = EditorSetting.WeaponName;
			bool flag = string.IsNullOrEmpty(weaponName);
			if (m_Settings.Length != 0)
			{
				m_Settings[0].Apply("武器", flag ? "----" : weaponName);
				for (int i = 0; i < EditorSetting.AccessoryNames.Length; i++)
				{
					string text = EditorSetting.AccessoryNames[i];
					bool flag2 = string.IsNullOrEmpty(text);
					m_Settings[0].Apply(string.Format("Accessory{0}", i + 1), flag2 ? "----" : text);
				}
			}
		}

		private void UpdateColor()
		{
			// The decomp read ColorPresetKeys (every colour preset) here; the binary loops over ColorNameList, the menu's six
			// colour pickers (Chara.CharacterViewer$$UpdateColor).
			for (int i = 0; i < CharacterViewerSettings.ColorNameList.Length; i++)
			{
				string name = CharacterViewerSettings.ColorNameList[i];
				string value = EditorSetting.Colors[i].ToString();
				m_Settings[0].Apply(name, value);
			}

			if (EditorSetting.Colors.Length != 0)
			{
				m_Builder.Appearance.SkinColor = EditorSetting.Colors[0];
				if (1 < EditorSetting.Colors.Length)
				{
					m_Builder.Appearance.HairColor = EditorSetting.Colors[1];
					if (2 < EditorSetting.Colors.Length)
					{
						m_Builder.Appearance.MaskColor100 = EditorSetting.Colors[2];
						if (3 < EditorSetting.Colors.Length)
						{
							m_Builder.Appearance.MaskColor075 = EditorSetting.Colors[3];
							if (4 < EditorSetting.Colors.Length)
							{
								m_Builder.Appearance.MaskColor050 = EditorSetting.Colors[4];
								if (5 < EditorSetting.Colors.Length)
								{
									m_Builder.Appearance.MaskColor025 = EditorSetting.Colors[5];
									m_Builder.Appearance.ModifyColors(m_Builder.gameObject);
								}
							}
						}
					}
				}
			}
		}

		private void UpdateScale()
		{
			for (int i = 0; i < CharacterViewerSettings.ScaleNameList.Length; i++)
			{
				m_Settings[0].Apply(CharacterViewerSettings.ScaleNameList[i], EditorSetting.Scales[i].ToString());
			}

			if (m_CharaProp == null)
			{
				return;
			}

			m_CharaProp.ProportionParameters.ScaleAll = EditorSetting.Scales[0];
			m_CharaProp.ProportionParameters.ScaleHead = EditorSetting.Scales[1];
			m_CharaProp.ProportionParameters.ScaleNeck = EditorSetting.Scales[2];
			m_CharaProp.ProportionParameters.ScaleTorso = EditorSetting.Scales[3];
			m_CharaProp.ProportionParameters.ScaleShoulders = EditorSetting.Scales[4];
			m_CharaProp.ProportionParameters.ScaleArms = EditorSetting.Scales[5];
			m_CharaProp.ProportionParameters.ScaleHands = EditorSetting.Scales[6];
			m_CharaProp.ProportionParameters.ScaleLegs = EditorSetting.Scales[7];
			m_CharaProp.ProportionParameters.ScaleFeet = EditorSetting.Scales[8];
			m_CharaProp.ProportionParameters.VolumeArms = EditorSetting.Scales[9];
			m_CharaProp.ProportionParameters.VolumeLegs = EditorSetting.Scales[10];
			m_CharaProp.ProportionParameters.VolumeBust = EditorSetting.Scales[11];
			m_CharaProp.ProportionParameters.VolumeTorso = EditorSetting.Scales[12];
			m_CharaProp.ProportionParameters.VolumeAbdomen = EditorSetting.Scales[13];
			m_CharaProp.ProportionParameters.Flush();
		}

		private void LoadPreset(string presetName)
		{
			EditorSetting.PresetName = presetName;
			EditorSetting.LoadPreset();
			ReloadCharacter();
		}

		private void ReloadCharacter()
		{
			IsReloading = true;
			m_Builder.UnloadD(m_Builder.transform);
			m_Builder.GetComponent<CharacterSound>()?.DestroyComponent();
			m_Builder.gameObject.AddComponent<CharacterSound>();
			AssetTable.Result result = AssetTable.Result.GetFromPreset(EditorSetting.PresetName);
			if (!string.IsNullOrEmpty(EditorSetting.DressName) && EditorSetting.DressName != "----")
			{
				typeof(AssetTable.Result).GetProperty("DressModel").SetValue(result, CharacterViewerSettings.DressDict[EditorSetting.DressName], null);
			}

			if (!string.IsNullOrEmpty(EditorSetting.WeaponName) && EditorSetting.WeaponName != "----")
			{
				string[] weaponParts = EditorSetting.WeaponName.Split('/');
				AssetTable.Result weaponResult = AssetTable.Result.GetFromItem(AssetTable.Modes.Combat, new UnitItem(weaponParts[weaponParts.Length - 1]));
				System.Reflection.PropertyInfo rightHand = typeof(AssetTable.Result).GetProperty("RightHand");
				System.Reflection.PropertyInfo leftHand = typeof(AssetTable.Result).GetProperty("LeftHand");
				rightHand.SetValue(result, weaponResult.RightHand, null);
				leftHand.SetValue(result, weaponResult.LeftHand, null);
			}

			result.Accessories.Clear();
			foreach (string accessoryName in EditorSetting.AccessoryNames)
			{
				if (!string.IsNullOrEmpty(accessoryName) && !(accessoryName == "----"))
				{
					AssetTable.Accessory accessory = new AssetTable.Accessory();
					System.Reflection.PropertyInfo model = typeof(AssetTable.Accessory).GetProperty("Model");
					System.Reflection.PropertyInfo locator = typeof(AssetTable.Accessory).GetProperty("Locator");
					string[] parts = accessoryName.Split('/');
					model.SetValue(accessory, parts[parts.Length - 1], null);
					locator.SetValue(accessory, parts[0], null);
					result.Accessories.Add(accessory);
				}
			}

			if (EditorSetting.AocType == 0)
			{
				result.BodyAnims.Clear();
				result.BodyAnims.Add(string.Empty);
				for (int i = 0; i < EditorSetting.Animset.Length; i++)
				{
					if (!string.IsNullOrEmpty(EditorSetting.Animset[i]))
					{
						if (i != 0)
						{
							result.BodyAnims[0] += ",";
						}

						string[] animParts = EditorSetting.Animset[i].Split('/');
						result.BodyAnims[0] += animParts[animParts.Length - 1];
					}
				}
			}
			else
			{
				string[] presetParts = EditorSetting.PresetName.Split('/');
				string presetName = presetParts[presetParts.Length - 1];
				foreach (AssetTable table in StructData<AssetTable>.GetList())
				{
					string anim;
					if (EditorSetting.AocType == 2)
					{
						anim = table.HubAnim;
					}
					else
					{
						if (EditorSetting.AocType != 1)
						{
							continue;
						}

						anim = table.DemoAnim;
					}

					if (anim == null || table.Comment != presetName)
					{
						continue;
					}

					System.Reflection.PropertyInfo bodyAnim = typeof(AssetTable.Result).GetProperty("BodyAnim");
					System.Reflection.PropertyInfo rideModel = typeof(AssetTable.Result).GetProperty("RideModel");
					System.Reflection.PropertyInfo leftHand = typeof(AssetTable.Result).GetProperty("LeftHand");
					System.Reflection.PropertyInfo rightHand = typeof(AssetTable.Result).GetProperty("RightHand");
					bodyAnim.SetValue(result, anim);
					rideModel.SetValue(result, null);
					leftHand.SetValue(result, null);
					rightHand.SetValue(result, null);
					break;
				}
			}

			m_Builder.SetViaTableResult(result);
			m_Builder.Build(null, false);
			m_Chara[0] = m_Builder.GetComponent<Character>();
			m_Chara[0].CallOnSetupDone(AfterReload);
		}

		private void AfterReload()
		{
#if UNITY_EDITOR || !UNITY_SWITCH
			// Viewer addition: hide the DecalOcclusion volumes the game's render pipeline never draws.
			Combat.CombatViewer.HideUndrawableRenderers(m_Builder.gameObject);
#endif
			Combat.CharacterJoint joint = GetComponentInChildren<Combat.CharacterJoint>();
			if (joint.c_ride_loc)
			{
				BodyAnimator = joint.c_ride_loc.GetChild(0).GetComponentInChildren<Animator>();
				RideAnimator = joint.GetComponent<Animator>();
			}
			else
			{
				BodyAnimator = joint.GetComponent<Animator>();
				RideAnimator = null;
			}

			if (joint.c_head_loc != null)
			{
				FaceAnimator = joint.c_head_loc.GetComponentInChildren<Animator>();
			}
			else
			{
				FaceAnimator = null;
			}

			List<string> bodyAnimNames;
			if (EditorSetting.PresetName.Contains("体型調整") || EditorSetting.AocType != 0)
			{
				bodyAnimNames = GetAnimNameList(m_Builder?.gameObject);
			}
			else
			{
				bodyAnimNames = PreloadAnimsEx.GetAllPreloadNames();
			}

			List<string> faceAnimNames = GetAnimNameList(FaceAnimator?.gameObject);
			List<IMenuElement> bodyItems = new List<IMenuElement>();
			bodyItems.Add(new MenuFunction("Idle", PlayAnimation));
			foreach (string animName in bodyAnimNames)
			{
				bodyItems.Add(new MenuFunction(animName, PlayAnimation));
			}

			List<IMenuElement> faceItems = new List<IMenuElement>();
			List<IMenuElement> lipItems = new List<IMenuElement>();
			lipItems.Add(new MenuFunction("LipIdle", PlayFacial));
			foreach (string animName in faceAnimNames)
			{
				if (animName.StartsWith("Lip"))
				{
					lipItems.Add(new MenuFunction(animName, PlayFacial));
				}
				else
				{
					faceItems.Add(new MenuFunction(animName, PlayFacial));
				}
			}

			faceItems.AddRange(lipItems);
			List<IMenuElement> colorItems = new List<IMenuElement>();
			foreach (string colorKey in CharacterViewerSettings.ColorPresetKeys)
			{
				colorItems.Add(new MenuFunction(colorKey, ApplyPresetColor));
			}

			if (faceItems.Count < 2)
			{
				faceItems.Add(new MenuFunction("読み込みに失敗しました", null));
			}

			if (colorItems.Count == 0)
			{
				colorItems.Add(new MenuFunction("読み込みに失敗しました", null));
			}

			m_AnimSetting = new ViewerSetting[3]
			{
				new ViewerSetting(IMenuElement.DisplayType.Selecter, "Bodyアニメ", bodyItems),
				new ViewerSetting(IMenuElement.DisplayType.Selecter, "Faceアニメ", faceItems),
				new ViewerSetting(IMenuElement.DisplayType.Selecter, "パーソナルカラー", colorItems)
			};
			m_Settings[1] = m_AnimSetting[AnimSelecting];
			m_CharaProp = GetComponentInChildren<CharacterProportion>();
			m_Builder.GetComponent<Character>().Signal.Subjectカメラ.Subscribe(chr =>
			{
				if (SingletonMonoBehaviour<CameraManager>.Instance.GetComponent<CameraSwitch>().IsInterrupting)
				{
					return;
				}

				if (m_Settings[0].GetValue("ｶﾒﾗのﾀｲﾌﾟ") != CharacterViewerSettings.CameraTypeList[2])
				{
					return;
				}

				SingletonMonoBehaviour<CameraManager>.Instance.UpdateSituation(chr.PlayingEvent, chr.Side);
			});
			m_Builder.GetComponent<Character>().Signal.Subjectカメラ戻す.Subscribe(chr =>
			{
				SingletonMonoBehaviour<CameraManager>.Instance.UpdateSituation(CameraSituation.SignalStop, false);
			});
			m_Builder.GetComponent<Character>().Signal.Subjectワールド時間.Subscribe(chr =>
			{
				if (TimeChanger)
				{
					WorldTime = chr.PlayingEvent.floatParameter;
				}
			});
			m_Builder.GetComponent<Character>().Signal.Subject重い動作始.Subscribe(chr =>
			{
				if (TimeChanger)
				{
					HeavinessFactor = chr.Config?.HeavinessFactor ?? 1f;
				}
			});
			m_Builder.GetComponent<Character>().Signal.Subject重い動作終.Subscribe(chr =>
			{
				HeavinessFactor = 1f;
			});
			m_Builder.GetComponent<Character>().Signal.Subject素早い動作始.Subscribe(chr =>
			{
				if (TimeChanger)
				{
					AgilityFactor = chr.Config?.AgilityFactor ?? 1f;
				}
			});
			m_Builder.GetComponent<Character>().Signal.Subject素早い動作終.Subscribe(chr =>
			{
				AgilityFactor = 1f;
			});
			if (!HideEffect)
			{
				typeof(Character).GetProperty("Effect").SetValue(m_Builder.GetComponent<Character>(), new CharacterEffect(m_Builder.GetComponent<Character>()));
			}

			if (joint.c_head_loc != null)
			{
				m_LookAt = joint.c_head_loc?.GetComponentInChildren<LookAtIK>();
				SetLookAt(m_Settings[0].GetValue("目線"));
			}
			else
			{
				m_LookAt = null;
			}

			Refresh();
			IsReloading = false;
		}

		private List<string> GetAllBodyAnimNames()
		{
			return PreloadAnimsEx.GetAllPreloadNames();
		}

		private List<string> GetAnimNameList(GameObject go)
		{
			if (go == null)
			{
				List<string> list = new List<string>();
				list.Add("Not Loaded");
				return list;
			}

			Combat.AniBodyRide aniBodyRide = new Combat.AniBodyRide(go);
			bool loaded = aniBodyRide != null && aniBodyRide.clipNames != null;
			List<string> animNames = new List<string>();
			if (loaded)
			{
				string[] clipNames = aniBodyRide.clipNames;
				for (int i = 0; i < clipNames.Length; i++)
				{
					string[] array = clipNames[i].Split(new char[] { '_' });
					string item = array[array.Length - 1];
					if (!animNames.Contains(item))
					{
						animNames.Add(item);
					}
				}

				animNames.Sort();
				return animNames;
			}

			animNames.Add("Not Loaded");
			return animNames;
		}

		private Action<string> SetBodyAnim(int bodyNum)
		{
			return animName =>
			{
				if (animName == "____")
				{
					animName = string.Empty;
				}

				EditorSetting.Animset[bodyNum] = animName;
				ReloadCharacter();
			};
		}

		private void SetBodyAnimImpl(int bodyNum, string animName)
		{
			if (animName == "____")
			{
				animName = string.Empty;
			}

			EditorSetting.Animset[bodyNum] = animName;
			ReloadCharacter();
		}

		private void SetWeapon(string weaponName)
		{
			if (weaponName == "----")
			{
				weaponName = string.Empty;
			}

			EditorSetting.WeaponName = weaponName;
			string[] parts = weaponName.Split('/');
			string iid = parts[parts.Length - 1];
			AssetTable.Result result = AssetTable.Result.GetFromItem((AssetTable.Modes)2, new UnitItem(iid));
			System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
			for (int i = 0; i < 8; i++)
			{
				string name = EditorSetting.AccessoryNames[i];
				if (!string.IsNullOrEmpty(name) && !(name == "----") && !name.Contains("uWep"))
				{
					names.Add(name);
				}
			}

			while (result.Accessories.Count + names.Count > 8)
			{
				names.RemoveAt(names.Count - 1);
			}

			for (int j = 0; j < result.Accessories.Count; j++)
			{
				names.Add(CharacterViewerSettings.GetIndexAccessoryName(result.Accessories[j]));
			}

			for (int index = 0; index < 8; index++)
			{
				SetAccessoryImpl(index, names.Count > index ? names[index] : string.Empty, false);
			}

			UpdateWeaponAndAccessory();
			ReloadCharacter();
		}

		private void SetDress(string dressName)
		{
			EditorSetting.DressName = dressName;
			ReloadCharacter();
		}

		private Action<string> SetAccessory(int accseId)
		{
			return accessoryName => SetAccessoryImpl(accseId, accessoryName, true);
		}

		private void SetAccessoryImpl(int accseId, string accessoryName, bool reload)
		{
			if (accessoryName == "----")
			{
				accessoryName = string.Empty;
			}

			EditorSetting.AccessoryNames[accseId] = accessoryName;
			m_Settings[0] = CreateMainMenuElementList();
			if (reload)
			{
				ReloadCharacter();
			}
		}

		private void UpdateColor(string targetName, Color color)
		{
			// ColorNameList as in the binary, the decomp read ColorPresetKeys (see UpdateColor above).
			for (int i = 0; i < CharacterViewerSettings.ColorNameList.Length; i++)
			{
				if (targetName == CharacterViewerSettings.ColorNameList[i])
				{
					EditorSetting.Colors[i] = color;
					break;
				}
			}

			UpdateColor();
		}

		private void UpdateScale(string name, float value)
		{
			for (int i = 0; i < EditorSetting.Scales.Length; i++)
			{
				if (name == CharacterViewerSettings.ScaleNameList[i])
				{
					EditorSetting.Scales[i] = value;
				}
			}

			UpdateScale();
		}

		private void ApplyPresetColor(string presetName)
		{
			if (!CharacterViewerSettings.ColorPresets.ContainsKey(presetName))
			{
				return;
			}

			EditorSetting.Colors[2] = CharacterViewerSettings.ColorPresets[presetName][0];
			EditorSetting.Colors[3] = CharacterViewerSettings.ColorPresets[presetName][1];
			EditorSetting.Colors[4] = CharacterViewerSettings.ColorPresets[presetName][2];
			EditorSetting.Colors[5] = CharacterViewerSettings.ColorPresets[presetName][3];
			UpdateColor();
		}

		// The decomp only had a "throw null" placeholder; body from the binary (Chara.CharacterViewer$$ChangeCameraType,
		// camera table from its InitializeArray blob F9F33341...: UnitDetail, UnitDetailRide, FullFigurePlayer, FreeCamera).
		private void ChangeCameraType(string typeName)
		{
			CameraPosition[] positions = new CameraPosition[4]
			{
				CameraPosition.UnitDetail,
				CameraPosition.UnitDetailRide,
				CameraPosition.FullFigurePlayer,
				CameraPosition.FreeCamera
			};
			for (int i = 0; i < positions.Length; i++)
			{
				if (typeName == CharacterViewerSettings.CameraTypeList[i])
				{
					EditorSetting.CameraType = i;
					SingletonMonoBehaviour<CameraManager>.Instance.SwitchCamera(positions[i]);
				}
			}

			if (m_Settings.Length == 0)
			{
				return;
			}

			// First item named ｶﾒﾗのﾀｲﾌﾟ gets the new value (what Apply does).
			m_Settings[0].Apply("ｶﾒﾗのﾀｲﾌﾟ", typeName);
		}

		private void ChangeMap(string mapName)
		{
			if (m_MapHandle != null)
			{
				m_MapHandle.UnloadSceneAsync();
			}

			if (mapName == "----")
			{
				MovePosition(new float[2]);
				return;
			}

			UnityEngine.Camera camera = UnityEngine.Camera.main;
			m_MapHandle = new App.ResourceHandle();
			m_MapHandle.LoadSceneAsync(mapName, UnityEngine.SceneManagement.LoadSceneMode.Additive);
			UniRx.Observable.FromMicroCoroutine(Combat.FieldLoader.LoadMapImpl).Subscribe(unit =>
			{
				UnityEngine.Camera.main.enabled = false;
				camera.enabled = true;
				MovePosition(m_CharacterPosition);
			});
		}

		private float[] MovePosition(string name, float[] newAxis)
		{
			return MovePosition(m_CharacterPosition);
		}

		private float[] MovePosition(float[] newAxis)
		{
			m_CharacterPosition = newAxis;
			m_Builder.transform.position = FXZEx.ToXHZ(new Vector3(m_CharacterPosition[0], 0f, m_CharacterPosition[1]));
			Combat.CameraManager cameraManager = App.SingletonMonoBehaviour<Combat.CameraManager>.Instance;
			if ((object)cameraManager != null)
			{
				cameraManager.Stabilize();
			}

			return newAxis;
		}

		private void RotateChara(string name, float value)
		{
			m_CharacterRotate = value;
			m_Builder.transform.rotation = UnityEngine.Quaternion.Euler(0f, m_CharacterRotate - 180f, 0f);
			m_Settings[0].Apply("向き", m_CharacterRotate.ToString());
		}

		private void SetLookAt(string target)
		{
			if (m_LookAt)
			{
				if (m_LookTarget)
				{
					m_LookAt.enabled = true;
					m_LookAt.solver.target = m_LookTarget.transform;
					if (target == Chara.CharacterViewerSettings.LookTargetList[0])
					{
						m_LookTarget.TargetVector = UnityEngine.Vector3.zero;
						return;
					}

					if (target == Chara.CharacterViewerSettings.LookTargetList[1])
					{
						m_LookAt.enabled = false;
						return;
					}

					if (target == Chara.CharacterViewerSettings.LookTargetList[2])
					{
						m_LookTarget.TargetVector = new UnityEngine.Vector3(1f, 0f, 0f);
						return;
					}

					if (target == Chara.CharacterViewerSettings.LookTargetList[3])
					{
						m_LookTarget.TargetVector = new UnityEngine.Vector3(-1f, 0f, 0f);
						return;
					}

					if (target == Chara.CharacterViewerSettings.LookTargetList[4])
					{
						m_LookTarget.TargetVector = new UnityEngine.Vector3(0f, 0.5f, 0f);
						return;
					}

					if (target == Chara.CharacterViewerSettings.LookTargetList[5])
					{
						m_LookTarget.TargetVector = new UnityEngine.Vector3(0f, -0.5f, 0f);
					}
				}
			}
		}

		private Action<string> UpdateAsset(AssetType type)
		{
			return delegate (string s)
			{
			};
		}

		private void PlayAnimation(string animName)
		{
			if (EditorSetting.PresetName.Contains("体型調整") && EditorSetting.AocType == 0)
			{
				Dictionary<string, string> dictionary = new Dictionary<string, string>();
				dictionary.Add("Idle", "Idle");
				dictionary.Add("APose", "Attack1");
				dictionary.Add("BindPose", "Attack2");
				dictionary.Add("Idle1", "Attack3");
				dictionary.Add("Idle2", "Attack4");
				dictionary.Add("RunLoop", "Attack5");
				dictionary.Add("RunLoopHub", "AttackC");
				dictionary.Add("DashLoopHub", "AttackT");
				dictionary.Add("WeightCheck", "DamageHigh");
				animName = dictionary[animName];
			}

			PlayingAnimName = animName;
			AnimTime = 0f;
		}

		private void PlayFacial(string animName)
		{
			EventCharacterMouthController ctrl = null;
			if (animName.StartsWith("Lip"))
			{
				ctrl = FaceAnimator.GetComponent<EventCharacterMouthController>();
				if (ctrl != null)
				{
					SetLip("a");
					SetLip("e");
					SetLip("i");
					SetLip("o");
					SetLip("u");
				}
			}
			else
			{
				m_Builder.GetComponent<Character>().PlayFacial(animName);
			}

			void SetLip(string chr)
			{
				System.Reflection.FieldInfo field = System.Type.GetTypeFromHandle(typeof(EventCharacterMouthController).TypeHandle).GetField("m_weight_" + chr, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
				float timeStart;
				float valueStart;
				if (animName.ToLower() == "lip" + chr)
				{
					timeStart = 1f;
					valueStart = 1f;
				}
				else
				{
					timeStart = 0f;
					valueStart = 0f;
				}

				AnimationCurve value = AnimationCurve.Linear(timeStart, valueStart, 1f, 1f);
				field.SetValue(ctrl, value);
			}
		}

		public IEnumerator StartCharaView()
		{
			string currentName = EditorSetting.PresetName;
			bool dispPanel = SharedCanvas.IsShown;
			SharedCanvas.Instance.Show(false);
			foreach (string presetName in AssetTable.PresetNames)
			{
				if (presetName.StartsWith("体型調整(男)") || presetName.StartsWith("体型調整(女)"))
				{
					bool isEnd = false;
					LoadPreset(presetName);
					while (IsReloading)
					{
						if (Pad.IsTrigger(Pad.B))
						{
							isEnd = true;
						}

						yield return null;
					}

					DateTime start = DateTime.Now;
					if (isEnd)
					{
						break;
					}

					while ((DateTime.Now - start).TotalMilliseconds < CharaViewWaitTime)
					{
						if (Pad.IsTrigger(Pad.B))
						{
							isEnd = true;
						}

						yield return null;
						if (isEnd)
						{
							break;
						}
					}

					if (isEnd)
					{
						break;
					}
				}
			}

			SharedCanvas.Instance.Show(dispPanel);
			LoadPreset(currentName);
		}

		public CharacterViewer()
		{
			CharaViewWaitTime = 2000;
			LeftWindowSize = 450;
			RightWindowSize = 320;
			WorldTime = 1f;
			HeavinessFactor = 1f;
			AgilityFactor = 1f;
			m_CharacterPosition = new float[2];
		}
	}
}
