using System;
using System.Collections.Generic;

namespace Combat
{
	// The rows stay put during playback. Track this pass by identity so dragging a
	// row across the playhead can neither skip it nor make it play twice.
	internal sealed class ViewerQueue
	{
		private readonly List<ViewerAction> rows = new List<ViewerAction>();
		private readonly HashSet<ViewerAction> started = new HashSet<ViewerAction>();
		private bool nextStartsPass = true;
		// Zero follows the viewer, including playlists saved before range was
		// configurable. A live edit takes effect when the next pass starts.
		private int range, passRange;
		public int Range
		{
			get => range;
			set { if (range != value) { range = value; Changed(); } }
		}
		internal int SelectedRange(int fallback) => range > 0 ? range : fallback;
		internal int CombatRange(int fallback) => passRange > 0 ? passRange : SelectedRange(fallback);
		// A preview failure belongs to this pass, never to the authored sequence.
		// Keep it editable, let the remaining rows play and stop before repeating.
		private readonly Dictionary<ViewerAction, string> failures = new Dictionary<ViewerAction, string>();
		public string Failure(ViewerAction row) => failures.TryGetValue(row, out var message) ? message : null;

		public IReadOnlyList<ViewerAction> Rows => rows;
		public ViewerAction PlayingRow { get; private set; }
		public ViewerAction Current { get; private set; }
		// A temporary exercise can test an indirect state, such as Ready,
		// before the first exchange has bound its attack and reaction.
		internal IReadOnlyList<ViewerAction> ExerciseClips { get; set; }
		internal int SoloSide { get; set; } = -1;
		private bool loop;
		public bool Loop
		{
			get => loop;
			set { if (loop != value) { loop = value; Changed(); } }
		}
		public event Action Edited;
		private void Changed()
		{
			Version++;
			Edited?.Invoke();
		}
		public bool StartsPass { get; private set; }
		internal bool NextStartsPass => nextStartsPass;
		public int Version { get; private set; }
		public int Remaining => rows.Count - started.Count;
		public bool WillLoop => Loop && failures.Count == 0 && rows.Count > 0 && Remaining == 0;
		public bool CanReplay => Current == null && rows.Count > 0 && Remaining == 0;
		public bool HasPlayed(ViewerAction row) => row != PlayingRow && started.Contains(row);
		// Look ahead without starting a row. Edits stay live until the actual
		// turn change. Loading a new playlist is always a new fight.
		internal ViewerAction NextExchange
		{
			get
			{
				if (nextStartsPass || Current == null || !Current.Exchange || Current.Finisher ||
					(Current.AttackDetails & Phase.Detail.Break) != 0) return null;
				var next = Next;
				if (next == null || next.StartingGap > 0 || !next.Exchange || next.RequiresScript || Current.SlotFor(0) != next.SlotFor(0) ||
					Current.SlotFor(1) != next.SlotFor(1)) return null;
				return next;
			}
		}

		internal ViewerAction FollowUp
		{
			get
			{
				var next = NextExchange;
				return next != null && Current.CanOverlap && next.CanOverlap ? next : null;
			}
		}

		public ViewerAction Next
		{
			get
			{
				if (Remaining == 0) return null;
				foreach (var row in rows)
					if (!started.Contains(row)) return row;
				return null;
			}
		}

		public void Add(ViewerAction request)
		{
			if (request == null) throw new ArgumentNullException(nameof(request));
			rows.Add(request);
			Changed();
		}

		public void Remove(ViewerAction request)
		{
			if (!rows.Remove(request)) return;
			started.Remove(request);
			failures.Remove(request);
			if (PlayingRow == request) PlayingRow = null;
			Changed();
		}

		public void SetPartner(ViewerAction request, int choice)
		{
			Edit(request, r => r.SetPartner(choice));
		}

		public void Edit(ViewerAction request, Action<ViewerAction> edit)
		{
			if (!rows.Contains(request)) return;
			edit(request);
			failures.Remove(request);
			Changed();
		}

		public void SwapSides()
		{
			foreach (var row in rows) row.Swap();
			failures.Clear();
			Changed();
		}

		public void Duplicate(ViewerAction request)
		{
			int index = rows.IndexOf(request);
			if (index < 0) return;
			rows.Insert(index + 1, request.Snapshot());
			Changed();
		}

		public void Move(ViewerAction request, ViewerAction destination)
		{
			int from = rows.IndexOf(request);
			int to = rows.IndexOf(destination);
			if (from < 0 || to < 0 || from == to) return;
			rows.RemoveAt(from);
			rows.Insert(to, request);
			Changed();
		}

		public void Clear() => Replace(Array.Empty<ViewerAction>(), false);

		public void Replace(IEnumerable<ViewerAction> source, bool repeat, int tiles = 0)
		{
			var copies = new List<ViewerAction>();
			foreach (var item in source) copies.Add(item.Snapshot());
			rows.Clear();
			rows.AddRange(copies);
			started.Clear();
			failures.Clear();
			PlayingRow = null;
			ExerciseClips = null;
			SoloSide = -1;
			loop = repeat;
			range = tiles;
			if (Current == null) passRange = 0;
			nextStartsPass = true;
			Changed();
		}

		public void Replay()
		{
			if (CanReplay) Rewind();
		}

		public void Rewind()
		{
			Current = PlayingRow = null;
			if (failures.Count > 0) Version++;
			failures.Clear();
			started.Clear();
			passRange = 0;
			nextStartsPass = true;
		}

		public void Begin(int defaultRange = 1)
		{
			if (Current != null) throw new InvalidOperationException("An exchange is already playing.");
			PlayingRow = Next;
			if (PlayingRow == null) return;
			StartsPass = nextStartsPass;
			if (StartsPass) passRange = SelectedRange(defaultRange);
			nextStartsPass = false;
			started.Add(PlayingRow);
			Current = PlayingRow.Snapshot();
			// Only a single-target With opponent test can stage a cue. Keep
			// this out of saved rows, comparisons and hand-authored sequences.
			if (rows.Count == 1 && ExerciseClips?.Count == 1)
				Current.SetExercise(ExerciseClips[0]);
#if UNITY_EDITOR
			Current.Trace = new ViewerTrace();
#endif
		}

		public void Finish(bool played, string error = null)
		{
			if (Current == null) return;
			if (!played && PlayingRow != null)
			{
				failures[PlayingRow] = error ?? ("Could not play " + Current.Action + ". Check both fighters and their clips.");
				Version++;
			}
			Current = PlayingRow = null;
			// Reordering or deleting a playing row can change its index and the
			// contents of started. Only an exhausted playlist ends this pass.
			if (nextStartsPass) passRange = 0; // Replaced while the old row was playing.
			if (Remaining != 0) return;
			passRange = 0;
			nextStartsPass = true;
			if (WillLoop) started.Clear();
		}
	}
}
