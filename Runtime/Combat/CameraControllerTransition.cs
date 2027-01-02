using System;
using App;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal.Custom;

namespace Combat
{
	[Serializable]
	[DisallowMultipleComponent]
	public class CameraControllerTransition : BaseTransitionCameraController
	{
		[Header("カメラの軌道(行き)")]
		public AnimationCurve StartCurve;
		[Header("カメラの軌道(帰り)")]
		public AnimationCurve ReturnCurve;
		[Header("回転開始タイミング(行き)")]
		[Range(0f, 1f)]
		[Tooltip("遷移前後でカメラの角度が大きく違う時にカメラの回転を開始する高さ (0は降下開始時、1は降下終了時)")]
		public float RotateStartHeightStart;
		[Range(0f, 1f)]
		[Header("回転開始タイミング(帰り)")]
		[Tooltip("遷移前後でカメラの角度が大きく違う時にカメラの回転を開始する高さ (0は降下開始時、1は降下終了時)")]
		public float RotateStartHeightReturn;
		private Vector3 SourceFollow { get; set; }
		private Vector3 SourceLookAt { get; set; }
		private float SourceFov { get; set; }
		private float TargetSSS { get; set; }
		private float DetourDegree { get; set; }

		private bool m_DoRotateTarget;
		private bool m_FramedFlight;
		private CustomRadialBlur m_RdialBlur;
		private float WaitProgress;
		protected override float TransitionTimeStart
		{
			get
			{
				return StartCurve.keys[StartCurve.keys.Length - 1].time;
			}
		}

		protected override float TransitionTimeReturn
		{
			get
			{
				return ReturnCurve.keys[ReturnCurve.keys.Length - 1].time;
			}
		}

		private float TargetFov
		{
			get
			{
				return Kaneko.GetFov(TargetCamera.VCam);
			}
		}

		private void Start()
		{
			Phase = TransitonPhase.MapCam;
			SourceCamera = MapCamera.GetCamera();
			Volume[] volumes = UnityEngine.Object.FindObjectsOfType<Volume>();
			foreach (Volume volume in volumes)
			{
				if (volume.name == "PostProcess_Combat")
				{
					volume.profile.TryGet<CustomRadialBlur>(out m_RdialBlur);
				}
			}
		}

		internal override void StartTransition(BaseCameraController nextCam)
		{
			ProgressTime = 0f;
			m_FramedFlight = false;
			GetSourceInfo();
			ChangeTaget(nextCam);
			Phase = TransitonPhase.Start;
			MoveQuick = true;
		}

		internal override void ChangeTaget(BaseCameraController nextCam)
		{
			if (!(TargetCamera == nextCam) && !(nextCam == null))
			{
				if ((object)TargetCamera != null)
				{
					TargetCamera.Deactivate();
				}

				TargetCamera = nextCam;
				TargetCamera.Activate();
				TargetCamera.MoveQuick = true;
				TargetCamera.UpdatePosition(false);
				TargetSSS = nextCam.SSS;
				CheckDetour();
			}
		}

		internal override void ReturnTransition(BaseCameraController currentCam)
		{
			while (currentCam.GetType() == typeof(BaseTransitionCameraController))
			{
				currentCam = ((BaseTransitionCameraController)currentCam).TargetCamera;
			}

			TargetCamera = currentCam;
			TargetSSS = currentCam.SSS;
			GetSourceInfo();
			ProgressTime = TransitionTimeReturn;
			CheckDetour();
			Phase = TransitonPhase.Return;
			VCam.m_Priority = 10000;
		}

		internal override (Vector3, Vector3) GetPositionInfo()
		{
			if (TargetCamera == null)
			{
				return (Follow.position, LookAt.position);
			}

			(Vector3, Vector3) info = (Vector3.zero, Vector3.zero);
			switch (Phase)
			{
				case TransitonPhase.Start:
					if (!m_FramedFlight) GetSourceInfo();
					info = ZoomInCameraPos();
					break;
				case TransitonPhase.Wait:
					info = WaitCameraPos();
					break;
				case TransitonPhase.Change:
					info = ChangeCameraPos();
					break;
				case TransitonPhase.Return:
					info = ZoomOutCameraPos();
					break;
				default:
					info = (SourceFollow, SourceLookAt);
					break;
			}

			return (info.Item1, info.Item2);
		}

