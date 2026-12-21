using App;

namespace Combat
{
	public sealed class AnimSetDB : StructData<AnimSetDB>
	{
		public string Name { get; private set; }
		public string Attack1 { get; private set; }
		public string Attack2 { get; private set; }
		public string Attack3 { get; private set; }
		public string Attack4 { get; private set; }
		public string Attack5 { get; private set; }
		public string AttackC { get; private set; }
		public string AttackT { get; private set; }
		public string DamageHigh { get; private set; }
		public string DamageMidB { get; private set; }
		public string DamageMidDU { get; private set; }
		public string DamageMidUD { get; private set; }
		public string DieB { get; private set; }
		public string DieL { get; private set; }
		public string DieR { get; private set; }
		public string Dive { get; private set; }
		public string Engage1 { get; private set; }
		public string Engage2 { get; private set; }
		public string Engage3 { get; private set; }
		public string EvasionB { get; private set; }
		public string EvasionL { get; private set; }
		public string EvasionR { get; private set; }
		public string Guard { get; private set; }
		public string HoveringLoop { get; private set; }
		public string IdleDying { get; private set; }
		public string IdleNormal { get; private set; }
		public string ParryL { get; private set; }
		public string ParryR { get; private set; }
		public string Ready { get; private set; }
		public string RelaxLoop { get; private set; }
		public string Repelled { get; private set; }
		public string RunLoop { get; private set; }
		public string RunStart { get; private set; }
		public string Special1 { get; private set; }
		public string Start { get; private set; }
		public string Win { get; private set; }
		public string WinLoop { get; private set; }

		public static void Load()
		{
			StructData<AnimSetDB>.Load("AnimSet", "内容", null);
		}

		// With one full edited workbook, its sheet is the result of applying its diff to
		// the base sheet, including deleted rows and deliberately blank cells.
		internal static System.Action PreviewWorkbook(UnityEngine.TextAsset xml)
		{
			var original = (s_list, s_dictionary, s_header);
			void Restore() => (s_list, s_dictionary, s_header) = original;
			try
			{
				s_list = new StructList<AnimSetDB>();
				s_dictionary = new StructDictionary<AnimSetDB>();
				Import(xml.bytes, "AnimSet", "内容");
				if (s_list.Count == 0) throw new System.IO.InvalidDataException("The AnimSet workbook is empty.");
				Completed();
				return Restore;
			}
			catch
			{
				Restore();
				throw;
			}
		}

		public AnimSetDB()
		{
		}
	}
}
