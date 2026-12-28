using System;
using System.Collections.Generic;
using System.Text;
using App;
using UnityEngine;

namespace Combat
{
	[Serializable]
	public sealed class CharacterAppearance : IDisposable
	{
		private static float s_StencilValue;
		[SerializeField]
		private CharacterAsset[] assets = new CharacterAsset[20];
		public List<string> AnimsetNames;
		[SerializeField]
		private string[] accTargets = new string[8];
		public Color MaskColor100 = Color.white;
		public Color MaskColor075 = Color.white;
		public Color MaskColor050 = Color.white;
		public Color MaskColor025 = Color.white;
		public Color SkinColor = Color.white;
		public Color GradColor = Color.white;
		public Color HairColor = Color.white;
		public Color ToonShadowColor = Color.white;
		public AssetTable.Sound Sound;
		public ProportionParameters Proportion;
		public CharacterAnimset AnimSet { get; private set; }
		public WeaponStyle WeaponStyle { get; private set; }

		private List<Material> m_InstancedMaterials;
		private GameParam.Holder m_HolderLoadSimultaneous = new GameParam.Holder("コンバット読込方式");
		private GameParam.Holder m_CharaTallWalk = new GameParam.Holder("キャラ高さ：歩兵");
		private GameParam.Holder m_CharaTallHorse = new GameParam.Holder("キャラ高さ：騎馬");
		private GameParam.Holder m_CharaTallWolf = new GameParam.Holder("キャラ高さ：狼");
		private GameParam.Holder m_CharaTallPegasus = new GameParam.Holder("キャラ高さ：ペガサス");
		private GameParam.Holder m_CharaTallDragon = new GameParam.Holder("キャラ高さ：ドラゴン");
		private GameParam.Holder m_CharaTallGriffon = new GameParam.Holder("キャラ高さ：グリフォン");
		private GameParam.Holder m_CharaTallEngage = new GameParam.Holder("キャラ高さ：エンゲージ");
		private GameParam.Holder m_CharaTallSombronHuman = new GameParam.Holder("キャラ高さ：ソンブル(人)");
		private GameParam.Holder m_CharaTallSombronDragon = new GameParam.Holder("キャラ高さ：ソンブル(竜)");
		private GameParam.Holder m_CharaTallEngageTiki = new GameParam.Holder("キャラ高さ：エンゲージ(チキ)");
		private GameParam.Holder m_CharaTallPhantomWolf = new GameParam.Holder("キャラ高さ：幻影狼");
		private GameParam.Holder m_CharaTallPhantomDragon = new GameParam.Holder("キャラ高さ：幻影飛竜");
		private GameParam.Holder m_CharaTallCorruptDragon = new GameParam.Holder("キャラ高さ：異形飛竜");
		private static readonly int hash_BaseColor = Shader.PropertyToID("_BaseColor");
		private static readonly int hash_StencilGroup = Shader.PropertyToID("_StencilGroup");
		private static readonly int hash_GradationColor = Shader.PropertyToID("_GradationColor");
		private static readonly int hash_ToonShadowColor = Shader.PropertyToID("_ToonShadowColor");
		private static readonly int hash_MaskColor100 = Shader.PropertyToID("_ColorChangeMask100");
		private static readonly int hash_MaskColor075 = Shader.PropertyToID("_ColorChangeMask075");
		private static readonly int hash_MaskColor050 = Shader.PropertyToID("_ColorChangeMask050");
		private static readonly int hash_MaskColor025 = Shader.PropertyToID("_ColorChangeMask025");
		private static readonly string[] Conditions = new string[]
		{
			"コンバット"
		};
		public CharacterAsset this[int index]
		{
			get
			{
				return assets[index];
			}
		}

		public CharacterAsset this[AssetType type]
		{
			get
			{
				return assets[(int)type];
			}
		}

		public string[] AccTargets
		{
			get
			{
				return accTargets;
			}
		}

		public AnimName.Race Race
		{
			get
			{
				return AnimName.GetRace(assets[10].Name);
			}
		}

		public bool IsRide
		{
			get
			{
				return Kaneko.IsNotNull(assets[4].Name);
			}
		}

		public bool IsFlying
		{
			get
			{
				return AnimName.IsFlying(assets[10].Name);
			}
		}

		public bool IsCorruptAnimal
		{
			get
			{
				return assets[1].Name == "uBody_null";
			}
		}