		public override void CheckUsable(bool isRoutine)
		{
			if ((Phase == TransitonPhase.Wait || Phase == TransitonPhase.Change) && !(TargetCamera == null) && PosData.IsCharacterLoadFinished)
			{
				IsUsable = false;
				return;
			}

			IsUsable = true;
		}

		private (Vector3, Vector3) ZoomInCameraPos()
		{
			float transitionTime = TransitionTimeStart;
			ProgressTime += GameTime.UnscaledDeltaTime;
			if (transitionTime <= ProgressTime)
			{
				ProgressTime = transitionTime;
				TransitonPhase nextPhase = TransitonPhase.Wait;
				if (PosData.IsCharacterLoadFinished)
				{
					nextPhase = TransitonPhase.Change;
				}

				Phase = nextPhase;
			}

			if (!m_DoRotateTarget && Progress > 0.8f && !PosData.IsCharacterLoadFinished)
			{
				m_DoRotateTarget = true;
			}

			if (m_DoRotateTarget)
			{
				float distance = (LookAt.position - Follow.position).magnitude;
				float sign = Mathf.Sign(DetourDegree);
				WaitProgress += 0.02f;
				TargetCamera.RotateByTransition = sign * 45f / distance * Mathf.Sin(WaitProgress);
			}

			if (Progress < 0.7f)
			{
				TargetCamera.Stabilize();
			}

			TargetCamera.UpdatePosition(false);
			Vector3 targetFollow = TargetCamera.Follow.position;
			Vector3 targetLookAt = TargetCamera.LookAt.position;
			// Mounts can finish loading after StartTransition. Align the opening
			// overview once, before blending toward the moving side camera.
			if (!m_FramedFlight && TargetCamera is CameraControllerSide side && side.FramingFlight)
			{
				SourceFollow += targetLookAt - SourceLookAt;
				SourceLookAt = targetLookAt;
				m_FramedFlight = true;
			}
			float weight = 1f - StartCurve.Evaluate(ProgressTime);
			SetCameraSetting(weight);
			Vector3 sourceFollow = GetFixedSourceFollow(weight, RotateStartHeightStart);
			float inverse = 1f - weight;
			return (targetFollow * weight + sourceFollow * inverse, targetLookAt * weight + SourceLookAt * inverse);
		}

		private (Vector3, Vector3) WaitCameraPos()
		{
			float distance = (LookAt.position - Follow.position).magnitude;
			float sign = Mathf.Sign(DetourDegree);
			WaitProgress += 0.02f;
			TargetCamera.RotateByTransition = sign * 45f / distance * Mathf.Sin(WaitProgress);
			TargetCamera.Stabilize();
			TargetCamera.UpdatePosition(false);
			return (TargetCamera.Follow.position, TargetCamera.LookAt.position);
		}

		private (Vector3, Vector3) ChangeCameraPos()
		{
			return (VCam.Follow.position, VCam.LookAt.position);
		}

		private (Vector3, Vector3) ZoomOutCameraPos()
		{
			GetSourceInfo();
			float time = ProgressTime - GameTime.UnscaledDeltaTime;
			if (time <= 0f)
			{
				time = 0f;
			}

			ProgressTime = time;
			TargetCamera.UpdatePosition(false);
			Vector3 targetFollow = TargetCamera.Follow.position;
			Vector3 targetLookAt = TargetCamera.LookAt.position;
			float weight = ReturnCurve.Evaluate(ProgressTime);
			SetCameraSetting(weight);
			Vector3 sourceFollow = GetFixedSourceFollow(weight, RotateStartHeightReturn);
			Vector3 follow = sourceFollow + (targetFollow - sourceFollow) * Mathf.Clamp01(weight);
			Vector3 lookAt = SourceLookAt + (targetLookAt - SourceLookAt) * Mathf.Clamp01(weight);
			return (follow, lookAt);
		}

		public override void Stabilize()
		{
			if (!(TargetCamera is BaseTransitionCameraController))
			{
				TargetCamera.Stabilize();
			}
		}

		public override void Deactivate()
		{
			ProgressTime = TransitionTimeReturn;
			Phase = TransitonPhase.Change;
			if (m_RdialBlur != null)
			{
				m_RdialBlur.intensity.value = 0f;
			}

			if (Collider != null)
			{
				Collider.enabled = true;
				Collider.m_CameraRadius = 0.6f;
			}
		}

