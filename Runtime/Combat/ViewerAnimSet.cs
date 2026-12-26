using System;
using System.Collections.Generic;
using UnityEngine;

namespace Combat
{
	/// <summary>A replacement for the last animation set on one fighter. A null source restores the game stack.</summary>
	public sealed class ViewerAnimSet
	{
		public struct Binding
		{
			public string Action;
			public AnimationClip Clip;
			public bool Clear;
		}

		public ViewerAnimSetSource Source;
		public string Row => Source != null ? Source.Row : null;
		public Binding[] Bindings = Array.Empty<Binding>();
		// Magic and ranged can load a custom normal row before applying their own cells.
		public ViewerAnimSet Normal;
		internal ViewerAnimSet Find(string name) => Row == name ? this : Normal?.Row == name ? Normal : null;

		// AssetTable selects whole entries. Each entry can then expand into
		// both a normal row and a weapon-specific row. Keep the original
		// appearance intact so removing the override restores both.
		public static List<string> WithLastRow(IEnumerable<string> names, string replacement)
		{
			var result = new List<string>(names);
			if (result.Count > 0 && !string.IsNullOrEmpty(replacement))
				result[result.Count - 1] = replacement;
			return result;
		}
	}
}
