using System;
using System.Collections.Generic;

namespace Combat
{
	// Owned by a single Play Mode viewer. Only pending requests can be moved or removed.
	internal sealed class ViewerQueue
	{
		private readonly List<ViewerAction> pending = new List<ViewerAction>();
		public IReadOnlyList<ViewerAction> Pending => pending;
		public ViewerAction Current { get; private set; }
		public ViewerAction Next => pending.Count == 0 ? null : pending[0];
		public bool Loop { get; set; }
		public int Version { get; private set; }

		public void Add(ViewerAction request)
		{
			if (request == null) throw new ArgumentNullException(nameof(request));
			pending.Add(request);
			Version++;
		}

		public void Remove(ViewerAction request)
		{
			if (pending.Remove(request)) Version++;
		}

		// Address both ends of the drag by identity. The next exchange may have
		// started while the user was dragging, changing all the row numbers.
		public void Move(ViewerAction request, ViewerAction destination)
		{
			int from = pending.IndexOf(request);
			int to = pending.IndexOf(destination);
			if (from < 0 || to < 0 || from == to) return;
			pending.RemoveAt(from);
			pending.Insert(to, request);
			Version++;
		}

		public void Clear()
		{
			pending.Clear();
			Loop = false;
			Version++;
		}

		public void Begin()
		{
			if (Current != null) throw new InvalidOperationException("An exchange is already playing.");
			Current = Next;
			if (Current != null) Remove(Current);
		}

		public void Finish(bool played)
		{
			if (Current == null) return;
			if (Loop && played) Add(Current);
			Current = null;
			Version++;
		}
	}
}