		private void GetSourceInfo()
		{
			if (CombatViewer.Instance != null)
			{
				SourceFollow = new Vector3(0f, 19f, -27f);
				SourceLookAt = Vector3.zero;
				SourceFov = 35f;
				return;
			}

			Transform sourceTransform = SourceCamera.transform;
			Vector3 position = sourceTransform.position;
			SourceFollow = position;
			Vector3 direction = sourceTransform.forward;
			string[] layerNames = new string[2]
			{
				"Height_Low",
				"Height_Over"
			};
			int layerMask = LayerMask.GetMask(layerNames);
			RaycastHit hit;
			if (Physics.Raycast(position, direction, out hit, 512f, layerMask))
			{
				SourceLookAt = hit.point;
			}
			else
			{
				Vector3 cursorPos = MapCursor.GetPos();
				Vector3 forward = sourceTransform.forward;
				Vector3 follow = SourceFollow;
				Vector3 offset = sourceTransform.forward * (SourceFollow.y - cursorPos.y);
				if (forward.y == 0f)
				{
					SourceLookAt = follow - offset;
				}
				else
				{
					SourceLookAt = follow - offset / sourceTransform.forward.y;
				}
			}

			SourceFov = Kaneko.GetFov(sourceTransform);
		}

		private void SetCameraSetting(float t)
		{
			float progress = Progress;
			var camera = Camera.main;
			ViewMode.SetTransition(camera, progress);
			// The viewer has no map units to stand in for the combat models.
			// Show the approach without advancing the camera or physics clock.
			var viewer = CombatViewer.Instance;
			if (camera && progress <= ViewMode.ModeThreshold && viewer && viewer.Record != null && Layer.Shift.Renderer >= 0 &&
				(viewer.Record.CombatStyle.Any(CombatStyle.Dive) ||
				TargetCamera is CameraControllerSide side && side.FramingFlight))
				camera.cullingMask |= 1 << Layer.Shift.Renderer;
			VCam.m_Lens.FieldOfView = Mathf.Lerp(SourceFov, Kaneko.GetFov(TargetCamera.VCam), t);
			SSS = Mathf.Lerp(0f, TargetSSS, t);
			TargetCamera.SSS = 0f;
			float blur;
			if (ViewMode.ModeThreshold <= progress)
			{
				blur = 1f - progress;
			}
			else
			{
				blur = progress / ViewMode.ModeThreshold;
			}

			float threshold = ViewMode.ModeThreshold;
			if (m_RdialBlur != null)
			{
				m_RdialBlur.intensity.value = Mathf.Pow(blur / (1f - threshold), 4f);
				m_RdialBlur.sampleCount.value = 16;
			}

			if (Collider != null)
			{
				if (!(progress >= 0.85f))
				{
					Collider.enabled = false;
					return;
				}

				bool hasCollider = TargetCamera.Collider != null;
				Collider.enabled = hasCollider;
				if (hasCollider)
				{
					Collider.m_CameraRadius = Mathf.Lerp(0f, 0.6f, (progress + -0.85f) / 0.14999998f);
				}
			}
		}

		private void CheckDetour()
		{
			Vector3 sourceDirection = new Vector3(SourceLookAt.x - SourceFollow.x, 0f, SourceLookAt.z - SourceFollow.z);
			Vector3 lookAtPos = TargetCamera.LookAt.position;
			Vector3 followPos = TargetCamera.Follow.position;
			Vector3 targetDirection = new Vector3(lookAtPos.x - followPos.x, 0f, lookAtPos.z - followPos.z);
			DetourDegree = Vector3.SignedAngle(sourceDirection, targetDirection, Vector3.up);
		}

		private Vector3 GetFixedSourceFollow(float trans, float rotHeight)
		{
			if (!(trans < rotHeight) && !(Mathf.Abs(DetourDegree) < 60f))
			{
				float rate = Curve.Calc(Curve.Type.Accel, 0f, 1f, trans - rotHeight, 1f - rotHeight, 2);
				Quaternion rotation = Quaternion.Euler(0f, rate * DetourDegree, 0f);
				Vector3 rotated = rotation * (SourceFollow - SourceLookAt);
				return rotated + SourceLookAt;
			}

			return SourceFollow;
		}

		private void RotateTargetFollow()
		{
			float distance = (LookAt.position - Follow.position).magnitude;
			float sign = Mathf.Sign(DetourDegree);
			WaitProgress += 0.02f;
			TargetCamera.RotateByTransition = sign * 45f / distance * Mathf.Sin(WaitProgress);
		}

		public override int[] GetCameraTargets()
		{
			return new int[0];
		}

		public CameraControllerTransition()
		{
		}
	}
}
