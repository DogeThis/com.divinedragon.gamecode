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
			UnityEngine.Vector3 pos = default(UnityEngine.Vector3);
			for (int i = 0; i < 2; i++)
			{
				var t = CombatViewer.Instance.transform.Find(Side.ToName(i));
				if (t == null)
				{
					continue;
				}

				UnityEngine.Vector3 position = t.transform.position;
				pos = position.ToXHZ();
				RoughPos[i] = pos;
				if (Side.IsMaster(i))
				{
					// A queued emblem uses the lead fighter's mark on the stage, but its own flight settings.
					var slot = Record.Preview == null ? t : CombatViewer.Instance.transform.Find(Record.Preview.SlotFor(i));
					CharacterBuilder builder = slot.GetComponent<CharacterBuilder>();
					IsFlying[i] = builder.Appearance.IsFlying;
					CanFly[i] = IsFlying[i] || App.AssetTable.PresetNames[builder.ViewerPresetIndex].StartsWith("エンゲージ");
				}
			}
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