		public bool IsBigDragon
		{
			get
			{
				string name = assets[1].Name;
				if (name == null)
				{
					return false;
				}

				if (name.EndsWith("T_c504"))
				{
					return true;
				}

				if (assets[1].Name.Contains("Tik1AT"))
				{
					return true;
				}

				if (assets[1].Name == "uBody_null")
				{
					// A class resolved for the editor can have no dress or mount.
					if (assets[5].Name?.Contains("Fyd") == true)
					{
						if (assets[5].Name.EndsWith("_c707"))
						{
							return true;
						}

						if (assets[5].Name.EndsWith("_c750"))
						{
							return true;
						}
					}
				}

				if (assets[1].Name.EndsWith("T_c099"))
				{
					return true;
				}

				return assets[1].Name.EndsWith("T_c049");
			}
		}

		public bool IsWyrm
		{
			get
			{
				return assets[1].Name.EndsWith("T_c706") || assets[1].Name.EndsWith("T_c715");
			}
		}

		public bool IsBrawl
		{
			get
			{
				return WeaponStyleEx.IsHit(WeaponStyle);
			}
		}

		public bool HasRod
		{
			get
			{
				CharacterAsset asset = assets[9];
				if (Kaneko.IsNull(asset.Name))
				{
					return false;
				}

				return asset.Name.StartsWith("RD_");
			}
		}

		public CharacterAsset MainHandModel
		{
			get
			{
				CharacterAsset characterAsset = assets[7];
				if (Kaneko.IsNotNull(characterAsset.Name))
				{
					return characterAsset;
				}

				characterAsset = assets[6];
				if (!Kaneko.IsNotNull(characterAsset.Name))
				{
					characterAsset = null;
				}

				return characterAsset;
			}
		}

		public bool IsHighClass
		{
			get
			{
				return AssetName.IsHighClass(assets[1].Name);
			}
		}

		public bool Is異形
		{
			get
			{
				string name = assets[1].Name;
				if (name == "uBody_null")
				{
					name = assets[5].Name;
				}

				return AssetName.Is異形(name);
			}
		}

		public float BackwardCancelPosition
		{
			get
			{
				CombatWorld world = CombatWorld.Instance;
				if (world == null)
				{
					return 0.5f;
				}

				if (AnimName.IsHeavy(assets[10].Name))
				{
					return world.Config.BackwardCancelPosition_Heavy;
				}

				if (!AssetName.IsHighClass(assets[1].Name))
				{
					string name = assets[10].Name;
					if (!name.Contains("Dge0") && !name.Contains("Dnc0") && !name.Contains("Rod0"))
					{
						return world.Config.BackwardCancelPosition_Low;
					}
				}

				return world.Config.BackwardCancelPosition_High;
			}
		}

		public static implicit operator bool (CharacterAppearance a)
		{
			return a != null;
		}

		public CharacterAppearance()
		{
			for (int i = 0; i < assets.Length; i++)
			{
				assets[i] = new CharacterAsset((AssetType)i);
			}

			Proportion = new ProportionParameters();
		}

		public CharacterAppearance(CharacterAppearance rhs, WeaponStyle weaponStyle)
			: this(rhs, weaponStyle, null) { }

		internal CharacterAppearance(CharacterAppearance rhs, WeaponStyle weaponStyle, ViewerAnimSet replacement)
		{
			Dispose();
			for (int i = 0; i < 20; i++)
			{
				assets[i] = new CharacterAsset(rhs.assets[i]);
			}

			for (int i = 0; i < accTargets.Length; i++)
			{
				accTargets[i] = rhs.accTargets[i];
			}

			WeaponStyle = weaponStyle;
			Sound = rhs.Sound;
			Proportion = new ProportionParameters(rhs.Proportion);
			m_HolderLoadSimultaneous = rhs.m_HolderLoadSimultaneous;
			MaskColor100 = rhs.MaskColor100;
			MaskColor075 = rhs.MaskColor075;
			MaskColor050 = rhs.MaskColor050;
			MaskColor025 = rhs.MaskColor025;
			SkinColor = rhs.SkinColor;
			GradColor = rhs.GradColor;
			HairColor = rhs.HairColor;
			ToonShadowColor = rhs.ToonShadowColor;
			if (Kaneko.IsNotNull(rhs.AnimsetNames))
			{
				AnimsetNames = ViewerAnimSet.WithLastRow(rhs.AnimsetNames, replacement?.Row);
				AnimSet = new CharacterAnimset(AnimsetNames, WeaponStyle, replacement);
			}
		}

		public void Dispose()
		{
			for (int i = assets.Length - 1; i >= 0; i--)
			{
				if (assets[i] != null)
				{
					assets[i].Dispose();
				}

				assets[i] = null;
			}

			if (AnimSet != null)
			{
				AnimSet.Dispose();
			}

			AnimSet = null;
			DestroyInstancedMaterials();
		}

