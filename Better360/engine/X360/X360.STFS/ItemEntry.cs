using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using X360.IO;
using X360.Other;

namespace X360.STFS
{
	public class ItemEntry
	{
		[CompilerGenerated]
		internal STFSPackage xPackage;

		[CompilerGenerated]
		internal int xCreated;

		[CompilerGenerated]
		internal int xAccessed;

		[CompilerGenerated]
		internal int xSize;

		[CompilerGenerated]
		internal uint xBlockCount;

		[CompilerGenerated]
		internal uint xStartBlock;

		[CompilerGenerated]
		private string xName;

		[CompilerGenerated]
		internal ushort xEntryID;

		[CompilerGenerated]
		internal ushort xFolderPointer = ushort.MaxValue;

		[CompilerGenerated]
		private byte xFlag;

		[CompilerGenerated]
		private long xDirectoryOffset;

		public DateTime Created
		{
			get
			{
				return TimeStamps.FatTimeDT(xCreated);
			}
		}

		public int Size
		{
			get
			{
				return xSize;
			}
		}

		public DateTime Accessed
		{
			get
			{
				return TimeStamps.FatTimeDT(xAccessed);
			}
		}

		public bool UnknownFlag
		{
			get
			{
				return ((xFlag >> 6) & 1) == 1;
			}
			set
			{
				if (value)
				{
					xFlag = (byte)(((FolderFlag ? 1 : 0) << 7) | 0x40 | xNameLength);
				}
				else
				{
					xFlag = (byte)(((FolderFlag ? 1 : 0) << 7) | xNameLength);
				}
			}
		}

		private byte xNameLength
		{
			get
			{
				return (byte)(xFlag & 0x3F);
			}
			set
			{
				if (value < 0)
				{
					value = 0;
				}
				else if (value > 40)
				{
					value = 40;
				}
				xFlag = (byte)(((FolderFlag ? 1 : 0) << 7) | ((UnknownFlag ? 1 : 0) << 6) | value);
			}
		}

		public ushort FolderPointer
		{
			get
			{
				return xFolderPointer;
			}
		}

		public bool IsDeleted
		{
			get
			{
				return xNameLength == 0;
			}
		}

		public long DirectoryOffset
		{
			get
			{
				return xDirectoryOffset;
			}
		}

		public bool FolderFlag
		{
			get
			{
				return ((xFlag >> 7) & 1) == 1;
			}
		}

		public string Name
		{
			get
			{
				return xName;
			}
			set
			{
				value.IsValidXboxName();
				if (value.Length >= 40)
				{
					value = value.Substring(0, 40);
				}
				xName = value;
				xNameLength = (byte)value.Length;
			}
		}

		public ushort EntryID
		{
			get
			{
				return xEntryID;
			}
		}

		public uint StartBlock
		{
			get
			{
				return xStartBlock;
			}
		}

		public uint BlockCount
		{
			get
			{
				return xBlockCount;
			}
		}

		internal ItemEntry(byte[] xDataIn, long DirectOffset, ushort xID, STFSPackage xPackageIn)
		{
			try
			{
				xPackage = xPackageIn;
				DJsIO dJsIO = new DJsIO(xDataIn, true)
				{
					Position = 0L
				};
				xEntryID = xID;
				dJsIO.Position = 40L;
				xFlag = dJsIO.ReadByte();
				if (xNameLength > 40)
				{
					xNameLength = 40;
				}
				dJsIO.Position = 0L;
				if (xNameLength != 0)
				{
					xName = dJsIO.ReadString(StringForm.ASCII, xNameLength);
					xName.IsValidXboxName();
					dJsIO.Position = 47L;
					xStartBlock = dJsIO.ReadUInt24(false);
					xFolderPointer = dJsIO.ReadUInt16();
					xSize = dJsIO.ReadInt32();
					xBlockCount = (uint)((xSize - 1) / 4096 + 1);
					xCreated = dJsIO.ReadInt32();
					xAccessed = dJsIO.ReadInt32();
					xDirectoryOffset = DirectOffset;
				}
			}
			catch
			{
				xNameLength = 0;
			}
		}

