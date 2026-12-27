using UnityEngine;

namespace Combat
{
	internal sealed class AnimAsset : CharacterAssetT<AnimationClip>
	{
		public int Hash { get; private set; }
		public bool HasProjectClip { get; private set; }
#if UNITY_EDITOR
		internal (string Row, string Cell) Source;
#endif

		public AnimAsset()
		{
		}

		public AnimAsset(string name)
		{
			base.Name = name;
		}

		public void SetNameAndHash(string name, int hash, AnimationClip clip = null)
		{
			Replace(name, clip);
			HasProjectClip = clip != null;
			Hash = hash;
		}
	}
}
