using X360.IO;

namespace X360.Profile
{
	public sealed class DashGPD : GPD
	{
		public TitlePlayedEntry[] TitlesPlayed
		{
			get
			{
				return xTitlesPlayed.ToArray();
			}
		}

		private bool xUpdateGS(uint NewGS)
		{
			try
			{
				Setting setting = xGetSetting(GPDIDs.GCardCredit, SettingType.UInt32);
				if (setting == null)
				{
					xAddSetting(268697606L, NewGS, true, SyncType.Server);
				}
				else
				{
					setting.Data = NewGS;
					setting.xUpdate(SyncType.Server);
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool UpdateGamerScore(uint NewGS)
		{
			if (!ParseCheck())
			{
				return false;
			}
			return xUpdateGS(NewGS) & !(xActive = false);
		}

		public bool UpdateGamerScore()
		{
			if (!ParseCheck())
			{
				return false;
			}
			return xUpdateGS(xCalcGST()) & !(xActive = false);
		}

		public uint GetGamerscore()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			Setting setting = xGetSetting(GPDIDs.GCardCredit, SettingType.UInt32);
			xActive = false;
			if (setting != null)
			{
				return (uint)setting.Data;
			}
			return 0u;
		}

		public uint CalculateAchievementsPossible()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint num = 0u;
			TitlePlayedEntry[] titlesPlayed = TitlesPlayed;
			foreach (TitlePlayedEntry titlePlayedEntry in titlesPlayed)
			{
				num += titlePlayedEntry.PossibleCount;
			}
			xActive = false;
			return num;
		}

		public uint CalculateAchievementsTotal()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint num = 0u;
			TitlePlayedEntry[] titlesPlayed = TitlesPlayed;
			foreach (TitlePlayedEntry titlePlayedEntry in titlesPlayed)
			{
				num += titlePlayedEntry.EarnedCount;
			}
			xActive = false;
			return num;
		}

		public uint CalculateGamerScorePossible()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint num = 0u;
			TitlePlayedEntry[] titlesPlayed = TitlesPlayed;
			foreach (TitlePlayedEntry titlePlayedEntry in titlesPlayed)
			{
				num += titlePlayedEntry.PossibleWorth;
			}
			xActive = false;
			return num;
		}

		private uint xCalcGST()
		{
			uint num = 0u;
			TitlePlayedEntry[] titlesPlayed = TitlesPlayed;
			foreach (TitlePlayedEntry titlePlayedEntry in titlesPlayed)
			{
				num += titlePlayedEntry.EarnedWorth;
			}
			return num;
		}

		public uint CalculateGamerScoreTotal()
		{
			if (!ParseCheck())
			{
				return 0u;
			}
			uint result = xCalcGST();
			xActive = false;
			return result;
		}

		public bool AddGameViaLiveHack(uint xTitleID)
		{
			if (!ParseCheck())
			{
				return false;
			}
			if (xTitleID == 0 || xTitleID == 4294838225u || xTitleID == 4294838238u)
			{
				return xActive = false;
			}
			foreach (TitlePlayedEntry item in xTitlesPlayed)
			{
				if (xTitleID == item.TitleID)
				{
					xActive = false;
					throw GPDExcepts.HasID;
				}
			}
			try
			{
				if (xTitlesPlayed.Count == 0)
				{
					return xActive = false;
				}
				xTitlesPlayed[0].xid = xTitleID;
				return xTitlesPlayed[0].xUpdate() && !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool AddGameViaGPD(GameGPD xTitle)
		{
			if (!ParseCheck())
			{
				return false;
			}
			if (xTitle.TitleID == 0 || xTitle.TitleID == 4294838225u || xTitle.TitleID == 4294838238u)
			{
				return xActive = false;
			}
			foreach (TitlePlayedEntry item in xTitlesPlayed)
			{
				if (xTitle.TitleID == item.TitleID)
				{
					xActive = false;
					throw GPDExcepts.HasID;
				}
			}
			try
			{
				string stringByID = xTitle.GetStringByID(32768L);
				if (stringByID == null)
				{
					xActive = false;
					throw GPDExcepts.NameError;
				}
				if (!xTitle.xErase())
				{
					return xActive = false;
				}
				int num = 40 + (stringByID.Length + 1) * 2;
				int num2 = AllocateData(num);
				if (num2 == -1)
				{
					return xActive = false;
				}
				XDBFEntry xEntry = new XDBFEntry(NameSpace.Title, xTitle.TitleID, num2, num, this);
				xIO.Position = num2 + HeaderSize;
				xIO.Write(xTitle.TitleID);
				xIO.Write((uint)xTitle.xAchievements.Count);
				xIO.Write(xTitle.xCalcUT());
				xIO.Write(xTitle.xCalcGSP());
				xIO.Write(xTitle.xCalcGST());
				xIO.Write(new byte[20]);
				xIO.Write(stringByID, StringForm.Unicode);
				xIO.Write((short)0);
				xIO.Flush();
				TitlePlayedEntry titlePlayedEntry = new TitlePlayedEntry(xEntry);
				if (!titlePlayedEntry.LoadDetails())
				{
					return xActive = false;
				}
				xTitlesPlayed.Add(titlePlayedEntry);
				Setting setting = xGetSetting(GPDIDs.GCardTitlesPlayed, SettingType.UInt32);
				if (setting == null)
				{
					xAddSetting(268697618L, xTitlesPlayed.Count, true, SyncType.Locale);
				}
				else
				{
					uint num3 = (uint)setting.Data;
					num3++;
					setting.Data = num3;
					setting.xUpdate(SyncType.Locale);
				}
				UpdateSync(NameSpace.Title, xTitle.TitleID, SyncType.Server);
				return UpdateHeader() & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool UpdateTitle(GameGPD xTitle)
		{
			if (!ParseCheck())
			{
				return false;
			}
			if (xTitle.TitleID == 0 || xTitle.TitleID == 4294838225u || xTitle.TitleID == 4294838238u)
			{
				return xActive = false;
			}
			try
			{
				xTitle.FCAC();
				bool flag = false;
				foreach (TitlePlayedEntry item in xTitlesPlayed)
				{
					if (item.TitleID == xTitle.TitleID)
					{
						item.EarnedCount = xTitle.CalculateUnlockCount();
						item.EarnedWorth = xTitle.CalculateTotalCred();
						item.PossibleWorth = xTitle.CalculatePossibleCred();
						item.xUpdate();
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return xActive = false;
				}
				return xUpdateGS(xCalcGST()) & !(xActive = false);
			}
			catch
			{
				return false;
			}
		}

		public DashGPD(string GPDLocale)
			: base(GPDLocale, 4294838225u)
		{
			if (!IsValid)
			{
				return;
			}
			xAchievements.Clear();
			for (int i = 0; i < xTitlesPlayed.Count; i++)
			{
				if (!xTitlesPlayed[i].LoadDetails())
				{
					xTitlesPlayed.RemoveAt(i--);
				}
			}
			xActive = false;
		}
	}
}
