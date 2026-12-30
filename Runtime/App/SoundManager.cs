using System.Collections.Generic;
using Combat;
using UnityEngine;
using nn.audio;

namespace App
{
	public class SoundManager : SingletonMonoBehaviour<SoundManager>
	{
		private class ParamFader
		{
			private float m_now;
			private float m_from;
			private float m_to;
			private float m_time;
			private float m_duration;
			public ParamFader()
			{
				m_duration = 0f;
				m_from = 1f;
				m_now = 1f;
				m_to = 1f;
				m_time = 0f;
			}

			public float Get()
			{
				return m_now;
			}

			public void Set(float param, int msec)
			{
				if (msec == 0)
				{
					m_now = param;
					m_from = param;
				}
				else
				{
					m_from = m_now;
				}

				m_to = param;
				m_time = 0f;
				m_duration = Ut.MSecToFrame((float)msec);
			}

			public void Tick()
			{
				m_time += GameTime.DeltaTime;
				if (m_duration <= m_time)
				{
					m_now = m_to;
				}
				else
				{
					m_now = m_from + m_time * (m_to - m_from) / m_duration;
				}
			}
		}

		public const float VoiceVolumeMin = -48f;
		public const float VoiceVolumeMax = 0f;
		public const float SeVolumeMin = -48f;
		public const float SeVolumeMax = 0f;
		private const string EventSeGameParamName = "EvtSeVolume";
		private bool m_isInitialized;
		private ParamFader m_masterBaseBgmVolume;
		private ParamFader m_masterBaseSeVolume;
		private ParamFader m_masterBaseEnvVolume;
		private ParamFader m_masterBaseVoiceVolume;
		private float m_masterBgmVolumeOld;
		private float m_masterSeVolumeOld;
		private float m_masterEnvVolumeOld;
		private float m_masterVoiceVolumeOld;
		private float m_configBgmVolumeOld;
		private float m_configSeVolumeOld;
		private float m_configEnvVolumeOld;
		private float m_configVoiceVolumeOld;
		private float m_mapCameraHeightRateOld;
		private float m_eventSeVolume;
		private AudioDevice.AudioDeviceName m_outputDeviceIndex;
		private SoundSystem.ISoundParam Param { get; set; }

#if UNITY_EDITOR || !UNITY_SWITCH
		/// <summary>True after Init finishes, even when the viewer uses the silent Wwise stub.</summary>
		public bool IsInitialized { get { return m_isInitialized; } }
#endif
		private SoundSystem.ISoundLoad Loader { get; set; }
		private SoundSystem.ISoundPlay Player { get; set; }
		private FieldBgmManager FieldBgmManager { get; set; }

		private List<SoundSystem.SoundHandle> m_soundHandleList;
		private List<SoundSystem.SoundHandle> m_deleteSoundHandleList;
		private Stack<uint> m_GlobalEnumParamStack_MapOrCombat;
		private float m_TimeCounterForUpdateOutput;
		private bool m_isMuteByGameSkip;
		private Dictionary<string, SoundSystem.LipSyncDataFile> m_lipSyncDataFileDictionary;
		public SoundManager()
		{
			Param = null;
			Loader = null;
			Player = null;
			FieldBgmManager = null;
		}

		private void OnEnable()
		{
			GameObject go = SingletonMonoBehaviour<SoundManager>.Find(SoundWwise.WwiseGlobalObjectName);
			if (go != null)
			{
				SoundWwise.Init(go);
				go.SetActive(true);
			}
		}

