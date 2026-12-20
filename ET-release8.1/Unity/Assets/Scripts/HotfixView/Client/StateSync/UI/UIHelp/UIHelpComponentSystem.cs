using System;
using System.Collections.Generic;
using ET;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using GameLogic;
using TEngine;

namespace ET.Client
{
    [EntitySystemOf(typeof(UIHelpComponent))]
    [FriendOf(typeof(UIHelpComponent))]
    public static partial class UIHelpComponentSystem
    {
        [EntitySystem]
		private static void Awake(this UIHelpComponent self)
		{ 
			UIBindComponent m_bindComponent = self.GetParent<UI>().GameObject.GetComponent<UIBindComponent>();
			self.m_goPanel = m_bindComponent.GetGameObject(0);
			self.m_btnTap1 = m_bindComponent.GetComponent<Button>(1);
			self.m_btnTap1.onClick.AddListener(() => { self.OnTap1(); });
			self.m_btnTap2 = m_bindComponent.GetComponent<Button>(2);
			self.m_btnTap2.onClick.AddListener(() => { self.OnTap2(); });
			self.m_btnTap3 = m_bindComponent.GetComponent<Button>(3);
			self.m_btnTap3.onClick.AddListener(() => { self.OnTap3(); });
			self.m_btnTap4 = m_bindComponent.GetComponent<Button>(4);
			self.m_btnTap4.onClick.AddListener(() => { self.OnTap4(); });
			self.m_inputAll = m_bindComponent.GetComponent<InputField>(5);
			self.m_toggle1 = m_bindComponent.GetComponent<Toggle>(6);
			self.m_goP1 = m_bindComponent.GetGameObject(7);
			self.m_btnP1rankList = m_bindComponent.GetComponent<Button>(8);
			self.m_btnP1rankList.onClick.AddListener(() => { self.OnP1rankList(); });
			self.m_btnP1addMail = m_bindComponent.GetComponent<Button>(9);
			self.m_btnP1addMail.onClick.AddListener(() => { self.OnP1addMail(); });
			self.m_btnP1GetMail = m_bindComponent.GetComponent<Button>(10);
			self.m_btnP1GetMail.onClick.AddListener(() => { self.OnP1GetMail(); });
			self.m_btnP1ReadMail = m_bindComponent.GetComponent<Button>(11);
			self.m_btnP1ReadMail.onClick.AddListener(() => { self.OnP1ReadMail(); });
			self.m_btnP1CollectMail = m_bindComponent.GetComponent<Button>(12);
			self.m_btnP1CollectMail.onClick.AddListener(() => { self.OnP1CollectMail(); });
			self.m_btnP1TransferMap = m_bindComponent.GetComponent<Button>(13);
			self.m_btnP1TransferMap.onClick.AddListener(() => { self.OnP1TransferMap(); });
			self.m_btnP1CreateTeam = m_bindComponent.GetComponent<Button>(14);
			self.m_btnP1CreateTeam.onClick.AddListener(() => { self.OnP1CreateTeam(); });
			self.m_btnP1LeaveTeam = m_bindComponent.GetComponent<Button>(15);
			self.m_btnP1LeaveTeam.onClick.AddListener(() => { self.OnP1LeaveTeam(); });
			self.m_btnP1DissolveTeam = m_bindComponent.GetComponent<Button>(16);
			self.m_btnP1DissolveTeam.onClick.AddListener(() => { self.OnP1DissolveTeam(); });
			self.m_btnP1NextDayNight = m_bindComponent.GetComponent<Button>(17);
			self.m_btnP1NextDayNight.onClick.AddListener(() => { self.OnP1NextDayNight(); });
			self.m_goP2 = m_bindComponent.GetGameObject(18);
			self.m_btnP2SetSkillLevel = m_bindComponent.GetComponent<Button>(19);
			self.m_btnP2SetSkillLevel.onClick.AddListener(() => { self.OnP2SetSkillLevel(); });
			self.m_btnP2SetHPSPFull = m_bindComponent.GetComponent<Button>(20);
			self.m_btnP2SetHPSPFull.onClick.AddListener(() => { self.OnP2SetHPSPFull(); });
			self.m_btnP2AddExp = m_bindComponent.GetComponent<Button>(21);
			self.m_btnP2AddExp.onClick.AddListener(() => { self.OnP2AddExp(); });
			self.m_btnP2AddLevel = m_bindComponent.GetComponent<Button>(22);
			self.m_btnP2AddLevel.onClick.AddListener(() => { self.OnP2AddLevel(); });
			self.m_goP3 = m_bindComponent.GetGameObject(23);
			self.m_btnP3bag = m_bindComponent.GetComponent<Button>(24);
			self.m_btnP3bag.onClick.AddListener(() => { self.OnP3bag(); });
			self.m_btnP3addItem = m_bindComponent.GetComponent<Button>(25);
			self.m_btnP3addItem.onClick.AddListener(() => { self.OnP3addItem(); });
			self.m_btnP3removeItem = m_bindComponent.GetComponent<Button>(26);
			self.m_btnP3removeItem.onClick.AddListener(() => { self.OnP3removeItem(); });
			self.m_goP4 = m_bindComponent.GetGameObject(27);
			self.m_btnP4CreateMonster = m_bindComponent.GetComponent<Button>(28);
			self.m_btnP4CreateMonster.onClick.AddListener(() => { self.OnP4CreateMonster(); });
			self.m_btnGM = m_bindComponent.GetComponent<Button>(29);
			self.m_btnGM.onClick.AddListener(() => { self.OnGM(); });
		
			self.m_GOs.Clear();
			self.m_GOs.Add(self.m_goP1);
			self.m_GOs.Add(self.m_goP2);
			self.m_GOs.Add(self.m_goP3);
			self.m_GOs.Add(self.m_goP4);

			self.HideAllPanel();
			self.m_goP1.SetActive(true);
			self.m_goPanel.SetActive(false);
		}
		
