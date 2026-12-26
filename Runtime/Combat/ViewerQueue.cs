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
		public IReadOnlyList<ViewerAction> Rows => rows;
		public ViewerAction PlayingRow { get; private set; }
		public ViewerAction Current { get; private set; }
		public bool Loop { get; set; }
		public int Version { get; private set; }
		public int Remaining => rows.Count - started.Count;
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
			Version++;
		}

		public void Remove(ViewerAction request)
		{
			if (!rows.Remove(request)) return;
			started.Remove(request);
			if (PlayingRow == request) PlayingRow = null;
			Version++;
		}

		public void SetPartner(ViewerAction request, int choice)
		{
			if (rows.Contains(request)) request.SetPartner(choice);
		}

		public void Move(ViewerAction request, ViewerAction destination)
		{
			int from = rows.IndexOf(request);
			int to = rows.IndexOf(destination);
			if (from < 0 || to < 0 || from == to) return;
			rows.RemoveAt(from);
			rows.Insert(to, request);
			Version++;
		}

		public void Clear()
		{
			rows.Clear();
			started.Clear();
			PlayingRow = null;
			Loop = false;
			Version++;
		}

		public void Replay()
		{
			if (CanReplay) started.Clear();
		}

		public void Begin()
		{
			if (Current != null) throw new InvalidOperationException("An exchange is already playing.");
			PlayingRow = Next;
			if (PlayingRow == null) return;
			started.Add(PlayingRow);
			Current = PlayingRow.Snapshot();
		}

		public void Finish(bool played)
		{
			if (Current == null) return;
			if (!played) Remove(PlayingRow);
			Current = PlayingRow = null;
			if (Loop && Remaining == 0) started.Clear();
		}
	}
}
