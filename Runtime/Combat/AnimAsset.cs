using UnityEngine;

namespace Combat
{
	internal sealed class AnimAsset : CharacterAssetT<AnimationClip>
	{
		public int Hash { get; private set; }
		public bool HasProjectClip { get; private set; }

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