		public void Init()
		{
			SoundWwise.SoundBankManager.Create();
			Param = new SoundWwise.SoundParam();
			Loader = new SoundWwise.SoundLoad();
			Player = new SoundWwise.SoundPlay();
			FieldBgmManager = new FieldBgmManager(this);
			ResetMasterVolume();
			m_mapCameraHeightRateOld = 0f;
			m_eventSeVolume = -48f;
			SetGameParam("EvtSeVolume", -48f);
			m_soundHandleList = new List<SoundSystem.SoundHandle>();
			m_deleteSoundHandleList = new List<SoundSystem.SoundHandle>();
			m_deleteSoundHandleList.Capacity = 64;
			m_GlobalEnumParamStack_MapOrCombat = new Stack<uint>();
			AudioDevice.SetOutputVolume(AudioDevice.AudioDeviceName.TvOutput, 1f);
			AudioDevice.SetOutputVolume(AudioDevice.AudioDeviceName.BuiltInSpeakerOutput, 1f);
			AudioDevice.SetOutputVolume(AudioDevice.AudioDeviceName.StereoJackOutput, 1f);
			AudioDevice.SetOutputVolume(AudioDevice.AudioDeviceName.UsbDeviceOutput, 1f);
			m_outputDeviceIndex = AudioDevice.InitNotificationForOutput();
			if (m_outputDeviceIndex != (AudioDevice.AudioDeviceName)(-1))
			{
				SetGlobalEnumParamByOutputDevice(m_outputDeviceIndex);
			}

			SetLanguage(Language.GetLang());
			m_isInitialized = true;
		}

		public void ResetMasterVolume()
		{
			Param.ResetMasterBgmVolume(0);
			if (m_masterBaseBgmVolume == null)
			{
				m_masterBaseBgmVolume = new ParamFader();
			}

			m_masterBaseBgmVolume.Set(Param.GetMasterBgmVolume(), 0);
			m_masterBgmVolumeOld = m_masterBaseBgmVolume.Get();
			Param.ResetMasterSeVolume(0);
			if (m_masterBaseSeVolume == null)
			{
				m_masterBaseSeVolume = new ParamFader();
			}

			m_masterBaseSeVolume.Set(Param.GetMasterSeVolume(), 0);
			m_masterSeVolumeOld = m_masterBaseSeVolume.Get();
			Param.ResetMasterEnvVolume(0);
			if (m_masterBaseEnvVolume == null)
			{
				m_masterBaseEnvVolume = new ParamFader();
			}

			m_masterBaseEnvVolume.Set(Param.GetMasterEnvVolume(), 0);
			m_masterEnvVolumeOld = m_masterBaseEnvVolume.Get();
			Param.ResetMasterVoiceVolume(0);
			if (m_masterBaseVoiceVolume == null)
			{
				m_masterBaseVoiceVolume = new ParamFader();
			}

			m_masterBaseVoiceVolume.Set(Param.GetMasterVoiceVolume(), 0);
			m_masterVoiceVolumeOld = m_masterBaseVoiceVolume.Get();
		}

		public void SetLanguage(Language.Langs language)
		{
			SoundWwise.SetLanguage(Language.GetVoice());
		}

		public bool IsEventPlaying(string eventName)
		{
			return FindSoundHandleByEventName(eventName) != null;
		}

		public SoundSystem.SoundHandle FindSoundHandleByEventName(string eventName)
		{
			foreach (SoundSystem.SoundHandle handle in m_soundHandleList)
			{
				if (handle.GetEventName() == eventName)
				{
					return handle;
				}
			}

			return null;
		}

		public bool PrepareEventAsync(string eventName, out SoundSystem.ResultSoundLoad resultSoundLoad)
		{
			return Loader.PrepareEventAsync(eventName, out resultSoundLoad);
		}

		public void UnprepareEvent(string eventNameArray)
		{
			Loader.UnprepareEvent(eventNameArray);
		}

		public bool PrepareSwitchAsync(string switchGroupName, string switchName, out SoundSystem.ResultSoundLoad resultSoundLoad)
		{
			return Loader.PrepareSwitchAsync(switchGroupName, switchName, out resultSoundLoad);
		}

		public bool PrepareSwitchAsync(string switchGroupName, string[] switchNameArray, out SoundSystem.ResultSoundLoad resultSoundLoad)
		{
			return Loader.PrepareSwitchAsync(switchGroupName, switchNameArray, out resultSoundLoad);
		}

		public void UnprepareSwitch(string switchGroupName, string switchNameArray)
		{
			Loader.UnprepareSwitch(switchGroupName, switchNameArray);
		}

		public void UnprepareSwitch(string switchGroupName, string[] switchNameArray)
		{
			Loader.UnprepareSwitch(switchGroupName, switchNameArray);
		}