		[EntitySystem]
		private static void Destroy(this UIHelpComponent self)
		{
			self.m_GOs.Clear();
		}

		private static void HideAllPanel(this UIHelpComponent self)
		{
			for (int i=0;i<self.m_GOs.Count;i++) {
				self.m_GOs[i].SetActive(false);
			}
		}

		public static void OnGM(this UIHelpComponent self)
		{
			self.m_goPanel.SetActive(!self.m_goPanel.activeSelf);
		}

		public static void OnTap1(this UIHelpComponent self)
		{
			self.HideAllPanel();
			self.m_goP1.SetActive(true);
		}

		public static void OnTap2(this UIHelpComponent self)
		{
			self.HideAllPanel();
			self.m_goP2.SetActive(true);
		}

		public static void OnTap3(this UIHelpComponent self)
		{
			self.HideAllPanel();
			self.m_goP3.SetActive(true);
		}

		public static void OnTap4(this UIHelpComponent self)
		{
			self.HideAllPanel();
			self.m_goP4.SetActive(true);
		}

		#region P1
		public static void OnP1rankList(this UIHelpComponent self)
		{
			RankHelper.GetRankInfo(self.Root()).Coroutine();
		}
		
		//新增一个邮件
		public static void OnP1addMail(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}

			if (int.TryParse(val,out int result))
			{
				MailHelper.GMAddMail(self.Root(),result).Coroutine();
			}
		}
		//获得自己身上所有邮件
		public static void OnP1GetMail(this UIHelpComponent self)
		{
			MailHelper.GMGetMail(self.Root()).Coroutine();
		}
		//读取邮件
		public static void OnP1ReadMail(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}

