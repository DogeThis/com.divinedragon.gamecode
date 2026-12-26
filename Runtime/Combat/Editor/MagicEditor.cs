#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Combat
{
	// The game hides every field of Magic because its own inspector isn't in the shipped build. This one stands in for it.
	[CustomEditor(typeof(Magic), true)]
	internal class MagicEditor : Editor
	{
		private static readonly (string Field, string Label, string Help)[] Tracks =
		{
			("Track開始時処理", "Attack start", "Runs when the attack motion starts."),
			("Track魔法動作1処理", "Magic action 1", "Runs when the attack animation passes its 魔法動作1 signal."),
			("Track魔法動作2処理", "Magic action 2", "Runs when the attack animation passes its 魔法動作2 signal."),
			("Track魔法動作3処理", "Magic action 3", "Runs when the attack animation passes its 魔法動作3 signal. Usually where the bullet is fired."),
			("Trackヒット時処理", "Hit", "Runs when the bullet hits."),
			("Trackミス時処理", "Miss", "Runs when the target dodges."),
			("Trackガード時処理", "Guard", "Runs when the target guards."),
			("Trackパリィ時処理", "Parry", "Runs when the bullet is knocked away."),
			("Track衝突時処理", "Collision", "Runs on the Collide bullet command, or when a decaying bullet reaches the ground."),
			("Track自然消滅処理", "Fade out", "Runs when the decay time has passed after the bullet arrived without colliding."),
			("Track打撃命中処理", "Melee hit", "Runs when a magic sword's melee strike lands."),
		};

		// Same order as MagicCommand
		private static readonly GUIContent[] Commands =
		{
			new GUIContent("None", "なし"),
			new GUIContent("Create effect", "エフェ生成"),
			new GUIContent("Delete effect", "エフェ削除"),
			new GUIContent("Fire bullet", "魔弾発射"),
			new GUIContent("Collide bullet", "魔弾衝突"),
			new GUIContent("Stop bullet", "魔弾停止"),
			new GUIContent("Deflect bullet", "目標変更"),
			new GUIContent("Sound", "サウンド"),
			new GUIContent("Cut change (unused by the game)", "カット切替"),
			new GUIContent("Camera", "カメラ"),
			new GUIContent("Restore camera", "カメラ戻す"),
			new GUIContent("Radial blur", "ラジブラー"),
			new GUIContent("Background darkness", "背景暗さ"),
			new GUIContent("Move node", "ノード移動"),
			new GUIContent("Create effect (uncached)", "新エフェ生成"),
		};

		// Same order as ParticleConnect
		private static readonly GUIContent[] Connects =
		{
			new GUIContent("Not set (position and rotation)", "未設定"),
			new GUIContent("Attach to node", "に接続"),
			new GUIContent("Node position and rotation", "の姿勢"),
			new GUIContent("Node position", "の位置"),
			new GUIContent("Ground below node", "の地面"),
			new GUIContent("Tiki claw (breaks in magic, creates nothing)", "チキ爪"),
			new GUIContent("Ground below node, level", "の地面水平"),
		};

		private static readonly GUIContent NodeHelp = new GUIContent("Node", "Joint name on the caster. Start with > for the target's joint. Empty means the bullet. A&B places it at A facing away from B, A|B uses B if A is missing.");

		private static bool s_ShowAll;
		private readonly Dictionary<string, ReorderableList> m_Lists = new Dictionary<string, ReorderableList>();

		private static float Line => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

		private void OnEnable()
		{
			Undo.undoRedoPerformed += m_Lists.Clear;
		}

		private void OnDisable()
		{
			Undo.undoRedoPerformed -= m_Lists.Clear;
		}

		public override void OnInspectorGUI()
		{
			serializedObject.Update();
			DrawPropertiesExcluding(serializedObject, "m_Script");
			DrawBullet(serializedObject.FindProperty("BulletSettings"));

			EditorGUILayout.Space();
			EditorGUILayout.LabelField("Tracks", EditorStyles.boldLabel);
			EditorGUI.BeginChangeCheck();
			s_ShowAll = EditorGUILayout.ToggleLeft(new GUIContent("Show all parameters", "Also show the raw parameters the selected command ignores."), s_ShowAll);
			bool relayout = EditorGUI.EndChangeCheck();

			EditorGUI.BeginChangeCheck();
			foreach ((string field, string label, string help) in Tracks)
			{
				if (serializedObject.FindProperty(field) != null)
				{
					DrawTrack(field, label, help);
				}
			}

			relayout |= EditorGUI.EndChangeCheck();
			serializedObject.ApplyModifiedProperties();
			if (relayout)
			{
				// ReorderableList caches the row heights, and they depend on the command
				m_Lists.Clear();
			}
		}

		private static void DrawBullet(SerializedProperty bullet)
		{
			EditorGUILayout.LabelField("Bullet", EditorStyles.boldLabel);
			Field(bullet, "HomeNodeName", "Start node", "Joint of the caster the bullet starts from.");
			Field(bullet, "TargetNodeName", "Target node", "Joint the bullet flies to. Start with > for the target's joint.");
			SerializedProperty arrival = bullet.FindPropertyRelative("ArrivalType");
			Popup(EditorGUILayout.GetControlRect(), new GUIContent("Arrival"), arrival, new[] { new GUIContent("Flying"), new GUIContent("Constant time") });
			if (arrival.intValue == (int)MagicArrivalType.ConstantTime)
			{
				Field(bullet, "ConstantArrivalFrame", "Arrival frames", "Frames until the hit, at 60 per second. The bullet jumps straight to the target.");
			}
			else
			{
				Field(bullet, "MoveSpeed", "Speed", "Metres per second. The flight always counts as at least 5 m and takes 2 seconds at most.");
				Field(bullet, "EaseType", "Easing", "Speed curve of the flight.");
				Field(bullet, "EasePower", "Easing power", "Strength of the curve, 1 is linear.");
			}

			Field(bullet, "DecayFrame", "Decay frames", "Frames after arrival before the Fade out track runs, at 60 per second.");
		}

		private static void Field(SerializedProperty parent, string name, string label, string help)
		{
			EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label, help));
		}

		private void DrawTrack(string field, string label, string help)
		{
			SerializedProperty signals = serializedObject.FindProperty(field).FindPropertyRelative("Signals");
			signals.isExpanded = EditorGUILayout.Foldout(signals.isExpanded, new GUIContent($"{label} ({signals.arraySize})", $"{help}\n{field}"), true);
			if (!signals.isExpanded)
			{
				return;
			}

			if (!m_Lists.TryGetValue(field, out ReorderableList list))
			{
				list = new ReorderableList(serializedObject, signals, true, false, true, true)
				{
					headerHeight = 2f,
					elementHeightCallback = i => Rows(signals.GetArrayElementAtIndex(i), null) + 4f,
					drawElementCallback = (rect, i, active, focused) => Rows(signals.GetArrayElementAtIndex(i), rect),
					onAddCallback = _ => AddSignal(signals),
				};
				m_Lists[field] = list;
			}

			list.DoLayoutList();
		}

		private static void AddSignal(SerializedProperty signals)
		{
			signals.arraySize++;
			SerializedProperty signal = signals.GetArrayElementAtIndex(signals.arraySize - 1);
			signal.FindPropertyRelative("level").intValue = (int)MagicLevels._123;
			signal.FindPropertyRelative("frame").floatValue = 0f;
			signal.FindPropertyRelative("command").intValue = (int)MagicCommand.エフェ生成;
			signal.FindPropertyRelative("prefab").objectReferenceValue = null;
			signal.FindPropertyRelative("parentName").stringValue = "";
			signal.FindPropertyRelative("connect").intValue = (int)ParticleConnect.に接続;
			signal.FindPropertyRelative("intParameter").intValue = 0;
			signal.FindPropertyRelative("floatParameter").floatValue = -1f;
			signal.FindPropertyRelative("stringParameter").stringValue = "";
			GUI.changed = true;
		}

		// Draws one signal, or only measures it when area is null
		private static float Rows(SerializedProperty signal, Rect? area)
		{
			float height = 0f;
			void Row(Action<Rect> draw)
			{
				if (area.HasValue)
				{
					draw(new Rect(area.Value.x, area.Value.y + 2f + height, area.Value.width, EditorGUIUtility.singleLineHeight));
				}

				height += Line;
			}

			void Prop(string name, GUIContent label)
			{
				Row(r => EditorGUI.PropertyField(r, signal.FindPropertyRelative(name), label));
			}

			SerializedProperty command = signal.FindPropertyRelative("command");
			Row(r => Popup(r, new GUIContent("Command"), command, Commands));
			Prop("frame", new GUIContent("Frame", "Frames after the track starts, at 60 per second."));
			if (s_ShowAll)
			{
				Prop("level", new GUIContent("Level", "Not read by the game's code."));
				Prop("prefab", new GUIContent("Prefab"));
				Prop("parentName", NodeHelp);
				Row(r => Popup(r, new GUIContent("Placement"), signal.FindPropertyRelative("connect"), Connects));
				Prop("intParameter", new GUIContent("Int parameter"));
				Prop("floatParameter", new GUIContent("Float parameter"));
				Prop("stringParameter", new GUIContent("String parameter"));
				return height;
			}

			switch ((MagicCommand)command.intValue)
			{
				case MagicCommand.エフェ生成:
				case MagicCommand.新エフェ生成:
					Prop("prefab", new GUIContent("Effect"));
					Prop("parentName", NodeHelp);
					Row(r => Popup(r, new GUIContent("Placement"), signal.FindPropertyRelative("connect"), Connects));
					break;
				case MagicCommand.エフェ削除:
					Prop("prefab", new GUIContent("Effect", "The same prefab the effect was created from."));
					Prop("floatParameter", new GUIContent("Fade time", "-1 stops emitting, 0 removes it at once, anything above fades it over that many seconds."));
					break;
				case MagicCommand.サウンド:
					Prop("stringParameter", new GUIContent("Sound event", "Wwise event name, for example Play_Magic_Fire1."));
					Prop("parentName", new GUIContent("Node", "Joint the sound plays from. Empty means the bullet."));
					break;
				case MagicCommand.カメラ:
					Prop("stringParameter", new GUIContent("Camera name"));
					Prop("intParameter", new GUIContent("Flags", "Add 8 to stop the camera from being mirrored when the enemy casts."));
					break;
				case MagicCommand.ラジブラー:
					Prop("floatParameter", new GUIContent("Intensity", "0 turns the blur off."));
					break;
				case MagicCommand.背景暗さ:
					Prop("floatParameter", new GUIContent("Darkness", "0 is normal, 1 is the full darkening set in the combat config."));
					break;
				case MagicCommand.ノード移動:
					Prop("stringParameter", new GUIContent("Node", "Joint to move."));
					Row(r => DrawOffset(r, signal));
					break;
			}

			return height;
		}

		private static void DrawOffset(Rect rect, SerializedProperty signal)
		{
			SerializedProperty f = signal.FindPropertyRelative("floatParameter");
			SerializedProperty i = signal.FindPropertyRelative("intParameter");
			EditorGUI.BeginChangeCheck();
			Vector3 offset = EditorGUI.Vector3Field(rect, new GUIContent("Offset", "0, -100, 0 means the centre of the defending side."), Quantizer.FItoVec3(f.floatValue, i.intValue));
			if (EditorGUI.EndChangeCheck())
			{
				Pack(offset, out float packedF, out int packedI);
				f.floatValue = packedF;
				i.intValue = packedI;
			}
		}

		// Inverse of Quantizer.FItoVec3: the largest axis goes in the float, the other two in the int as 15 bit fractions of it
		internal static void Pack(Vector3 v, out float f, out int i)
		{
			int axis = 0;
			for (int n = 1; n < 3; n++)
			{
				if (Mathf.Abs(v[n]) > Mathf.Abs(v[axis]))
				{
					axis = n;
				}
			}

			f = v[axis];
			i = axis;
			if (f != 0f)
			{
				int a = Mathf.RoundToInt(v[axis == 0 ? 1 : 0] / f * 16383f);
				int b = Mathf.RoundToInt(v[axis == 2 ? 1 : 2] / f * 16383f);
				i |= (a << 17) | ((b & 0x7fff) << 2);
			}
		}

		private static void Popup(Rect rect, GUIContent label, SerializedProperty property, GUIContent[] options)
		{
			label = EditorGUI.BeginProperty(rect, label, property);
			EditorGUI.BeginChangeCheck();
			int value = EditorGUI.Popup(rect, label, property.intValue, options);
			if (EditorGUI.EndChangeCheck())
			{
				property.intValue = value;
			}

			EditorGUI.EndProperty();
		}
	}

	[CustomEditor(typeof(MagicSub), true)]
	internal sealed class MagicSubEditor : MagicEditor
	{
	}
}
#endif