		public void SetDefaultName()
		{
			assets[0].Name = "uRig_HumnM1";
			assets[1].Name = "uBody_Box0AM_c000";
			assets[7].Name = "uWep_Sw00-Sw";
			assets[10].Name = "AOC_Def0AM-All_c000_N";
			Sound.VoiceID = "Ile";
		}

		public void LoadAsync()
		{
			if (m_HolderLoadSimultaneous.GetBool())
			{
				foreach (CharacterAsset asset in assets)
				{
					if (asset != null && asset.IsLoadable)
					{
						asset.LoadAsync();
					}
				}
			}

			if (AnimSet != null && AnimSet.PreloadAnims.IsFullLoadable())
			{
				AnimSet.LoadAsync();
			}
		}

		public void LoadAnimSetAsync()
		{
			if (AnimSet != null && !AnimSet.PreloadAnims.IsFullLoadable())
			{
				AnimSet.LoadAsync();
			}
		}

		public bool IsLoading()
		{
			if (m_HolderLoadSimultaneous.GetBool())
			{
				foreach (CharacterAsset asset in assets)
				{
					if (asset && asset.IsLoading())
					{
						return true;
					}
				}
			}
			else
			{
				foreach (CharacterAsset asset in assets)
				{
					if (asset != null && asset.IsLoadable)
					{
						if (!asset.IsReady())
						{
							asset.LoadAsync();
							return true;
						}

						if (asset.IsLoading())
						{
							return true;
						}
					}
				}
			}

			return AnimSet != null && AnimSet.IsLoading();
		}

		public float GetTall()
		{
			string name = assets[10].Name;
			int index = name.IndexOf('-');
			GameParam.Holder holder;
			if (name.Contains("_c504_"))
			{
				if (name[index - 1] == 'M')
				{
					return m_CharaTallSombronHuman.GetFloat();
				}

				if (name[index - 1] == 'T')
				{
					return m_CharaTallSombronDragon.GetFloat() * Proportion.ScaleAll;
				}
			}

			if (name.Contains("Sds1AT"))
			{
				holder = m_CharaTallWalk;
			}
			else
			{
				if (name.Substring(index - 6, 2) == "En")
				{
					if (name[index - 4] == 't')
					{
						holder = m_CharaTallEngageTiki;
					}
					else
					{
						holder = m_CharaTallEngage;
					}

					return holder.GetFloat();
				}

				if (IsBigDragon)
				{
					return m_CharaTallCorruptDragon.GetFloat();
				}

				if (assets[1].Name == "uBody_null")
				{
					AnimName.Race phantomRace = AnimName.GetRace(assets[10].Name);
					if (phantomRace == AnimName.Race.Dragon)
					{
						return m_CharaTallPhantomDragon.GetFloat();
					}

					if (phantomRace == AnimName.Race.Wolf)
					{
						return m_CharaTallPhantomWolf.GetFloat();
					}
				}

				switch (AnimName.GetRace(assets[10].Name))
				{
					case AnimName.Race.Horse:
						holder = m_CharaTallHorse;
						break;
					case AnimName.Race.Wolf:
						holder = m_CharaTallWolf;
						break;
					case AnimName.Race.Dragon:
						holder = m_CharaTallDragon;
						break;
					case AnimName.Race.Pegasus:
						holder = m_CharaTallPegasus;
						break;
					case AnimName.Race.Griffon:
						holder = m_CharaTallGriffon;
						break;
					default:
						holder = m_CharaTallWalk;
						break;
				}
			}

			return holder.GetFloat();
		}

		public float GetBodySize()
		{
			if (IsBigDragon)
			{
				return 3f;
			}

			switch (Race)
			{
				case AnimName.Race.Horse:
					return 0.8f;
				case AnimName.Race.Wolf:
					return 0.6f;
				case AnimName.Race.Dragon:
				case AnimName.Race.Pegasus:
				case AnimName.Race.Griffon:
					return 1.3f;
				default:
					return 0.3f;
			}
		}

