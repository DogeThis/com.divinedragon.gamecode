using UnityEngine;

namespace Combat
{
	/// <summary>A fighter's saved animation overrides. Resolve afresh when building a fight.</summary>
	public abstract class ViewerAnimSetSource : ScriptableObject
	{
		public abstract string Row { get; }
		public abstract ViewerAnimSet Resolve();
	}
}
