using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace App
{
	internal struct UnitEnum
	{
		public struct Enumerator : IEnumerator<Unit>, IEnumerator, IDisposable
		{
			private Force.Type[] m_Types;
			private int m_Index;
			private Unit m_Next;
			private Unit m_Current;
			object IEnumerator.Current
			{
				[MethodImpl((MethodImplOptions)256)]
				get
				{
					return m_Current;
				}
			}

			public Unit Current
			{
				[MethodImpl((MethodImplOptions)256)]
				get
				{
					return m_Current;
				}
			}

			public Enumerator(params Force.Type[] types)
			{
				m_Types = types;
				m_Index = 0;
				m_Next = null;
				m_Current = null;
			}

			public void Dispose()
			{
				m_Next = null;
				m_Current = null;
			}

			[MethodImpl((MethodImplOptions)256)]
			public bool MoveNext()
			{
				m_Current = m_Next;
				if (m_Current == null)
				{
					do
					{
						if (m_Index >= m_Types.Length)
						{
							m_Next = null;
							return m_Current != null;
						}

						m_Current = UnitPool.GetForce((int)m_Types[m_Index]).First;
						m_Index++;
					}
					while (m_Current == null);
				}

				m_Next = m_Current.Next;
				return m_Current != null;
			}

			[MethodImpl((MethodImplOptions)256)]
			public void Reset()
			{
				m_Index = 0;
				m_Next = null;
				m_Current = null;
			}
		}

		public struct TargetEnumerator : IEnumerable<Unit>, IEnumerable, IEnumerator<Unit>, IEnumerator, IDisposable
		{
			public Unit Current
			{
				[MethodImpl((MethodImplOptions)256)]
				get
{return default;}			}

			object IEnumerator.Current
			{
				[MethodImpl((MethodImplOptions)256)]
				get
{return default;}			}

			public void Dispose()
{}
			[MethodImpl((MethodImplOptions)256)]
			public bool MoveNext()
{return default;}
			[MethodImpl((MethodImplOptions)256)]
			public void Reset()
{}
			IEnumerator<Unit> IEnumerable<Unit>.GetEnumerator()
{yield break;}
			IEnumerator IEnumerable.GetEnumerator()
{yield break;}		}

		private static readonly UnitEnum s_OnMapForce;
		// The viewer initializes UnitPool during a fight. A later Alear lookup
		// can enumerate the active forces even after returning to Edit Mode.
		private static readonly UnitEnum s_UsedForce = new UnitEnum
		{
			m_Types = new[] { Force.Type.Player, Force.Type.Enemy, Force.Type.Ally, Force.Type.Absent,
				Force.Type.Dead, Force.Type.Lost, Force.Type.Temporary }
		};
		private static readonly UnitEnum s_F1stForce;
		private static readonly UnitEnum s_F2ndForce;
		private static readonly UnitEnum s_F3rdForce;
		private static readonly UnitEnum s_SortieForce;
		private static readonly UnitEnum s_AbsentForce;
		private static readonly UnitEnum s_DeadForce;
		private static readonly UnitEnum s_LostForce;
		private static readonly UnitEnum s_Temporary;
		private static readonly UnitEnum s_SamePlayerForce;
		private static readonly UnitEnum s_F1and2Force;
		private static readonly UnitEnum s_F2and3Force;
		private static readonly UnitEnum s_F1and3Force;
		private static readonly UnitEnum s_NullForce;
		private static readonly TargetEnumerator s_TargetEnumerator;
		private static readonly UnitEnum[] s_ForceMask;
		private Force.Type[] m_Types;

		[MethodImpl((MethodImplOptions)256)]
		public static UnitEnum GetUsedForce()
		{
			return s_UsedForce;
		}

		[MethodImpl((MethodImplOptions)256)]
		public static UnitEnum Get(Force.Type type)
		{
			switch (type)
			{
				case Force.Type.Player:
					return s_F1stForce;
				case Force.Type.Enemy:
					return s_F2ndForce;
				case Force.Type.Ally:
					return s_F3rdForce;
				case Force.Type.Absent:
					return s_AbsentForce;
				case Force.Type.Dead:
					return s_DeadForce;
				case Force.Type.Lost:
					return s_LostForce;
				case Force.Type.Temporary:
					return s_Temporary;
				default:
					return s_NullForce;
			}
		}

		public Enumerator GetEnumerator()
		{
			return new Enumerator(m_Types);
		}
	}
}
