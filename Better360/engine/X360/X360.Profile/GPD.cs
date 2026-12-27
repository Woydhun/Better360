using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using X360.IO;
using X360.Other;

namespace X360.Profile
{
	public class GPD
	{
		[CompilerGenerated]
		internal bool xActive;

		[CompilerGenerated]
		public uint TitleID;

		[CompilerGenerated]
		internal DJsIO xIO;

		[CompilerGenerated]
		internal int xEntryMax;

		[CompilerGenerated]
		internal int xEntryCurrent;

		[CompilerGenerated]
		internal int xFreeMax;

		[CompilerGenerated]
		internal int xFreeCurrent;

		[CompilerGenerated]
		internal bool xIsInErase;

		[CompilerGenerated]
		internal List<AchievementEntry> xAchievements = new List<AchievementEntry>();

		[CompilerGenerated]
		internal List<TitlePlayedEntry> xTitlesPlayed = new List<TitlePlayedEntry>();

		[CompilerGenerated]
		internal List<SyncEntry> xSyncs = new List<SyncEntry>();

		[CompilerGenerated]
		internal List<ImageEntry> xImages = new List<ImageEntry>();

		[CompilerGenerated]
		internal List<StringEntry> xStrings = new List<StringEntry>();

		[CompilerGenerated]
		internal List<Setting> xUserSettings = new List<Setting>();

		[CompilerGenerated]
		internal List<OtherEntry> xUnknownData = new List<OtherEntry>();

		[CompilerGenerated]
		internal List<RecordEntry> xIndexRecords = new List<RecordEntry>();

		[CompilerGenerated]
		internal List<FreeSpaceEntry> xFreeEnts = new List<FreeSpaceEntry>();

		public ImageEntry[] Images
		{
			get
			{
				return xImages.ToArray();
			}
		}

		public StringEntry[] Strings
		{
			get
			{
				return xStrings.ToArray();
			}
		}

		public Setting[] UserSettings
		{
			get
			{
				return xUserSettings.ToArray();
			}
		}

		public OtherEntry[] UnknownData
		{
			get
			{
				return xUnknownData.ToArray();
			}
		}

		internal int HeaderSize
		{
			get
			{
				return 24 + xEntryMax * 18 + xFreeMax * 8;
			}
		}

		public bool IsValid
		{
			get
			{
				return xIO != null;
			}
		}

		public RecordEntry[] IndexRecords
		{
			get
			{
				return xIndexRecords.ToArray();
			}
		}

		public SyncEntry[] SyncRecords
		{
			get
			{
				return xSyncs.ToArray();
			}
		}

		public string FileLocation
		{
			get
			{
				return xIO.FileNameLong;
			}
		}

