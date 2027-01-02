namespace Combat
{
	// The fighter slots and equipment loaded for one CombatWorld. A different
	// take only swaps an animation. A different fighter needs its own rig.
	internal sealed class ViewerStage
	{
		private readonly CombatViewer viewer;
		private readonly CombatWorld world;
		private readonly int distance;
		// A scripted attack can require a different cast. Preserve the lead
		// fighters' positions without keeping the old world alive.
		internal sealed class Placement
		{
			internal readonly FXZ[] Marks = new FXZ[2];
			internal readonly FXZ[] Last = new FXZ[2];
			internal bool CustomGap;
		}
		private readonly Placement placement;
		private readonly string[] names = new string[2];
		private readonly CharacterAppearance[] appearances = new CharacterAppearance[2];
		private readonly bool reusable;

		internal ViewerStage(CombatViewer viewer, CombatWorld world)
		{
			this.viewer = viewer;
			this.world = world;
			distance = world.Record.MapDistance;
			placement = viewer.ResumePlacement ?? new Placement { CustomGap = viewer.ActiveAction?.StartingGap > 0 };
			reusable = viewer.PreloadViewerActions && world.FSMBuilder is FSMBuilderStandard &&
				world.ChainAttackers == null && !world.Characters[2] && !world.Characters[3];
			for (int side = 0; side < 2; side++)
			{
				names[side] = viewer.ActiveAction?.SlotFor(side) ?? Side.ToName(side);
				appearances[side] = Appearance(side);
				if (viewer.ResumePlacement == null && world.Characters[side])
					placement.Marks[side] = world.Characters[side].Pos2D;
			}
		}

		private CharacterAppearance Appearance(int side) =>
			viewer.transform.Find(names[side])?.GetComponent<CharacterBuilder>()?.Appearance;

		// The playlist starts another fight after defeat or a successful
		// Break. Check the outcome, not just the selected attack's name.
		public bool Ended => world && (world.Record.GameStatus[0].IsDead || world.Record.GameStatus[1].IsDead ||
			world.Record.GameStatus[0].IsStun || world.Record.GameStatus[1].IsStun);
		private bool CanContinue => world && world.Characters[0] && world.Characters[1] && !Ended;
		public bool Ready => reusable && CanContinue;

		internal Placement SavePositions(ViewerAction next)
		{
			if (next == null || !CanContinue || !Matches(next)) return null;
			for (int side = 0; side < 2; side++)
				placement.Last[side] = world.Characters[side].Pos2D;
			return placement;
		}

		public bool Matches(ViewerAction request)
		{
			// A fixed opening gap starts a fresh fight. On replay discard marks
			// from a staged exchange even if the first row uses automatic spacing.
			if (request.StartingGap > 0 || (placement.CustomGap && viewer.Playback.NextStartsPass) ||
				distance != viewer.CombatRange) return false;
			for (int side = 0; side < 2; side++)
				if (names[side] != request.SlotFor(side) || appearances[side] != Appearance(side)) return false;
			return true;
		}

		public bool Waiting(ViewerAction request)
		{
			if (request == null || !request.Playing || !request.Exchange || !Ready) return CombatWorld.IsRunning;
			var next = request.Continuous ? viewer.Playback.FollowUp : null;
			// The turn changes on the actual hit, never on a dummy hit or
			// the earlier dodge cue. Only the next attacker's lane must be free.
			if (request.HitPassed && next != null && Matches(next))
				return world.Characters[next.AttackSide].FSM.CurrentState != null ||
					next.ChangingActiveSlot(world.Characters, false);
			if (CombatWorld.IsRunning) return true;
			// A last row can also become the last one during a live edit.
			// Finish its recovery before the loop hold or Play again.
			if (viewer.NextAction == null)
				return Recovering(world.Characters[0]) || Recovering(world.Characters[1]);
			return request.Continuous && (!world.Characters[0].IsIdle || !world.Characters[1].IsIdle);
		}

		private static bool Recovering(Character actor)
		{
			var animator = actor.BodyAnimator;
			if (!animator || !animator.isActiveAndEnabled) return false;
			var state = animator.GetCurrentAnimatorStateInfo(0);
			if (state.fullPathHash == Hash.Idle || state.fullPathHash == Hash.RelaxLoop) return false;
			return animator.IsInTransition(0) || (!state.loop && state.normalizedTime < 1f);
		}

		public void Begin(ViewerAction request)
		{
			// Keep knockback and dodges between attacks. Restore the original
			// spacing once per pass so a loop cannot drift across the stage.
			if (viewer.Playback.StartsPass)
			{
				for (int side = 0; side < 2; side++)
					world.Characters[side].Move.WarpTo(placement.Marks[side]);
				for (int side = 0; side < 2; side++)
					world.Characters[side].Turn.SetToEnemy();
				if (CameraManager.Instance) CameraManager.Instance.Stabilize();
			}
			world.ContinueViewerFight(request, viewer.Playback.StartsPass);
		}

		// A defeated stage is never reused. Keep its last frame available for
		// inspection without letting WinLoop repeat while the queue is finished.
		internal void HoldEnding()
		{
			if (!Ended) return;
			for (int side = 0; side < 2; side++)
			{
				var actor = world.Characters[side];
				if (!actor || !actor.Timespace || !actor.BodyAnimator) continue;
				actor.Timespace.PerAnimationPlaybackRate = 0f;
				actor.SetPlaybackRate(0f);
			}
		}

		public void Settle(bool keepMotion)
		{
			for (int side = 0; side < 2; side++)
			{
				var actor = world.Characters[side];
				// IsIdle also means "can cancel". Let the controller blend out
				// of attacks and reactions instead of cutting to frame zero.
				if (!keepMotion) actor.PlayIdleNormalInstant();
				actor.Turn.TurnToEnemy();
			}
		}
	}
}