		public void ModifyColors(GameObject go)
		{
			if (go == null)
			{
				return;
			}

			s_StencilValue += 1f;
			if (s_StencilValue > 127f)
			{
				s_StencilValue = 1f;
			}

			Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
			m_InstancedMaterials = new List<Material>(16);
			foreach (Renderer renderer in renderers)
			{
				if (renderer is ParticleSystemRenderer)
				{
					continue;
				}

				if (!HasMaterialToModify(renderer.sharedMaterials))
				{
					continue;
				}

				Material[] materials = Ut.GetInstanceMaterials(renderer);
				foreach (Material material in materials)
				{
					if (material == null)
					{
						continue;
					}

					m_InstancedMaterials.Add(material);
					string name = material.name;
					if (AssetTable.HasColor(HairColor))
					{
						if (material.HasProperty(hash_BaseColor) && name.StartsWith("MtHair"))
						{
							material.SetColor(hash_BaseColor, HairColor);
						}
					}

					if (AssetTable.HasColor(SkinColor))
					{
						if (material.HasProperty(hash_BaseColor) && (name.StartsWith("MtSkin") || name.StartsWith("MtuSkin")))
						{
							material.SetColor(hash_BaseColor, SkinColor);
						}
					}

					if (material.HasProperty(hash_StencilGroup))
					{
						material.SetFloat(hash_StencilGroup, s_StencilValue);
					}

					if (0f < GradColor.a)
					{
						if (material.HasProperty(hash_GradationColor))
						{
							material.SetColor(hash_GradationColor, GradColor);
						}
					}

					if (AssetTable.HasColor(ToonShadowColor))
					{
						if (material.HasProperty(hash_ToonShadowColor))
						{
							material.SetColor(hash_ToonShadowColor, ToonShadowColor);
						}
					}

					if (AssetTable.HasColor(MaskColor100))
					{
						if (material.HasProperty(hash_MaskColor100))
						{
							material.SetColor(hash_MaskColor100, MaskColor100);
						}
					}

					if (AssetTable.HasColor(MaskColor075))
					{
						if (material.HasProperty(hash_MaskColor075))
						{
							material.SetColor(hash_MaskColor075, MaskColor075);
						}
					}

					if (AssetTable.HasColor(MaskColor050))
					{
						if (material.HasProperty(hash_MaskColor050))
						{
							material.SetColor(hash_MaskColor050, MaskColor050);
						}
					}

					if (AssetTable.HasColor(MaskColor025))
					{
						if (material.HasProperty(hash_MaskColor025))
						{
							material.SetColor(hash_MaskColor025, MaskColor025);
						}
					}
				}
			}
		}

		private bool HasMaterialToModify(Material[] mats)
		{
			foreach (Material mat in mats)
			{
				if (mat == null)
				{
					continue;
				}

				string name = mat.name;
				if (AssetTable.HasColor(HairColor))
				{
					if (mat.HasProperty(hash_BaseColor) && name.StartsWith("MtHair"))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(SkinColor))
				{
					if (mat.HasProperty(hash_BaseColor))
					{
						if (name.StartsWith("MtSkin"))
						{
							return true;
						}

						if (name.StartsWith("MtuSkin"))
						{
							return true;
						}
					}
				}

				if (mat.HasProperty(hash_StencilGroup))
				{
					return true;
				}

				if (0f < GradColor.a)
				{
					if (mat.HasProperty(hash_GradationColor))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(ToonShadowColor))
				{
					if (mat.HasProperty(hash_ToonShadowColor))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(MaskColor100))
				{
					if (mat.HasProperty(hash_MaskColor100))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(MaskColor075))
				{
					if (mat.HasProperty(hash_MaskColor075))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(MaskColor050))
				{
					if (mat.HasProperty(hash_MaskColor050))
					{
						return true;
					}
				}

				if (AssetTable.HasColor(MaskColor025))
				{
					if (mat.HasProperty(hash_MaskColor025))
					{
						return true;
					}
				}
			}

			return false;
		}

		private void DestroyInstancedMaterials()
		{
			if (m_InstancedMaterials == null)
			{
				return;
			}

			for (int i = m_InstancedMaterials.Count - 1; i >= 0; i--)
			{
				if (m_InstancedMaterials[i])
				{
					Kaneko.Destroy(m_InstancedMaterials[i]);
					m_InstancedMaterials[i] = null;
				}
			}

			m_InstancedMaterials = null;
		}

		public static CharacterAppearance CreateFromGameStatus(CharacterGameStatus gameStatus, int mapDistance = 1, params string[] conditions)
		{
			string[] allConditions = GetConstions(conditions);
			UnitItem weapon = gameStatus.Weapon;
			if (gameStatus.IsStun)
			{
				weapon = null;
			}

			ItemData equipped = weapon;
			AssetTable.Result r = AssetTable.Result.GetFromUnit((AssetTable.Modes)2, gameStatus.Unit, equipped, allConditions);
			return CreateFromResult(r, mapDistance);
		}

		public static CharacterAppearance CreateFromGodUnit(GodUnit gunit, params string[] conditions)
		{
			conditions = GetConstions(conditions);
			AssetTable.Result r = AssetTable.Result.GetFromGod((AssetTable.Modes)2, gunit, conditions);
			return CreateFromResult(r, 1);
		}

