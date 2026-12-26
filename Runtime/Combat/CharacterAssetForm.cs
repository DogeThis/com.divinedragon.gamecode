using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using App;
using UnityEngine;

namespace Combat
{
	[DisallowMultipleComponent]
	public abstract class CharacterAssetForm : MonoBehaviour
	{
		[HideInInspector]
		public CharacterAppearance Appearance;
		private bool m_bSelfAppearance;
		[HideInInspector]
		public int ViewerPresetIndex;
		[HideInInspector]
		public int ViewerPersonIndex;
		[HideInInspector]
		public int ViewerJobIndex;
		[HideInInspector]
		public int ViewerWeaponIndex;
#if UNITY_EDITOR
		// Extra AssetTable keys cannot be recovered from a model name. Keep them with
		// the slot so Undo, scene reloads and the selector use the same choices.
		[HideInInspector] public bool ViewerConditionsSet;
		[HideInInspector] public string[] ViewerConditions;
		// An Emblem's native weapon and an explicit unarmed choice both have no item index.
		[HideInInspector] public string ViewerGodId;
		[HideInInspector] public bool ViewerWeaponOverride;
		// Both hero appearances share the same person index. None preserves older scenes.
		[HideInInspector] public Gender ViewerHeroGender;
#endif
		[HideInInspector]
		public ViewerAnimSetSource ViewerAnimationDraft;
		// A Play Mode comparison never changes the saved draft or its active takes.
		[NonSerialized] public ViewerAnimSet ViewerAnimationPreview;

		// Empty slots keep a placeholder rig and a default animation. Presets use negative indices.
		public bool HasViewerSelection => ViewerPersonIndex != 0 || ViewerJobIndex != 0 || ViewerWeaponIndex != 0;

		public ViewerAnimSet ResolveViewerAnimations(WeaponStyle? style = null)
		{
			if (!HasViewerSelection) return null;
			return ViewerAnimationPreview ?? (ViewerAnimationDraft != null ? ViewerAnimationDraft.ResolveFor(this, style) : null);
		}

		public bool InitialInvisibility { get; private set; }
		public bool IsDone { get; private set; }

		protected bool isBuilding_WatchFromCharacterAssetForm;
		public CharacterAsset this[int index]
		{
			get
			{
				return Appearance[index];
			}
		}

		public CharacterAsset this[AssetType type]
		{
			get
			{
				return Appearance[(int)type];
			}
		}

		public void Build([Optional] CharacterAppearance appearance, bool invisible = false)
		{
			if (appearance)
			{
				if (Appearance != null)
				{
					Appearance.Dispose();
				}

				Appearance = appearance;
			}

			Appearance.LoadAsync();
			InitialInvisibility = invisible;
			Kaneko.Coroutine(() => BuildCoroutine());
		}

		public IEnumerator BuildForTest()
		{
			Appearance.LoadAsync();
			while (Appearance.IsLoading())
			{
				yield return null;
			}

			BuildHierarchy();
			IsDone = true;
		}

		private IEnumerator BuildCoroutine()
		{
			while (Appearance.IsLoading())
			{
				yield return null;
			}

			if (this == null)
			{
				yield break;
			}

			isBuilding_WatchFromCharacterAssetForm = true;
			Kaneko.Coroutine(CoBuildHierarchy);
			while (isBuilding_WatchFromCharacterAssetForm && !(this == null))
			{
				yield return null;
			}

			if (this == null)
			{
				yield break;
			}

			CharacterAsset asset = this[AssetType.BodyModel];
			CharacterLod.Setup(asset);
			Character character = GetComponent<Character>();
			if (character)
			{
				Animator exists = character.GetComponent<Animator>();
				if (exists)
				{
					character.Observable.OnSetupDone.OnNext(character);
				}
			}

			IsDone = true;
		}

		protected abstract void BuildHierarchy();
		protected abstract IEnumerator CoBuildHierarchy();
		public void BeginContentsChange()
		{
		}

		public void EndContentsChange()
		{
		}

		public virtual void SetViaTableResult(AssetTable.Result r)
		{
			Appearance = CharacterAppearance.CreateFromResult(r);
			m_bSelfAppearance = true;
		}

		public virtual void UnloadD(Transform chr)
		{
			for (int i = chr.childCount - 1; i >= 0; i--)
			{
				chr.GetChild(i).gameObject.Destroy();
			}

			GetComponent<Animator>().DestroyComponent();
			GetComponent<CharacterSignal>().DestroyComponent();
			GetComponent<AnimatorInEditor>().DestroyComponent();
			GetComponent<ParticleSystem>().DestroyComponent();
		}

		protected static void Attach(GameObject me, Transform parent)
		{
			if (me && parent)
			{
				me.transform.SetParent(parent, false);
			}
		}

		public void Attach(GameObject me, string parent)
		{
			if (me && parent.IsNotNull())
			{
				Transform transform = this.transform.FindInChildren(parent);
				if (transform != null)
				{
					Attach(me, transform);
				}
			}
		}

		public Transform FindInChildren(string parent)
		{
			return transform.FindInChildren(parent);
		}

		public IEnumerable<CharacterAsset> GetAccessories()
		{
			for (int i = 12; i < 20; i++)
			{
				yield return this[(AssetType)i];
			}
		}

		private void OnDestroy()
		{
			if (!m_bSelfAppearance)
			{
				return;
			}

			Appearance.Dispose();
		}

		public static void LoadDatabase()
		{
		}

		protected CharacterAssetForm()
		{
			Appearance = new CharacterAppearance();
		}
	}
}
