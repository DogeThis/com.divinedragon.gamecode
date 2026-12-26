using UnityEngine;

namespace Combat
{
	internal class MagicSubLinear : MagicSub
	{
		private Transform m_TargetNode;
		private Vector3 m_StartPos;
		private Vector3 m_EndPos;
		private Vector3 m_Forward;
		private float m_Distance;
		private float m_FlyingTime;
		private float m_Elapsed;
		public override void Setup(Character chr, in Vector3 initialStartPos, in Vector3 initialEndPos)
		{
			m_TargetNode = chr.Joint[BulletSettings.TargetNodeName];
			if (m_TargetNode == null)
			{
				return;
			}

			m_StartPos = transform.position;
			m_EndPos = m_TargetNode.position;
			m_Forward = (m_EndPos - m_StartPos).normalized;
			m_Distance = Vector3.Distance(m_StartPos, m_EndPos);
			transform.forward = m_Forward;
			if (BulletSettings.ArrivalType == MagicArrivalType.ConstantTime)
			{
				m_FlyingTime = BulletSettings.ConstantArrivalFrame * 0.016666668f;
			}
			else
			{
				float distance = Vector3.Distance(initialStartPos, initialEndPos);
				if (distance <= 5f)
				{
					distance = 5f;
				}

				float time = distance / BulletSettings.MoveSpeed;
				if (2f < time)
				{
					time = 2f;
				}

				m_FlyingTime = time;
			}
		}

		private void Update()
		{
			if (m_TargetNode == null)
			{
				return;
			}

			m_Elapsed += Time.deltaTime;
			float rate = App.Curve.Calc(BulletSettings.EaseType, 0f, 1f, m_Elapsed, m_FlyingTime, BulletSettings.EasePower);
			Vector3 position = m_StartPos + (m_EndPos - m_StartPos) * rate;
			Kaneko.SetPositionAndForward(transform, position, m_Forward);
		}

		public MagicSubLinear()
		{
		}
	}
}
