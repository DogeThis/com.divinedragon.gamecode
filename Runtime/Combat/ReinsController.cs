using System.Collections.Generic;
using UniRx;
using UnityEngine;

namespace Combat
{
	[DefaultExecutionOrder(-470)]
	[DisallowMultipleComponent]
	public class ReinsController : MonoBehaviour
	{
		// The template's extracted ReinsController_Bridge can be an empty
		// MonoBehaviour. Restore its rig bindings on the runtime instance only.
		internal static void Connect(Transform hand)
		{
			if (!hand || hand.GetComponent<ReinsController>() || !hand.GetComponent("ReinsController_Bridge")) return;
			var reins = hand.gameObject.AddComponent<ReinsController>();
			reins.names.Add("c_reins_loc");
			reins.names.Add("l_wpn1_loc");
			reins.Weight = 1f;
		}

		private Character _cp;
		private bool m_bInitialized;
		private Vector3 m_LastPos;
		public List<string> names = new List<string>();
		[Range(0f, 1f)]
		public float Weight;
		private Transform[] transforms = new Transform[2];
		public Vector3 WorldOffset = new Vector3(0f, 0.025f, 0f);
		public bool FrameLatencyCompensation = true;
		private Character CP
		{
			get
			{
				if (_cp == null)
				{
					_cp = GetComponentInParent<Character>();
				}

				return _cp;
			}
		}

		public float SetWeight(float weight)
		{
			Weight = weight;
			return weight;
		}

		private void Start()
		{
			Character cp = CP;
			if (cp)
			{
				cp.CallOnSetupDone(() => MyStart());
			}
		}

		private void MyStart()
		{
			Character cp = CP;
			if (cp.Signal == null || names == null || names.Count < 2)
			{
				return;
			}

			transforms[0] = cp.Joint[names[0]];
			transforms[1] = cp.Joint[names[1]];
			cp.Signal.Subject手綱.Subscribe(chr => Weight = chr.PlayingEvent.intParameter).AddTo(cp.gameObject);
			m_bInitialized = true;
		}

		private void LateUpdate()
		{
			if (!m_bInitialized)
			{
				return;
			}

			Transform a = transforms[0];
			Transform b = transforms[1];
			if (a == null || b == null)
			{
				return;
			}

			if (!(Weight < 0.01f))
			{
				Vector3 pa = a.position;
				Vector3 pb = b.position;
				Vector3 pos = new Vector3(pa.x + Weight * (pb.x - pa.x), pa.y + Weight * (pb.y - pa.y), pa.z + Weight * (pb.z - pa.z));
				Quaternion rot = Quaternion.Slerp(a.rotation, b.rotation, Weight);
				TR tr = new TR(pos, rot);
				Vector3 last;
				if (m_LastPos.IsZero())
				{
					m_LastPos = tr.position;
					last = tr.position;
				}
				else
				{
					last = m_LastPos;
				}

				m_LastPos = tr.position;
				if (FrameLatencyCompensation)
				{
					tr.position = (tr.position - last) + tr.position;
				}

				tr.position += WorldOffset;
				transform.SetTR(tr);
			}
			else
			{
				// The rider may cross the field before taking the reins again.
				// Do not extrapolate that entire displacement on reattachment.
				m_LastPos = Vector3.zero;
				transform.SetPositionAndRotation(a.position, a.rotation);
			}
		}
	}
}