		public SoundSystem.SoundHandle PostEvent(string eventName, Character character, bool isGetPosition)
		{
			if (!string.IsNullOrEmpty(eventName))
			{
				if (eventName.StartsWith("BGM_") && FindSoundHandleByEventName(eventName) != null)
				{
					return new SoundSystem.SoundHandle();
				}
			}

			SoundSystem.SoundHandle item = Player.PostEvent(eventName, isGetPosition);
			if (item.IsEnable())
			{
				item.SetCharacter(character);
				EventCharacterMouthController mouthController = null;
				if (character != null)
				{
					mouthController = character.GetComponentInChildren<EventCharacterMouthController>();
				}

				item.SetEventCharacterMouthController(mouthController);
				m_soundHandleList.Add(item);
			}

			return item;
		}

		public SoundSystem.SoundHandle PostEvent(string eventName, GameObject gameObject, Character character, bool isGetPosition)
		{
			if (!string.IsNullOrEmpty(eventName))
			{
				if (eventName.StartsWith("BGM_") && FindSoundHandleByEventName(eventName) != null)
				{
					return new SoundSystem.SoundHandle();
				}
			}

			SoundSystem.SoundHandle soundHandle = Player.PostEvent(eventName, gameObject, isGetPosition);
			if (soundHandle.IsEnable())
			{
				soundHandle.SetCharacter(character);
				EventCharacterMouthController mouthController = null;
				if (character != null)
				{
					mouthController = character.GetComponentInChildren<EventCharacterMouthController>();
				}

				soundHandle.SetEventCharacterMouthController(mouthController);
				m_soundHandleList.Add(soundHandle);
			}

			return soundHandle;
		}

		public void SetVolume(float vol, GameObject gameObject)
		{
			Param.SetVolume(vol, gameObject);
		}

		public bool SetGlobalEnumParam(string valueName, string value)
		{
			return Param.SetValue(valueName, true, value);
		}

		public bool SetEnumParam(string valueName, string value, GameObject gameObject)
		{
			return Param.SetValue(valueName, false, value, gameObject);
		}

		public bool SetGameParam(string valueName, float value)
		{
			float current = 0f;
			Param.GetValue(valueName, out current);
			if (current == value)
			{
				return true;
			}

			return Param.SetValue(valueName, value);
		}

		public bool SetGameParam(string valueName, float value, GameObject gameObject)
		{
			float current = 0f;
			Param.GetValue(valueName, out current);
			if (current == value)
			{
				return true;
			}

			return Param.SetValue(valueName, value, gameObject);
		}

		public void FieldBgm_Final(int fadeMsec)
		{
			FieldBgmManager.Final(fadeMsec);
		}

		public void FieldBgm_PauseBgm(int fadeMsec)
		{
			FieldBgmManager.PauseBgm(fadeMsec);
		}

		private void Update()
		{
#if UNITY_EDITOR || !UNITY_SWITCH
			// Combat still uses the sound wrappers. Mixing requires a running engine,
			// a game configuration and bus metering, which the silent viewer lacks.
			if (!AkSoundEngine.IsInitialized()) return;
#endif
			if (m_isInitialized)
			{
				UpdateListenerPosition();
				UpdateMasterVolume();
				UpdateConfigVolume();
				UpdateMapCameraHeight();
				FieldBgmManager.Tick();
				MeasureBusVolume();
				UpdateOutputDevice();
				UpdateSoundHandleList();
			}
		}

