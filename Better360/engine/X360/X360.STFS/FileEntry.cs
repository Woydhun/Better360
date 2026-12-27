using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using X360.IO;
using X360.IO.STFSExtensions;
using X360.Other;
using X360.Security.Cryptography;

namespace X360.STFS
{
	public sealed class FileEntry : ItemEntry
	{
		[CompilerGenerated]
		internal BlockRecord[] xBlocks;

		[CompilerGenerated]
		internal DJsIO RealStream;

		internal bool Opened
		{
			get
			{
				if (xBlocks != null)
				{
					return xBlocks.Length > 0;
				}
				return false;
			}
		}

		internal FileEntry(ItemEntry xEntry)
			: base(xEntry)
		{
		}

		internal FileEntry(string NameIn, int SizeIn, bool xIsFolder, ushort xID, ushort xFolder, STFSPackage xPackageIn)
			: base(NameIn, SizeIn, xIsFolder, xID, xFolder, xPackageIn)
		{
		}

		internal bool ReadBlocks()
		{
			try
			{
				if (RealStream != null)
				{
					return false;
				}
				xPackage.GetBlocks(xBlockCount, xStartBlock, out xBlocks);
				if (xBlocks.Length < xBlockCount)
				{
					ClearBlocks();
				}
				return Opened;
			}
			catch
			{
				return false;
			}
		}

		internal bool ClearBlocks()
		{
			try
			{
				if (RealStream != null)
				{
					return false;
				}
				xBlocks = null;
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool FixHashes(RSAParams SignTypeOrNull)
		{
			if (SignTypeOrNull != null && !SignTypeOrNull.Valid)
			{
				throw CryptoExcepts.ParamError;
			}
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			if (!Opened && !ReadBlocks())
			{
				return xPackage.xActive = false;
			}
			try
			{
				List<uint> list = new List<uint>();
				BlockRecord[] array = xBlocks;
				foreach (BlockRecord blockRecord in array)
				{
					xPackage.AddToLog("Fixing Level 0");
					xPackage.XTakeHash(xPackage.GenerateDataOffset(blockRecord.ThisBlock), xPackage.GenerateHashOffset(blockRecord.ThisBlock, TreeLevel.L0), 4096);
					if (!list.Contains(blockRecord.ThisBlock / Constants.BlockLevel[0]))
					{
						list.Add(blockRecord.ThisBlock / Constants.BlockLevel[0]);
					}
				}
				if (xPackage.xSTFSStruct.BlockCount >= Constants.BlockLevel[0])
				{
					xPackage.AddToLog("Fixing Level 1");
					List<uint> list2 = new List<uint>();
					foreach (uint item in list)
					{
						xPackage.XTakeHash(xPackage.GenerateBaseOffset(item * Constants.BlockLevel[0], TreeLevel.L0), xPackage.GenerateHashOffset(item * Constants.BlockLevel[0], TreeLevel.L1), 4096);
						if (!list2.Contains(item / Constants.BlockLevel[0]))
						{
							list2.Add(item / Constants.BlockLevel[0]);
						}
					}
					if (xPackage.xSTFSStruct.BlockCount > 28900)
					{
						xPackage.AddToLog("Fixing Level 2");
						foreach (uint item2 in list2)
						{
							xPackage.XTakeHash(xPackage.GenerateBaseOffset(item2 * Constants.BlockLevel[1], TreeLevel.L1), xPackage.GenerateHashOffset(item2 * Constants.BlockLevel[1], TreeLevel.L2), 4096);
						}
					}
				}
				if (SignTypeOrNull != null)
				{
					xPackage.xWriteHeader(SignTypeOrNull);
				}
				ClearBlocks();
				return !(xPackage.xActive = false);
			}
			catch
			{
				ClearBlocks();
				return xPackage.xActive = false;
			}
		}

		public bool Replace(DJsIO xIOIn)
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			return xReplace(xIOIn) & !(xPackage.xActive = false);
		}

		public bool Replace(string FileIn)
		{
			DJsIO dJsIO = null;
			try
			{
				dJsIO = new DJsIO(FileIn, DJFileMode.Open, true);
				bool result = Replace(dJsIO);
				dJsIO.Dispose();
				return result;
			}
			catch
			{
				if (dJsIO != null)
				{
					dJsIO.Dispose();
				}
				return xPackage.xActive = false;
			}
		}

		internal bool xReplace(DJsIO xIOin)
		{
			if (!Opened)
			{
				ReadBlocks();
			}
			if (!xIOin.Accessed || xIOin.Length > uint.MaxValue)
			{
				return false;
			}
			try
			{
				xPackage.AddToLog("Allocating blocks");
				BlockRecord[] xEntAlloc = xPackage.xAllocateBlocks(xPackage.xCurEntBlckCnt, 0u);
				BlockRecord[] xFileAlloc = xPackage.xAllocateBlocks(xIOin.BlockCountSTFS(), xEntAlloc[xEntAlloc.Length - 1].ThisBlock + 1);
				xPackage.AddToLog("Updating entry");
				xStartBlock = xFileAlloc[0].ThisBlock;
				xSize = (int)xIOin.Length;
				xBlockCount = xIOin.BlockCountSTFS();
				if (xPackage.xDoAdd(ref xIOin, ref xEntAlloc, ref xFileAlloc))
				{
					xPackage.xDeleteChain(xBlocks);
					ClearBlocks();
					return true;
				}
				return false;
			}
			catch
			{
				ClearBlocks();
				return false;
			}
		}

		internal bool xExtract(DJsIO xIOOut)
		{
			if (!Opened && !ReadBlocks())
			{
				return false;
			}
			try
			{
				xIOOut.Position = 0L;
				for (uint num = 0u; num < xBlockCount; num++)
				{
					xPackage.xIO.Position = xPackage.GenerateDataOffset(xBlocks[num].ThisBlock);
					if (num < xBlockCount - 1)
					{
						xIOOut.Write(xPackage.xIO.ReadBytes(4096));
					}
					else
					{
						xIOOut.Write(xPackage.xIO.ReadBytes((Size - 1) % 4096 + 1));
					}
				}
				xIOOut.Flush();
				ClearBlocks();
				return true;
			}
			catch
			{
				ClearBlocks();
				return false;
			}
		}

		public bool Extract(string DialogTitle, string DialogFilter)
		{
			string userFileLocale = VariousFunctions.GetUserFileLocale(DialogTitle, DialogFilter, false);
			if (userFileLocale == null)
			{
				return false;
			}
			return Extract(userFileLocale);
		}

		public bool Extract(string FileOut)
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			bool flag = false;
			DJsIO dJsIO = new DJsIO(true);
			try
			{
				flag = xExtract(dJsIO);
				dJsIO.Close();
				if (flag && !VariousFunctions.MoveFile(dJsIO.FileNameLong, FileOut))
				{
					throw new Exception();
				}
			}
			catch
			{
				flag = false;
				dJsIO.Close();
			}
			VariousFunctions.DeleteFile(dJsIO.FileNameLong);
			xPackage.xActive = false;
			return flag;
		}

