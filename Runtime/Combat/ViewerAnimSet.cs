using System;
using UnityEngine;

namespace Combat
{
	/// <summary>Resolved changes for one fight. An empty set clears a temporary override.</summary>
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
	}
}
