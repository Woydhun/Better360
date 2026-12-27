using System;
using System.Drawing;
using X360.Other;

namespace X360.Profile
{
	public sealed class GameGPD : GPD
	{
		public AchievementEntry[] Achievements
		{
			get
			{
				return xAchievements.ToArray();
			}
		}

		internal uint xCalcGST()
		{
			uint num = 0u;
			AchievementEntry[] achievements = Achievements;
			foreach (AchievementEntry achievementEntry in achievements)
			{
				if (achievementEntry.Unlocked)
				{
					num += achievementEntry.Worth;
				}
			}
			return num;
		}

		internal uint xCalcUT()
		{
			uint num = 0u;
			AchievementEntry[] achievements = Achievements;
			foreach (AchievementEntry achievementEntry in achievements)
			{
				if (achievementEntry.Unlocked)
				{
					num++;
				}
			}
			return num;
		}

		internal uint xCalcGSP()
		{
			uint num = 0u;
			AchievementEntry[] achievements = Achievements;
			foreach (AchievementEntry achievementEntry in achievements)
			{
				num += achievementEntry.Worth;
			}
			return num;
		}

		public uint CalculateTotalCred()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint result = xCalcGST();
			xActive = false;
			return result;
		}

		public uint CalculateUnlockCount()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint result = xCalcUT();
			xActive = false;
			return result;
		}

		public uint CalculatePossibleCred()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint result = xCalcGSP();
			xActive = false;
			return result;
		}

		internal bool xFC(uint xIn)
		{
			Setting setting = xGetSetting(GPDIDs.GCardTitleCreditEarned, SettingType.UInt32);
			if (setting == null)
			{
				xAddSetting(268697656L, xIn, true, SyncType.Server);
			}
			else
			{
				setting.Data = xIn;
				setting.xUpdate(SyncType.Server);
			}
			return true;
		}

		public bool FixCredit(uint xIn)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				return xFC(xIn) & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		internal bool xFUC(uint xIn)
		{
			Setting setting = xGetSetting(GPDIDs.GCardTitleAchievementsEarned, SettingType.UInt32);
			if (setting == null)
			{
				xAddSetting(268697657L, xIn, true, SyncType.Server);
			}
			else
			{
				setting.Data = xIn;
				setting.xUpdate(SyncType.Server);
			}
			return true;
		}

		public bool FixUnlockedCount(uint xIn)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				return xFUC(xIn) & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		internal bool FCAC()
		{
			return xFUC(xCalcUT()) & xFC(xCalcGST());
		}

		public bool FixCredAndCount()
		{
			if (!ParseCheck())
			{
				return false;
			}
			return FCAC() & !(xActive = false);
		}

		public bool UnlockAll(uint MinutesBetween)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				DateTime now = DateTime.Now;
				AchievementEntry[] achievements = Achievements;
				foreach (AchievementEntry achievementEntry in achievements)
				{
					if (!achievementEntry.Unlocked)
					{
						achievementEntry.LockType = FlagType.UnlockedOnline;
						achievementEntry.UnlockTime = now;
						achievementEntry.xUpdate(true);
						now.AddMinutes(MinutesBetween);
					}
				}
				FCAC();
				return !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		private int sortsync(SyncPair xb, SyncPair xc)
		{
			return xb.ID.CompareTo(xc.ID);
		}

		internal bool xErase()
		{
			for (int i = 0; i < xImages.Count; i++)
			{
				if (xImages[i].ID != 32768)
				{
					xFreeEnts.Add(new FreeSpaceEntry(xImages[i]));
					xImages.RemoveAt(i--);
				}
			}
			for (int j = 0; j < xSyncs.Count; j++)
			{
				if (xSyncs[j].NS == NameSpace.Achievement || xSyncs[j].NS == NameSpace.Setting)
				{
					xSyncs[j].xLastSync = 0L;
					xSyncs[j].xNext = 1L;
					xSyncs[j].xServerSync = TimeStamps.DateTimeZero.ToBinary();
					xSyncs[j].xUpdate();
				}
			}
			foreach (AchievementEntry item in xAchievements)
			{
				item.LockType = FlagType.Locked;
				item.xUpdate(true);
			}
			for (int k = 0; k < xUserSettings.Count; k++)
			{
				if (xDeleteSetting(xUserSettings[k].ID))
				{
					k--;
				}
			}
			for (int l = 0; l < xIndexRecords.Count; l++)
			{
				if (xIndexRecords[l].NS == NameSpace.Achievement)
				{
					xIndexRecords[l].xpairs.Reverse();
					xIndexRecords[l].xUpdate();
				}
				else if (xIndexRecords[l].NS == NameSpace.Setting)
				{
					xFreeEnts.Add(new FreeSpaceEntry(xIndexRecords[l]));
					xIndexRecords.RemoveAt(l--);
				}
			}
			return PatchFree() & UpdateHeader(true);
		}

		public bool EraseGPD()
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				return xErase() & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public Image GetAchievementImage(int xAchievementIndex)
		{
			if (xAchievements.Count == 0)
			{
				return PublicResources.NoImage;
			}
			if (xAchievements[xAchievementIndex].Unlocked)
			{
				Image imageByID = GetImageByID(xAchievements[xAchievementIndex].imageID);
				if (imageByID != null)
				{
					return imageByID;
				}
				return PublicResources.NoImage;
			}
			return PublicResources.Locked;
		}

		public GameGPD(string GPDLocale, uint TitleID)
			: base(GPDLocale, TitleID)
		{
			if (!IsValid)
			{
				return;
			}
			xTitlesPlayed.Clear();
			for (int i = 0; i < xAchievements.Count; i++)
			{
				if (!xAchievements[i].LoadDetails())
				{
					xAchievements.RemoveAt(i--);
				}
			}
			xActive = false;
		}
	}
}