		internal bool xInject(DJsIO xIOin)
		{
			if (!Opened && !ReadBlocks())
			{
				return false;
			}
			try
			{
				if (xIOin.Length > uint.MaxValue)
				{
					return false;
				}
				uint num = xIOin.BlockCountSTFS();
				List<BlockRecord> list = xBlocks.ToList();
				List<BlockRecord> list2 = null;
				if (num > xBlocks.Length)
				{
					list.AddRange(xPackage.xAllocateBlocks((uint)(num - xBlocks.Length), 0u));
				}
				else
				{
					list2 = new List<BlockRecord>();
					for (int i = (int)num; i < list.Count; i++)
					{
						list2.Add(list[i]);
						list.RemoveAt(i--);
					}
				}
				bool flag = xPackage.xWriteTo(ref xIOin, list.ToArray());
				if (flag)
				{
					xBlocks = list.ToArray();
					if (list2 != null && list2.Count != 0)
					{
						xPackage.xDeleteChain(list2.ToArray());
					}
				}
				return flag & ClearBlocks();
			}
			catch
			{
				ClearBlocks();
				return false;
			}
		}

		public bool Inject(DJsIO xIOin)
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			return xInject(xIOin) & !(xPackage.xActive = false);
		}

		public bool Inject(string FileIn)
		{
			DJsIO dJsIO = null;
			try
			{
				dJsIO = new DJsIO(FileIn, DJFileMode.Open, true);
				bool result = Inject(dJsIO);
				dJsIO.Dispose();
				return result;
			}
			catch
			{
				if (dJsIO != null)
				{
					dJsIO.Dispose();
				}
				return xPackage.xActive = false;
			}
		}

		public DJsIO GrabSTFSStream(bool MakeCopy, bool BigEndian)
		{
			try
			{
				if (RealStream != null)
				{
					return RealStream;
				}
				if (!xPackage.ActiveCheck())
				{
					return null;
				}
				if (MakeCopy)
				{
					DJsIO dJsIO = new DJsIO(true);
					if (!xExtract(dJsIO))
					{
						dJsIO.Close();
						VariousFunctions.DeleteFile(dJsIO.FileNameLong);
						return null;
					}
					bool flag = xReplace(dJsIO);
					dJsIO.Close();
					VariousFunctions.DeleteFile(dJsIO.FileNameLong);
					if (!flag)
					{
						return null;
					}
				}
				if (!Opened && !ReadBlocks())
				{
					return null;
				}
				return RealStream = new STFSStreamIO(this, BigEndian);
			}
			catch
			{
				RealStream = null;
				xPackage.xActive = false;
				return null;
			}
		}

		internal DJsIO xGetTempIO(bool BigEndian)
		{
			if (!Opened && !ReadBlocks())
			{
				return null;
			}
			DJsIO dJsIO = new DJsIO(BigEndian);
			if (!xExtract(dJsIO))
			{
				dJsIO.Close();
				VariousFunctions.DeleteFile(dJsIO.FileNameLong);
				dJsIO = null;
			}
			ClearBlocks();
			return dJsIO;
		}

		public DJsIO GetTempIO(bool BigEndian)
		{
			if (!xPackage.ActiveCheck())
			{
				return null;
			}
			DJsIO result = xGetTempIO(BigEndian);
			xPackage.xActive = false;
			return result;
		}

		internal FileEntry Copy()
		{
			FileEntry fileEntry = new FileEntry(this);
			fileEntry.xBlocks = xBlocks;
			return fileEntry;
		}
	}
}