		private void UpdateListenerPosition()
		{
			UnityEngine.Camera camera = UnityEngine.Camera.main;
			if (!(camera != null))
			{
				return;
			}

			UnityEngine.Transform transform = camera.transform;
			UnityEngine.Vector3 forward = transform.forward;
			UnityEngine.Vector3 listenerPosition;
			if (IsInUnitDetailOrClassChange() || IsInCombat())
			{
				listenerPosition = transform.position;
			}
			else if (SingletonProcInst<EventDemoSequence>.Instance != null)
			{
				listenerPosition = transform.position;
			}
			else if (SingletonProcInst<MapSequence>.Instance == null)
			{
				listenerPosition = transform.position;
			}
			else
			{
				int cursorX = MapCursor.GetX();
				int cursorZ = MapCursor.GetZ();
				float height = 0f;
				if (MapHeight.Instance != null)
				{
					height = MapHeight.Instance.Get((float)cursorX, (float)cursorZ, MapHeight.Layers.Over);
				}

				float distance = transform.position.y - height;
				if (0.001f <= UnityEngine.Mathf.Abs(forward.y))
				{
					distance /= forward.y;
				}

				distance = UnityEngine.Mathf.Abs(distance);
				UnityEngine.Vector3 position = transform.position;
				listenerPosition = new UnityEngine.Vector3(forward.x * distance * 0.6f + position.x, forward.y * distance * 0.6f + position.y, forward.z * distance * 0.6f + position.z);
			}

			Param.SetAudioListenerPosition(listenerPosition);
			Param.SetAudioListenerRotation(transform.rotation);
		}

		private void UpdateMasterVolume()
		{
			if (!m_isMuteByGameSkip)
			{
				if (GameSkip.IsSkip())
				{
					m_isMuteByGameSkip = true;
					PostEvent("Skip_Start", null, false);
				}
			}
			else
			{
				if (!GameSkip.IsSkip() && !Fade.IsFadeOut() && !SingletonMonoBehaviour<LoadingLogo>.IsBind())
				{
					m_isMuteByGameSkip = false;
					PostEvent("Skip_End", null, false);
				}
			}

			m_masterBaseBgmVolume.Tick();
			float bgmVolume = m_masterBaseBgmVolume.Get();
			if (bgmVolume != m_masterBgmVolumeOld)
			{
				m_masterBgmVolumeOld = bgmVolume;
				Param.SetMasterBgmVolume(bgmVolume, 0);
			}

			m_masterBaseSeVolume.Tick();
			float seVolume = m_masterBaseSeVolume.Get();
			if (seVolume != m_masterSeVolumeOld)
			{
				m_masterSeVolumeOld = seVolume;
				Param.SetMasterSeVolume(seVolume, 0);
			}

			m_masterBaseEnvVolume.Tick();
			float envVolume = m_masterBaseEnvVolume.Get();
			if (envVolume != m_masterEnvVolumeOld)
			{
				m_masterEnvVolumeOld = envVolume;
				Param.SetMasterEnvVolume(envVolume, 0);
			}

			m_masterBaseVoiceVolume.Tick();
			float voiceVolume = m_masterBaseVoiceVolume.Get();
			if (voiceVolume != m_masterVoiceVolumeOld)
			{
				m_masterVoiceVolumeOld = voiceVolume;
				Param.SetMasterVoiceVolume(voiceVolume, 0);
			}
		}

		private void UpdateConfigVolume()
		{
			float bgmVolume = SingletonClass<GameConfig>.Instance.VolumeBgm;
			if (bgmVolume != m_configBgmVolumeOld)
			{
				m_configBgmVolumeOld = bgmVolume;
				Param.SetConfigBgmVolume(bgmVolume, 0);
			}

			float seVolume = SingletonClass<GameConfig>.Instance.VolumeSe;
			if (seVolume != m_configSeVolumeOld)
			{
				m_configSeVolumeOld = seVolume;
				Param.SetConfigSeVolume(seVolume, 0);
			}

			float envVolume = SingletonClass<GameConfig>.Instance.VolumeEnv;
			if (envVolume != m_configEnvVolumeOld)
			{
				m_configEnvVolumeOld = envVolume;
				Param.SetConfigEnvVolume(envVolume, 0);
			}

			float voiceVolume = SingletonClass<GameConfig>.Instance.VolumeVoice;
			if (voiceVolume != m_configVoiceVolumeOld)
			{
				m_configVoiceVolumeOld = voiceVolume;
				Param.SetConfigVoiceVolume(voiceVolume, 0);
			}
		}