		internal ItemEntry(string NameIn, int SizeIn, bool xIsFolder, ushort xID, ushort xFolder, STFSPackage xPackageIn)
		{
			xPackage = xPackageIn;
			xEntryID = xID;
			xFolderPointer = xFolder;
			if (NameIn.Length >= 40)
			{
				xName = NameIn.Substring(0, 40);
			}
			else
			{
				xName = NameIn;
			}
			xFlag = (byte)(((xIsFolder ? 1 : 0) << 7) | xName.Length);
			DateTime now = DateTime.Now;
			xCreated = TimeStamps.FatTimeInt(now);
			xAccessed = xCreated;
			if (xIsFolder)
			{
				xSize = 0;
				xStartBlock = 0u;
				xBlockCount = 0u;
				return;
			}
			xSize = SizeIn;
			if (xSize != 0)
			{
				xBlockCount = (uint)((xSize - 1) / 4096 + 1);
			}
		}

		internal ItemEntry(ItemEntry x)
		{
			xName = x.xName;
			xAccessed = x.xAccessed;
			xCreated = x.xCreated;
			xBlockCount = x.xBlockCount;
			xDirectoryOffset = x.xDirectoryOffset;
			xFlag = x.xFlag;
			xEntryID = x.xEntryID;
			xFolderPointer = x.xFolderPointer;
			xSize = x.xSize;
			xStartBlock = x.xStartBlock;
			xFlag = (byte)(((x.FolderFlag ? 1 : 0) << 7) | ((x.UnknownFlag ? 1 : 0) << 6) | xName.Length);
			xPackage = x.xPackage;
		}

		internal void xFixOffset()
		{
			xDirectoryOffset = xPackage.STFSStruct.GenerateDataOffset(xPackage.xFileBlocks[xEntryID / 64].ThisBlock) + 64 * xEntryID % 64;
		}

		private int DelFold(ushort foldID)
		{
			for (int i = 0; i < xPackage.xFileDirectory.Count; i++)
			{
				if (xPackage.xFileDirectory[i].FolderPointer == foldID)
				{
					xPackage.xFileDirectory[i].xNameLength = 0;
					xPackage.xFileDirectory.RemoveAt(i--);
				}
			}
			for (int j = 0; j < xPackage.xFolderDirectory.Count; j++)
			{
				FolderEntry folderEntry = xPackage.xFolderDirectory[j];
				if (folderEntry.FolderPointer == foldID)
				{
					j = DelFold(folderEntry.EntryID);
				}
			}
			return xPackage.xDeleteEntry(this);
		}

		public bool Delete()
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			try
			{
				if (FolderFlag)
				{
					DelFold(EntryID);
				}
				else
				{
					xNameLength = 0;
					xPackage.xDeleteEntry(this);
				}
				return !(xPackage.xActive = false);
			}
			catch
			{
				return xPackage.xActive = false;
			}
		}

		public byte[] GetEntryData()
		{
			try
			{
				List<byte> list = new List<byte>();
				list.AddRange(Encoding.ASCII.GetBytes(xName.ToCharArray()));
				list.AddRange(new byte[40 - xName.Length]);
				list.Add(xFlag);
				List<byte> list2 = new List<byte>();
				list2.AddRange(BitConv.GetBytes(xBlockCount, false));
				list2.RemoveAt(3);
				list.AddRange(list2);
				list.AddRange(list2);
				list2.Clear();
				list2.AddRange(BitConv.GetBytes(xStartBlock, false));
				list2.RemoveAt(3);
				list.AddRange(list2);
				list2.Clear();
				list2 = null;
				list.AddRange(BitConv.GetBytes(xFolderPointer, true));
				list.AddRange(BitConv.GetBytes(xSize, true));
				list.AddRange(BitConv.GetBytes(xCreated, false));
				list.AddRange(BitConv.GetBytes(xAccessed, false));
				return list.ToArray();
			}
			catch
			{
				return new byte[0];
			}
		}

		public bool WriteEntry()
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			try
			{
				xPackage.xIO.Position = xDirectoryOffset;
				xPackage.xIO.Write(GetEntryData());
				xPackage.xIO.Flush();
				return !(xPackage.xActive = false);
			}
			catch
			{
				return xPackage.xActive = false;
			}
		}

		public string GetPath()
		{
			string text = "";
			try
			{
				text = Name;
				ushort num = xFolderPointer;
				while (num != ushort.MaxValue)
				{
					ItemEntry itemEntry = xPackage.xGetFolder(num);
					if (itemEntry != null)
					{
						text = itemEntry.Name + "/" + text;
						num = itemEntry.xFolderPointer;
						continue;
					}
					return null;
				}
				return text;
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}
	}
}
