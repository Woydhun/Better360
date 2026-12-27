using System.Collections.Generic;
using X360.IO;
using X360.IO.FATXExtensions;
using X360.Other;

namespace X360.FATX
{
	public sealed class FATXFolderEntry : FATXEntry
	{
		internal FATXFolderEntry(FATXEntry xEntry, ref FATXDrive xdrive)
			: base(ref xEntry, ref xdrive)
		{
		}

		public FATXReadContents Read()
		{
			if (xDrive.ActiveCheck())
			{
				return null;
			}
			FATXReadContents result = xRead();
			xDrive.xActive = false;
			return result;
		}

		internal FATXReadContents xRead()
		{
			FATXReadContents fATXReadContents = new FATXReadContents();
			try
			{
				xDrive.GetIO();
				List<FATXEntry> list = new List<FATXEntry>();
				uint[] blocks = Partition.xTable.GetBlocks(xStartBlock);
				for (int i = 0; i < blocks.Length; i++)
				{
					long num = Partition.BlockToOffset(blocks[i]);
					if (num == -1)
					{
						break;
					}
					for (int j = 0; j < Partition.xEntryCount; j++)
					{
						xDrive.xIO.Position = num + 64 * j;
						FATXEntry fATXEntry = new FATXEntry(num + 64 * j, xDrive.xIO.ReadBytes(64), ref xDrive);
						fATXEntry.SetAtts(Partition);
						if (fATXEntry.xIsValid)
						{
							list.Add(fATXEntry);
						}
						else if (fATXEntry.xNLen != 229)
						{
							break;
						}
					}
				}
				fATXReadContents.xfolds = new List<FATXFolderEntry>();
				fATXReadContents.xfiles = new List<FATXFileEntry>();
				for (int k = 0; k < list.Count; k++)
				{
					if (list[k].IsFolder)
					{
						fATXReadContents.xfolds.Add(new FATXFolderEntry(list[k], ref xDrive));
					}
					else
					{
						fATXReadContents.xfiles.Add(new FATXFileEntry(list[k], ref xDrive));
					}
				}
				return fATXReadContents;
			}
			catch
			{
				return fATXReadContents = null;
			}
		}

		private long GetNewEntryPos(out uint block)
		{
			block = 0u;
			List<uint> list = new List<uint>(Partition.xTable.GetBlocks(xStartBlock));
			xDrive.GetIO();
			for (int i = 0; i < list.Count; i++)
			{
				long num = Partition.BlockToOffset(list[i]);
				for (int j = 0; j < Partition.xEntryCount; j++)
				{
					xDrive.xIO.Position = num + 64 * j;
					byte b = xDrive.xIO.ReadByte();
					if (b == 0 || b > 42 || b == byte.MaxValue)
					{
						return --xDrive.xIO.Position;
					}
				}
			}
			uint[] newBlockChain = Partition.xTable.GetNewBlockChain(1u, 1u);
			if (newBlockChain.Length > 0)
			{
				xDrive.xIO.Position = Partition.BlockToOffset(newBlockChain[0]);
				new List<byte>();
				byte[] xIn = new byte[Partition.xBlockSize];
				xDrive.xIO.Write(xIn);
				list.Add(newBlockChain[0]);
				block = newBlockChain[0];
				return Partition.BlockToOffset(newBlockChain[0]);
			}
			return -1L;
		}

		public bool AddFolder(string FolderName)
		{
			FolderName.IsValidXboxName();
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			try
			{
				FATXReadContents fATXReadContents = xRead();
				foreach (FATXFolderEntry item in fATXReadContents.xfolds)
				{
					if (item.Name == FolderName)
					{
						return xDrive.xActive = false;
					}
				}
				DJsIO xIOIn = new DJsIO(new byte[Partition.xBlockSize], true);
				uint block = 0u;
				long newEntryPos = GetNewEntryPos(out block);
				if (newEntryPos == -1)
				{
					return xDrive.xActive = false;
				}
				uint[] xChain = Partition.xTable.GetNewBlockChain(xIOIn.BlockCountFATX(Partition), block + 1);
				if (xChain.Length == 0)
				{
					return xDrive.xActive = false;
				}
				if (!Partition.WriteFile(xChain, ref xIOIn))
				{
					return xDrive.xActive = false;
				}
				FATXEntry fATXEntry = new FATXEntry(FolderName, xChain[0], (int)xIOIn.Length, newEntryPos, true, ref xDrive);
				if (!fATXEntry.xWriteEntry())
				{
					return xDrive.xActive = false;
				}
				if (block != 0)
				{
					List<uint> list = new List<uint>(Partition.xTable.GetBlocks(xStartBlock));
					list.Add(block);
					uint[] xChain2 = list.ToArray();
					if (!Partition.xTable.WriteChain(ref xChain2))
					{
						return xDrive.xActive = false;
					}
				}
				if (!Partition.xTable.WriteChain(ref xChain))
				{
					return xDrive.xActive = false;
				}
				if (!Partition.WriteAllocTable())
				{
					return xDrive.xActive = false;
				}
				bool flag9 = (xDrive.xActive = false);
				return !flag9;
			}
			catch
			{
				return xDrive.xActive = false;
			}
		}