		public static CharacterAppearance CreateFromPreset(string name)
		{
			AssetTable.Result r = AssetTable.Result.GetFromPreset(name);
			return CreateFromResult(r, 1);
		}

		private static string[] GetConstions(string[] conditions)
		{
			if (conditions == null || conditions.Length == 0)
			{
				return Conditions;
			}

			string[] result = new string[Conditions.Length + conditions.Length];
			for (int i = 0; i < Conditions.Length; i++)
			{
				result[i] = Conditions[i];
			}

			for (int i = 0; i < conditions.Length; i++)
			{
				result[Conditions.Length + i] = conditions[i];
			}

			return result;
		}

		public static CharacterAppearance CreateFromResult(AssetTable.Result result, int mapDistance_1or2 = 1)
		{
			if (result == null)
			{
				return null;
			}

			if (Kaneko.IsNull(result.BodyModel))
			{
				return null;
			}

			CharacterAppearance appearance = new CharacterAppearance();
			appearance.assets[0].Name = result.BodyModel;
			appearance.assets[1].Name = result.DressModel;
			appearance.assets[2].Name = result.HeadModel;
			appearance.assets[3].Name = result.HairModel;
			appearance.assets[4].Name = result.RideModel;
			appearance.assets[5].Name = result.RideDressModel;
			appearance.assets[6].Name = result.LeftHand;
			appearance.assets[7].Name = result.RightHand;
			appearance.assets[8].Name = result.Trail;
			appearance.assets[9].Name = result.Magic;
			appearance.WeaponStyle = appearance.CalcWeaponStyle(mapDistance_1or2);
			if (AnimName.GetRace(result.BodyAnim) == AnimName.Race.Unknown)
			{
				appearance.assets[10].Name = result.BodyAnim;
				if (AnimName.IsRide(result.BodyAnim))
				{
					appearance.assets[11].Name = AnimName.ToRideName(result.BodyAnim);
				}
			}
			else
			{
				appearance.AnimsetNames = CharacterAnimset.FixCommaSeparated(result.BodyAnims).Item2;
				appearance.AnimSet = new CharacterAnimset(appearance.AnimsetNames, appearance.WeaponStyle);
				if (appearance.AnimsetNames.Count > 0)
				{
					appearance.assets[10].Name = appearance.AnimsetNames[appearance.AnimsetNames.Count - 1];
				}

				if (appearance.WeaponStyle == WeaponStyle.DoNothing)
				{
					if (appearance.IsBigDragon || appearance.assets[1].Name == "uBody_null")
					{
						appearance.WeaponStyle = mapDistance_1or2 == 1 ? WeaponStyle.Hit : WeaponStyle.Magic;
					}
				}
			}

			int count = UnityEngine.Mathf.Min(appearance.accTargets.Length, result.Accessories.Count);
			for (int i = 0; i < count; i++)
			{
				appearance.assets[12 + i].Name = result.Accessories[i].Model;
				appearance.accTargets[i] = result.Accessories[i].Locator;
			}

			appearance.MaskColor100 = result.MaskColor100;
			appearance.MaskColor075 = result.MaskColor075;
			appearance.MaskColor050 = result.MaskColor050;
			appearance.MaskColor025 = result.MaskColor025;
			appearance.SkinColor = result.SkinColor;
			appearance.GradColor = result.GradColor;
			appearance.HairColor = result.HairColor;
			appearance.ToonShadowColor = result.ToonShadowColor;
			appearance.Sound = result.Sound;
			appearance.Proportion.ImportFromAssetResult(result);
			result.TryDump();
			return appearance;
		}

		public WeaponStyle CalcWeaponStyle(int mapDistance = 1)
		{
			CharacterAsset mainHand = MainHandModel;
			if (mainHand == null)
			{
				return WeaponStyle.DoNothing;
			}

			string name = mainHand.Name;
			if (name.Contains("_Bw"))
			{
				return WeaponStyle.Shoot;
			}

			if (name.Contains("_Mg") || name.Contains("_Rd"))
			{
				return WeaponStyle.Magic;
			}

			if (mapDistance != 1)
			{
				CharacterAsset asset = assets[9];
				string assetName = asset == null ? null : asset.Name;
				if (Kaneko.IsNotNull(assetName))
				{
					if (assetName.StartsWith("WP_"))
					{
						return WeaponStyle.Shoot;
					}

					return WeaponStyle.Magic;
				}
			}

			return WeaponStyle.Hit;
		}
	}
}
