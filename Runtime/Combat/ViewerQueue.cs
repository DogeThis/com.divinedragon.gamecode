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
		// A preview failure belongs to this pass, never to the authored sequence.
		// Keep it editable, let the remaining rows play and stop before repeating.
		private readonly Dictionary<ViewerAction, string> failures = new Dictionary<ViewerAction, string>();
		public string Failure(ViewerAction row) => failures.TryGetValue(row, out var message) ? message : null;

		public IReadOnlyList<ViewerAction> Rows => rows;
		public ViewerAction PlayingRow { get; private set; }
		public ViewerAction Current { get; private set; }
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
		public int Version { get; private set; }
		public int Remaining => rows.Count - started.Count;
		public bool WillLoop => Loop && failures.Count == 0 && rows.Count > 0 && Remaining == 0;
		public bool CanReplay => Current == null && rows.Count > 0 && Remaining == 0;
		public bool HasPlayed(ViewerAction row) => row != PlayingRow && started.Contains(row);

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

		public void Replace(IEnumerable<ViewerAction> source, bool repeat)
		{
			var copies = new List<ViewerAction>();
			foreach (var item in source) copies.Add(item.Snapshot());
			rows.Clear();
			rows.AddRange(copies);
			started.Clear();
			failures.Clear();
			PlayingRow = null;
			loop = repeat;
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
			nextStartsPass = true;
		}

		public void Begin()
		{
			if (Current != null) throw new InvalidOperationException("An exchange is already playing.");
			PlayingRow = Next;
			if (PlayingRow == null) return;
			StartsPass = nextStartsPass;
			nextStartsPass = false;
			started.Add(PlayingRow);
			Current = PlayingRow.Snapshot();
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
			if (Remaining != 0) return;
			nextStartsPass = true;
			if (WillLoop) started.Clear();
		}
	}
}