		internal GPD(string GPDLocale, uint xTitleID)
		{
			xActive = true;
			xIO = new DJsIO(GPDLocale, DJFileMode.Open, true);
			if (!xIO.Accessed)
			{
				return;
			}
			TitleID = xTitleID;
			xIO.IsBigEndian = true;
			xIO.Position = 0L;
			if (xIO.ReadUInt32() != 1480868422)
			{
				throw GPDExcepts.IsntXDBF;
			}
			xIO.Position += 4L;
			xEntryMax = xIO.ReadInt32();
			xEntryCurrent = xIO.ReadInt32();
			xFreeMax = xIO.ReadInt32();
			xFreeCurrent = xIO.ReadInt32();
			List<XDBFEntry> list = new List<XDBFEntry>();
			try
			{
				for (int i = 0; i < xEntryCurrent; i++)
				{
					list.Add(new XDBFEntry(this));
				}
				xIO.Position = 24 + xEntryMax * 18;
				for (int j = 0; j < xFreeCurrent - 1; j++)
				{
					FreeSpaceEntry item = new FreeSpaceEntry(this);
					xFreeEnts.Add(item);
				}
				PatchFree();
				for (int k = 0; k < list.Count; k++)
				{
					XDBFEntry xDBFEntry = list[k];
					switch (xDBFEntry.ID)
					{
					case 4294967296L:
					{
						RecordEntry recordEntry = new RecordEntry(xDBFEntry);
						xIndexRecords.Add(recordEntry);
						if (recordEntry.NS == NameSpace.Achievement && xAchievements.Count == 0)
						{
							xIsInErase = true;
						}
						continue;
					}
					case 8589934592L:
					{
						SyncEntry item2 = new SyncEntry(xDBFEntry);
						xSyncs.Add(item2);
						continue;
					}
					}
					switch (xDBFEntry.NS)
					{
					case NameSpace.Nothing:
						list.RemoveAt(k--);
						break;
					case NameSpace.Achievement:
					{
						AchievementEntry item7 = new AchievementEntry(xDBFEntry);
						xAchievements.Add(item7);
						break;
					}
					case NameSpace.Image:
						if (!ContainsEntry(xDBFEntry))
						{
							ImageEntry item4 = new ImageEntry(xDBFEntry);
							xImages.Add(item4);
						}
						break;
					case NameSpace.Setting:
						if (!ContainsEntry(xDBFEntry))
						{
							Setting item6 = new Setting(xDBFEntry);
							xUserSettings.Add(item6);
						}
						break;
					case NameSpace.Title:
						if (!ContainsEntry(xDBFEntry))
						{
							TitlePlayedEntry item5 = new TitlePlayedEntry(xDBFEntry);
							xTitlesPlayed.Add(item5);
						}
						break;
					case NameSpace.String:
						if (!ContainsEntry(xDBFEntry))
						{
							StringEntry item3 = new StringEntry(xDBFEntry);
							xStrings.Add(item3);
						}
						break;
					default:
						list.RemoveAt(k--);
						xEntryCurrent--;
						break;
					}
				}
				for (int l = 0; l < xUserSettings.Count; l++)
				{
					if (!xUserSettings[l].LoadDetails())
					{
						OtherEntry item8 = new OtherEntry(xUserSettings[l]);
						xUnknownData.Add(item8);
						xUserSettings.RemoveAt(l--);
					}
				}
				for (int m = 0; m < xUnknownData.Count; m++)
				{
					if (!xUnknownData[m].LoadData())
					{
						xUnknownData.RemoveAt(m--);
						xEntryCurrent--;
					}
				}
				for (int n = 0; n < xImages.Count; n++)
				{
					if (!xImages[n].LoadImage())
					{
						xImages.RemoveAt(n--);
						xEntryCurrent--;
					}
				}
				for (int num = 0; num < xStrings.Count; num++)
				{
					if (!xStrings[num].LoadString())
					{
						xStrings.RemoveAt(num--);
						xEntryCurrent--;
					}
				}
				for (int num2 = 0; num2 < xIndexRecords.Count; num2++)
				{
					if (!xIndexRecords[num2].xLoadDetails())
					{
						xIndexRecords.RemoveAt(num2--);
						xEntryCurrent--;
					}
				}
				for (int num3 = 0; num3 < xSyncs.Count; num3++)
				{
					if (!xSyncs[num3].LoadSyncs())
					{
						xSyncs.RemoveAt(num3--);
						xEntryCurrent--;
					}
				}
				for (int num4 = 0; num4 < xFreeEnts.Count; num4++)
				{
					if (xFreeEnts[num4].Size == 0)
					{
						xFreeEnts.RemoveAt(num4--);
						xEntryCurrent--;
					}
				}
				xUserSettings.Sort(sortbyid);
				xAchievements.Sort(sortbyid);
			}
			catch (Exception ex)
			{
				xIO = null;
				throw ex;
			}
		}

