namespace Combat
{
	internal sealed class ActionPlay : ActionBase
	{
		private int m_Hash;
		internal int Motion => m_Hash;
		private bool m_WaitIdle;
		private float m_StartTime;
		public override string Name
		{
			get
			{
				return "Play:" + Hash.ToName(m_Hash);
			}
		}

		public override bool AbortByInterrupt
		{
			get
			{
				return true;
			}
		}

		public ActionPlay(Character chr, int hash, bool waitIdle = true, float startTime = -1f) : base(chr)
		{
			m_Hash = hash;
			m_WaitIdle = waitIdle;
			m_StartTime = startTime;
			CP.WillPlay(hash);
		}

		public override void OnEnter()
		{
			CP.Play(m_Hash, (PlayFlags)0, -1f, m_StartTime);
		}

		public override void OnUpdate()
		{
			if (!CP.IsIdle && m_WaitIdle)
			{
				return;
			}

			Exit();
		}
	}
}
