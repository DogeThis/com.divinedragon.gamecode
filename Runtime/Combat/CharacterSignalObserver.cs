using System;
using System.Text;
using UniRx;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal.Custom;

namespace Combat
{
	[DisallowMultipleComponent]
	public sealed class CharacterSignalObserver : MonoBehaviour
	{
		private Character _cp;
		private CustomRadialBlur _radialBlur;
		private StringBuilder sb = new StringBuilder(64);
		private bool pushedFootIKEnabled;
		private Character CP
		{
			get
			{
				if (_cp == null)
				{
					_cp = GetComponent<Character>();
				}

				return _cp;
			}
		}

		public CustomRadialBlur RadialBlur
		{
			get
			{
				if (_radialBlur == null)
				{
					Volume volume = FindVolumeFromScene();
					if (volume != null)
					{
						volume.profile.TryGet<CustomRadialBlur>(out _radialBlur);
					}
				}

				return _radialBlur;
			}
		}

		private static Volume FindVolumeFromScene()
		{
			Volume[] volumes = UnityEngine.Object.FindObjectsOfType<Volume>();
			foreach (Volume volume in volumes)
			{
				if (volume.name == "PostProcess_Combat")
				{
					return volume;
				}
			}

			return null;
		}

		private void Start()
		{
			CP.CallOnSetupDone(() => MyStart());
		}