		internal bool IncreaseXDBFCount()
		{
			DJsIO dJsIO = new DJsIO(true);
			try
			{
				dJsIO.Position = HeaderSize + 4590;
				xIO.Position = HeaderSize;
				int num = (int)(xIO.Length - xIO.Position);
				for (int i = 0; i < num; i++)
				{
					dJsIO.Write(xIO.ReadByte());
				}
				dJsIO.Position = 0L;
				dJsIO.Write(1480868422u);
				dJsIO.Write(65536);
				xEntryMax += 255;
				dJsIO.Write(xEntryMax);
				dJsIO.Write(xEntryCurrent);
				dJsIO.Write(xFreeCurrent);
				dJsIO.Write(xFreeMax);
				List<XDBFEntry> entries = GetEntries();
				foreach (XDBFEntry item in entries)
				{
					dJsIO.Write((ushort)item.NS);
					dJsIO.Write(item.ID);
					dJsIO.Write(item.xOffset);
					dJsIO.Write(item.Size);
				}
				dJsIO.Write(new byte[18 * (xEntryMax - entries.Count)]);
				foreach (FreeSpaceEntry item2 in xFreeEnts)
				{
					if (item2.Size != 0)
					{
						dJsIO.Write(item2.offset);
						dJsIO.Write(item2.Size);
					}
				}
				int num2 = (int)(dJsIO.Length - HeaderSize);
				dJsIO.Write(num2);
				dJsIO.Write(-1 - num2);
				dJsIO.Write(new byte[8 * (xFreeMax - (xFreeEnts.Count + 1))]);
				dJsIO.Flush();
				dJsIO.Close();
				xIO.Close();
				VariousFunctions.MoveFile(dJsIO.FileNameLong, xIO.FileNameLong);
				xIO = new DJsIO(xIO.FileNameLong, DJFileMode.Open, true);
				return true;
			}
			catch
			{
				dJsIO.Dispose(true);
				return false;
			}
		}

		internal bool ParseCheck()
		{
			if (!IsValid)
			{
				throw GPDExcepts.IsntXDBF;
			}
			if (xActive)
			{
				return false;
			}
			return xActive = true;
		}

		internal Setting xGetSetting(GPDIDs xIDType, SettingType xDataType)
		{
			if (!Enum.IsDefined(typeof(SettingType), xDataType))
			{
				return null;
			}
			foreach (Setting item in xUserSettings)
			{
				if (item.IDType == xIDType && item.ContentType == xDataType)
				{
					return item;
				}
			}
			return null;
		}

		internal Setting xGetSetting(GPDIDs xIDType)
		{
			foreach (Setting item in xUserSettings)
			{
				if (item.IDType == xIDType)
				{
					return item;
				}
			}
			return null;
		}

		public Setting GetSetting(GPDIDs xIDType)
		{
			if (!ParseCheck())
			{
				return null;
			}
			Setting result = xGetSetting(xIDType);
			xActive = false;
			return result;
		}

		public Setting GetSetting(GPDIDs xIDType, SettingType xDataType)
		{
			if (!ParseCheck())
			{
				return null;
			}
			Setting result = xGetSetting(xIDType, xDataType);
			xActive = false;
			return result;
		}

		public string GetStringByID(long xID)
		{
			if (!ParseCheck())
			{
				return null;
			}
			foreach (StringEntry item in xStrings)
			{
				if (item.ID == xID)
				{
					xActive = false;
					return item.Data;
				}
			}
			xActive = false;
			return null;
		}

		public Image GetImageByID(long xID)
		{
			if (!ParseCheck())
			{
				return null;
			}
			foreach (ImageEntry item in xImages)
			{
				if (item.ID == xID)
				{
					xActive = false;
					return item.ImageOutput;
				}
			}
			xActive = false;
			return null;
		}

		internal int AllocateData(int xSize)
		{
			int result = (int)xIO.Length - HeaderSize;
			for (int i = 0; i < xFreeEnts.Count; i++)
			{
				if (xFreeEnts[i].Size >= xSize)
				{
					result = xFreeEnts[i].offset;
					xFreeEnts[i].Allocate(xSize);
					if (xFreeEnts[i].Size == 0)
					{
						xFreeEnts.RemoveAt(i);
					}
					return result;
				}
			}
			List<XDBFEntry> entries = GetEntries();
			if (entries.Count < xEntryMax)
			{
				return result;
			}
			return -1;
		}

		private int sortbyid(XDBFEntry x1, XDBFEntry x2)
		{
			return x1.ID.CompareTo(x2.ID);
		}

		private XDBFEntry[] SortID(XDBFEntry[] xIn)
		{
			List<XDBFEntry> list = new List<XDBFEntry>();
			foreach (XDBFEntry item in xIn)
			{
				list.Add(item);
			}
			list.Sort(sortbyid);
			return list.ToArray();
		}

