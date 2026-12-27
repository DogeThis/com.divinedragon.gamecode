using System;

namespace Combat
{
	internal sealed class ActionInvoke : State
	{
		// Give generic callbacks an identity without executing them or
		// depending on compiler-generated closure names in Clip History.
		internal enum Purpose { Other, AnnounceTurn, EndChain, ResetCamera, FaceOpponent }
		internal Purpose Role { get; set; }
		private Action m_Func;
		public override string Name
		{
			get
			{
				return "Invoke";
			}
		}

		public ActionInvoke(Action func)
		{
			m_Func = func;
		}

		public override void OnEnter()
		{
			if (m_Func != null)
			{
				m_Func();
			}

			Exit();
		}
	}
}
