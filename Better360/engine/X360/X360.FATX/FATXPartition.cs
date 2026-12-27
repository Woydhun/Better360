using System.Collections.Generic;
using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.FATX
{
	public sealed class FATXPartition
	{
		[CompilerGenerated]
		private long xBase;

		[CompilerGenerated]
		internal int xFATSize;

		[CompilerGenerated]
		private uint SectorsPerBlock;

		[CompilerGenerated]
		internal List<FATXFolderEntry> xFolders;

		[CompilerGenerated]
		internal List<FATXFileEntry> xFiles;

		[CompilerGenerated]
		internal FATXType FatType;

		[CompilerGenerated]
		internal FATXDrive xdrive;

		[CompilerGenerated]
		internal AllocationTable xTable;

		[CompilerGenerated]
		internal List<FATXPartition> xExtParts;

		[CompilerGenerated]
		private string xName;

		public FATXFolderEntry[] Folders
		{
			get
			{
				return xFolders.ToArray();
			}
		}

		public FATXFileEntry[] Files
		{
			get
			{
				return xFiles.ToArray();
			}
		}

		public FATXPartition[] SubPartitions
		{
			get
			{
				return xExtParts.ToArray();
			}
		}

		internal long xFATLocale
		{
			get
			{
				return xBase + 4096;
			}
		}

		private long xDataStart
		{
			get
			{
				return xBase + 4096 + xFATSize;
			}
		}

		internal int xBlockSize
		{
			get
			{
				return (int)(SectorsPerBlock * xdrive.SectorSize);
			}
		}

		internal short xEntryCount
		{
			get
			{
				return (short)(xBlockSize / 64);
			}
		}

		public bool IsValid
		{
			get
			{
				if (xFolders != null && xFiles != null)
				{
					return true;    // an empty partition is fine too
				}
				return false;
			}
		}

		public string PartitionName
		{
			get
			{
				return xName;
			}
		}

		internal FATXPartition(long xOffset, long xPartitionSize, FATXDrive xDrive, string xLocaleName)
		{
			xdrive = xDrive;
			xName = xLocaleName;
			xBase = xOffset;
			xDrive.GetIO();
			xDrive.xIO.IsBigEndian = true;
			xDrive.xIO.Position = xOffset;
			if (xDrive.xIO.ReadUInt32() != 1481916742)
			{
				return;
			}
			xDrive.xIO.ReadBytes(4);
			SectorsPerBlock = xDrive.xIO.ReadUInt32();
			uint num = (uint)(xPartitionSize / xBlockSize);
			if (num < 65525)
			{
				FatType = FATXType.FATX16;
			}
			else
			{
				FatType = FATXType.FATX32;
			}
			uint xBlock = xdrive.xIO.ReadUInt32();
			xFATSize = (int)num * (int)FatType;
			xFATSize += 4096 - xFATSize % 4096;
			xTable = new AllocationTable(new DJsIO(true), (uint)((xPartitionSize - 4096 - xFATSize) / xBlockSize), FatType);
			xTable.xAllocTable.Position = 0L;
			xDrive.xIO.Position = xFATLocale;
			for (int i = 0; i < xFATSize; i += 4096)
			{
				xTable.xAllocTable.Write(xdrive.xIO.ReadBytes(4096));
			}
			xTable.xAllocTable.Flush();
			long num2 = BlockToOffset(xBlock);
			xFolders = new List<FATXFolderEntry>();
			xFiles = new List<FATXFileEntry>();
			List<FATXEntry> list = new List<FATXEntry>();
			for (int b = 0; b < xEntryCount; b++)
			{
				xDrive.xIO.Position = num2 + 64 * b;
				FATXEntry fATXEntry = new FATXEntry(num2 + 64 * b, xdrive.xIO.ReadBytes(64), ref xdrive);
				fATXEntry.SetAtts(this);
				if (fATXEntry.xIsValid)
				{
					list.Add(fATXEntry);
				}
				else if (fATXEntry.xNLen != 229)
				{
					break;
				}
			}
			foreach (FATXEntry item in list)
			{
				if (item.IsFolder)
				{
					xFolders.Add(new FATXFolderEntry(item, ref xdrive));
				}
				else
				{
					xFiles.Add(new FATXFileEntry(item, ref xdrive));
				}
			}
			xExtParts = new List<FATXPartition>();
			for (int j = 0; j < xFiles.Count; j++)
			{
				if (!(xFiles[j].Name.ToLower() != "extendedsystem.partition"))
				{
					FATXPartition fATXPartition = new FATXPartition(BlockToOffset(xFiles[j].StartBlock), xFiles[j].Size, xdrive, xFiles[j].Name);
					if (fATXPartition.IsValid)
					{
						xExtParts.Add(fATXPartition);
						xFiles.RemoveAt(j--);
					}
				}
			}
		}

		internal long BlockToOffset(uint xBlock)
		{
			switch (FatType)
			{
			case FATXType.FATX16:
				if (xBlock != 65535 && xBlock != 0 && xBlock < xTable.BlockCount)
				{
					return (xBlock - 1) * xBlockSize + xDataStart;
				}
				return -1L;
			case FATXType.FATX32:
				if (xBlock != uint.MaxValue && xBlock != 0 && xBlock < xTable.BlockCount)
				{
					return (xBlock - 1) * xBlockSize + xDataStart;
				}
				return -1L;
			default:
				return -1L;
			}
		}

		internal bool WriteFile(uint[] xChain, ref DJsIO xIOIn)
		{
			try
			{
				xdrive.GetIO();
				for (int i = 0; i < xChain.Length; i++)
				{
					xdrive.xIO.Position = BlockToOffset(xChain[i]);
					xIOIn.Position = (long)i * xBlockSize;
					xdrive.xIO.Write(xIOIn.ReadBytes(xBlockSize));
					xdrive.xIO.Flush();
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal void RestoreAllocTable()
		{
			string fileNameLong = xTable.xAllocTable.FileNameLong;
			xTable.xAllocTable.Close();
			xTable.xAllocTable = new DJsIO(fileNameLong, DJFileMode.Create, true);
			xdrive.GetIO();
			xdrive.xIO.Position = xFATLocale;
			xTable.xAllocTable.Write(xdrive.xIO.ReadBytes(xFATSize));
			xTable.xAllocTable.Flush();
		}

		internal bool WriteAllocTable()
		{
			try
			{
				xdrive.GetIO();
				xdrive.xIO.Position = xFATLocale;
				for (int i = 0; i < (xFATSize - 1) / xdrive.SectorSize + 1; i++)
				{
					xTable.xAllocTable.Position = i * xdrive.SectorSize;
					xdrive.xIO.Write(xTable.xAllocTable.ReadBytes((int)xdrive.SectorSize));
					xdrive.xIO.Flush();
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
