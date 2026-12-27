using System;
using System.Runtime.CompilerServices;
using System.Threading;
using X360.IO;
using X360.Other;
using X360.Profile;

namespace X360.STFS
{
	public sealed class ProfilePackage : STFSPackage
	{
		[CompilerGenerated]
		private DashGPD xUserGPD;

		[CompilerGenerated]
		private UserAccount xUserFile;

		public DashGPD UserGPD
		{
			get
			{
				return xUserGPD;
			}
		}

		public bool IsValidProfile
		{
			get
			{
				if (xUserFile != null)
				{
					return xUserFile != null;
				}
				return false;
			}
		}

		public bool HasDashGPD
		{
			get
			{
				return xUserGPD != null;
			}
		}

		public bool HasValidAccount
		{
			get
			{
				return xUserFile != null;
			}
		}

		public UserAccount UserFile
		{
			get
			{
				return xUserFile;
			}
		}

		public ProfilePackage(ref STFSPackage x)
			: base(ref x)
		{
			if (Header.ThisType == PackageType.Profile)
			{
				LoadProfile(true);
			}
		}

		public ProfilePackage(ref DJsIO x, LogRecord LogIn)
			: base(x, LogIn)
		{
			if (Header.ThisType == PackageType.Profile)
			{
				LoadProfile(true);
			}
		}

		public bool SaveDash()
		{
			if (!ParseCheck() || !HasDashGPD)
			{
				return false;
			}
			return xSaveDash();
		}

		public bool SaveAccount()
		{
			if (!ParseCheck() || !HasValidAccount)
			{
				return false;
			}
			return xSaveAccount();
		}

		private bool xSaveDash()
		{
			FileEntry file = GetFile("FFFE07D1.gpd");
			if (file == null)
			{
				return false;
			}
			return file.Replace(xUserGPD.xIO);
		}

		private bool xSaveAccount()
		{
			FileEntry file = GetFile("Account");
			if (file == null)
			{
				return false;
			}
			return file.Replace(xUserFile.IO);
		}

		public GameGPD ReadGame(uint ID, out FileEntry xEntry)
		{
			xEntry = null;
			if (!ParseCheck())
			{
				return null;
			}
			if (UserGPD == null)
			{
				return null;
			}
			FileEntry file = GetFile(ID.ToString("X") + ".gpd");
			if (file == null)
			{
				return null;
			}
			DJsIO tempIO = file.GetTempIO(true);
			if (tempIO == null || !tempIO.Accessed)
			{
				tempIO.Close();
				VariousFunctions.DeleteFile(tempIO.FileNameLong);
				return null;
			}
			tempIO.Close();
			GameGPD gameGPD = new GameGPD(tempIO.FileNameLong, ID);
			if (gameGPD.IsValid)
			{
				xEntry = file;
				return gameGPD;
			}
			return null;
		}

		public bool LoadProfile()
		{
			return LoadProfile(true);
		}

		private bool LoadProfile(bool xboth)
		{
			if (!ParseCheck())
			{
				return false;
			}
			bool flag = true;
			if (xboth)
			{
				FileEntry file = GetFile("Account");
				if (file != null && file.Size == 404)
				{
					if (HasValidAccount)
					{
						xUserFile.IO.Dispose();
					}
					AddToLog("Parsing Account file");
					DJsIO tempIO = file.GetTempIO(true);
					if (tempIO == null || !tempIO.Accessed)
					{
						if (tempIO != null)
						{
							tempIO.Dispose();
							VariousFunctions.DeleteFile(tempIO.FileNameLong);
						}
					}
					else
					{
						xUserFile = new UserAccount(tempIO, AccountType.Stock, true);
						flag = xUserFile.Success;
						if (!xUserFile.Success)
						{
							xUserFile = new UserAccount(tempIO, AccountType.Kits, true);
							flag = xUserFile.Success;
							if (!xUserFile.Success)
							{
								xUserFile = null;
							}
						}
					}
				}
			}
			FileEntry file2 = GetFile("FFFE07D1.gpd");
			if (file2 != null)
			{
				AddToLog("Parsing User GPD");
				DJsIO tempIO2 = file2.GetTempIO(true);
				if (tempIO2 == null || !tempIO2.Accessed)
				{
					if (tempIO2 != null)
					{
						VariousFunctions.DeleteFile(tempIO2.FileNameLong);
					}
				}
				else
				{
					try
					{
						tempIO2.Close();
						if (HasDashGPD)
						{
							xUserGPD.xIO.Dispose();
						}
						xUserGPD = new DashGPD(tempIO2.FileNameLong);
						flag &= xUserGPD.IsValid;
						if (!xUserGPD.IsValid)
						{
							xUserGPD = null;
							tempIO2.Dispose();
							VariousFunctions.DeleteFile(tempIO2.FileNameLong);
						}
					}
					catch
					{
						xUserGPD = null;
					}
				}
			}
			return flag;
		}

