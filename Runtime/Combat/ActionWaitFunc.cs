using System;

namespace Combat
{
	internal sealed class ActionWaitFunc : ActionBase
	{
		internal float? CameraThreshold { get; set; }
		private Func<Character, bool> m_Func;
		public override string Name
		{
			get
			{
				return "WaitFunc";
			}
		}

		public ActionWaitFunc(Character chr, Func<Character, bool> waitFunc_whileTrue) : base(chr)
		{
			m_Func = waitFunc_whileTrue;
		}

		public override void OnEnter()
		{
			if (m_Func != null && !m_Func(CP))
			{
				Exit();
			}
		}

		public override void OnUpdate()
		{
			if (m_Func != null && !m_Func(CP))
			{
				Exit();
			}
		}
	}
}