		public bool AddFile(string FileName, string FileLocation, AddType xType)
		{
			FileName.IsValidXboxName();
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			DJsIO dJsIO = null;
			try
			{
				dJsIO = new DJsIO(FileLocation, DJFileMode.Open, true);
				return xAddFile(FileName, dJsIO, xType);
			}
			catch
			{
				return false;
			}
			finally
			{
				xDrive.xActive = false;
				if (dJsIO != null)
				{
					dJsIO.Close();
				}
			}
		}

		private bool xAddFile(string FileName, DJsIO dJsIO, AddType xType)
		{
			try
			{
				FATXReadContents fATXReadContents = xRead();
				foreach (FATXFileEntry item in fATXReadContents.xfiles)
				{
					if (item.Name == FileName)
					{
						bool flag2 = false;
						switch (xType)
						{
						case AddType.NoOverWrite:
							return xDrive.xActive = false;
						case AddType.Inject:
							flag2 = item.xInject(dJsIO);
							break;
						default:
							flag2 = item.xReplace(dJsIO);
							break;
						}
						bool flag4 = flag2;
						bool flag5 = (xDrive.xActive = false);
						return flag4 & !flag5;
					}
				}
				uint block = 0u;
				long newEntryPos = GetNewEntryPos(out block);
				if (newEntryPos == -1)
				{
					return xDrive.xActive = false;
				}
				uint[] xChain = Partition.xTable.GetNewBlockChain(dJsIO.BlockCountFATX(Partition), block + 1);
				if (xChain.Length == 0)
				{
					return xDrive.xActive = false;
				}
				if (!Partition.WriteFile(xChain, ref dJsIO))
				{
					return xDrive.xActive = false;
				}
				FATXEntry fATXEntry = new FATXEntry(FileName, xChain[0], (int)dJsIO.Length, newEntryPos, false, ref xDrive);
				if (!fATXEntry.xWriteEntry())
				{
					return xDrive.xActive = false;
				}
				if (block != 0)
				{
					List<uint> list = new List<uint>(Partition.xTable.GetBlocks(xStartBlock));
					list.Add(block);
					uint[] xChain2 = list.ToArray();
					if (!Partition.xTable.WriteChain(ref xChain2))
					{
						return xDrive.xActive = false;
					}
				}
				if (!Partition.xTable.WriteChain(ref xChain))
				{
					return xDrive.xActive = false;
				}
				if (!Partition.WriteAllocTable())
				{
					return xDrive.xActive = false;
				}
				bool flag14 = (xDrive.xActive = false);
				return !flag14;
			}
			catch
			{
				dJsIO.Close();
				return xDrive.xActive = false;
			}
		}

		private bool xExtract(string xOut, bool Sub)
		{
			if (!VariousFunctions.xCheckDirectory(xOut))
			{
				return false;
			}
			FATXReadContents fATXReadContents = xRead();
			if (fATXReadContents == null)
			{
				return false;
			}
			FATXFileEntry[] files = fATXReadContents.Files;
			foreach (FATXFileEntry fATXFileEntry in files)
			{
				DJsIO xIOOut = new DJsIO(xOut + "/" + fATXFileEntry.Name, DJFileMode.Create, true);
				if (xIOOut.Accessed)
				{
					fATXFileEntry.xExtract(ref xIOOut);
					xIOOut.Dispose();
				}
			}
			if (!Sub)
			{
				return true;
			}
			FATXFolderEntry[] folders = fATXReadContents.Folders;
			foreach (FATXFolderEntry fATXFolderEntry in folders)
			{
				fATXFolderEntry.xExtract(xOut + "/" + fATXFolderEntry.Name, Sub);
			}
			return true;
		}

		public bool Extract(string xOutPath, bool IncludeSubFolders)
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			xOutPath = xOutPath.Replace('\\', '/');
			xOutPath = ((xOutPath[xOutPath.Length - 1] != '/') ? (xOutPath + "/" + xName) : (xOutPath + xName));
			bool flag = xExtract(xOutPath, IncludeSubFolders);
			bool flag2 = (xDrive.xActive = false);
			return flag & !flag2;
		}
	}
}