		private int SortDate(AchievementEntry Ee, AchievementEntry Er)
		{
			return Ee.UnlockTime.CompareTo(Er.UnlockTime);
		}

		private int SortID(AchievementEntry Ee, AchievementEntry Er)
		{
			return Ee.ID.CompareTo(Er.ID);
		}

		private List<XDBFEntry> GetEntries()
		{
			return GetEntries(xIsInErase);
		}

		private List<XDBFEntry> GetEntries(bool EraseMode)
		{
			List<XDBFEntry> list = new List<XDBFEntry>();
			if (EraseMode)
			{
				list.AddRange(SortID(xAchievements.ToArray()));
			}
			foreach (RecordEntry item in xIndexRecords)
			{
				if (item.NS == NameSpace.Achievement)
				{
					list.Add(item);
					break;
				}
			}
			foreach (SyncEntry item2 in xSyncs)
			{
				if (item2.NS == NameSpace.Achievement)
				{
					list.Add(item2);
					break;
				}
			}
			if (!EraseMode)
			{
				list.AddRange(SortID(xAchievements.ToArray()));
			}
			list.AddRange(SortID(xImages.ToArray()));
			list.AddRange(SortID(xUserSettings.ToArray()));
			foreach (RecordEntry item3 in xIndexRecords)
			{
				if (item3.NS == NameSpace.Setting)
				{
					list.Add(item3);
					break;
				}
			}
			foreach (SyncEntry item4 in xSyncs)
			{
				if (item4.NS == NameSpace.Setting)
				{
					list.Add(item4);
					break;
				}
			}
			list.AddRange(SortID(xTitlesPlayed.ToArray()));
			foreach (RecordEntry item5 in xIndexRecords)
			{
				if (item5.NS == NameSpace.Title)
				{
					list.Add(item5);
					break;
				}
			}
			foreach (SyncEntry item6 in xSyncs)
			{
				if (item6.NS == NameSpace.Title)
				{
					list.Add(item6);
					break;
				}
			}
			list.AddRange(SortID(xStrings.ToArray()));
			return list;
		}

		internal bool UpdateHeader()
		{
			return UpdateHeader(false);
		}