		private void MyStart()
		{
			GameObject go = gameObject;
			if (CP.Enemy)
			{
				CP.Signal.Subject相手動作.Subscribe(chr =>
				{
					if (chr == null)
					{
						return;
					}

					CombatWorld world = CombatWorld.Instance;
					if (world)
					{
						if (world.Skip.IsBlackout)
						{
							return;
						}
					}

					Character enemy = chr.Enemy;
					if (enemy != null)
					{
						int hash = chr.PlayingEvent == null ? Hash.Ready : Hash.ToHash(chr.PlayingEvent.stringParameter);
						bool available = enemy.IsIdle;
						if (hash == Hash.Ready)
							chr.FSM?.Trace?.Record(ViewerTrace.Kind.Ready, chr.FSM.CurrentState,
								available ? Hash.Ready : 0, enemy.PlayingHash);
						if (available) enemy.Play(hash, 0, -1f, -1f);
					}
				}).AddToWorldDisposer(go);
			}

			if (!CP.Sound.IsMute)
			{
				TimeSpan dueTime = TimeSpan.FromSeconds(0.25);
				CP.Signal.Subject左足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible)
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.l_leg_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
				CP.Signal.Subject右足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible)
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.r_leg_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
				CP.Signal.Subject左前足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible && !Side.IsPairedGrandew(chr.Side))
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.l_limbF_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
				CP.Signal.Subject右前足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible && !Side.IsPairedGrandew(chr.Side))
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.r_limbF_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
				CP.Signal.Subject左後足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible && !Side.IsPairedGrandew(chr.Side))
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.l_limbR_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
				CP.Signal.Subject右後足接地.ThrottleFirst(dueTime).Subscribe(chr =>
				{
					if (chr.IsVisible && !Side.IsPairedGrandew(chr.Side))
					{
						sb.Clear();
						sb.Append("Footstep_00_");
						GroundAttrDirt(sb, chr.Joint.r_limbR_loc_position);
						chr.Sound.Footstep();
					}
				}).AddToWorldDisposer(go);
			}

			CP.Signal.Subject地面パーティクル.Subscribe(chr =>
			{
				AnimationEvent ev = chr.PlayingEvent;
				GroundParticle(ev.intParameter, ev.stringParameter);
			}).AddToWorldDisposer(go);
			if (CombatWorld.Instance && CP.Sound)
			{
				CP.Signal.Subject武器軌跡始.Subscribe(chr =>
				{
					if ((chr.PlayingEvent.intParameter & 1) == 0)
					{
						CP.Sound.Swing();
					}
				}).AddToWorldDisposer(go);
			}

			CP.Signal.Subject残像始.Subscribe(chr => chr.Illusion.On()).AddToWorldDisposer(go);
			CP.Signal.Subject残像終.Subscribe(chr => chr.Illusion.Off()).AddToWorldDisposer(go);
			CP.Signal.Subjectフェード.Subscribe(chr =>
			{
				AnimationEvent ev = chr.PlayingEvent;
				float duration = ev.floatParameter;
				int effectType = ev.intParameter;
				if (effectType != 2)
				{
					if (effectType == 1)
					{
						App.Fade.FadeOut(App.Fade.Layer.Combat, Color.white, duration);
					}
					else if (effectType == 0)
					{
						App.Fade.FadeOut(App.Fade.Layer.Combat, Color.black, duration);
					}
				}
				else
				{
					App.Fade.FadeIn(App.Fade.Layer.Combat, duration);
				}
			}).AddToWorldDisposer(go);
			CP.Signal.Subject表情.Subscribe(chr =>
			{
				string name = chr.PlayingEvent.stringParameter;
				if (name == "Pain")
				{
					chr.PlayFacial(Hash.FacialPain, 0f);
				}
				else
				{
					chr.PlayFacial(name);
				}
			}).AddToWorldDisposer(go);
			CP.Signal.Subject画面揺れ.Subscribe(chr => CameraManager.Instance.StartShake(1f, chr.Pos3D, false)).AddToWorldDisposer(go);
			CP.Signal.Subjectアーマー振動.Subscribe(chr => CameraManager.Instance.ArmorShake(1f, chr.Pos3D)).AddToWorldDisposer(go);
			CP.Signal.Subjectカメラ.Subscribe(chr =>
			{
				AnimationEvent ev = chr.PlayingEvent;
				if (SignalToWhom.IsForMe(chr, ev.intParameter))
				{
					_ = CombatWorld.Instance;
					CameraManager.Instance.UpdateSituation(ev, chr.Side);
					chr.IKAim.enabled = false;
					PushAndEnableFootIK(false);
				}
			}).AddToWorldDisposer(go);
			CP.Signal.Subjectカメラ戻す.Subscribe(chr =>
			{
				if ((chr.PlayingEvent.intParameter == 1 && Side.IsEnemySide(chr.Side)) || (chr.PlayingEvent.intParameter == 2 && Side.IsPlayerSide(chr.Side)))
				{
					return;
				}

				CameraManager.Instance.UpdateSituation(CameraSituation.SignalStop, false);
				Observable.NextFrame().Subscribe(_ => chr.IKAim.enabled = true).AddToWorldDisposer(go);
				PopFootIK();
			}).AddToWorldDisposer(go);
			CP.Signal.Subject姿を隠す.Subscribe(chr =>
			{
				int effectType = chr.PlayingEvent.intParameter;
				if (effectType != 0 && Side.IsMaster(chr.Side) && RuntimeAnimUtil.IsDie(chr.PlayingHash))
				{
					Kaneko.ManualTween(chr, 0.26666668f, progress =>
					{
						Iron19CharacterFader ditherFade = chr.DitherFade;
						if (ditherFade)
						{
							ditherFade.SetFadeAlpha(1f - progress);
						}

						if (1f <= progress)
						{
							chr.IsVisible = false;
						}

						return !(1f <= progress);
					}, null).AddToWorldDisposer(chr.gameObject);
				}
				else
				{
					chr.IsVisible = effectType == 0;
				}
			}).AddToWorldDisposer(go);
			CP.Signal.Subjectラジアルブラー.Subscribe(chr =>
			{
				CustomRadialBlur rb = RadialBlur;
				if (rb == null)
				{
					return;
				}

				float start = rb.intensity.value;
				float end = chr.PlayingEvent.floatParameter;
				Kaneko.ManualTween(null, 0.2f, progress =>
				{
					rb.intensity.value = Mathf.Lerp(start, end, progress);
					return true;
				}, null).AddToWorldDisposer(go);
			}).AddToWorldDisposer(go);
			CP.Signal.Subject背景暗さ.Subscribe(chr =>
			{
				AnimationEvent ev = chr.PlayingEvent;
				CombatWorld world = CombatWorld.Instance;
				float end = (object)world == null ? -2.5f : -world.Config.BGDarknessScale;
				float startValue = CustomRP.Settings.GetCustomEV(CustomRP.Settings.CustomEVType.Map);
				float endValue = end * ev.floatParameter;
				if (startValue != endValue)
				{
					Kaneko.ManualTween(null, 0.13333334f, progress =>
					{
						CustomRP.Settings.SetCustomEV(CustomRP.Settings.CustomEVType.Map, Mathf.Lerp(startValue, endValue, progress));
						return true;
					}, null).AddToWorldDisposer(go);
				}
			}).AddToWorldDisposer(go);
			CP.Signal.SubjectFootIK.Subscribe(chr => CP.IKFoot.SetActive(chr.PlayingEvent.intParameter != 0));
		}

		private void PushAndEnableFootIK(bool v)
		{
			CharacterIKFoot iKFoot = CP.IKFoot;
			if (iKFoot)
			{
				pushedFootIKEnabled = iKFoot.IsActive;
				iKFoot.SetActive(v);
			}
		}

		private void PopFootIK()
		{
			CharacterIKFoot iKFoot = CP.IKFoot;
			if (iKFoot)
			{
				iKFoot.SetActive(pushedFootIKEnabled);
			}
		}

		private void GroundAttrDirt(StringBuilder sb, Vector3 pos)
		{
			var ground = App.Map.GetGroundAttribute(pos);
			if (ground != null && ground.Particle != null)
			{
				sb.Append(ground.Particle);
				EffectCatalog.Create(sb.ToString(), pos, transform.forward);
			}
		}

		public void GroundParticle(int effectType, string nodeName)
		{
			Character cp = CP;
			if (cp.IsVisible)
			{
				Transform joint = cp.Joint[nodeName];
				if (!(joint == null))
				{
					Vector3 position = joint.position;
					float height = FXZEx.SampleHeight(position);
					if (!(position.y - 1f > height))
					{
						sb.Clear();
						string footstep = "Footstep_00_";
						switch (effectType)
						{
							case 1:
								footstep = "Footstep_01_";
								break;
							case 2:
								footstep = "Footstep_02_";
								break;
							case 3:
								footstep = "Footstep_03_";
								break;
						}

						sb.Append(footstep);
						position.y = height;
						GroundAttrDirt(sb, position);
					}
				}
			}
		}

		public void StopFootstepObservers()
		{
			CharacterSignal signal = CP.Signal;
			signal.Subject左足接地.OnCompleted();
			signal.Subject右足接地.OnCompleted();
			signal.Subject左前足接地.OnCompleted();
			signal.Subject右前足接地.OnCompleted();
			signal.Subject左後足接地.OnCompleted();
			signal.Subject右後足接地.OnCompleted();
		}

		public CharacterSignalObserver()
		{
			;
		}
	}
}
