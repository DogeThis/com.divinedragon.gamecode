using System.Collections.Generic;
using UnityEngine;

namespace App
{
	public class FieldBgmManager
	{
		private class BgmHandle
		{
			private SoundSystem.SoundHandle m_soundHandle;
			private bool m_isPaused;

			public void Stop(int fadeMsec)
			{
				m_soundHandle.Stop(fadeMsec);
			}

			public void Pause(int fadeMsec)
			{
				if (m_isPaused)
				{
					return;
				}

				m_soundHandle.Pause(fadeMsec);
				m_isPaused = true;
			}
		}

		private class VolumeFader
		{
			private float m_vol;
			private float m_volFrom;
			private float m_volTo;
			private float m_time;
			private float m_duration;
			public VolumeFader()
			{
				m_duration = 0f;
				m_volFrom = 1f;
				m_vol = 1f;
				m_volTo = 1f;
				m_time = 0f;
			}

			public void Reset()
			{
				m_duration = 0f;
				m_volFrom = 1f;
				m_vol = 1f;
				m_volTo = 1f;
				m_time = 0f;
			}

			public float Get()
			{
				return m_vol;
			}

			public void Tick()
			{
				m_time += GameTime.DeltaTime;
				if (m_duration <= m_time)
				{
					m_vol = m_volTo;
				}
				else
				{
					m_vol = m_volFrom + m_time * (m_volTo - m_volFrom) / m_duration;
				}
			}
		}

		public const string GameObjectName = "FieldBgmSndObj";
		private const int FadeInMsec_ChangeBgm = 1000;
		private const int FadeOutMsec_ChangeBgm = 750;
		private const int FadeInMsec_ReturnToNormalBgm = 2000;
		private const int FadeInMsec_SpecialBattleBgm = 1000;
		private const int FadeOutMsec_SpecialBattleBgm = 1000;
		private const int SpecialBattleBgmContinueTurnMax = 2;
		private bool m_isSetPhaseBgm;
		private bool[] m_isFirstPhaseChanged;
		private SoundManager m_sndMgr;
		private GameObject m_gameObject;
		private string[] m_handleNameArray;
		private string m_prevBgmHandleName;
		private string m_curBgmHandleName;
		private Dictionary<string, BgmHandle> m_bgmHandleList;
		private Dictionary<string, BgmHandle> m_specialCombatBgmHandleList;
		private string m_warSituationStateName;
		private VolumeFader m_volume;
		private string[] m_restoreEventNameArray;
		private string m_restoreWarSituationStateName;
		private int m_BattleBgmContinueTurn;
		private const int NowStreamVersion = 1;
		public FieldBgmManager(SoundManager sndMgr)
		{
			m_isFirstPhaseChanged = new bool[3];
			m_handleNameArray = new string[3];
			m_bgmHandleList = new Dictionary<string, BgmHandle>();
			m_specialCombatBgmHandleList = new Dictionary<string, BgmHandle>();
			m_warSituationStateName = "None";
			m_volume = new VolumeFader();
			m_restoreEventNameArray = new string[3];
			m_restoreWarSituationStateName = "None";
			m_sndMgr = sndMgr;
			Reset(0, true);
		}

		public void Final(int fadeMsec)
		{
			Reset(fadeMsec, true);
		}

		public void Reset(int fadeMsec, bool isResetRestoreData)
		{
			ClearBgm(fadeMsec);
			m_volume.Reset();
			string stateGroupName = GetStateGroupName();
			if (!string.IsNullOrEmpty(stateGroupName))
			{
				uint state = 0;
				if (SoundWwise.GetState(stateGroupName, out state))
				{
					m_sndMgr.SetGlobalEnumParam(stateGroupName, "None");
				}
			}

			m_warSituationStateName = "None";
			if (m_gameObject != null)
			{
				UnityEngine.Object.Destroy(m_gameObject);
				m_gameObject = null;
			}

			if (isResetRestoreData)
			{
				for (int i = 0; i < m_restoreEventNameArray.Length; i++)
				{
					m_restoreEventNameArray[i] = "";
				}

				m_restoreWarSituationStateName = "None";
			}

			m_BattleBgmContinueTurn = 0;
			m_isSetPhaseBgm = false;
		}

		public void Tick()
		{
			if (m_gameObject == null)
			{
				return;
			}

			m_volume.Tick();
			m_sndMgr.SetVolume(m_volume.Get(), m_gameObject);
		}

		public void PauseBgm(int fadeMsec)
		{
			string name = m_curBgmHandleName;
			BgmHandle bgmHandle = null;
			if (!string.IsNullOrEmpty(name) && m_bgmHandleList.TryGetValue(name, out bgmHandle))
			{
				bgmHandle.Pause(fadeMsec);
			}
		}

		private void ClearBgm(int fadeMsec)
		{
			for (int i = 0; i < m_handleNameArray.Length; i++)
			{
				string name = m_handleNameArray[i];
				if (name != null)
				{
					BgmHandle handle;
					if (!string.IsNullOrEmpty(name) && m_bgmHandleList.TryGetValue(name, out handle))
					{
						handle.Stop(fadeMsec);
					}
				}

				m_handleNameArray[i] = null;
			}

			foreach (KeyValuePair<string, BgmHandle> pair in m_specialCombatBgmHandleList)
			{
				BgmHandle handle;
				if (!string.IsNullOrEmpty(pair.Key) && m_specialCombatBgmHandleList.TryGetValue(pair.Key, out handle))
				{
					handle.Stop(1000);
				}
			}

			m_bgmHandleList.Clear();
			m_specialCombatBgmHandleList.Clear();
			m_prevBgmHandleName = null;
			m_curBgmHandleName = null;
			m_isFirstPhaseChanged[0] = false;
			m_isFirstPhaseChanged[1] = false;
			m_isFirstPhaseChanged[2] = false;
			m_volume.Reset();
		}

		private string GetStateGroupName()
		{
			// The viewers start without a save, so even the user data can be absent.
			string cid = SingletonClass<GameUserData>.Instance?.Chapter?.Cid;
			if (cid == null || !cid.StartsWith("CID_"))
			{
				return "";
			}

			return cid.Substring("CID_".Length);
		}
	}
}
