using System.Collections.Generic;
using UnityEngine;

namespace Combat
{
	public sealed class PrefetchedSignalStore
	{
		private Dictionary<int, PrefetchedSignal> dic = new Dictionary<int, PrefetchedSignal>();
		public int lastHash;
		public PrefetchedSignal lastSignal;
		private static PrefetchedSignalStore s_null;
		private static readonly int[] attackHashes = new int[5]
		{
			Hash.Attack1,
			Hash.Attack2,
			Hash.Attack3,
			Hash.Attack4,
			Hash.Attack5
		};
		private PrefetchedSignal[] items;
		public PrefetchedSignal this[int hash]
		{
			get
			{
				if (lastHash != hash)
				{
					lastHash = hash;
					if (!dic.TryGetValue(hash, out lastSignal))
					{
						lastSignal = PrefetchedSignal.Null;
					}
				}

				return lastSignal;
			}
			internal set
			{
				if (value == PrefetchedSignal.Null) dic.Remove(hash);
				else dic[hash] = value;
				if (lastHash == hash) lastSignal = value;
			}
		}

		public static PrefetchedSignalStore Null
		{
			get
			{
				if (s_null == null)
				{
					s_null = new PrefetchedSignalStore();
				}

				return s_null;
			}
		}

		public bool HasKnockoffAttack
		{
			get
			{
				foreach (int hash in attackHashes)
				{
					PrefetchedSignal signal = this[hash];
					if (signal != null && !signal.isInternalNull && signal.HitCount == 1 && signal.HitSignal.HitSlashType() == SlashType.Slash)
					{
						return true;
					}
				}

				return false;
			}
		}

		private PrefetchedSignalStore()
		{
		}

		public PrefetchedSignalStore(Character chr, Animator bodyAni, Animator rideAni)
		{
			List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
			AnimatorOverrideController bodyController = bodyAni.runtimeAnimatorController as AnimatorOverrideController;
			bodyController.GetOverrides(overrides);
			AnimatorOverrideController rideController = null;
			List<KeyValuePair<AnimationClip, AnimationClip>> rideOverrides = null;
			if (rideAni != null)
			{
				rideController = (AnimatorOverrideController)rideAni.runtimeAnimatorController;
				rideOverrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
				rideController.GetOverrides(rideOverrides);
			}

			for (int i = 0; i < overrides.Count; i++)
			{
				AnimationClip bodyAnim = overrides[i].Key;
				AnimationClip x = overrides[i].Value;
				string stateName = ClipNameToStateName(bodyAnim.name);
				int stateHash = Animator.StringToHash(stateName);
				if (dic.ContainsKey(stateHash))
				{
					continue;
				}

				GameObject rideGO = null;
				AnimationClip rideAnim = null;
				if (rideController != null)
				{
					rideAnim = rideOverrides[i].Value;
					_ = rideAnim == null;
					rideGO = rideAni.gameObject;
				}

				if (!(x == null))
				{
					bodyAnim = x;
				}

				if (bodyAnim != null)
				{
					dic.Add(stateHash, new PrefetchedSignal(stateName, stateHash, bodyAni.gameObject, bodyAnim, rideGO, rideAnim));
				}
			}
		}

		private static string ClipNameToStateName(string clipName)
		{
			string[] parts = clipName.Split(new char[1] { '_' });
			if (parts.Length == 4)
			{
				string name = parts[3];
				if (name.Contains("Idle"))
				{
					return "Base Layer.Idle";
				}

				return "Base Layer." + name;
			}

			return "";
		}
	}
}