			if (long.TryParse(val,out long result))
			{
				MailHelper.GMReadMail(self.Root(),result).Coroutine();
			}
			
		}
		//领取邮箱奖励
		public static void OnP1CollectMail(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}

			if (long.TryParse(val,out long result))
			{
				MailHelper.GMCollectAttachmentMail(self.Root(),result).Coroutine();
			}

		}
		//传送
		public static void OnP1TransferMap(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}

			if (int.TryParse(val,out int result))
			{
				MapHelper.GMTransferMap(self.Root(),result).Coroutine();
			}

		}

		//创建队伍
		public static void OnP1CreateTeam(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}
			RelationshipHelper.GMCreateTeam(self.Root(),val).Coroutine();
		}
		//离开队伍
		public static void OnP1LeaveTeam(this UIHelpComponent self)
		{
			RelationshipHelper.GMLeaveTeam(self.Root(),false).Coroutine();
		}
		//解散队伍
		public static void OnP1DissolveTeam(this UIHelpComponent self)
		{
			RelationshipHelper.GMLeaveTeam(self.Root(),true).Coroutine();
		}
		
		public static void OnP1NextDayNight(this UIHelpComponent self)
		{
			DayNightHelper.GMNextDayNight(self.Root()).Coroutine();
		}

		public static void OnToggle1Change(this UIHelpComponent self, bool isOn)
		{
		}

		#endregion

		#region  P2
		
		//释放技能测试 直接找最近的单位
		public static void OnP2CastSimple(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrEmpty(val))
			{
				return;
			}

			if (int.TryParse(val,out int result))
			{
				BattleHelper.GMCastSimple(self.Root(), result).Coroutine();
			}

		}
		
		
		// 学技能：输入 SkillConfig.Id,等级（如 1,5）；服务端 SkillLevels / CD 均 keyed by SkillConfig.Id
		public static void OnP2SetSkillLevel(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrWhiteSpace(val))
			{
				return;
			}

			val = val.Trim();
			int skillConfigId;
			int level = 1;
			int comma = val.IndexOf(',');
			if (comma >= 0)
			{
				if (!int.TryParse(val.Substring(0, comma).Trim(), out skillConfigId))
				{
					return;
				}

				if (!int.TryParse(val.Substring(comma + 1).Trim(), out level) || level <= 0)
				{
					return;
				}
			}
			else if (!int.TryParse(val, out skillConfigId))
			{
				return;
			}

			GmSetSkillLevelAndRefreshSkillUiAsync(self, skillConfigId, level).Coroutine();
		}

		private static async ETTask GmSetSkillLevelAndRefreshSkillUiAsync(UIHelpComponent self, int skillConfigId, int level)
		{
			await BattleHelper.GMSetSkillLevel(self.Root(), skillConfigId, level);
			self.Scene().GetComponent<UIComponent>()?.Get(UIType.UISkill)?.GetComponent<UISkillComponent>()?.RefreshSkillPanel();
		}
		
		public static void OnP2SetHPSPFull(this UIHelpComponent self)
		{
			BattleHelper.GMSetHPSPFull(self.Root()).Coroutine();
		}
		
		// 加经验：输入栏填增加的经验值（当前等级经验条），可连续升级
		public static void OnP2AddExp(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrWhiteSpace(val))
			{
				Log.Warning("GM 加经验：请在输入栏填写经验数值");
				return;
			}

			if (!long.TryParse(val.Trim(), out long exp) || exp <= 0)
			{
				Log.Warning("GM 加经验：须为大于 0 的整数");
				return;
			}

			BattleHelper.GMAddBaseExp(self.Root(), exp).Coroutine();
		}

		// 升级：输入栏填升级次数（不扣经验条）
		public static void OnP2AddLevel(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrWhiteSpace(val))
			{
				Log.Warning("GM 升级：请在输入栏填写升级次数");
				return;
			}

			if (!int.TryParse(val.Trim(), out int count) || count <= 0)
			{
				Log.Warning("GM 升级：须为大于 0 的整数");
				return;
			}

			BattleHelper.GMLevelUp(self.Root(), count).Coroutine();
		}

		#endregion
		
		#region p3
		// 背包按钮：已打开则关闭，否则打开并拉取服务器背包数据
		public static void OnP3bag(this UIHelpComponent self)
		{
			Scene scene = self.Root().CurrentScene();
			if (scene != null)
			{
				UIBagHelper.Open(scene);
			}
		}
		
		//增加道具：配置Id 或 配置Id,数量，例如 1001 或 1001,5
		public static void OnP3addItem(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrWhiteSpace(val))
			{
				return;
			}

			val = val.Trim();
			int configId;
			int count = 1;
			int comma = val.IndexOf(',');
			if (comma >= 0)
			{
				if (!int.TryParse(val.Substring(0, comma).Trim(), out configId))
				{
					return;
				}

				if (!int.TryParse(val.Substring(comma + 1).Trim(), out count) || count <= 0)
				{
					return;
				}
			}
			else if (!int.TryParse(val, out configId))
			{
				return;
			}

			KnapsackHelper.RequestAddItem(self.Root(), KnapsackContainerType.Inventory, configId, count).Coroutine();
		}
		
		// 移除道具：输入背包格子 Index 0~29，客户端换算 ItemId 后走原删除协议
		public static void OnP3removeItem(this UIHelpComponent self)
		{
			var val = self.m_inputAll.text;
			if (string.IsNullOrWhiteSpace(val))
			{
				return;
			}

			if (!int.TryParse(val.Trim(), out int slotIndex))
			{
				return;
			}

			int maxLoad = KnapsackConfigHelper.GetKnapsackMaxLoad();
			if (!KnapsackSlotHelper.IsValidSlotIndex(slotIndex, maxLoad))
			{
				Log.Warning($"GM 移除道具：Index 须在 0~{maxLoad - 1}，当前={slotIndex}");
				return;
			}

			ClientKnapsackComponent knapsack = self.Root().GetComponent<ClientKnapsackComponent>();
			if (knapsack == null)
			{
				Log.Error("GM 移除道具：未找到 ClientKnapsackComponent");
				return;
			}

			ClientKnapsackContainerComponent inventory =
				knapsack.GetContainer((int)KnapsackContainerType.Inventory);
			Item item = inventory?.GetItemBySlotIndex(slotIndex);
			if (item == null)
			{
				Log.Warning($"GM 移除道具：格子 {slotIndex} 为空");
				return;
			}

			KnapsackHelper.RequestRemoveItem(self.Root(), KnapsackContainerType.Inventory, item.Id).Coroutine();
		}

		#endregion

		#region  P4
		/// <summary>仅作朝向提示；落点由服务端按玩家坐标与前后偏移计算。</summary>
		private const float P4CreateMonsterOffset = 1f;

		/// <summary>输入 MonsterConfigId 或 MonsterConfigId,阵营Id（阵营省略=与主角相同）。CampB(2)刷前方，其余刷后方。</summary>
		public static void OnP4CreateMonster(this UIHelpComponent self)
		{
			if (!TryParseP4CreateMonsterInput(self.m_inputAll.text, out int monsterConfigId, out int factionId))
			{
				return;
			}

			Scene scene = self.Root().CurrentScene();
			if (scene == null)
			{
				Log.Warning("GM 创建怪物：CurrentScene 为空");
				return;
			}

			Unit myUnit = UnitHelper.GetMyUnitFromCurrentScene(scene);
			if (myUnit == null)
			{
				Log.Warning("GM 创建怪物：未找到主角单位");
				return;
			}

			bool spawnInFront = factionId == (int)CampType.CampB;
			float3 position = CalcP4SpawnHintPosition(myUnit, spawnInFront);
			MonsterHelper.GMCreateMonster(self.Root(), position, monsterConfigId, spawnInFront, factionId).Coroutine();
		}

		private static bool TryParseP4CreateMonsterInput(string raw, out int monsterConfigId, out int factionId)
		{
			monsterConfigId = 0;
			factionId = 0;
			if (string.IsNullOrWhiteSpace(raw))
			{
				Log.Warning("GM 创建怪物：请填写 MonsterConfig Id 或 Id,阵营（如 99999,1）");
				return false;
			}

			string val = raw.Trim();
			int comma = val.IndexOf(',');
			if (comma >= 0)
			{
				if (!int.TryParse(val.Substring(0, comma).Trim(), out monsterConfigId) || monsterConfigId <= 0)
				{
					Log.Warning("GM 创建怪物：怪物 Id 须为大于 0 的整数");
					return false;
				}

				if (!int.TryParse(val.Substring(comma + 1).Trim(), out factionId) || factionId < 0)
				{
					Log.Warning("GM 创建怪物：阵营 Id 须为不小于 0 的整数");
					return false;
				}

				return true;
			}

			if (!int.TryParse(val, out monsterConfigId) || monsterConfigId <= 0)
			{
				Log.Warning("GM 创建怪物：怪物 Id 须为大于 0 的整数");
				return false;
			}

			return true;
		}

		private static float3 CalcP4SpawnHintPosition(Unit myUnit, bool spawnInFront)
		{
			float3 forward = myUnit.Forward;
			if (math.lengthsq(forward) < 1e-6f)
			{
				forward = new float3(0f, 0f, 1f);
			}
			else
			{
				forward = math.normalize(new float3(forward.x, 0f, forward.z));
			}

			return spawnInFront
				? myUnit.Position + forward * P4CreateMonsterOffset
				: myUnit.Position - forward * P4CreateMonsterOffset;
		}

		#endregion
    }
}
