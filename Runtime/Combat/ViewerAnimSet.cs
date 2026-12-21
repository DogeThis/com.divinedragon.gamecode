using System;
using UnityEngine;

namespace Combat
{
	/// <summary>A game workbook row, or loose clip bindings for a compact preview.</summary>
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
		public bool UseWorkbook;
		public UnityEngine.Object Folder;
		public string Row;
		public Binding[] Bindings;
	}
}
