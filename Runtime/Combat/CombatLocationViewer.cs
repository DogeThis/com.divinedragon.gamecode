namespace Combat
{
	public class CombatLocationViewer : BaseCombatLocation
	{
		protected override int RoughPosCount
		{
			get
			{
				return 1;
			}
		}

		protected override int PatternCount
		{
			get
			{
				return 1;
			}
		}

		public CombatLocationViewer(CombatRecord record) : base(record)
		{
		}

		protected override void SetRoughPos(int tryCount)
		{
			var viewer = CombatViewer.Instance;
			for (int i = 0; i < 2; i++)
			{
				var t = viewer.transform.Find(Side.ToName(i));
				if (t == null)
				{
					continue;
				}

				RoughPos[i] = viewer.ResumePlacement != null
					? Record.GameStatus[i].WorldPos : (FXZ)t.position.ToXHZ();
				if (Side.IsMaster(i))
				{
					// A queued emblem uses the lead fighter's mark on the stage, but its own flight settings.
					var slot = Record.Preview == null ? t : viewer.transform.Find(viewer.PreviewSlot(Record.Preview, i));
					CharacterBuilder builder = slot.GetComponent<CharacterBuilder>();
					IsFlying[i] = builder.Appearance.IsFlying;
					CanFly[i] = IsFlying[i] || App.AssetTable.PresetNames[builder.ViewerPresetIndex].StartsWith("エンゲージ");
				}
			}
			// Only set the physical gap at setup. MapDistance still controls the
			// weapon style. Without an override, keep the normal viewer marks for
			// melee and use the game's shooting distance for ranged attacks.
			if (viewer.ActiveAction == null || viewer.ResumePlacement != null) return;
			int requested = viewer.ActiveAction.StartingGap;
			if (requested == 0 && !Record.CombatStyle.Any(CombatStyle.Shoot)) return;
			FXZ center = (RoughPos[0] + RoughPos[1]) * 0.5f;
			FXZ axis = RoughPos[1] - RoughPos[0];
			float gap = requested > 0 ? requested :
				App.Map.CellToWorld(UnityEngine.Mathf.Min(Record.MapDistance, 3)) - App.Map.CellToWorld(0);
			if (axis.isZero && requested == 0) return;
			if (axis.isZero) axis = new FXZ(1f, 0f);
			FXZ half = axis.normalized * (gap * 0.5f);
			if ((center - half).SampleHeight() < -80f || (center + half).SampleHeight() < -80f)
			{
				if (requested > 0) throw new System.InvalidOperationException("No ground at this starting distance. Try a smaller gap.");
				return;
			}
			RoughPos[0] = Record.GameStatus[0].WorldPos = center - half;
			RoughPos[1] = Record.GameStatus[1].WorldPos = center + half;
		}

		protected override void SetBattlePatern(int pattern)
		{
			OutPos[0] = RoughPos[0];
			OutPos[1] = RoughPos[1];
		}

		protected override void CalcLocation()
		{
			if ((Record.CombatStyle & (CombatStyle.ChainAttack | CombatStyle.ChainGuard)) != 0)
			{
				return;
			}

			if (CanFly[0] && CanFly[1])
			{
				OutPos[0].y = GetHeightForFly(OutPos[0], StandardFlyingHight);
				OutPos[1].y = GetHeightForFly(OutPos[1], StandardFlyingHight);
				SetFlying[0] = true;
				SetFlying[1] = true;
				return;
			}

			bool enemyBrawl = false;
			bool playerBrawl = false;
			foreach (Phase phase in Record.PhaseArray)
			{
				if (phase.IsPlayerSideAttack)
				{
					playerBrawl |= Record.GameStatus[0].Appearance.IsBrawl;
				}

				if (phase.IsEnemySideAttack)
				{
					enemyBrawl |= Record.GameStatus[1].Appearance.IsBrawl;
				}
			}

			if (enemyBrawl || playerBrawl)
			{
				AboidStep();
				return;
			}

			if (IsFlying[0])
			{
				OutPos[0].y = GetHeightForFly(OutPos[0], StandardFlyingHight);
				SetFlying[0] = true;
			}

			if (IsFlying[1])
			{
				OutPos[1].y = GetHeightForFly(OutPos[1], StandardFlyingHight);
				SetFlying[1] = true;
			}
		}
	}
}