		public bool MakeHDDAccountCopy(string xOutLocation)
		{
			if (!ParseCheck())
			{
				return false;
			}
			ProfilePackage profilePackage = null;
			try
			{
				if (MakeBackup(xOutLocation))
				{
					profilePackage = (ProfilePackage)new STFSPackage(xOutLocation, null);
					if (!profilePackage.ParseSuccess)
					{
						throw new Exception();
					}
					profilePackage.UserFile.ForceIntoHDDAccount();
					profilePackage.xSaveAccount();
					profilePackage.xIO.Close();
					return true;
				}
				return false;
			}
			catch
			{
				profilePackage.xIO.Close();
				VariousFunctions.DeleteFile(profilePackage.xIO.FileNameLong);
				return false;
			}
		}

		public bool UnlockAll(uint MinutesBetween)
		{
			if (!ParseCheck())
			{
				return false;
			}
			if (!HasDashGPD)
			{
				return false;
			}
			try
			{
				TitlePlayedEntry[] titlesPlayed = UserGPD.TitlesPlayed;
				foreach (TitlePlayedEntry titlePlayedEntry in titlesPlayed)
				{
					FileEntry xEntry;
					GameGPD gameGPD = ReadGame(titlePlayedEntry.TitleID, out xEntry);
					if (gameGPD != null)
					{
						gameGPD.UnlockAll(MinutesBetween);
						uint earnedCount = 0u;
						uint earnedWorth = 0u;
						gameGPD.FixCredAndCount();
						if (xEntry.Replace(gameGPD.xIO))
						{
							titlePlayedEntry.EarnedCount = earnedCount;
							titlePlayedEntry.EarnedWorth = earnedWorth;
							titlePlayedEntry.PossibleWorth = gameGPD.xCalcGSP();
							titlePlayedEntry.xUpdate();
						}
					}
				}
				xUserGPD.UpdateGamerScore();
				xSaveDash();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public UserInfo GetUserStrings()
		{
			if (!ParseCheck() || !HasDashGPD)
			{
				return null;
			}
			UserInfo userInfo = new UserInfo();
			Setting setting = xUserGPD.GetSetting(GPDIDs.GCardName);
			if (setting != null && setting.ContentType == SettingType.Unicode)
			{
				userInfo.Name = (string)setting.Data;
			}
			setting = xUserGPD.GetSetting(GPDIDs.GCardMotto);
			if (setting != null && setting.ContentType == SettingType.Unicode)
			{
				userInfo.Motto = (string)setting.Data;
			}
			setting = xUserGPD.GetSetting(GPDIDs.GCardUserLocale);
			if (setting != null && setting.ContentType == SettingType.Unicode)
			{
				userInfo.Location = (string)setting.Data;
			}
			setting = xUserGPD.GetSetting(GPDIDs.GCardUserBio);
			if (setting != null && setting.ContentType == SettingType.Unicode)
			{
				userInfo.Bio = (string)setting.Data;
			}
			return userInfo;
		}

		public bool AddGame(GameGPD xTitleGPD)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				if (xUserGPD == null || !xUserGPD.xIO.Accessed || !xTitleGPD.xIO.Accessed || !xTitleGPD.IsValid)
				{
					return false;
				}
				if (!UserGPD.AddGameViaGPD(xTitleGPD))
				{
					LoadProfile(false);
					return false;
				}
				if (!MakeFile(xTitleGPD.TitleID.ToString("X").ToUpper() + ".gpd", xTitleGPD.xIO, AddType.Replace))
				{
					return false;
				}
				if (!xSaveDash())
				{
					GetFile(xTitleGPD.TitleID.ToString("X").ToLower() + ".gpd").Delete();
					LoadProfile(false);
					return false;
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool SaveProfileInfo(string Name, string Motto, string Location, string Bio)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				if (Name != null)
				{
					if (Name != "")
					{
						xUserGPD.AddSetting(1090781248L, Name, true, SyncType.Server);
					}
					else
					{
						xUserGPD.DeleteSetting(1090781248L);
					}
				}
				if (Motto != null)
				{
					if (Motto != "")
					{
						xUserGPD.AddSetting(1076625425L, Motto, true, SyncType.Server);
					}
					else
					{
						xUserGPD.DeleteSetting(1076625425L);
					}
				}
				if (Location != null)
				{
					if (Location != "")
					{
						xUserGPD.AddSetting(1079115841L, Location, true, SyncType.Server);
					}
					else
					{
						xUserGPD.DeleteSetting(1079115841L);
					}
				}
				if (Bio != null)
				{
					if (Bio != "")
					{
						xUserGPD.AddSetting(1139277891L, Bio, true, SyncType.Server);
					}
					else
					{
						xUserGPD.DeleteSetting(1139277891L);
					}
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool RemovePhDAT()
		{
			if (!ParseCheck())
			{
				return false;
			}
			FileEntry file = GetFile("cache/ph.dat");
			if (file == null)
			{
				return true;
			}
			return file.Delete();
		}

		public bool DeleteProfileFiles()
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				if (HasDashGPD)
				{
					UserGPD.xIO.Close();
					VariousFunctions.DeleteFile(UserGPD.xIO.FileNameLong);
				}
				if (HasValidAccount)
				{
					UserFile.IO.Close();
					VariousFunctions.DeleteFile(UserFile.IO.FileNameLong);
				}
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
