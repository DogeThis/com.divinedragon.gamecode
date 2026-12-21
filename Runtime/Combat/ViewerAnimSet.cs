using System;
using UnityEngine;

namespace Combat
{
	/// <summary>Project clips assigned to one viewer slot. The XML is resolved by the editor on Apply.</summary>
	[Serializable]
	public sealed class ViewerAnimSet
	{
		[Serializable]
		public struct Binding
		{
			public string Action;
			public AnimationClip Clip;
			public bool Clear;
		}

		public TextAsset Xml;
		public UnityEngine.Object Folder;
		public string Row;
		public Binding[] Bindings;
	}
}