		internal bool UpdateHeader(bool EraseMode)
		{
			try
			{
				List<XDBFEntry> entries = GetEntries(EraseMode);
				xIO.Position = 8L;
				xIO.Write(xEntryMax);
				xEntryCurrent = entries.Count;
				xIO.Write(entries.Count);
				xIO.Write(xFreeMax);
				xFreeCurrent = xFreeEnts.Count + 1;
				xIO.Write(xFreeCurrent);
				foreach (XDBFEntry item in entries)
				{
					xIO.Write((ushort)item.NS);
					xIO.Write(item.ID);
					xIO.Write(item.xOffset);
					xIO.Write(item.Size);
				}
				xIO.Write(new byte[18 * (xEntryMax - entries.Count)]);
				foreach (FreeSpaceEntry item2 in xFreeEnts)
				{
					if (item2.Size != 0)
					{
						xIO.Write(item2.offset);
						xIO.Write(item2.Size);
					}
				}
				int num = (int)(xIO.Length - HeaderSize);
				xIO.Write(num);
				xIO.Write(-1 - num);
				xIO.Write(new byte[8 * (xFreeMax - (xFreeEnts.Count + 1))]);
				xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		private int sortbyoff(FreeSpaceEntry x1, FreeSpaceEntry x2)
		{
			return x1.offset.CompareTo(x2.offset);
		}

		internal bool PatchFree()
		{
			xFreeEnts.Sort(sortbyoff);
			for (int i = 0; i < xFreeEnts.Count; i++)
			{
				if (i != 0 && xFreeEnts[i - 1].offset + xFreeEnts[i - 1].Size >= xFreeEnts[i].offset)
				{
					xFreeEnts[i - 1].Size = xFreeEnts[i].offset + xFreeEnts[i].Size - xFreeEnts[i - 1].offset;
					xFreeEnts.RemoveAt(i--);
				}
			}
			return true;
		}

		internal int sortns(XDBFEntry Ee, XDBFEntry Er)
		{
			return ((byte)Ee.NS).CompareTo((byte)Er.NS);
		}

		internal bool UpdateSync(NameSpace xNS, long ID, SyncType xType)
		{
			if (xType == SyncType.None)
			{
				return true;
			}
			int num = -1;
			int num2 = -1;
			for (int i = 0; i < xIndexRecords.Count; i++)
			{
				if (xIndexRecords[i].NS == xNS)
				{
					num = i;
					break;
				}
			}
			for (int j = 0; j < xSyncs.Count; j++)
			{
				if (xSyncs[j].NS == xNS)
				{
					num2 = j;
					break;
				}
			}
			if (num == -1 || num2 == -1)
			{
				RecordEntry recordEntry = null;
				SyncEntry syncEntry = null;
				if (num == -1)
				{
					int num3 = ((xNS == NameSpace.Achievement) ? (16 * xAchievements.Count) : 16);
					int num4 = AllocateData(num3);
					if (num4 == -1)
					{
						return false;
					}
					recordEntry = new RecordEntry(new XDBFEntry(xNS, 4294967296L, num4, num3, this));
					if (xNS == NameSpace.Achievement)
					{
						for (int k = 0; k < xAchievements.Count; k++)
						{
							recordEntry.xpairs.Add(new SyncPair(xAchievements[k].ID, k + 1));
						}
					}
				}
				if (num2 == -1)
				{
					int num5 = AllocateData(24);
					if (num5 == -1)
					{
						return false;
					}
					syncEntry = new SyncEntry(new XDBFEntry(xNS, 8589934592L, num5, 24, this));
					if (xNS == NameSpace.Achievement)
					{
						syncEntry.xLastSync = 0L;
						syncEntry.xNext = xAchievements.Count + 1;
					}
				}
				if (recordEntry != null)
				{
					xIndexRecords.Add(recordEntry);
					xIndexRecords.Sort(sortns);
					num = xIndexRecords.IndexOf(recordEntry);
				}
				if (syncEntry != null)
				{
					xSyncs.Add(syncEntry);
					xSyncs.Sort(sortns);
					num2 = xSyncs.IndexOf(syncEntry);
				}
			}
			long next = xSyncs[num2].Next;
			for (int l = 0; l < xIndexRecords[num].xpairs.Count; l++)
			{
				if (xIndexRecords[num].xpairs[l].ID == ID)
				{
					xIndexRecords[num].xpairs.RemoveAt(l--);
				}
			}
			if (xType == SyncType.Server)
			{
				xIndexRecords[num].xpairs.Add(new SyncPair(ID, next++));
			}
			else
			{
				xIndexRecords[num].xpairs.Add(new SyncPair(ID, 0L));
			}
			if (xIndexRecords[num].xUpdate())
			{
				xSyncs[num2].xNext = next;
				return xSyncs[num2].xUpdate();
			}
			return false;
		}

		private bool ContainsEntry(XDBFEntry xEnt)
		{
			switch (xEnt.NS)
			{
			case NameSpace.Image:
			{
				for (int k = 0; k < xImages.Count; k++)
				{
					if (xImages[k].ID == xEnt.ID)
					{
						new FreeSpaceEntry(xEnt);
						PatchFree();
						return true;
					}
				}
				return false;
			}
			case NameSpace.Setting:
			{
				for (int j = 0; j < xUserSettings.Count; j++)
				{
					if (xUserSettings[j].ID == xEnt.ID)
					{
						new FreeSpaceEntry(xEnt);
						PatchFree();
						return true;
					}
				}
				return false;
			}
			case NameSpace.Title:
			{
				for (int l = 0; l < xTitlesPlayed.Count; l++)
				{
					if (xTitlesPlayed[l].ID == xEnt.ID)
					{
						new FreeSpaceEntry(xEnt);
						PatchFree();
						return true;
					}
				}
				return false;
			}
			case NameSpace.String:
			{
				for (int i = 0; i < xStrings.Count; i++)
				{
					if (xStrings[i].ID == xEnt.ID)
					{
						new FreeSpaceEntry(xEnt);
						PatchFree();
						return true;
					}
				}
				return false;
			}
			default:
				return false;
			}
		}

		private bool ContainsOther(XDBFEntry xEnt)
		{
			for (int i = 0; i < xUnknownData.Count; i++)
			{
				if (xUnknownData[i].ID == xEnt.ID)
				{
					new FreeSpaceEntry(xEnt);
					PatchFree();
					return true;
				}
			}
			return false;
		}

		private int ContainsSetting(long ID)
		{
			for (int i = 0; i < xUserSettings.Count; i++)
			{
				if (xUserSettings[i].ID == ID)
				{
					return i;
				}
			}
			return -1;
		}

		internal bool xAddSetting(long ID, object Data, bool AutomaticOverwrite, SyncType xSync)
		{
			try
			{
				int num = ContainsSetting(ID);
				if (num != -1 && !AutomaticOverwrite)
				{
					return false;
				}
				int num2 = 24;
				long num3 = 0L;
				SettingType settingType = SettingType.Null;
				for (int i = 0; i < 2; i++)
				{
					switch (Data.GetType().ToString().ToLower())
					{
					case "system.single":
						if (i == 0)
						{
							settingType = SettingType.Float;
							break;
						}
						xIO.Write((float)Data);
						xIO.Write(0);
						break;
					case "system.double":
						if (i == 0)
						{
							settingType = SettingType.Double;
						}
						else
						{
							xIO.Write((double)Data);
						}
						break;
					case "system.int32":
						if (i == 0)
						{
							settingType = SettingType.UInt32;
							break;
						}
						xIO.Write((int)Data);
						xIO.Write(0);
						break;
					case "system.uint32":
						if (i == 0)
						{
							settingType = SettingType.UInt32;
							break;
						}
						xIO.Write((uint)Data);
						xIO.Write(0u);
						break;
					case "system.int64":
						if (i == 0)
						{
							settingType = SettingType.Int64;
						}
						else
						{
							xIO.Write((long)Data);
						}
						break;
					case "system.datetime":
						if (i == 0)
						{
							settingType = SettingType.DateTime;
						}
						else
						{
							xIO.Write(((DateTime)Data).ToFileTime());
						}
						break;
					case "system.byte[]":
						if (i == 0)
						{
							settingType = SettingType.Binary;
							byte[] array = (byte[])Data;
							num2 += array.Length;
						}
						else
						{
							byte[] array2 = (byte[])Data;
							xIO.Write(array2.Length);
							xIO.Write(new byte[4]);
							xIO.Write(array2);
						}
						break;
					case "system.string":
						if (i == 0)
						{
							settingType = SettingType.Unicode;
							string text = (string)Data;
							num2 += (text.Length + 1) * 2;
						}
						else
						{
							string text2 = (string)Data;
							xIO.Write((text2.Length + 1) * 2);
							xIO.Write(new byte[4]);
							xIO.Write(text2, StringForm.Unicode);
							xIO.Write((short)0);
						}
						break;
					default:
						return xActive = false;
					}
					if (i == 0)
					{
						if (settingType == SettingType.Null)
						{
							return false;
						}
						num3 = AllocateData(num2);
						if (num3 == -1)
						{
							return false;
						}
						if (num != -1)
						{
							xFreeEnts.Add(new FreeSpaceEntry(xUserSettings[num]));
							PatchFree();
							xUserSettings.RemoveAt(num);
						}
						xIO.Position = num3 + HeaderSize;
						xIO.Write((uint)ID);
						xIO.Write(new byte[4]);
						xIO.Write((byte)settingType);
						xIO.Write(new byte[7]);
					}
					else
					{
						xIO.Flush();
					}
				}
				XDBFEntry xDBFEntry = new XDBFEntry(NameSpace.Setting, ID, (int)num3, num2, this);
				if (!xDBFEntry.Valid)
				{
					return false;
				}
				xUserSettings.Add(new Setting(xDBFEntry));
				xUserSettings[xUserSettings.Count - 1].LoadDetails();
				if (xSync != SyncType.None)
				{
					UpdateSync(NameSpace.Setting, ID, xSync);
				}
				return UpdateHeader();
			}
			catch
			{
				return false;
			}
		}

		public bool AddSetting(long ID, object Data, bool AutomaticOverwrite, SyncType xType)
		{
			if (!ParseCheck())
			{
				return false;
			}
			return xAddSetting(ID, Data, AutomaticOverwrite, xType) & !(xActive = false);
		}

		public bool AddString(long ID, string xIn, bool AutomaticOverwrite)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				int num = -1;
				for (int i = 0; i < xStrings.Count; i++)
				{
					if (xStrings[i].ID == ID)
					{
						if (!AutomaticOverwrite)
						{
							return xActive = false;
						}
						num = i;
						break;
					}
				}
				int num2 = AllocateData(xIn.Length * 2);
				if (num2 == -1)
				{
					return xActive = false;
				}
				if (num != -1)
				{
					new FreeSpaceEntry(this, xStrings[num].xOffset, xStrings[num].Size);
					PatchFree();
					xStrings.RemoveAt(num);
				}
				foreach (RecordEntry item in xIndexRecords)
				{
					if (item.NS != NameSpace.Setting)
					{
						continue;
					}
					for (int j = 0; j < item.xpairs.Count; j++)
					{
						if (item.xpairs[j].ID == ID)
						{
							item.xpairs.RemoveAt(j--);
						}
					}
					item.xUpdate();
				}
				xIO.Position = num2 + HeaderSize;
				xIO.Write(xIn, StringForm.Unicode);
				StringEntry stringEntry = new StringEntry(new XDBFEntry(NameSpace.String, ID, num2, xIn.Length * 2, this));
				stringEntry.LoadString();
				xStrings.Add(stringEntry);
				return UpdateHeader() & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool AddImage(Image xIn, long ID, bool AutomaticOverWrite)
		{
			if (!ParseCheck())
			{
				return false;
			}
			try
			{
				int num = -1;
				for (int i = 0; i < xImages.Count; i++)
				{
					if (ID == xImages[i].ID)
					{
						if (!AutomaticOverWrite)
						{
							return xActive = false;
						}
						num = i;
						break;
					}
				}
				byte[] array = xIn.ImageToBytes(ImageFormat.Png);
				if (array.LongLength > 65535)
				{
					return xActive = false;
				}
				int num2 = AllocateData(array.Length);
				if (num2 == -1)
				{
					return xActive = false;
				}
				if (num != -1)
				{
					new FreeSpaceEntry(xImages[num]);
					PatchFree();
					xImages.RemoveAt(num);
				}
				xIO.Position = num2 + HeaderSize;
				xIO.Write(array);
				xIO.Flush();
				ImageEntry imageEntry = new ImageEntry(new XDBFEntry(NameSpace.Image, ID, num2, array.Length, this));
				if (!imageEntry.LoadImage())
				{
					return xActive = false;
				}
				xImages.Add(imageEntry);
				return UpdateHeader() & !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		internal bool xDeleteSetting(long ID)
		{
			try
			{
				for (int i = 0; i < xUserSettings.Count; i++)
				{
					if (xUserSettings[i].SettingID == ID)
					{
						new FreeSpaceEntry(xUserSettings[i]);
						xUserSettings.RemoveAt(i--);
					}
				}
				foreach (RecordEntry item in xIndexRecords)
				{
					if (item.NS != NameSpace.Setting)
					{
						continue;
					}
					for (int j = 0; j < item.xpairs.Count; j++)
					{
						if (item.xpairs[j].ID == ID)
						{
							item.xpairs.RemoveAt(j);
						}
					}
					item.xUpdate();
				}
				PatchFree();
				return UpdateHeader();
			}
			catch
			{
				return false;
			}
		}

		public bool DeleteSetting(long ID)
		{
			if (!ParseCheck())
			{
				return false;
			}
			return xDeleteSetting(ID) & (xActive = false);
		}

		public bool Close()
		{
			if (!ParseCheck())
			{
				return false;
			}
			xIO.Close();
			xAchievements.Clear();
			xStrings.Clear();
			xImages.Clear();
			xUserSettings.Clear();
			xIndexRecords.Clear();
			xSyncs.Clear();
			xUnknownData.Clear();
			xFreeEnts.Clear();
			return true;
		}

		public DJsIO GetStream()
		{
			return xIO;
		}
	}
}
