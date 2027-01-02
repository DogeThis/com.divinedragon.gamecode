namespace Combat.SituationConverter
{
	public class ConvertInterrupt : BaseConverter
	{
		private CameraPosition MainCamera { get; set; }
		private (bool, bool) MainInverse { get; set; }
		private CameraPosition InterruptCamera { get; set; }

		public ConvertInterrupt(CameraDataSet data) : base(data)
		{
			MainCamera = CameraPosition.NoSpecific;
			MainInverse = (false, false);
			InterruptCamera = CameraPosition.NoSpecific;
		}

		private CameraPosition ReturnCamera()
		{
			var camera = DataSet.Switch.CurrentCamera;
			// A flying critical can interrupt the viewer's opening blend.
			// Return to the destination camera when the critical ends.
			if (camera == CameraPosition.Transition && CombatViewer.Instance &&
				DataSet.Record != null && DataSet.Record == CombatViewer.Instance.Record &&
				DataSet.Switch[camera] is BaseTransitionCameraController transition && transition.TargetCamera &&
				transition.TargetCamera.Positions?.Count > 0)
				return transition.TargetCamera.Positions[0];
			return camera;
		}

		public override CameraPosition Convert(CameraSituation situation, string arg)
		{
			bool finish = false;
			if (situation < (CameraSituation)33)
			{
				if (situation == CameraSituation.EnterDamage)
				{
					if ((InterruptCamera == CameraPosition.CriticalPlayer1 || InterruptCamera == CameraPosition.Selfie) && (MainCamera == CameraPosition.CrosscutPlayer || MainCamera == CameraPosition.CrosscutEnemy || MainCamera == CameraPosition.FullFigureEnemy || MainCamera == CameraPosition.FullFigurePlayer))
					{
						MainInverse = (false, false);
						InterruptCamera = CameraPosition.NoSpecific;
						MainCamera = CameraPosition.NoSpecific;
					}
				}
				else if (situation == CameraSituation.SignalStart)
				{
					InterruptCamera = NameToPosition(arg);
					if (MainCamera == CameraPosition.NoSpecific)
					{
						MainCamera = ReturnCamera();
						if (MainCamera == CameraPosition.NoSpecific)
						{
							return InterruptCamera;
						}
					}

					if (DataSet.Switch[MainCamera] != null)
					{
						MainInverse = DataSet.Switch[MainCamera].GetInverse();
					}
				}
				else if (situation == CameraSituation.SignalStop)
				{
					finish = true;
				}
			}
			else if (situation > CameraSituation.SkillStop)
			{
				if (situation == CameraSituation.FinInterrupt || situation == CameraSituation.Unusable)
				{
					finish = true;
				}
			}
			else if (situation != CameraSituation.SkillStart)
			{
				if (situation == CameraSituation.SkillStop)
				{
					finish = true;
				}
			}
			else
			{
				if (MainCamera == CameraPosition.NoSpecific)
				{
					MainCamera = ReturnCamera();
				}

				if (MainCamera != CameraPosition.NoSpecific && DataSet.Switch[MainCamera] != null)
				{
					MainInverse = DataSet.Switch[MainCamera].GetInverse();
				}

				if (!Side.IsPlayerSide(DataSet.Record.CurrentPhase.AttackSide))
				{
					if (MainCamera == CameraPosition.BehindPlayer)
					{
						InterruptCamera = CameraPosition.FullFigureEnemy;
						return InterruptCamera;
					}

					InterruptCamera = CameraPosition.BehindPlayer;
					return InterruptCamera;
				}

				if (MainCamera == CameraPosition.BehindEnemy)
				{
					InterruptCamera = CameraPosition.FullFigurePlayer;
					return InterruptCamera;
				}

				InterruptCamera = CameraPosition.BehindEnemy;
				return InterruptCamera;
			}

			if (!finish)
			{
				return InterruptCamera;
			}

			CameraPosition result = CameraPosition.NoSpecific;
			if (InterruptCamera != CameraPosition.NoSpecific)
			{
				CameraPosition pos = MainCamera;
				if (pos != CameraPosition.NoSpecific && DataSet.Switch.CurrentCamera == InterruptCamera)
				{
					result = pos;
					if (DataSet.Switch[pos] != null)
					{
						(bool, bool) inverse = MainInverse;
						DataSet.Switch[pos].SetInverse(inverse.Item1, inverse.Item2);
					}
				}
			}

			MainInverse = (false, false);
			InterruptCamera = CameraPosition.NoSpecific;
			MainCamera = CameraPosition.NoSpecific;
			return result;
		}
	}
}
