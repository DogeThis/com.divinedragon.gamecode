using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Combat
{
	public sealed class CharacterAnimset : IDisposable
	{
		public PreloadAnims PreloadAnims { get; set; } = (Combat.PreloadAnims)long.MaxValue;

		private AnimatorOverrideController BodyDAOC;
		private AnimatorOverrideController RideDAOC;
		internal bool Owns(AnimatorOverrideController controller) => controller && controller == BodyDAOC;
		private AnimAsset Attack1;
		private AnimAsset Attack1R;
		private AnimAsset Attack2;
		private AnimAsset Attack2R;
		private AnimAsset Attack3;
		private AnimAsset Attack3R;
		private AnimAsset Attack4;
		private AnimAsset Attack4R;
		private AnimAsset Attack5;
		private AnimAsset Attack5R;
		private AnimAsset AttackC;
		private AnimAsset AttackCR;
		private AnimAsset AttackT;
		private AnimAsset AttackTR;
		private AnimAsset DamageHigh;
		private AnimAsset DamageHighR;
		private AnimAsset DamageMidB;
		private AnimAsset DamageMidBR;
		private AnimAsset DamageMidDU;
		private AnimAsset DamageMidDUR;
		private AnimAsset DamageMidUD;
		private AnimAsset DamageMidUDR;
		private AnimAsset DieB;
		private AnimAsset DieBR;
		private AnimAsset DieL;
		private AnimAsset DieLR;
		private AnimAsset DieR;
		private AnimAsset DieRR;
		private AnimAsset Dive;
		private AnimAsset DiveR;
		private AnimAsset Engage1;
		private AnimAsset Engage1R;
		private AnimAsset Engage2;
		private AnimAsset Engage2R;
		private AnimAsset Engage3;
		private AnimAsset Engage3R;
		private AnimAsset EvasionB;
		private AnimAsset EvasionBR;
		private AnimAsset EvasionL;
		private AnimAsset EvasionLR;
		private AnimAsset EvasionR;
		private AnimAsset EvasionRR;
		private AnimAsset Guard;
		private AnimAsset GuardR;
		private AnimAsset HoveringLoop;
		private AnimAsset HoveringLoopR;
		private AnimAsset IdleDying;
		private AnimAsset IdleDyingR;
		private AnimAsset IdleNormal;
		private AnimAsset IdleNormalR;
		private AnimAsset ParryL;
		private AnimAsset ParryLR;
		private AnimAsset ParryR;
		private AnimAsset ParryRR;
		private AnimAsset Ready;
		private AnimAsset ReadyR;
		private AnimAsset RelaxLoop;
		private AnimAsset RelaxLoopR;
		private AnimAsset Repelled;
		private AnimAsset RepelledR;
		private AnimAsset RunLoop;
		private AnimAsset RunLoopR;
		private AnimAsset RunStart;
		private AnimAsset RunStartR;
		private AnimAsset Special1;
		private AnimAsset Special1R;
		private AnimAsset Start;
		private AnimAsset StartR;
		private AnimAsset Win;
		private AnimAsset WinR;
		private AnimAsset WinLoop;
		private AnimAsset WinLoopR;
		public bool HasWinAsStandingDie
		{
			get
			{
				if (Win && DieB == null && DieL == null)
				{
					return DieR == null;
				}

				return false;
			}
		}

		public bool CanBeSmashed
		{
			get
			{
				if (DamageHigh != null)
				{
					return !(DamageHigh.Name == "uAnim_Sdp0AF-Mg1_c551_DamageHigh");
				}

				return false;
			}
		}

		public static implicit operator bool (CharacterAnimset a)
		{
			return a != null;
		}

		public void Dispose()
		{
			if (Attack1)
			{
				Attack1.Dispose();
				Attack1 = null;
			}

			if (Attack1R)
			{
				Attack1R.Dispose();
				Attack1R = null;
			}

			if (Attack2)
			{
				Attack2.Dispose();
				Attack2 = null;
			}

			if (Attack2R)
			{
				Attack2R.Dispose();
				Attack2R = null;
			}

			if (Attack3)
			{
				Attack3.Dispose();
				Attack3 = null;
			}

			if (Attack3R)
			{
				Attack3R.Dispose();
				Attack3R = null;
			}

			if (Attack4)
			{
				Attack4.Dispose();
				Attack4 = null;
			}

			if (Attack4R)
			{
				Attack4R.Dispose();
				Attack4R = null;
			}

			if (Attack5)
			{
				Attack5.Dispose();
				Attack5 = null;
			}

			if (Attack5R)
			{
				Attack5R.Dispose();
				Attack5R = null;
			}

			if (AttackC)
			{
				AttackC.Dispose();
				AttackC = null;
			}

			if (AttackCR)
			{
				AttackCR.Dispose();
				AttackCR = null;
			}

			if (AttackT)
			{
				AttackT.Dispose();
				AttackT = null;
			}

			if (AttackTR)
			{
				AttackTR.Dispose();
				AttackTR = null;
			}

			if (DamageHigh)
			{
				DamageHigh.Dispose();
				DamageHigh = null;
			}

			if (DamageHighR)
			{
				DamageHighR.Dispose();
				DamageHighR = null;
			}

			if (DamageMidB)
			{
				DamageMidB.Dispose();
				DamageMidB = null;
			}

			if (DamageMidBR)
			{
				DamageMidBR.Dispose();
				DamageMidBR = null;
			}

			if (DamageMidDU)
			{
				DamageMidDU.Dispose();
				DamageMidDU = null;
			}

			if (DamageMidDUR)
			{
				DamageMidDUR.Dispose();
				DamageMidDUR = null;
			}

			if (DamageMidUD)
			{
				DamageMidUD.Dispose();
				DamageMidUD = null;
			}

			if (DamageMidUDR)
			{
				DamageMidUDR.Dispose();
				DamageMidUDR = null;
			}

			if (DieB)
			{
				DieB.Dispose();
				DieB = null;
			}

			if (DieBR)
			{
				DieBR.Dispose();
				DieBR = null;
			}

			if (DieL)
			{
				DieL.Dispose();
				DieL = null;
			}

			if (DieLR)
			{
				DieLR.Dispose();
				DieLR = null;
			}

			if (DieR)
			{
				DieR.Dispose();
				DieR = null;
			}

			if (DieRR)
			{
				DieRR.Dispose();
				DieRR = null;
			}

			if (Dive)
			{
				Dive.Dispose();
				Dive = null;
			}

			if (DiveR)
			{
				DiveR.Dispose();
				DiveR = null;
			}

			if (Engage1)
			{
				Engage1.Dispose();
				Engage1 = null;
			}

			if (Engage1R)
			{
				Engage1R.Dispose();
				Engage1R = null;
			}

			if (Engage2)
			{
				Engage2.Dispose();
				Engage2 = null;
			}

			if (Engage2R)
			{
				Engage2R.Dispose();
				Engage2R = null;
			}

			if (Engage3)
			{
				Engage3.Dispose();
				Engage3 = null;
			}

			if (Engage3R)
			{
				Engage3R.Dispose();
				Engage3R = null;
			}

			if (EvasionB)
			{
				EvasionB.Dispose();
				EvasionB = null;
			}

			if (EvasionBR)
			{
				EvasionBR.Dispose();
				EvasionBR = null;
			}

			if (EvasionL)
			{
				EvasionL.Dispose();
				EvasionL = null;
			}

			if (EvasionLR)
			{
				EvasionLR.Dispose();
				EvasionLR = null;
			}

			if (EvasionR)
			{
				EvasionR.Dispose();
				EvasionR = null;
			}

			if (EvasionRR)
			{
				EvasionRR.Dispose();
				EvasionRR = null;
			}

			if (Guard)
			{
				Guard.Dispose();
				Guard = null;
			}

			if (GuardR)
			{
				GuardR.Dispose();
				GuardR = null;
			}

			if (HoveringLoop)
			{
				HoveringLoop.Dispose();
				HoveringLoop = null;
			}

			if (HoveringLoopR)
			{
				HoveringLoopR.Dispose();
				HoveringLoopR = null;
			}

			if (IdleDying)
			{
				IdleDying.Dispose();
				IdleDying = null;
			}

			if (IdleDyingR)
			{
				IdleDyingR.Dispose();
				IdleDyingR = null;
			}

			if (IdleNormal)
			{
				IdleNormal.Dispose();
				IdleNormal = null;
			}

			if (IdleNormalR)
			{
				IdleNormalR.Dispose();
				IdleNormalR = null;
			}

			if (ParryL)
			{
				ParryL.Dispose();
				ParryL = null;
			}

			if (ParryLR)
			{
				ParryLR.Dispose();
				ParryLR = null;
			}

			if (ParryR)
			{
				ParryR.Dispose();
				ParryR = null;
			}

			if (ParryRR)
			{
				ParryRR.Dispose();
				ParryRR = null;
			}

			if (Ready)
			{
				Ready.Dispose();
				Ready = null;
			}

			if (ReadyR)
			{
				ReadyR.Dispose();
				ReadyR = null;
			}

			if (RelaxLoop)
			{
				RelaxLoop.Dispose();
				RelaxLoop = null;
			}

			if (RelaxLoopR)
			{
				RelaxLoopR.Dispose();
				RelaxLoopR = null;
			}

			if (Repelled)
			{
				Repelled.Dispose();
				Repelled = null;
			}

			if (RepelledR)
			{
				RepelledR.Dispose();
				RepelledR = null;
			}

			if (RunLoop)
			{
				RunLoop.Dispose();
				RunLoop = null;
			}

			if (RunLoopR)
			{
				RunLoopR.Dispose();
				RunLoopR = null;
			}

			if (RunStart)
			{
				RunStart.Dispose();
				RunStart = null;
			}

			if (RunStartR)
			{
				RunStartR.Dispose();
				RunStartR = null;
			}

			if (Special1)
			{
				Special1.Dispose();
				Special1 = null;
			}

			if (Special1R)
			{
				Special1R.Dispose();
				Special1R = null;
			}

			if (Start)
			{
				Start.Dispose();
				Start = null;
			}

			if (StartR)
			{
				StartR.Dispose();
				StartR = null;
			}

			if (Win)
			{
				Win.Dispose();
				Win = null;
			}

			if (WinR)
			{
				WinR.Dispose();
				WinR = null;
			}

			if (WinLoop)
			{
				WinLoop.Dispose();
				WinLoop = null;
			}

			if (WinLoopR)
			{
				WinLoopR.Dispose();
				WinLoopR = null;
			}

			if (BodyDAOC)
			{
				Kaneko.Destroy(BodyDAOC);
				BodyDAOC = null;
			}

			if (RideDAOC)
			{
				Kaneko.Destroy(RideDAOC);
				RideDAOC = null;
			}
		}

		public CharacterAnimset()
		{
			PreloadAnims = (Combat.PreloadAnims)long.MaxValue;
		}

		public CharacterAnimset(List<string> animsetNames, WeaponStyle weaponStyle)
			: this(animsetNames, weaponStyle, null) { }

		internal CharacterAnimset(List<string> animsetNames, WeaponStyle weaponStyle, ViewerAnimSet replacement)
		{
			var names = InsertNML(animsetNames, weaponStyle.ToNML(), name => replacement?.Find(name) != null || HasRow(name));
			foreach (string name in names)
			{
				// Even a set with no bindings replaces the final entry. Its
				// blanks inherit only from the rows we actually loaded before it.
				ApplyRow(name, replacement?.Find(name));
			}
		}

		public void Override(string animsetName) => ApplyRow(animsetName, null);

		// Apply just this clip to the fight's private character. Preserve
		// all game rows, the assigned custom set and its main take.
		internal void ApplyExercise(ViewerAction target)
		{
			if (!target.Clip || FindAssetPair(target.Action).Item1?.Asset == target.Clip) return;
			var binding = new ViewerAnimSet.Binding { Action = target.Action, Clip = target.Clip };
			ApplyRow(null, new ViewerAnimSet { Bindings = new[] { binding } });
		}

		private void ApplyRow(string animsetName, ViewerAnimSet animations)
		{
			// An empty row reuses the game's slot and hash mapping without a database entry.
			string setTitle = null;
			AnimSetDB row = animations == null ? App.StructData<AnimSetDB>.TryGet(animsetName) : new AnimSetDB();
			if (row != null)
			{
				if (animations == null) setTitle = animsetName.Substring(0, animsetName.Length - 1);
				applyCell(ref Attack1, "Attack1", row.Attack1, 0x12fbdca6);
				applyCell(ref Attack2, "Attack2", row.Attack2, -0x740d72e4);
				applyCell(ref Attack3, "Attack3", row.Attack3, -0x30a4276);
				applyCell(ref Attack4, "Attack4", row.Attack4, 0x62912829);
				applyCell(ref Attack5, "Attack5", row.Attack5, 0x159618bf);
				applyCell(ref AttackC, "AttackC", row.AttackC, -0x530f334a);
				applyCell(ref AttackT, "AttackT", row.AttackT, 0x2f234971);
				applyCell(ref DamageHigh, "DamageHigh", row.DamageHigh, 0x5a9948eb);
				applyCell(ref DamageMidB, "DamageMidB", row.DamageMidB, -0x622edd34);
				applyCell(ref DamageMidDU, "DamageMidDU", row.DamageMidDU, 0xd16b2c9);
				applyCell(ref DamageMidUD, "DamageMidUD", row.DamageMidUD, 0x347fb12b);
				applyCell(ref DieB, "DieB", row.DieB, -0x24ecfa2b);
				applyCell(ref DieL, "DieL", row.DieL, 0x3cab28d2);
				applyCell(ref DieR, "DieR", row.DieR, -0x395bea4f);
				applyCell(ref Dive, "Dive", row.Dive, 0x1ff6f12c);
				applyCell(ref Engage1, "Engage1", row.Engage1, -0x5cc4eb8);
				applyCell(ref Engage2, "Engage2", row.Engage2, 0x633ae0f2);
				applyCell(ref Engage3, "Engage3", row.Engage3, 0x143dd064);
				applyCell(ref EvasionB, "EvasionB", row.EvasionB, 0x7a0e730a);
				applyCell(ref EvasionL, "EvasionL", row.EvasionL, -0x6249a1f3);
				applyCell(ref EvasionR, "EvasionR", row.EvasionR, 0x67b9636e);
				applyCell(ref Guard, "Guard", row.Guard, -0x14608cb6);
				applyCell(ref HoveringLoop, "HoveringLoop", row.HoveringLoop, 0x47b10ddc);
				applyCell(ref ParryL, "ParryL", row.ParryL, 0xdf942c7);
				applyCell(ref ParryR, "ParryR", row.ParryR, -0x809805c);
				applyCell(ref Ready, "Ready", row.Ready, 0x6c18e529);
				applyCell(ref RelaxLoop, "RelaxLoop", row.RelaxLoop, -0x46e4d33a);
				applyCell(ref Repelled, "Repelled", row.Repelled, 0x790d6c2a);
				applyCell(ref RunLoop, "RunLoop", row.RunLoop, -0x64cbc30a);
				applyCell(ref RunStart, "RunStart", row.RunStart, -0x73d05908);
				applyCell(ref Special1, "Special1", row.Special1, -0x56203bfa);
				applyCell(ref Start, "Start", row.Start, -0x240bcaf7);
				applyCell(ref Win, "Win", row.Win, 0x2e14b7ef);
				applyCell(ref WinLoop, "WinLoop", row.WinLoop, -0x42e72e4f);
				applyCell(ref IdleDying, "IdleDying", row.IdleDying, 0x55694079);
				applyCell(ref IdleNormal, "IdleNormal", row.IdleNormal, 0x55694079);
			}

			void applyCell(ref AnimAsset aa, string clipName, string cellValue, int hash)
			{
				if (animations != null)
				{
					foreach (var binding in animations.Bindings)
					{
						if (binding.Action != clipName) continue;
						if (binding.Clear)
							aa = null;
						else if (binding.Clip != null)
						{
							aa ??= new AnimAsset();
							aa.SetNameAndHash(binding.Clip.name, hash, binding.Clip);
#if UNITY_EDITOR
							aa.Source = (animsetName, null);
#endif
						}
						break;
					}
					return;
				}
				if (Kaneko.IsNull(cellValue))
				{
					return;
				}

				if (cellValue != "null")
				{
					if (aa == null)
					{
						aa = new AnimAsset();
					}

					aa.SetNameAndHash(complement(clipName, cellValue), hash);
#if UNITY_EDITOR
					aa.Source = (animsetName, cellValue);
#endif
				}
				else
				{
					aa = null;
				}
			}

			string complement(string clipName, string cellValue)
			{
				if (Kaneko.IsNull(cellValue))
				{
					return "";
				}

				StrOpe result;
				int length = cellValue.IndexOf('=');
				if (length < 0)
				{
					result = StrOpe.i + "uAnim_";
					clipName = cellValue;
				}
				else
				{
					int cellLength = cellValue.Length;
					if (cellLength == 1)
					{
						result = StrOpe.i + "uAnim_";
						result = result + setTitle;
					}
					else
					{
						if (length == 0)
						{
							result = StrOpe.i + "uAnim_" + setTitle;
							clipName = cellValue.Substring(1);
							return result + clipName;
						}

						if (length != cellLength - 1)
						{
							return "";
						}

						result = StrOpe.i + "uAnim_" + cellValue.Substring(0, length);
						result = result + "_";
					}
				}

				result = result + clipName;
				return result;
			}
		}

		public void MaskUnusedAnims(PreloadAnims f)
		{
			if (f.not(PreloadAnims.Engage1))
			{
				f |= PreloadAnims.RelaxLoop | PreloadAnims.IdleNormal | PreloadAnims.IdleDying;
				if (f.has(PreloadAnims.Attack1 | PreloadAnims.Attack2 | PreloadAnims.Attack3 | PreloadAnims.Attack4 | PreloadAnims.Attack5 | PreloadAnims.AttackC | PreloadAnims.AttackT))
				{
					f |= PreloadAnims.RunStart | PreloadAnims.RunLoop | PreloadAnims.EvasionB;
				}

				if (f.has(PreloadAnims.DamageHigh | PreloadAnims.DamageMidB | PreloadAnims.DamageMidDU | PreloadAnims.DamageMidUD | PreloadAnims.DieB | PreloadAnims.DieL | PreloadAnims.DieR | PreloadAnims.EvasionB | PreloadAnims.EvasionL | PreloadAnims.EvasionR | PreloadAnims.Guard | PreloadAnims.ParryL | PreloadAnims.ParryR))
				{
					f |= PreloadAnims.Ready | PreloadAnims.Guard;
				}

				if (f.has(PreloadAnims.RunStart))
				{
					f |= PreloadAnims.RunLoop;
				}

				if (f.has(PreloadAnims.Win))
				{
					f |= PreloadAnims.WinLoop;
				}
			}

			if (f.not(PreloadAnims.Attack1))
			{
				Attack1 = null;
				Attack1R = null;
			}

			if (f.not(PreloadAnims.Attack2))
			{
				Attack2 = null;
				Attack2R = null;
			}

			if (f.not(PreloadAnims.Attack3))
			{
				Attack3 = null;
				Attack3R = null;
			}

			if (f.not(PreloadAnims.Attack4))
			{
				Attack4 = null;
				Attack4R = null;
			}

			if (f.not(PreloadAnims.Attack5))
			{
				Attack5 = null;
				Attack5R = null;
			}

			if (f.not(PreloadAnims.AttackC))
			{
				AttackC = null;
				AttackCR = null;
			}

			if (f.not(PreloadAnims.AttackT))
			{
				AttackT = null;
				AttackTR = null;
			}

			if (f.not(PreloadAnims.DamageHigh))
			{
				DamageHigh = null;
				DamageHighR = null;
			}

			if (f.not(PreloadAnims.DamageMidB))
			{
				DamageMidB = null;
				DamageMidBR = null;
			}

			if (f.not(PreloadAnims.DamageMidDU))
			{
				DamageMidDU = null;
				DamageMidDUR = null;
			}

			if (f.not(PreloadAnims.DamageMidUD))
			{
				DamageMidUD = null;
				DamageMidUDR = null;
			}

			if (f.not(PreloadAnims.DieB))
			{
				DieB = null;
				DieBR = null;
			}

			if (f.not(PreloadAnims.DieL))
			{
				DieL = null;
				DieLR = null;
			}

			if (f.not(PreloadAnims.DieR))
			{
				DieR = null;
				DieRR = null;
			}

			if (f.not(PreloadAnims.Dive))
			{
				Dive = null;
				DiveR = null;
			}

			if (f.not(PreloadAnims.Engage1))
			{
				Engage1 = null;
				Engage1R = null;
			}

			if (f.not(PreloadAnims.Engage2))
			{
				Engage2 = null;
				Engage2R = null;
			}

			if (f.not(PreloadAnims.Engage3))
			{
				Engage3 = null;
				Engage3R = null;
			}

			if (f.not(PreloadAnims.EvasionB))
			{
				EvasionB = null;
				EvasionBR = null;
			}

			if (f.not(PreloadAnims.EvasionL))
			{
				EvasionL = null;
				EvasionLR = null;
			}

			if (f.not(PreloadAnims.EvasionR))
			{
				EvasionR = null;
				EvasionRR = null;
			}

			if (f.not(PreloadAnims.Guard))
			{
				Guard = null;
				GuardR = null;
			}

			if (f.not(PreloadAnims.HoveringLoop))
			{
				HoveringLoop = null;
				HoveringLoopR = null;
			}

			if (f.not(PreloadAnims.IdleDying))
			{
				IdleDying = null;
				IdleDyingR = null;
			}

			if (f.not(PreloadAnims.IdleNormal))
			{
				IdleNormal = null;
				IdleNormalR = null;
			}

			if (f.not(PreloadAnims.ParryL))
			{
				ParryL = null;
				ParryLR = null;
			}

			if (f.not(PreloadAnims.ParryR))
			{
				ParryR = null;
				ParryRR = null;
			}

			if (f.not(PreloadAnims.Ready))
			{
				Ready = null;
				ReadyR = null;
			}

			if (f.not(PreloadAnims.RelaxLoop))
			{
				RelaxLoop = null;
				RelaxLoopR = null;
			}

			if (f.not(PreloadAnims.Repelled))
			{
				Repelled = null;
				RepelledR = null;
			}

			if (f.not(PreloadAnims.RunLoop))
			{
				RunLoop = null;
				RunLoopR = null;
			}

			if (f.not(PreloadAnims.RunStart))
			{
				RunStart = null;
				RunStartR = null;
			}

			if (f.not(PreloadAnims.Special1))
			{
				Special1 = null;
				Special1R = null;
			}

			if (f.not(PreloadAnims.Start))
			{
				Start = null;
				StartR = null;
			}

			if (f.not(PreloadAnims.Win))
			{
				Win = null;
				WinR = null;
			}

			if (f.not(PreloadAnims.WinLoop))
			{
				WinLoop = null;
				WinLoopR = null;
			}
		}

#if UNITY_EDITOR
		internal bool OtherIdleUses(string action, AnimationClip clip) =>
			(action == "IdleDying" ? IdleNormal : IdleDying)?.Asset == clip;

		// Capture the last binding that actually supplied this body clip.
		// A later blank keeps the binding. A clear discards the asset with it.
		internal (string row, string action, string cell) SourceOf(int hash, AnimationClip observed)
		{
			if (!observed) return default;
			string action = Hash.ToName(hash).Trim();
			if (hash == Hash.Idle)
			{
				bool normal = IdleNormal?.Asset == observed;
				bool dying = IdleDying?.Asset == observed;
				if (normal == dying) return default;
				action = normal ? "IdleNormal" : "IdleDying";
			}
			else if (hash == Hash.Engage1 && Engage1 == null) action = "Engage2";
			var asset = FindAssetPair(action).Item1;
			if (asset == null || asset.Asset != observed) return default;
			return (asset.Source.Row, action, asset.Source.Cell);
		}
#endif

		private (AnimAsset, AnimAsset) FindAssetPair(string keyword)
		{
			switch (keyword)
			{
				case "Attack1":
					return (Attack1, Attack1R);
				case "Attack2":
					return (Attack2, Attack2R);
				case "Attack3":
					return (Attack3, Attack3R);
				case "Attack4":
					return (Attack4, Attack4R);
				case "Attack5":
					return (Attack5, Attack5R);
				case "AttackC":
					return (AttackC, AttackCR);
				case "AttackT":
					return (AttackT, AttackTR);
				case "DamageHigh":
					return (DamageHigh, DamageHighR);
				case "DamageMidB":
					return (DamageMidB, DamageMidBR);
				case "DamageMidDU":
					return (DamageMidDU, DamageMidDUR);
				case "DamageMidUD":
					return (DamageMidUD, DamageMidUDR);
				case "DieB":
					return (DieB, DieBR);
				case "DieL":
					return (DieL, DieLR);
				case "DieR":
					return (DieR, DieRR);
				case "Dive":
					return (Dive, DiveR);
				case "Engage1":
					return (Engage1, Engage1R);
				case "Engage2":
					return (Engage2, Engage2R);
				case "Engage3":
					return (Engage3, Engage3R);
				case "EvasionB":
					return (EvasionB, EvasionBR);
				case "EvasionL":
					return (EvasionL, EvasionLR);
				case "EvasionR":
					return (EvasionR, EvasionRR);
				case "Guard":
					return (Guard, GuardR);
				case "HoveringLoop":
					return (HoveringLoop, HoveringLoopR);
				case "IdleDying":
					return (IdleDying, IdleDyingR);
				case "IdleNormal":
					return (IdleNormal, IdleNormalR);
				case "ParryL":
					return (ParryL, ParryLR);
				case "ParryR":
					return (ParryR, ParryRR);
				case "Ready":
					return (Ready, ReadyR);
				case "RelaxLoop":
					return (RelaxLoop, RelaxLoopR);
				case "Repelled":
					return (Repelled, RepelledR);
				case "RunLoop":
					return (RunLoop, RunLoopR);
				case "RunStart":
					return (RunStart, RunStartR);
				case "Special1":
					return (Special1, Special1R);
				case "Start":
					return (Start, StartR);
				case "Win":
					return (Win, WinR);
				case "WinLoop":
					return (WinLoop, WinLoopR);
				default:
					return (null, null);
			}
		}

		public void LoadAsync()
		{
			MaskUnusedAnims(PreloadAnims);
			load(Attack1, ref Attack1R);
			load(Attack2, ref Attack2R);
			load(Attack3, ref Attack3R);
			load(Attack4, ref Attack4R);
			load(Attack5, ref Attack5R);
			load(AttackC, ref AttackCR);
			load(AttackT, ref AttackTR);
			load(DamageHigh, ref DamageHighR);
			load(DamageMidB, ref DamageMidBR);
			load(DamageMidDU, ref DamageMidDUR);
			load(DamageMidUD, ref DamageMidUDR);
			load(DieB, ref DieBR);
			load(DieL, ref DieLR);
			load(DieR, ref DieRR);
			load(Dive, ref DiveR);
			load(Engage1, ref Engage1R);
			load(Engage2, ref Engage2R);
			load(Engage3, ref Engage3R);
			load(EvasionB, ref EvasionBR);
			load(EvasionL, ref EvasionLR);
			load(EvasionR, ref EvasionRR);
			load(Guard, ref GuardR);
			load(HoveringLoop, ref HoveringLoopR);
			load(IdleDying, ref IdleDyingR);
			load(IdleNormal, ref IdleNormalR);
			load(ParryL, ref ParryLR);
			load(ParryR, ref ParryRR);
			load(Ready, ref ReadyR);
			load(RelaxLoop, ref RelaxLoopR);
			load(Repelled, ref RepelledR);
			load(RunLoop, ref RunLoopR);
			load(RunStart, ref RunStartR);
			load(Special1, ref Special1R);
			load(Start, ref StartR);
			load(Win, ref WinR);
			load(WinLoop, ref WinLoopR);
			static void load(AnimAsset body, ref AnimAsset ride)
			{
				// A project clip is already bound and may have no game address.
				if (body && !body.HasProjectClip)
				{
					body.LoadAsync();
					if (AnimName.IsRide(body.Name))
					{
						string name = body.Name;
						ride = new AnimAsset(StrOpe.i + name.Substring(0, 11) + "R" + name.Substring(12));
						if (!ride.FileExists())
						{
							AnimAsset current = ride;
							string rideName = current.Name;
							current.Name = StrOpe.i + rideName.Substring(0, 18) + "000" + rideName.Substring(21);
						}

						ride.LoadAsync();
					}
				}
			}
		}

		public bool IsLoading()
		{
			if (Attack1 && Attack1.IsLoading())
			{
				return true;
			}

			if (Attack1R && Attack1R.IsLoading())
			{
				return true;
			}

			if (Attack2 && Attack2.IsLoading())
			{
				return true;
			}

			if (Attack2R && Attack2R.IsLoading())
			{
				return true;
			}

			if (Attack3 && Attack3.IsLoading())
			{
				return true;
			}

			if (Attack3R && Attack3R.IsLoading())
			{
				return true;
			}

			if (Attack4 && Attack4.IsLoading())
			{
				return true;
			}

			if (Attack4R && Attack4R.IsLoading())
			{
				return true;
			}

			if (Attack5 && Attack5.IsLoading())
			{
				return true;
			}

			if (Attack5R && Attack5R.IsLoading())
			{
				return true;
			}

			if (AttackC && AttackC.IsLoading())
			{
				return true;
			}

			if (AttackCR && AttackCR.IsLoading())
			{
				return true;
			}

			if (AttackT && AttackT.IsLoading())
			{
				return true;
			}

			if (AttackTR && AttackTR.IsLoading())
			{
				return true;
			}

			if (DamageHigh && DamageHigh.IsLoading())
			{
				return true;
			}

			if (DamageHighR && DamageHighR.IsLoading())
			{
				return true;
			}

			if (DamageMidB && DamageMidB.IsLoading())
			{
				return true;
			}

			if (DamageMidBR && DamageMidBR.IsLoading())
			{
				return true;
			}

			if (DamageMidDU && DamageMidDU.IsLoading())
			{
				return true;
			}

			if (DamageMidDUR && DamageMidDUR.IsLoading())
			{
				return true;
			}

			if (DamageMidUD && DamageMidUD.IsLoading())
			{
				return true;
			}

			if (DamageMidUDR && DamageMidUDR.IsLoading())
			{
				return true;
			}

			if (DieB && DieB.IsLoading())
			{
				return true;
			}

			if (DieBR && DieBR.IsLoading())
			{
				return true;
			}

			if (DieL && DieL.IsLoading())
			{
				return true;
			}

			if (DieLR && DieLR.IsLoading())
			{
				return true;
			}

			if (DieR && DieR.IsLoading())
			{
				return true;
			}

			if (DieRR && DieRR.IsLoading())
			{
				return true;
			}

			if (Dive && Dive.IsLoading())
			{
				return true;
			}

			if (DiveR && DiveR.IsLoading())
			{
				return true;
			}

			if (Engage1 && Engage1.IsLoading())
			{
				return true;
			}

			if (Engage1R && Engage1R.IsLoading())
			{
				return true;
			}

			if (Engage2 && Engage2.IsLoading())
			{
				return true;
			}

			if (Engage2R && Engage2R.IsLoading())
			{
				return true;
			}

			if (Engage3 && Engage3.IsLoading())
			{
				return true;
			}

			if (Engage3R && Engage3R.IsLoading())
			{
				return true;
			}

			if (EvasionB && EvasionB.IsLoading())
			{
				return true;
			}

			if (EvasionBR && EvasionBR.IsLoading())
			{
				return true;
			}

			if (EvasionL && EvasionL.IsLoading())
			{
				return true;
			}

			if (EvasionLR && EvasionLR.IsLoading())
			{
				return true;
			}

			if (EvasionR && EvasionR.IsLoading())
			{
				return true;
			}

			if (EvasionRR && EvasionRR.IsLoading())
			{
				return true;
			}

			if (Guard && Guard.IsLoading())
			{
				return true;
			}

			if (GuardR && GuardR.IsLoading())
			{
				return true;
			}

			if (HoveringLoop && HoveringLoop.IsLoading())
			{
				return true;
			}

			if (HoveringLoopR && HoveringLoopR.IsLoading())
			{
				return true;
			}

			if (IdleDying && IdleDying.IsLoading())
			{
				return true;
			}

			if (IdleDyingR && IdleDyingR.IsLoading())
			{
				return true;
			}

			if (IdleNormal && IdleNormal.IsLoading())
			{
				return true;
			}

			if (IdleNormalR && IdleNormalR.IsLoading())
			{
				return true;
			}

			if (ParryL && ParryL.IsLoading())
			{
				return true;
			}

			if (ParryLR && ParryLR.IsLoading())
			{
				return true;
			}

			if (ParryR && ParryR.IsLoading())
			{
				return true;
			}

			if (ParryRR && ParryRR.IsLoading())
			{
				return true;
			}

			if (Ready && Ready.IsLoading())
			{
				return true;
			}

			if (ReadyR && ReadyR.IsLoading())
			{
				return true;
			}

			if (RelaxLoop && RelaxLoop.IsLoading())
			{
				return true;
			}

			if (RelaxLoopR && RelaxLoopR.IsLoading())
			{
				return true;
			}

			if (Repelled && Repelled.IsLoading())
			{
				return true;
			}

			if (RepelledR && RepelledR.IsLoading())
			{
				return true;
			}

			if (RunLoop && RunLoop.IsLoading())
			{
				return true;
			}

			if (RunLoopR && RunLoopR.IsLoading())
			{
				return true;
			}

			if (RunStart && RunStart.IsLoading())
			{
				return true;
			}

			if (RunStartR && RunStartR.IsLoading())
			{
				return true;
			}

			if (Special1 && Special1.IsLoading())
			{
				return true;
			}

			if (Special1R && Special1R.IsLoading())
			{
				return true;
			}

			if (Start && Start.IsLoading())
			{
				return true;
			}

			if (StartR && StartR.IsLoading())
			{
				return true;
			}

			if (Win && Win.IsLoading())
			{
				return true;
			}

			if (WinR && WinR.IsLoading())
			{
				return true;
			}

			if (WinLoop && WinLoop.IsLoading())
			{
				return true;
			}

			if (WinLoopR && WinLoopR.IsLoading())
			{
				return true;
			}

			return false;
		}

		public void MakeDAOC(CharacterAppearance ap)
		{
			if (BodyDAOC)
			{
				Kaneko.Destroy(BodyDAOC);
				BodyDAOC = null;
			}

			if (RideDAOC)
			{
				Kaneko.Destroy(RideDAOC);
				RideDAOC = null;
			}

			string animsetName = ap.AnimsetNames[ap.AnimsetNames.Count - 1];
			var(body, ride) = MakeDAOC(ap.IsRide, animsetName);
			ap[10].Replace(animsetName, body);
			BodyDAOC = body;
			if (ride != null)
			{
				ap[11].Replace(AnimName.ToRideName(animsetName), ride);
				RideDAOC = ride;
			}
		}

		private (AnimatorOverrideController, AnimatorOverrideController) MakeDAOC(bool isRide, string name)
		{
			UnityEngine.RuntimeAnimatorController controller = App.PublicObject.GetAsset<UnityEngine.RuntimeAnimatorController>("AOC_Nul0AM-All_c000_N");
			UnityEngine.AnimatorOverrideController aoc = new UnityEngine.AnimatorOverrideController(controller);
			aoc.name = name;
			System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>> overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>>();
			aoc.GetOverrides(overrides);
			UnityEngine.AnimatorOverrideController rideAoc = null;
			System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>> rideOverrides = null;
			if (isRide)
			{
				rideAoc = new UnityEngine.AnimatorOverrideController(controller);
				rideAoc.name = AnimName.ToRideName(name);
				rideOverrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>>();
				rideAoc.GetOverrides(rideOverrides);
			}

			for (int i = 0; i < overrides.Count; i++)
			{
				UnityEngine.AnimationClip original = overrides[i].Key;
				string clipName = original.name;
				int index = clipName.LastIndexOf('_');
				string keyword = "";
				if (index > -1)
				{
					keyword = clipName.Substring(index + 1);
				}

				if (keyword == "Engage1" && Engage1 == null && Engage2)
				{
					keyword = "Engage2";
				}

				(AnimAsset, AnimAsset) pair = FindAssetPair(keyword);
				AnimAsset asset = pair.Item1;
				AnimAsset rideAsset = pair.Item2;
				if (asset != null && asset.IsReady())
				{
					overrides[i] = new System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>(original, asset.Asset);
				}

				if (rideAsset != null && isRide && rideAsset.IsReady())
				{
					rideOverrides[i] = new System.Collections.Generic.KeyValuePair<UnityEngine.AnimationClip, UnityEngine.AnimationClip>(rideOverrides[i].Key, rideAsset.Asset);
				}
			}

			aoc.ApplyOverrides(overrides);
			if ((object)rideAoc != null)
			{
				rideAoc.ApplyOverrides(rideOverrides);
			}

			return (aoc, rideAoc);
		}

		public bool Has(int hash)
		{
			AnimAsset a;
			switch (hash)
			{
				case -0x740d72e4:
					a = Attack2;
					break;
				case -0x73d05908:
					a = RunStart;
					break;
				case -0x64cbc30a:
					a = RunLoop;
					break;
				case -0x6249a1f3:
					a = EvasionL;
					break;
				case -0x622edd34:
					a = DamageMidB;
					break;
				case -0x56203bfa:
					a = Special1;
					break;
				case -0x530f334a:
					a = AttackC;
					break;
				case -0x46e4d33a:
					a = RelaxLoop;
					break;
				case -0x42e72e4f:
					a = WinLoop;
					break;
				case -0x395bea4f:
					a = DieR;
					break;
				case -0x24ecfa2b:
					a = DieB;
					break;
				case -0x240bcaf7:
					a = Start;
					break;
				case -0x14608cb6:
					a = Guard;
					break;
				case -0x809805c:
					a = ParryR;
					break;
				case -0x5cc4eb8:
					a = Engage1;
					break;
				case -0x30a4276:
					a = Attack3;
					break;
				case 0xd16b2c9:
					a = DamageMidDU;
					break;
				case 0xdf942c7:
					a = ParryL;
					break;
				case 0x12fbdca6:
					a = Attack1;
					break;
				case 0x143dd064:
					a = Engage3;
					break;
				case 0x159618bf:
					a = Attack5;
					break;
				case 0x1ff6f12c:
					a = Dive;
					break;
				case 0x2e14b7ef:
					a = Win;
					break;
				case 0x2f234971:
					a = AttackT;
					break;
				case 0x347fb12b:
					a = DamageMidUD;
					break;
				case 0x3cab28d2:
					a = DieL;
					break;
				case 0x47b10ddc:
					a = HoveringLoop;
					break;
				case 0x5a9948eb:
					a = DamageHigh;
					break;
				case 0x62912829:
					a = Attack4;
					break;
				case 0x633ae0f2:
					a = Engage2;
					break;
				case 0x67b9636e:
					a = EvasionR;
					break;
				case 0x6c18e529:
					a = Ready;
					break;
				case 0x790d6c2a:
					a = Repelled;
					break;
				case 0x7a0e730a:
					a = EvasionB;
					break;
				default:
					return false;
			}

			return a;
		}

		public bool HasDie()
		{
			if (DieB || DieL)
			{
				return true;
			}

			return DieR;
		}

		public static (string, List<string>) FixCommaSeparated(List<string> src)
		{
			string last;
			if (Kaneko.IsNull(src))
			{
				src = null;
				last = "";
			}
			else
			{
				string s = Kaneko.GetOnlyOne(src);
				if (Kaneko.IsNotNull(s))
				{
					src = new List<string>();
					foreach (string part in s.Split(','))
					{
						src.Add(part);
					}
				}

				last = src[src.Count - 1];
			}

			return (last, src);
		}

		private static bool HasRow(string name) => App.StructData<AnimSetDB>.TryGet(name) != null;

		public static List<string> InsertNML(List<string> aset, char myNML) =>
			Kaneko.IsNull(aset) ? null : InsertNML(aset, myNML, HasRow);

		// The editor can supply its extracted workbook instead of requiring
		// an initialized game database. Both paths use the same load order.
		public static List<string> InsertNML(IEnumerable<string> names, char style, Func<string, bool> exists)
		{
			var result = new List<string>();
			var seen = new HashSet<string>();
			foreach (string name in names)
			{
				if (string.IsNullOrEmpty(name) || !seen.Add(name)) continue;
				string stem = name.Substring(0, name.Length - 1);
				if (style == 'L' || style == 'M')
				{
					Add(stem + "N");
					Add(stem + style);
				}
				else if (style == 'N')
				{
					if (!Add(stem + "N") && !Add(name) && !Add(stem + "M"))
						Add(stem + "L");
				}
			}
			return result;

			bool Add(string row)
			{
				if (!exists(row)) return false;
				if (!result.Contains(row)) result.Add(row);
				return true;
			}
		}

		private int SelectImpl(bool shuffle, int lastHash, int[] candidates)
		{
			if (shuffle)
			{
				Kaneko.ShuffleSelf<int>(candidates);
			}

			for (int i = 0; i < candidates.Length; i++)
			{
				int hash = candidates[i];
				if (hash != lastHash)
				{
					if (Has(hash))
					{
						return hash;
					}
				}
			}

			return lastHash;
		}

		public int SelectRandom(int lashHash, params int[] candidates)
		{
			return SelectImpl(true, lashHash, candidates);
		}

		public int SelectRandomAttack12345(int lastHash = 0)
		{
			return SelectImpl(true, lastHash, new int[5] { 318495910, -1947038436, -51004022, 1653680169, 362158271 });
		}

		public int SelectInOrder(params int[] candidates)
		{
			foreach (int hash in candidates)
			{
				if (hash != 0 && Has(hash))
				{
					return hash;
				}
			}

			return 0;
		}
	}
}
