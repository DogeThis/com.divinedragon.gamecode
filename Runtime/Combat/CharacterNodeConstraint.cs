using UnityEngine;

namespace Combat
{
	// Move authored camera nodes from the saddle to the mount's root space
	// before CameraControllerSelfie reads them in LateUpdate.
	[DefaultExecutionOrder(-2)]
	[DisallowMultipleComponent]
	public abstract class CharacterNodeConstraint : MonoBehaviour
	{
		private enum State
		{
			Uninitialized,
			NoUse,
			Running
		}

		private State state;
		public Transform[] SpecialPurposeCameraNodes;
		public Transform[] SpecialPurposeParticleNodes;
		private Vector3[] specialPurposeParticleNodesOffset;
		private Transform _ctr;
		private Transform CTR
		{
			get
			{
				if (_ctr == null)
				{
					Character character = GetComponentInParent<Character>();
					if (character)
					{
						_ctr = Kaneko.FindInChildren(character.transform, "c_trans_ride");
					}
				}

				return _ctr;
			}
		}

		private void AllocOnce()
		{
			if (specialPurposeParticleNodesOffset == null)
			{
				specialPurposeParticleNodesOffset = new Vector3[SpecialPurposeParticleNodes.Length];
			}
		}

		public void LateUpdate()
		{
			AllocOnce();
			if (state == State.Running)
			{
				Transform ctr = CTR;
				Transform[] cameraNodes = SpecialPurposeCameraNodes;
				for (int i = 0; i < cameraNodes.Length; i++)
				{
					Transform node = cameraNodes[i];
					if (node)
					{
						node.position = ctr.TransformPoint(node.localPosition);
					}
				}

				for (int j = 0; j < SpecialPurposeParticleNodes.Length; j++)
				{
					Transform node2 = SpecialPurposeParticleNodes[j];
					if (node2)
					{
						Vector3 position = node2.parent.localPosition + specialPurposeParticleNodesOffset[j];
						node2.position = ctr.TransformPoint(position);
					}
				}
			}
			else if (state == State.Uninitialized)
			{
				state = (CTR == null) ? State.NoUse : State.Running;
			}
		}

		public void SetNodeOffset(Transform node, Vector3 offset)
		{
			if (specialPurposeParticleNodesOffset == null)
			{
				specialPurposeParticleNodesOffset = new Vector3[SpecialPurposeParticleNodes.Length];
			}

			for (int index = 0; index < SpecialPurposeParticleNodes.Length; index++)
			{
				if (SpecialPurposeParticleNodes[index] == node)
				{
					specialPurposeParticleNodesOffset[index] = offset;
					SpecialPurposeParticleNodes[index].localPosition = offset;
					return;
				}
			}
		}

		protected CharacterNodeConstraint()
		{
		}
	}
}
