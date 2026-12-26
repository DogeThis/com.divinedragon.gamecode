namespace Combat
{
	// The fighter slots and equipment loaded for one CombatWorld. A different
	// take only swaps an animation. A different fighter needs its own rig.
	internal sealed class ViewerStage
	{
		private readonly CombatViewer viewer;
		private readonly CombatWorld world;
		private readonly int distance;
		private readonly FXZ[] marks = new FXZ[2];
		private readonly string[] names = new string[2];
		private readonly CharacterAppearance[] appearances = new CharacterAppearance[2];
		private readonly bool reusable;

		internal ViewerStage(CombatViewer viewer, CombatWorld world)
		{
			this.viewer = viewer;
			this.world = world;
			distance = viewer.Settings.MapDistance;
			reusable = viewer.PreloadViewerActions && world.FSMBuilder is FSMBuilderStandard &&
				world.ChainAttackers == null && !world.Characters[2] && !world.Characters[3];
			for (int side = 0; side < 2; side++)
			{
				names[side] = viewer.ActiveAction?.SlotFor(side) ?? Side.ToName(side);
				appearances[side] = Appearance(side);
				if (world.Characters[side]) marks[side] = world.Characters[side].Pos2D;
			}
		}

		private CharacterAppearance Appearance(int side) =>
			viewer.transform.Find(names[side])?.GetComponent<CharacterBuilder>()?.Appearance;

		public bool Ready => reusable && world && world.Characters[0] && world.Characters[1] &&
			!world.Record.GameStatus[0].IsDead && !world.Record.GameStatus[1].IsDead;

		public bool Matches(ViewerAction request)
		{
			if (distance != viewer.Settings.MapDistance) return false;
			for (int side = 0; side < 2; side++)
				if (names[side] != request.SlotFor(side) || appearances[side] != Appearance(side)) return false;
			return true;
		}

		public void Begin(ViewerAction request)
		{
			// Keep knockback and dodges between attacks. Restore the original
			// spacing once per pass so a loop cannot drift across the stage.
			if (viewer.Playback.StartsPass)
			{
				for (int side = 0; side < 2; side++)
					world.Characters[side].Move.WarpTo(marks[side]);
				for (int side = 0; side < 2; side++)
					world.Characters[side].Turn.SetToEnemy();
				if (CameraManager.Instance) CameraManager.Instance.Stabilize();
			}
			world.ContinueViewerFight(request);
		}

		public void Idle()
		{
			for (int side = 0; side < 2; side++)
			{
				var actor = world.Characters[side];
				actor.PlayIdleNormalInstant();
				actor.Turn.TurnToEnemy();
			}
		}
	}
}
