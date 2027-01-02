using System;
using UnityEngine;

namespace Combat
{
	[Serializable]
	[DisallowMultipleComponent]
	public class CameraControllerSide : BaseCameraController
	{
		public AnimationCurve DistanceCurve;
		public float CameraHeight;
		public bool CameraHeighWithTarget;
		internal bool FramingFlight { get; private set; }
		private float MaxDistance
		{
			get
			{
				return DistanceCurve.keys[DistanceCurve.keys.Length - 1].time;
			}
		}

		internal override (Vector3, Vector3) GetPositionInfo()
		{
			Vector3 center = (PosData.GetCenter(0) + PosData.GetCenter(1)) * 0.5f;
			float distance = DistanceCurve.Evaluate(PosData.BattleDistance);
			FitViewerFlight(ref center, ref distance);
			Vector3 position = center + PosData.BattleNormalVector * distance + Vector3.up * CameraHeight;
			if (CameraHeighWithTarget)
			{
				center += Vector3.up * CameraHeight;
			}

			return (position, center);
		}

		// Fit the default viewer camera before it smooths and blends its target.
		private void FitViewerFlight(ref Vector3 center, ref float distance)
		{
			FramingFlight = false;
			var viewer = CombatViewer.Instance;
			if (!viewer || viewer.Record == null ||
				!viewer.Settings || viewer.Settings.CameraStyle != 0 || !Switch || Switch[CameraPosition.SideNear] != this) return;
			var actors = CombatWorld.Instance?.Characters;
			if (actors == null || !actors[0] || !actors[1] || !Switch.MainCamera) return;
			float span = 0, low = float.PositiveInfinity, high = float.NegativeInfinity;
			for (int side = 0; side < 2; side++)
			{
				var actor = actors[side];
				float y = actor.transform.position.y;
				float height = actor.GetTall();
				low = Mathf.Min(low, y);
				if (actor.Builder.Appearance.IsFlying && actor.Joint?.c_ride_loc)
				{
					float width = actor.ViewerWingspan();
					span = Mathf.Max(span, width);
					float saddle = actor.Joint.c_ride_loc.position.y - y;
					// Leave room for ordinary wing beats without chasing the saddle.
					height = Mathf.Max(Mathf.Max(height * 2.1f, width * .62f), saddle + height);
				}
				high = Mathf.Max(high, y + height);
			}
			if (span <= 0) return;
			FramingFlight = true;
			center.y = (low + high) * .5f;
			float vertical = (high - low) * .5f + .35f;
			float horizontal = PosData.BattleDistance * .5f + span * .45f;
			float slope = Mathf.Tan(VCam.m_Lens.FieldOfView * Mathf.Deg2Rad * .5f);
			float radius = Mathf.Max(vertical, horizontal / Switch.MainCamera.aspect);
			distance = Mathf.Max(distance, radius / slope + span * .45f);
		}

		public override void CheckUsable(bool isRoutine)
		{
			if (!IsActiveVCam)
			{
				MoveQuick = true;
				UpdatePosition(false);
			}

			if (MaxDistance < PosData.BattleDistance)
			{
				if (CombatViewer.Instance == null || CombatViewer.Instance.Settings.CameraStyle != 0)
				{
					IsUsable = false;
					return;
				}
			}

			if (CheckCollision() || CheckObstacle(0, true, 1.5f, false))
			{
				IsUsable = false;
				return;
			}

			IsUsable = true;
		}

		public override int[] GetCameraTargets()
		{
			return new int[2]
			{
				0,
				1
			};
		}

		public CameraControllerSide()
		{
		}
	}
}
