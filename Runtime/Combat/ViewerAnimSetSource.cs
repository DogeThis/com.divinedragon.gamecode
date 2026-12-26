using UnityEngine;

namespace Combat
{
	/// <summary>A fighter's saved animation overrides. Resolve afresh when building a fight.</summary>
	public abstract class ViewerAnimSetSource : ScriptableObject
	{
		public abstract ViewerAnimSet ResolveFor(CharacterAssetForm fighter, WeaponStyle? style = null);
	}
}