		private void UpdateMapCameraHeight()
		{
			float value = 0f;
			if (UnityEngine.Camera.main)
			{
				if (SingletonProcInst<MapSequence>.Instance != null && !IsInCombat())
				{
					value = MapCursor.GetDistanceRateForSound();
				}
			}

			if (value != m_mapCameraHeightRateOld)
			{
				SetGameParam("MapCameraHeight", value);
				m_mapCameraHeightRateOld = value;
			}
		}

		private void UpdateSoundHandleList()
		{
			if (m_soundHandleList != null && m_deleteSoundHandleList != null)
			{
				m_deleteSoundHandleList.Clear();
				foreach (SoundSystem.SoundHandle item in m_soundHandleList)
				{
					if (!item.IsEnable())
					{
						m_deleteSoundHandleList.Add(item);
					}
					else if (!item.IsPlaying())
					{
						m_deleteSoundHandleList.Add(item);
					}
				}

				foreach (SoundSystem.SoundHandle item in m_deleteSoundHandleList)
				{
					m_soundHandleList.Remove(item);
				}

				m_deleteSoundHandleList.Clear();
			}
		}

		private void UpdateOutputDevice()
		{
			m_TimeCounterForUpdateOutput += GameTime.DeltaTime;
			if (1f <= m_TimeCounterForUpdateOutput)
			{
				nn.audio.AudioDevice.AudioDeviceName deviceIndex = nn.audio.AudioDevice.TickNotificationForOutput();
				if (deviceIndex != (nn.audio.AudioDevice.AudioDeviceName)(-1) && deviceIndex != m_outputDeviceIndex)
				{
					SetGlobalEnumParamByOutputDevice(deviceIndex);
					m_outputDeviceIndex = deviceIndex;
				}

				m_TimeCounterForUpdateOutput = 0f;
			}
		}

		private void SetGlobalEnumParamByOutputDevice(AudioDevice.AudioDeviceName deviceIndex)
		{
			switch (deviceIndex)
			{
				case AudioDevice.AudioDeviceName.StereoJackOutput:
				case AudioDevice.AudioDeviceName.UsbDeviceOutput:
					SetGlobalEnumParam("PlayMode", "HeadPhone");
					break;
				case AudioDevice.AudioDeviceName.BuiltInSpeakerOutput:
					SetGlobalEnumParam("PlayMode", "Speaker");
					break;
				case AudioDevice.AudioDeviceName.TvOutput:
					SetGlobalEnumParam("PlayMode", "TV");
					break;
			}
		}

		private void MeasureBusVolume()
		{
			throw null;
		}

		private bool IsInUnitDetailOrClassChange()
		{
			if (CombatWorld.Instance == null)
			{
				if (SingletonMonoBehaviour<CameraManager>.Instance != null)
				{
					return SingletonMonoBehaviour<CameraManager>.Instance.TransitionProgress == 1f;
				}
			}

			return false;
		}

		private bool IsInCombat()
		{
			if (CombatWorld.Instance != null)
			{
				if (SingletonMonoBehaviour<CameraManager>.Instance != null)
				{
					return SingletonMonoBehaviour<CameraManager>.Instance.TransitionProgress == 1f;
				}
			}

			return false;
		}

		public void LoadLipSyncDataAsync(string lipSyncDataFileName)
		{
			if (!string.IsNullOrEmpty(lipSyncDataFileName) && !m_lipSyncDataFileDictionary.ContainsKey(lipSyncDataFileName))
			{
				SoundSystem.LipSyncDataFile lipSyncDataFile = new SoundSystem.LipSyncDataFile();
				lipSyncDataFile.LoadAsync(lipSyncDataFileName);
				m_lipSyncDataFileDictionary.Add(lipSyncDataFileName, lipSyncDataFile);
			}
		}

		public void UnloadLipSyncData(string lipSyncDataFileName)
		{
			SoundSystem.LipSyncDataFile lipSyncDataFile = null;
			if (m_lipSyncDataFileDictionary.TryGetValue(lipSyncDataFileName, out lipSyncDataFile))
			{
				lipSyncDataFile.Unload();
				m_lipSyncDataFileDictionary.Remove(lipSyncDataFileName);
			}
		}
	}
}
