using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading;
using X360.IO;
using X360.IO.STFSExtensions;
using X360.Other;
using X360.Properties;
using X360.Security.Cryptography;

namespace X360.STFS
{
	public class STFSPackage
	{
		private enum SwitchType
		{
			None,
			Allocate,
			Delete
		}

		[CompilerGenerated]
		private HeaderData xHeader;

		[CompilerGenerated]
		internal List<FileEntry> xFileDirectory = new List<FileEntry>();

		[CompilerGenerated]
		internal List<FolderEntry> xFolderDirectory = new List<FolderEntry>();

		[CompilerGenerated]
		internal DJsIO xIO;

		[CompilerGenerated]
		internal STFSDescriptor xSTFSStruct;

		[CompilerGenerated]
		private LogRecord xLog;

		[CompilerGenerated]
		internal BlockRecord[] xFileBlocks;

		[CompilerGenerated]
		internal bool xActive;

		[CompilerGenerated]
		private FolderEntry xroot;

		public bool ParseSuccess
		{
			get
			{
				return xIO != null;
			}
		}

		public LogRecord Log
		{
			get
			{
				return xLog;
			}
		}

		private bool IsLogged
		{
			get
			{
				return xLog != null;
			}
		}

		public STFSDescriptor STFSStruct
		{
			get
			{
				return xSTFSStruct;
			}
		}

		public HeaderData Header
		{
			get
			{
				return xHeader;
			}
		}

		public FolderEntry RootDirectory
		{
			get
			{
				return xroot;
			}
		}

		internal uint xCurEntBlckCnt
		{
			get
			{
				int num = xFileDirectory.Count + xFolderDirectory.Count;
				if (num != 0)
				{
					return (uint)((num - 1) / 64 + 1);
				}
				return 0u;
			}
		}

		public string FileNameLong
		{
			get
			{
				return xIO.FileNameLong;
			}
		}

		public string FileNameShort
		{
			get
			{
				return xIO.FileNameShort;
			}
		}

		public string FilePath
		{
			get
			{
				return xIO.FilePath;
			}
		}

		public string FileExtension
		{
			get
			{
				return xIO.FileExtension;
			}
		}

		private uint xNewEntBlckCnt(uint xCount)
		{
			uint num = (uint)(xFileDirectory.Count + xFolderDirectory.Count + xCount);
			if (num != 0)
			{
				return (num - 1) / 64 + 1;
			}
			return 0u;
		}

		private bool xExtractPayload(string xOutLocale, bool xIncludeSubItems, bool xIncludeHeader)
		{
			try
			{
				AddToLog("Checking Directory");
				xOutLocale.Replace("\\", "/");
				if (xOutLocale[xOutLocale.Length - 1] == '/')
				{
					xOutLocale = xOutLocale.Substring(0, xOutLocale.Length - 1);
				}
				if (!VariousFunctions.xCheckDirectory(xOutLocale))
				{
					AddToLog("Directory error");
					return false;
				}
				if (xIncludeHeader)
				{
					AddToLog("Noting Header Information");
					DJsIO x = new DJsIO(VariousFunctions.xGetUnusedFile(xOutLocale + "/" + dlcname() + ".txt"), DJFileMode.Create, true);
					xHeader.WriteText(ref x);
					x.Dispose();
					x = new DJsIO(VariousFunctions.xGetUnusedFile(xOutLocale + "/Content Image.png"), DJFileMode.Create, true);
					x.Position = 0L;
					x.Write(xHeader.ContentImageBinary);
					x.Dispose();
					x = new DJsIO(VariousFunctions.xGetUnusedFile(xOutLocale + "/Package Image.png"), DJFileMode.Create, true);
					x.Position = 0L;
					x.Write(xHeader.PackageImageBinary);
					x.Dispose();
				}
				xOutLocale += "/Root";
				if (!VariousFunctions.xCheckDirectory(xOutLocale))
				{
					return xActive = false;
				}
				AddToLog("Extracting payload");
				RootDirectory.folderextract(xIncludeSubItems, xOutLocale);
				AddToLog("Package Extracted");
				return !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		protected internal void AddToLog(string xInput)
		{
			if (xInput != null && !(xInput == "") && IsLogged)
			{
				Thread thread = new Thread(xLog.DoLog);
				thread.Start(xInput);
			}
		}

		protected internal bool ParseCheck()
		{
			if (xIO == null || !xIO.Accessed || !ParseSuccess)
			{
				throw STFSExcepts.Unsuccessful;
			}
			return true;
		}

		internal bool ActiveCheck()
		{
			if (!ParseCheck())
			{
				return false;
			}
			if (xActive)
			{
				return false;
			}
			return xActive = true;
		}

		internal bool GetBlocks(uint xCount, uint xStartBlock, out BlockRecord[] xOutBlocks)
		{
			List<BlockRecord> list = new List<BlockRecord>();
			BlockRecord record = GetRecord(xStartBlock, TreeLevel.L0);
			if (record.ThisBlock >= xSTFSStruct.xBlockCount)
			{
				throw STFSExcepts.InvalBlock;
			}
			for (uint num = 0u; num < xCount; num++)
			{
				if (list.ContainsBlock(record))
				{
					break;
				}
				list.Add(record);
				if (record.NextBlock == 16777215)
				{
					break;
				}
				if (record.NextBlock >= xSTFSStruct.xBlockCount)
				{
					throw STFSExcepts.InvalBlock;
				}
				record = GetRecord(record.NextBlock, TreeLevel.L0);
			}
			xOutBlocks = list.ToArray();
			return list.Count == xCount;
		}

		internal bool XTakeHash(long xRead, long xWrite, int xSize)
		{
			try
			{
				return XTakeHash(ref xIO, xRead, xWrite, xSize, ref xIO);
			}
			catch
			{
				return false;
			}
		}

		private bool XTakeHash(long xRead, long xWrite, int xSize, ref DJsIO io)
		{
			try
			{
				return XTakeHash(ref io, xRead, xWrite, xSize, ref io);
			}
			catch
			{
				return false;
			}
		}

		private bool XTakeHash(ref DJsIO ioin, long xRead, long xWrite, int xSize, ref DJsIO ioout)
		{
			try
			{
				ioin.Position = xRead;
				byte[] xData = ioin.ReadBytes(xSize);
				ioout.Position = xWrite;
				ioout.Write(SHA1Quick.ComputeHash(xData));
				return true;
			}
			catch
			{
				return false;
			}
		}

		private bool XVerifyHash(long xRead, int xSize, ref byte[] xHash)
		{
			try
			{
				xIO.Position = xRead;
				byte[] xData = xIO.ReadBytes(xSize);
				return BitConverter.ToString(xHash) == BitConverter.ToString(SHA1Quick.ComputeHash(xData));
			}
			catch
			{
				return false;
			}
		}

		private bool xEntriesToFile(out DJsIO xFile)
		{
			xFile = null;
			try
			{
				xFile = new DJsIO(true);
				ushort num = 0;
				foreach (FolderEntry item in xFolderDirectory)
				{
					if (item.IsDeleted)
					{
						continue;
					}
					xFile.Position = 64 * num;
					foreach (FolderEntry item2 in xFolderDirectory)
					{
						if (item2.xFolderPointer == item.EntryID)
						{
							item2.xFolderPointer = num;
						}
					}
					foreach (FileEntry item3 in xFileDirectory)
					{
						if (item3.xFolderPointer == item.EntryID)
						{
							item3.xFolderPointer = num;
						}
					}
					item.xEntryID = num;
					xFile.Write(item.GetEntryData());
					num++;
				}
				for (int i = 0; i < xFolderDirectory.Count; i++)
				{
					xFile.Position = 64 * i + 50;
					xFile.Write(xFolderDirectory[i].xFolderPointer);
				}
				foreach (FileEntry item4 in xFileDirectory)
				{
					if (!item4.IsDeleted)
					{
						item4.xEntryID = num;
						xFile.Position = 64 * num;
						xFile.Write(item4.GetEntryData());
						num++;
					}
				}
				xFile.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal bool xWriteTo(ref DJsIO xIOIn, BlockRecord[] xBlocks)
		{
			if (!xIOIn.Accessed || xIOIn.BlockCountSTFS() != xBlocks.Length)
			{
				return false;
			}
			try
			{
				xIOIn.Position = 0L;
				for (int i = 0; i < xBlocks.Length - 1; i++)
				{
					xIO.Position = GenerateDataOffset(xBlocks[i].ThisBlock);
					xIO.Write(xIOIn.ReadBytes(4096));
				}
				xIO.Position = GenerateDataOffset(xBlocks[xBlocks.Length - 1].ThisBlock);
				xIO.Write(xIOIn.ReadBytes(xIOIn.BlockRemainderSTFS()));
				xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal bool xDoAdd(ref DJsIO xIOIn, ref BlockRecord[] xEntAlloc, ref BlockRecord[] xFileAlloc)
		{
			DJsIO xFile;
			if (!xEntriesToFile(out xFile))
			{
				return xActive = false;
			}
			AddToLog("Adding new entry table to package");
			if (!xWriteTo(ref xFile, xEntAlloc))
			{
				xFile.Close();
				VariousFunctions.DeleteFile(xFile.FileNameLong);
				return xActive = false;
			}
			xFile.Close();
			VariousFunctions.DeleteFile(xFile.FileNameLong);
			AddToLog("Writing file to package");
			if (!xWriteTo(ref xIOIn, xFileAlloc))
			{
				return xActive = false;
			}
			if (!xWriteChain(xEntAlloc))
			{
				return xActive = false;
			}
			if (!xWriteChain(xFileAlloc))
			{
				return xActive = false;
			}
			AddToLog("Fixing Package variables");
			xDeleteChain(xFileBlocks);
			xFileBlocks = xEntAlloc;
			xSTFSStruct.xDirectoryBlock = xEntAlloc[0].ThisBlock;
			foreach (FileEntry item in xFileDirectory)
			{
				item.xFixOffset();
			}
			foreach (FolderEntry item2 in xFolderDirectory)
			{
				item2.xFixOffset();
			}
			xWriteDescriptor(ref xIO);
			return !(xActive = false);
		}

		private bool xWriteDescriptor(ref DJsIO io)
		{
			AddToLog("Writing new Descriptor");
			io.Position = 889L;
			xSTFSStruct.xDirectoryBlockCount = (ushort)xCurEntBlckCnt;
			io.Write(xSTFSStruct.GetData());
			io.Flush();
			return true;
		}

		internal long GenerateDataOffset(uint xBlock)
		{
			return xSTFSStruct.GenerateDataOffset(xBlock);
		}

		internal long GenerateHashOffset(uint xBlock, TreeLevel xTree)
		{
			long num = xSTFSStruct.GenerateHashOffset(xBlock, xTree);
			if (xSTFSStruct.ThisType == STFSType.Type1)
			{
				num += GetRecord(xBlock, xTree + 1).Index << 12;
			}
			return num;
		}

		internal long GenerateBaseOffset(uint xBlock, TreeLevel xTree)
		{
			long num = xSTFSStruct.GenerateBaseOffset(xBlock, xTree);
			if (xSTFSStruct.ThisType == STFSType.Type1)
			{
				num += GetRecord(xBlock, xTree + 1).Index << 12;
			}
			return num;
		}

		private Verified VerifySignature(bool xDev)
		{
			try
			{
				AddToLog("Verifying Signature");
				RSAParameters xParam = default(RSAParameters);
				short num = 0;
				switch (xHeader.Magic)
				{
				case PackageMagic.CON:
					num = 428;
					xIO.Position = 40L;
					xParam.Exponent = xIO.ReadBytes(4);
					xParam.Modulus = ScrambleMethods.StockScramble(xIO.ReadBytes(128), false);
					break;
				case PackageMagic.LIVE:
					num = 4;
					if (!xDev)
					{
						xParam.Exponent = new byte[4] { 0, 1, 0, 1 };
						xParam.Modulus = Resources.XK1;
					}
					else
					{
						xParam.Exponent = new byte[4] { 0, 0, 0, 3 };
						DJsIO dJsIO2 = new DJsIO(Resources.XK4, true);
						xParam.Modulus = dJsIO2.ReadBytes(256);
						dJsIO2.Close();
					}
					break;
				case PackageMagic.PIRS:
					num = 4;
					if (!xDev)
					{
						xParam.Exponent = new byte[4] { 0, 0, 0, 3 };
						xParam.Modulus = Resources.XK2;
					}
					else
					{
						xParam.Exponent = new byte[4] { 0, 0, 0, 3 };
						DJsIO dJsIO = new DJsIO(Resources.XK5, true);
						xParam.Modulus = dJsIO.ReadBytes(256);
						dJsIO.Close();
					}
					break;
				}
				xIO.Position = num;
				byte[] xSignature = ScrambleMethods.StockScramble(xIO.ReadBytes(xParam.Modulus.Length), true);
				xIO.Position = 556L;
				byte[] xData = xIO.ReadBytes(280);
				return new Verified(ItemType.Signature, RSAQuick.SignatureVerify(xParam, SHA1Quick.ComputeHash(xData), xSignature), 556L, num);
			}
			catch
			{
				throw CryptoExcepts.CryptoVeri;
			}
		}

		private void SetSamePackage(ref STFSPackage xIn)
		{
			xLog = xIn.xLog;
			AddToLog("Setting Package");
			xIO = xIn.xIO;
			xSTFSStruct = xIn.STFSStruct;
			xFolderDirectory = xIn.xFolderDirectory;
			xFileDirectory = xIn.xFileDirectory;
			xHeader = xIn.xHeader;
			xFileBlocks = xIn.xFileBlocks;
			xActive = xIn.xActive;
			xroot = xIn.xroot;
			xIn = null;
			foreach (FileEntry item in xFileDirectory)
			{
				item.xPackage = this;
			}
			foreach (FolderEntry item2 in xFolderDirectory)
			{
				item2.xPackage = this;
			}
		}

		private bool xWriteTables()
		{
			AddToLog("Fixing Level 0");
			for (uint num = 0u; num < STFSStruct.BlockCount; num++)
			{
				XTakeHash(GenerateDataOffset(num), GenerateHashOffset(num, TreeLevel.L0), 4096, ref xIO);
			}
			if (STFSStruct.BlockCount > Constants.BlockLevel[0])
			{
				AddToLog("Fixing Level 1");
				uint num2 = (xSTFSStruct.BlockCount - 1) / Constants.BlockLevel[0] + 1;
				for (uint num3 = 0u; num3 < num2; num3++)
				{
					XTakeHash(GenerateBaseOffset(num3 * Constants.BlockLevel[0], TreeLevel.L0), GenerateHashOffset(num3 * Constants.BlockLevel[0], TreeLevel.L1), 4096, ref xIO);
				}
				if (STFSStruct.BlockCount > Constants.BlockLevel[1])
				{
					AddToLog("Fixing Level 2");
					num2 = (xSTFSStruct.BlockCount - 1) / Constants.BlockLevel[1] + 1;
					for (uint num4 = 0u; num4 < num2; num4++)
					{
						XTakeHash(GenerateHashOffset(num4 * Constants.BlockLevel[1], TreeLevel.L1), GenerateHashOffset(num4 * Constants.BlockLevel[1], TreeLevel.L2), 4096, ref xIO);
					}
				}
			}
			xIO.Flush();
			return true;
		}

		internal bool xWriteHeader(RSAParams xParams)
		{
			if (!xParams.Valid)
			{
				throw CryptoExcepts.ParamError;
			}
			AddToLog("Writing Header values");
			DJsIO x = new DJsIO(true);
			if (!x.Accessed)
			{
				return false;
			}
			if (!xHeader.Write(ref x))
			{
				x.Close();
				return false;
			}
			xHeader.SetSize(xIO.Length - xSTFSStruct.BaseBlock);
			x.Position = 832L;
			if (xSTFSStruct.ThisType == STFSType.Type0)
			{
				x.Write(44302);
			}
			else
			{
				x.Write(38682);
			}
			x.Position = x.Length;
			x.Write(new byte[2278 + (xSTFSStruct.BaseBlock - 40960)]);
			x.Position = 889L;
			xWriteDescriptor(ref x);
			AddToLog("Writing Master hash");
			long num = 0L;
			XTakeHash(xRead: (xSTFSStruct.xBlockCount <= Constants.BlockLevel[0]) ? GenerateBaseOffset(0u, TreeLevel.L0) : ((xSTFSStruct.xBlockCount > Constants.BlockLevel[1]) ? GenerateBaseOffset(0u, TreeLevel.L2) : GenerateBaseOffset(0u, TreeLevel.L1)), ioin: ref xIO, xWrite: 897L, xSize: 4096, ioout: ref x);
			AddToLog("Writing Header hash");
			int num2 = 0;
			num2 = ((xSTFSStruct.BaseBlock != 40960) ? 44220 : 40124);
			XTakeHash(836L, 812L, num2, ref x);
			AddToLog("Signing Header");
			x.Position = 556L;
			byte[] xHash = SHA1Quick.ComputeHash(x.ReadBytes(280));
			x.Position = 4L;
			if (xParams.Type == PackageMagic.CON)
			{
				x.Write(xParams.Certificate);
				x.Write(ScrambleMethods.StockScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xHash), true));
			}
			else
			{
				x.Write(ScrambleMethods.DevScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xHash)));
				x.Write(new byte[296]);
			}
			x.IsBigEndian = true;
			x.Position = 0L;
			x.Write((uint)xParams.Type);
			x.Flush();
			xHeader.xMagic = xParams.Type;
			AddToLog("Writing Header to Package");
			xIO.Position = 0L;
			xIO.Write(x.ReadStream());
			xIO.Flush();
			x.Close();
			VariousFunctions.DeleteFile(x.FileNameLong);
			return true;
		}

		internal string GetFolderNameByID(ushort ID)
		{
			foreach (FolderEntry item in xFolderDirectory)
			{
				if (item.EntryID == ID)
				{
					return item.Name;
				}
			}
			return null;
		}

		internal FolderEntry xGetFolder(ushort ID)
		{
			foreach (FolderEntry item in xFolderDirectory)
			{
				if (item.EntryID == ID)
				{
					return item;
				}
			}
			return null;
		}

		internal FolderEntry xGetParentFolder(string Path)
		{
			Path = Path.xExtractLegitPath();
			List<string> list = Path.Split('/').ToList();
			foreach (string item in list)
			{
				item.IsValidXboxName();
			}
			list.RemoveAt(list.Count - 1);
			FolderEntry folderEntry = xroot;
			foreach (string item2 in list)
			{
				bool flag = false;
				FolderEntry[] array = folderEntry.xGetFolders();
				FolderEntry[] array2 = array;
				foreach (FolderEntry folderEntry2 in array2)
				{
					if (!(folderEntry2.Name.ToLower() != item2.ToLower()))
					{
						flag = true;
						ushort folderPointer = folderEntry2.FolderPointer;
						folderEntry = folderEntry2;
						break;
					}
				}
				if (!flag)
				{
					return null;
				}
			}
			return folderEntry;
		}

		internal FileEntry xGetFile(string Name, ushort FolderPointer)
		{
			foreach (FileEntry item in xFileDirectory)
			{
				if (item.FolderPointer == FolderPointer && !(item.Name.ToLower() != Name.ToLower()))
				{
					return item;
				}
			}
			return null;
		}

		private bool xAddFile(DJsIO xIOIn, string xFileName, ushort Folder)
		{
			try
			{
				if (xIOIn == null || !xIOIn.Accessed || xIOIn.Length > xSTFSStruct.SpaceBetween[2] - 1 << 12)
				{
					return xActive = false;
				}
				foreach (FileEntry item in xFileDirectory)
				{
					if (item.FolderPointer == Folder && item.Name == xFileName)
					{
						return xActive = false;
					}
				}
				AddToLog("Allocating blocks");
				BlockRecord[] xEntAlloc = xAllocateBlocks(xNewEntBlckCnt(1u), 0u);
				BlockRecord[] xFileAlloc = xAllocateBlocks(xIOIn.BlockCountSTFS(), xEntAlloc[xEntAlloc.Length - 1].ThisBlock + 1);
				AddToLog("Adding file information");
				ItemEntry xEntry = new ItemEntry(xFileName, (int)xIOIn.Length, false, (ushort)(xFileDirectory.Count + xFolderDirectory.Count), Folder, this);
				FileEntry fileEntry = new FileEntry(xEntry);
				fileEntry.xStartBlock = xFileAlloc[0].ThisBlock;
				xFileDirectory.Add(fileEntry);
				return xDoAdd(ref xIOIn, ref xEntAlloc, ref xFileAlloc);
			}
			catch (Exception)
			{
				return xActive = false;
			}
		}

		internal int xDeleteEntry(ItemEntry x)
		{
			if (x.FolderFlag)
			{
				for (int i = 0; i < xFolderDirectory.Count; i++)
				{
					if (xFolderDirectory[i].EntryID == x.EntryID)
					{
						xFolderDirectory.RemoveAt(i);
						return i;
					}
				}
			}
			else
			{
				for (int j = 0; j < xFileDirectory.Count; j++)
				{
					if (xFileDirectory[j].EntryID == x.EntryID)
					{
						if (xFileDirectory[j].ReadBlocks())
						{
							xDeleteChain(xFileDirectory[j].xBlocks);
						}
						xFileDirectory.RemoveAt(j);
						return j;
					}
				}
			}
			return 0;
		}

		private int sortpathct(CFolderEntry x1, CFolderEntry x2)
		{
			return x1.xthispath.xPathCount().CompareTo(x2.xthispath.xPathCount());
		}

		private string dlcname()
		{
			try
			{
				xIO.Position = 812L;
				return xIO.ReadBytes(20).HexString() + ((byte)(xHeader.TitleID >> 16)).ToString("X2");
			}
			catch
			{
				return "00000000000000000000000000000000000000000000";
			}
		}

		private void SwitchNWrite(BlockRecord RecIn, SwitchType Change)
		{
			bool flag = xSTFSStruct.ThisType == STFSType.Type1;
			BlockRecord blockRecord = xSTFSStruct.TopRecord;
			long[] array = new long[3];
			long[] array2 = array;
			if (RecIn.ThisBlock >= Constants.BlockLevel[0] || xSTFSStruct.xBlockCount > Constants.BlockLevel[0])
			{
				if (RecIn.ThisBlock >= Constants.BlockLevel[1] || xSTFSStruct.xBlockCount > Constants.BlockLevel[1])
				{
					array2[0] = xSTFSStruct.GenerateHashOffset(RecIn.ThisBlock, TreeLevel.L2) + 20;
				}
				array2[1] = xSTFSStruct.GenerateHashOffset(RecIn.ThisBlock, TreeLevel.L1) + 20;
			}
			array2[2] = xSTFSStruct.GenerateHashOffset(RecIn.ThisBlock, TreeLevel.L0) + 20;
			long num = GenerateDataOffset(RecIn.ThisBlock) + 4096;
			if (xIO.Length < num)
			{
				xIO.SetLength(num);
			}
			switch (Change)
			{
			case SwitchType.Allocate:
				xSTFSStruct.TopRecord.BlocksFree--;
				break;
			case SwitchType.Delete:
				xSTFSStruct.TopRecord.BlocksFree++;
				break;
			}
			if (array2[0] != 0)
			{
				if (flag)
				{
					array2[0] += blockRecord.Index << 12;
				}
				xIO.Position = array2[0];
				blockRecord = new BlockRecord(xIO.ReadUInt32());
				if (Change != SwitchType.None)
				{
					if (Change == SwitchType.Allocate)
					{
						blockRecord.BlocksFree--;
					}
					else
					{
						blockRecord.BlocksFree++;
					}
					xIO.Position = array2[0];
					xIO.Write(blockRecord.Flags);
					xIO.Flush();
				}
			}
			if (array2[1] != 0)
			{
				if (flag)
				{
					array2[1] += blockRecord.Index << 12;
				}
				xIO.Position = array2[1];
				blockRecord = new BlockRecord(xIO.ReadUInt32());
				if (Change != SwitchType.None)
				{
					if (Change == SwitchType.Allocate)
					{
						blockRecord.BlocksFree--;
					}
					else
					{
						blockRecord.BlocksFree++;
					}
					xIO.Position = array2[1];
					xIO.Write(blockRecord.Flags);
					xIO.Flush();
				}
			}
			if (flag)
			{
				array2[2] += blockRecord.Index << 12;
			}
			switch (Change)
			{
			case SwitchType.Allocate:
				if (RecIn.Status == HashStatus.Old)
				{
					RecIn.Status = HashStatus.Reused;
				}
				else
				{
					RecIn.Status = HashStatus.New;
				}
				break;
			case SwitchType.Delete:
				RecIn.MarkOld();
				break;
			}
			xIO.Position = array2[2];
			xIO.Write(RecIn.Flags);
			xIO.Flush();
			if (RecIn.ThisBlock >= xSTFSStruct.xBlockCount)
			{
				xSTFSStruct.xBlockCount = RecIn.ThisBlock + 1;
			}
		}

		private BlockRecord GetRecord(uint xBlock, TreeLevel xLevel)
		{
			if (xLevel == TreeLevel.LT)
			{
				return xSTFSStruct.TopRecord;
			}
			BlockRecord blockRecord = xSTFSStruct.TopRecord;
			bool flag = xSTFSStruct.ThisType == STFSType.Type1;
			if (xSTFSStruct.xBlockCount > Constants.BlockLevel[1])
			{
				xIO.Position = xSTFSStruct.GenerateHashOffset(xBlock, TreeLevel.L2) + 20;
				if (flag)
				{
					xIO.Position += blockRecord.Index << 12;
				}
				blockRecord = new BlockRecord(xIO.ReadUInt32());
				if (xLevel == TreeLevel.L2)
				{
					blockRecord.ThisBlock = xBlock;
					blockRecord.ThisLevel = TreeLevel.L2;
					return blockRecord;
				}
			}
			else if (xLevel == TreeLevel.L2)
			{
				return xSTFSStruct.TopRecord;
			}
			if (xSTFSStruct.xBlockCount > Constants.BlockLevel[0])
			{
				xIO.Position = xSTFSStruct.GenerateHashOffset(xBlock, TreeLevel.L1) + 20;
				if (flag)
				{
					xIO.Position += blockRecord.Index << 12;
				}
				blockRecord = new BlockRecord(xIO.ReadUInt32());
				if (xLevel == TreeLevel.L1)
				{
					blockRecord.ThisBlock = xBlock;
					blockRecord.ThisLevel = TreeLevel.L1;
					return blockRecord;
				}
			}
			else if (xLevel == TreeLevel.L1)
			{
				return xSTFSStruct.TopRecord;
			}
			xIO.Position = xSTFSStruct.GenerateHashOffset(xBlock, TreeLevel.L0) + 20;
			if (flag)
			{
				xIO.Position += blockRecord.Index << 12;
			}
			blockRecord = new BlockRecord(xIO.ReadUInt32());
			blockRecord.ThisBlock = xBlock;
			blockRecord.ThisLevel = TreeLevel.L0;
			return blockRecord;
		}

		internal bool xWriteChain(BlockRecord[] xRecs)
		{
			for (int i = 0; i < xRecs.Length; i++)
			{
				if (i + 1 < xRecs.Length)
				{
					xRecs[i].NextBlock = xRecs[i + 1].ThisBlock;
				}
				else
				{
					xRecs[i].NextBlock = 16777215u;
				}
				SwitchNWrite(xRecs[i], SwitchType.Allocate);
			}
			return true;
		}

		internal bool xDeleteChain(BlockRecord[] xBlocks)
		{
			if (xBlocks == null)
			{
				return true;
			}
			foreach (BlockRecord recIn in xBlocks)
			{
				SwitchNWrite(recIn, SwitchType.Delete);
			}
			return true;
		}

		internal BlockRecord[] xAllocateBlocks(uint count, uint xStart)
		{
			if (xSTFSStruct.BlockCount + count > xSTFSStruct.SpaceBetween[2])
			{
				return new BlockRecord[0];
			}
			List<BlockRecord> list = new List<BlockRecord>();
			for (uint num = 0u; num < count; num++)
			{
				BlockRecord blockRecord = null;
				while (blockRecord == null && xStart <= xSTFSStruct.SpaceBetween[2])
				{
					if (xStart < xSTFSStruct.xBlockCount)
					{
						BlockRecord record = GetRecord(xStart, TreeLevel.L0);
						if (record.Status == HashStatus.Old || record.Status == HashStatus.Unused)
						{
							blockRecord = record;
						}
					}
					else
					{
						if (xStart == Constants.BlockLevel[0])
						{
							xIO.Position = GenerateHashOffset(0u, TreeLevel.L1) + (xSTFSStruct.TopRecord.Index << 12) + 20;
							xIO.Write(xSTFSStruct.TopRecord.Flags);
							xIO.Flush();
						}
						else if (xStart == Constants.BlockLevel[1])
						{
							xIO.Position = GenerateHashOffset(0u, TreeLevel.L2) + (xSTFSStruct.TopRecord.Index << 12) + 20;
							xIO.Write(xSTFSStruct.TopRecord.Flags);
							xIO.Flush();
						}
						blockRecord = new BlockRecord(HashStatus.New, 16777215u);
						blockRecord.ThisBlock = xStart;
						blockRecord.ThisLevel = TreeLevel.L0;
					}
					xStart++;
				}
				list.Add(blockRecord);
			}
			return list.ToArray();
		}

		public STFSPackage(LogRecord LogIn)
			: this(new DJsIO(DJFileMode.Open, "Open an Xbox Package", "", true), LogIn)
		{
			if (!ParseSuccess && xIO != null)
			{
				xIO.Dispose();
			}
		}

		public STFSPackage(DJsIO xIOIn, LogRecord LogIn)
		{
			if (!xIOIn.Accessed)
			{
				return;
			}
			xIO = xIOIn;
			xLog = LogIn;
			xActive = true;
			try
			{
				xIO.Position = 0L;
				xIO.IsBigEndian = true;
				uint num = xIOIn.ReadUInt32();
				PackageMagic packageMagic = PackageMagic.Unknown;
				if (Enum.IsDefined(typeof(PackageMagic), num))
				{
					packageMagic = (PackageMagic)num;
					xHeader = new HeaderData(this, packageMagic);
					if (xIO.Length % 4096 != 0)
					{
						xIO.Position = xIO.Length;
						xIO.Write(new byte[(int)(4096 - xIO.Length % 4096)]);
						xIO.Flush();
					}
					if (xHeader.ThisType == PackageType.HDDInstalledGame || xHeader.ThisType == PackageType.OriginalXboxGame || xHeader.ThisType == PackageType.GamesOnDemand || xHeader.ThisType == PackageType.SocialTitle)
					{
						throw STFSExcepts.Game;
					}
					AddToLog("Getting Package Structure");
					xSTFSStruct = new STFSDescriptor(this);
					AddToLog("Reading Entry table");
					xFileBlocks = new BlockRecord[0];
					GetBlocks(xSTFSStruct.DirectoryBlockCount, xSTFSStruct.DirectoryBlock, out xFileBlocks);
					ushort num2 = 0;
					BlockRecord[] array = xFileBlocks;
					foreach (BlockRecord blockRecord in array)
					{
						long num3 = GenerateDataOffset(blockRecord.ThisBlock);
						for (int j = 0; j < 64; j++)
						{
							xIO.Position = num3 + 64 * j;
							if (xIO.ReadByte() == 0)
							{
								continue;
							}
							xIO.Position--;
							ItemEntry itemEntry = new ItemEntry(xIO.ReadBytes(64), xIO.Position - 64, num2, this);
							if (!itemEntry.IsDeleted)
							{
								if (!itemEntry.FolderFlag)
								{
									xFileDirectory.Add(new FileEntry(itemEntry));
								}
								else
								{
									xFolderDirectory.Add(new FolderEntry(itemEntry));
								}
								num2++;
							}
						}
					}
					xroot = new FolderEntry("", 0, ushort.MaxValue, ushort.MaxValue, this);
					xActive = false;
					return;
				}
				throw new Exception("Invalid Package");
			}
			catch (Exception ex)
			{
				xIO = null;
				throw ex;
			}
		}

		public STFSPackage(string xLocation, LogRecord LogIn)
			: this(new DJsIO(xLocation, DJFileMode.Open, true), LogIn)
		{
		}

		public STFSPackage(CreateSTFS xSession, RSAParams xSigning, string xOutPath, LogRecord LogIn)
		{
			xActive = true;
			if (!xSigning.Valid)
			{
				throw CryptoExcepts.ParamError;
			}
			if (xSession.xFileDirectory.Count == 0)
			{
				throw new Exception();
			}
			try
			{
				AddToLog("Setting Package variables");
				xroot = new FolderEntry("", 0, ushort.MaxValue, ushort.MaxValue, this);
				if (xSession.HeaderData.ThisType == PackageType.ThematicSkin)
				{
					DJsIO dJsIO = new DJsIO(true);
					DJsIO dJsIO2 = new DJsIO(true);
					dJsIO.Write((int)xSession.ThemeSettings.StyleType);
					dJsIO.Flush();
					dJsIO.Close();
					if (!xSession.AddFile(dJsIO.FileNameLong, "DashStyle"))
					{
						throw STFSExcepts.ThemeError;
					}
					dJsIO2.Write("SphereColor=" + ((byte)xSession.ThemeSettings.Sphere).ToString().PadRight(2, '\0'));
					dJsIO2.Write(new byte[2] { 13, 10 });
					dJsIO2.Write("AvatarLightingDirectional=" + xSession.ThemeSettings.AvatarLightingDirectional0.ToString("#0.0") + "," + xSession.ThemeSettings.AvatarLightingDirectional1.ToString("#0.0000") + "," + xSession.ThemeSettings.AvatarLightingDirectional2.ToString("#0.0") + ",0x" + xSession.ThemeSettings.AvatarLightingDirectional3.ToString("X"));
					dJsIO2.Write(new byte[2] { 13, 10 });
					dJsIO2.Write("AvatarLightingAmbient=0x" + xSession.ThemeSettings.AvatarLightingAmbient.ToString("X"));
					dJsIO2.Write(new byte[2] { 13, 10 });
					dJsIO2.Flush();
					dJsIO2.Close();
					if (!xSession.AddFile(dJsIO2.FileNameLong, "parameters.ini"))
					{
						throw STFSExcepts.ThemeError;
					}
				}
				else if (xSession.HeaderData.ThisType == PackageType.GamesOnDemand || xSession.HeaderData.ThisType == PackageType.HDDInstalledGame || xSession.HeaderData.ThisType == PackageType.OriginalXboxGame || xSession.HeaderData.ThisType == PackageType.SocialTitle)
				{
					throw STFSExcepts.Game;
				}
				xLog = LogIn;
				xHeader = xSession.HeaderData;
				xSTFSStruct = new STFSDescriptor(xSession.STFSType, 0u);
				xIO = new DJsIO(true);
				List<BlockRecord> list = new List<BlockRecord>();
				uint num = 0u;
				for (ushort num2 = 0; num2 < xSession.GetDirectoryCount; num2++)
				{
					list.Add(new BlockRecord());
					list[list.Count - 1].ThisBlock = num++;
				}
				xFileBlocks = list.ToArray();
				xWriteChain(xFileBlocks);
				xSTFSStruct.xDirectoryBlockCount = (ushort)xFileBlocks.Length;
				ushort num3 = 0;
				xSession.xFolderDirectory.Sort(sortpathct);
				foreach (CFolderEntry item in xSession.xFolderDirectory)
				{
					ushort xFolder = ushort.MaxValue;
					if (item.xthispath.xPathCount() > 1)
					{
						xFolder = xGetParentFolder(item.Path).EntryID;
					}
					xFolderDirectory.Add(new FolderEntry(item.Name, 0, num3++, xFolder, this));
					xFolderDirectory[xFolderDirectory.Count - 1].xFixOffset();
				}
				foreach (CFileEntry item2 in xSession.xFileDirectory)
				{
					ushort xFolder2 = ushort.MaxValue;
					if (item2.xthispath.xPathCount() > 1)
					{
						xFolder2 = xGetParentFolder(item2.Path).EntryID;
					}
					xFileDirectory.Add(new FileEntry(item2.Name, item2.GetLength(), false, num3++, xFolder2, this));
					List<BlockRecord> list2 = new List<BlockRecord>();
					for (uint num4 = 0u; num4 < item2.BlockCount(); num4++)
					{
						list2.Add(new BlockRecord());
						list2[list2.Count - 1].ThisBlock = num++;
					}
					xFileDirectory[xFileDirectory.Count - 1].xBlockCount = (uint)list2.Count;
					xFileDirectory[xFileDirectory.Count - 1].xStartBlock = list2[0].ThisBlock;
					xFileDirectory[xFileDirectory.Count - 1].xPackage = this;
					xFileDirectory[xFileDirectory.Count - 1].xFixOffset();
					xWriteChain(list2.ToArray());
				}
				AddToLog("Writing Entry Table");
				DJsIO xFile;
				if (!xEntriesToFile(out xFile))
				{
					throw new Exception();
				}
				xWriteTo(ref xFile, xFileBlocks);
				xFile.Close();
				VariousFunctions.DeleteFile(xFile.FileNameLong);
				AddToLog("Writing Files");
				uint getDirectoryCount = xSession.GetDirectoryCount;
				foreach (CFileEntry item3 in xSession.xFileDirectory)
				{
					List<BlockRecord> list3 = new List<BlockRecord>();
					uint num5 = item3.BlockCount();
					for (uint num6 = 0u; num6 < num5; num6++)
					{
						list3.Add(new BlockRecord());
						list3[list3.Count - 1].ThisBlock = getDirectoryCount++;
					}
					DJsIO xIOIn = null;
					try
					{
						xIOIn = new DJsIO(item3.FileLocale, DJFileMode.Open, true);
						xWriteTo(ref xIOIn, list3.ToArray());
					}
					catch
					{
					}
					if (xIOIn != null)
					{
						xIOIn.Dispose();
					}
				}
				xWriteTables();
				xWriteHeader(xSigning);
				xIO.Close();
				VariousFunctions.MoveFile(xIO.FileNameLong, xOutPath);
				xIO = new DJsIO(xOutPath, DJFileMode.Open, true);
				xActive = false;
			}
			catch (Exception ex)
			{
				xFileDirectory = null;
				xFolderDirectory = null;
				xIO.Dispose();
				throw ex;
			}
		}

		protected STFSPackage(ref STFSPackage xIn)
		{
			xActive = true;
			SetSamePackage(ref xIn);
			xActive = false;
		}

		public bool UpdateHeader(RSAParams xParams)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			try
			{
				bool result = xWriteHeader(xParams);
				xActive = false;
				return result;
			}
			catch (Exception ex)
			{
				xActive = false;
				throw ex;
			}
		}

		public bool FlushPackage(RSAParams xParams)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			try
			{
				bool result = xWriteTables() && xWriteHeader(xParams);
				xActive = false;
				return result;
			}
			catch (Exception ex)
			{
				xActive = false;
				throw ex;
			}
		}

		public Verified[] VerifyHashTables()
		{
			if (!ActiveCheck())
			{
				return null;
			}
			List<Verified> list = new List<Verified>();
			try
			{
				AddToLog("Verifying Level 0");
				for (uint num = 0u; num < xSTFSStruct.BlockCount; num++)
				{
					BlockRecord record = GetRecord(num, TreeLevel.L1);
					if (record.BlocksFree < Constants.BlockLevel[0])
					{
						long num2 = GenerateDataOffset(num);
						if (num2 < xIO.Length)
						{
							long num3 = xSTFSStruct.GenerateHashOffset(num, TreeLevel.L0) + (record.Index << 12);
							xIO.Position = num3;
							byte[] xHash = xIO.ReadBytes(20);
							list.Add(new Verified(ItemType.Data, XVerifyHash(num2, 4096, ref xHash), num2, num3));
						}
					}
				}
				if (STFSStruct.BlockCount > Constants.BlockLevel[0])
				{
					AddToLog("Verifying Level 1");
					uint num4 = (xSTFSStruct.xBlockCount - 1) / Constants.BlockLevel[0] + 1;
					for (uint num5 = 0u; num5 < num4; num5++)
					{
						BlockRecord record2 = GetRecord(num5 * Constants.BlockLevel[0], TreeLevel.L2);
						BlockRecord record3 = GetRecord(num5 * Constants.BlockLevel[0], TreeLevel.L1);
						if (record2.BlocksFree < Constants.BlockLevel[1] || record3.BlocksFree < Constants.BlockLevel[0])
						{
							long num6 = xSTFSStruct.GenerateBaseOffset(num5 * Constants.BlockLevel[0], TreeLevel.L0) + (record3.Index << 12);
							if (num6 < xIO.Length)
							{
								long num7 = xSTFSStruct.GenerateHashOffset(num5 * Constants.BlockLevel[0], TreeLevel.L1) + (record2.Index << 12);
								xIO.Position = num7;
								byte[] xHash2 = xIO.ReadBytes(20);
								list.Add(new Verified(ItemType.TableTree0, XVerifyHash(num6, 4096, ref xHash2), num6, num7));
							}
						}
					}
					if (STFSStruct.BlockCount > Constants.BlockLevel[1])
					{
						AddToLog("Verifying Level 2");
						num4 = (xSTFSStruct.xBlockCount - 1) / Constants.BlockLevel[1] + 1;
						for (uint num8 = 0u; num8 < num4; num8++)
						{
							BlockRecord record4 = GetRecord(num8 * Constants.BlockLevel[1], TreeLevel.L2);
							if (record4.BlocksFree < Constants.BlockLevel[1])
							{
								long num9 = xSTFSStruct.GenerateBaseOffset(num8 * Constants.BlockLevel[1], TreeLevel.L1) + (record4.Index << 12);
								long num10 = GenerateHashOffset(num8 * Constants.BlockLevel[1], TreeLevel.L2);
								xIO.Position = num10;
								byte[] xHash3 = xIO.ReadBytes(20);
								list.Add(new Verified(ItemType.TableTree1, XVerifyHash(num9, 4096, ref xHash3), num9, num10));
							}
						}
					}
				}
				xActive = false;
				return list.ToArray();
			}
			catch (Exception ex)
			{
				xActive = false;
				throw ex;
			}
		}

		public Verified[] VerifyHeader()
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				List<Verified> list = new List<Verified>();
				AddToLog("Verifying Master hash");
				xIO.Position = 917L;
				xIO.IsBigEndian = true;
				int num = xIO.ReadInt32();
				long num2 = 0L;
				if (num <= Constants.BlockLevel[0])
				{
					num2 = GenerateBaseOffset(0u, TreeLevel.L0);
				}
				else
				{
					num2 = ((num > Constants.BlockLevel[1]) ? GenerateBaseOffset(0u, TreeLevel.L2) : GenerateBaseOffset(0u, TreeLevel.L1));
				}
				xIO.Position = 897L;
				byte[] xHash = xIO.ReadBytes(20);
				list.Add(new Verified(ItemType.Master, XVerifyHash(num2, 4096, ref xHash), num2, 897L));
				AddToLog("Verifying Header hash");
				int num3 = 0;
				num3 = ((xSTFSStruct.BaseBlock != 40960) ? 44220 : 40124);
				xIO.Position = 812L;
				xHash = xIO.ReadBytes(20);
				list.Add(new Verified(ItemType.Header, XVerifyHash(836L, num3, ref xHash), 836L, 812L));
				PackageMagic magic = xHeader.Magic;
				if (magic == PackageMagic.CON)
				{
					AddToLog("Verifying Certificate");
					RSAParameters xParam = new RSAParameters
					{
						Exponent = new byte[4] { 0, 0, 0, 3 },
						Modulus = Resources.XK6
					};
					xIO.Position = 4L;
					byte[] xData = xIO.ReadBytes(168);
					byte[] xPiece = xIO.ReadBytes(256);
					list.Add(new Verified(ItemType.Certificate, RSAQuick.SignatureVerify(xParam, SHA1Quick.ComputeHash(xData), ScrambleMethods.StockScramble(xPiece, true)), 4L, 172L));
					list.Add(VerifySignature(false));
					xActive = false;
					return list.ToArray();
				}
				list.Add(VerifySignature(false));
				list.Add(VerifySignature(true));
				xActive = false;
				return list.ToArray();
			}
			catch
			{
				xActive = false;
				throw STFSExcepts.General;
			}
		}

		public bool AddFolder(string FolderPath)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			try
			{
				if (xFileDirectory.Count + xFolderDirectory.Count + 1 >= 415029)
				{
					return xActive = false;
				}
				FolderPath = FolderPath.Replace("\\", "/");
				if (FolderPath[0] == '/')
				{
					FolderPath = FolderPath.Substring(1, FolderPath.Length - 1);
				}
				if (FolderPath[FolderPath.Length - 1] == '/')
				{
					FolderPath = FolderPath.Substring(0, FolderPath.Length - 1);
				}
				List<string> list = FolderPath.Split('/').ToList();
				foreach (string item in list)
				{
					item.IsValidXboxName();
				}
				string text = list[list.Count - 1];
				list.RemoveAt(list.Count - 1);
				ushort num = ushort.MaxValue;
				foreach (string item2 in list)
				{
					bool flag = false;
					foreach (FolderEntry item3 in xFolderDirectory)
					{
						if (item3.FolderPointer == num && !(item3.Name.ToLower() != item2.ToLower()))
						{
							flag = true;
							num = item3.FolderPointer;
							if (item3.Name == item2)
							{
								break;
							}
						}
					}
					if (!flag)
					{
						return xActive = false;
					}
				}
				if (xFileDirectory.Count + xFolderDirectory.Count + 1 >= 415029)
				{
					return xActive = false;
				}
				return !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool ExtractPayload(string xOutLocale, bool xIncludeSubItems, bool xIncludeHeader)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			return xExtractPayload(xOutLocale, xIncludeSubItems, xIncludeHeader);
		}

		public bool ExtractPayload(bool xIncludeSubItems, string xDescription, bool xIncludeHeader)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			string userFolderLocale = VariousFunctions.GetUserFolderLocale(xDescription);
			if (userFolderLocale != null)
			{
				return xExtractPayload(userFolderLocale, xIncludeSubItems, xIncludeHeader);
			}
			return xActive = false;
		}

		public FileEntry GetFile(string Path)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				if (Path == null || Path == "")
				{
					throw new Exception();
				}
				Path = Path.Replace("\\", "/");
				if (Path[0] == '/')
				{
					Path = Path.Substring(1, Path.Length - 1);
				}
				if (Path[Path.Length - 1] == '/')
				{
					Path = Path.Substring(0, Path.Length - 1);
				}
				FolderEntry folderEntry = xGetParentFolder(Path);
				if (folderEntry == null)
				{
					throw new Exception();
				}
				string text = Path.Split('/').LastValue();
				if (text == null || text == "")
				{
					throw new Exception();
				}
				FileEntry result = xGetFile(text, folderEntry.EntryID);
				xActive = false;
				return result;
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public FileEntry GetFile(string Name, ushort FolderPointer)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				FileEntry result = xGetFile(Name, FolderPointer);
				xActive = false;
				return result;
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public FolderEntry GetFolder(ushort FolderID)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				FolderEntry result = xGetFolder(FolderID);
				xActive = false;
				return result;
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public FolderEntry GetFolder(string Path)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				Path = Path.Replace("\\", "/");
				if (Path[0] == '/')
				{
					Path = Path.Substring(1, Path.Length - 1);
				}
				if (Path[Path.Length - 1] == '/')
				{
					Path = Path.Substring(0, Path.Length - 1);
				}
				FolderEntry folderEntry = xGetParentFolder(Path);
				if (folderEntry == null)
				{
					throw new Exception();
				}
				string text = Path.Split('/').LastValue();
				if (text == null || text == "")
				{
					throw new Exception();
				}
				FolderEntry[] array = folderEntry.xGetFolders();
				FolderEntry[] array2 = array;
				foreach (FolderEntry folderEntry2 in array2)
				{
					if (!(folderEntry2.Name.ToLower() != text.ToLower()))
					{
						xActive = false;
						return folderEntry2;
					}
				}
				throw new Exception();
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public FileEntry[] GetFiles(ushort FolderPointer)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				List<FileEntry> list = new List<FileEntry>();
				foreach (FileEntry item in xFileDirectory)
				{
					if (item.FolderPointer == FolderPointer)
					{
						list.Add(item);
					}
				}
				xActive = false;
				return list.ToArray();
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public FileEntry[] GetFiles(string FolderPath)
		{
			if (!ActiveCheck())
			{
				return null;
			}
			try
			{
				if (FolderPath == null || FolderPath == "")
				{
					throw new Exception();
				}
				FolderPath = FolderPath.Replace("\\", "/");
				if (FolderPath[0] == '/')
				{
					FolderPath = FolderPath.Substring(1, FolderPath.Length - 1);
				}
				if (FolderPath[FolderPath.Length - 1] == '/')
				{
					FolderPath = FolderPath.Substring(0, FolderPath.Length - 1);
				}
				FolderPath += "/a";
				FolderEntry folderEntry = xGetParentFolder(FolderPath);
				if (folderEntry == null)
				{
					throw new Exception();
				}
				List<FileEntry> list = new List<FileEntry>();
				foreach (FileEntry item in xFileDirectory)
				{
					if (item.FolderPointer == folderEntry.FolderPointer)
					{
						list.Add(item);
					}
				}
				xActive = false;
				return list.ToArray();
			}
			catch
			{
				xActive = false;
				return null;
			}
		}

		public bool MakeFile(string Name, DJsIO xIOIn, ushort FolderID, AddType xType)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			foreach (FileEntry item in xFileDirectory)
			{
				if (item.FolderPointer == FolderID && item.Name.ToLower() == Name.ToLower())
				{
					if (xType == AddType.NoOverWrite)
					{
						return xActive = false;
					}
					return item.Replace(xIOIn);
				}
			}
			try
			{
				return xAddFile(xIOIn, Name, FolderID);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool MakeFile(string Path, DJsIO xIOIn, AddType xType)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			if (Path == null || Path == "")
			{
				return xActive = false;
			}
			Path = Path.Replace("\\", "/");
			if (Path[0] == '/')
			{
				Path = Path.Substring(1, Path.Length - 1);
			}
			if (Path[Path.Length - 1] == '/')
			{
				Path = Path.Substring(0, Path.Length - 1);
			}
			FolderEntry folderEntry = xGetParentFolder(Path);
			if (folderEntry == null)
			{
				return xActive = false;
			}
			string text = Path.Split('/').LastValue();
			if (text == null || text == "")
			{
				return xActive = false;
			}
			FileEntry fileEntry = xGetFile(text, folderEntry.FolderPointer);
			if (fileEntry != null && xType == AddType.NoOverWrite)
			{
				return xActive = false;
			}
			if (fileEntry == null)
			{
				if (xFileDirectory.Count + xFolderDirectory.Count + 1 >= 65535)
				{
					return xActive = false;
				}
				return xAddFile(xIOIn, text, folderEntry.FolderPointer);
			}
			if (xType == AddType.Inject)
			{
				return fileEntry.xInject(xIOIn);
			}
			return fileEntry.xReplace(xIOIn);
		}

		public bool MakeBackup(string xOutLocation)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			try
			{
				AddToLog("Attempting to copy to given location");
				File.Copy(xIO.FileNameLong, xOutLocation);
				return !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		public bool RebuildPackage(RSAParams xParams)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			if (!xParams.Valid)
			{
				return xActive = false;
			}
			CreateSTFS createSTFS = new CreateSTFS();
			createSTFS.HeaderData = xHeader;
			createSTFS.STFSType = xSTFSStruct.ThisType;
			foreach (FolderEntry item in xFolderDirectory)
			{
				createSTFS.AddFolder(item.GetPath());
			}
			foreach (FileEntry item2 in xFileDirectory)
			{
				DJsIO dJsIO = item2.xGetTempIO(true);
				if (dJsIO != null && dJsIO.Accessed)
				{
					dJsIO.Close();
					createSTFS.AddFile(dJsIO.FileNameLong, item2.GetPath());
				}
			}
			STFSPackage xIn = new STFSPackage(createSTFS, xParams, VariousFunctions.GetTempFileLocale(), xLog);
			if (xIn.ParseSuccess)
			{
				xIO.Close();
				xIn.xIO.Close();
				if (!VariousFunctions.MoveFile(xIn.xIO.FileNameLong, xIO.FileNameLong))
				{
					return xActive = false;
				}
				xIn.xIO = xIO;
				SetSamePackage(ref xIn);
				xIO.OpenAgain();
				return !(xActive = false);
			}
			xIn.xIO.Close();
			VariousFunctions.DeleteFile(xIn.xIO.FileNameLong);
			return xActive = false;
		}

		public string GetCurrentDLCFileName()
		{
			if (!ActiveCheck())
			{
				return null;
			}
			string result = dlcname();
			xActive = false;
			return result;
		}

		public bool CloseIO()
		{
			if (xActive)
			{
				return false;
			}
			xActive = true;
			if (xIO != null)
			{
				xIO.Close();
			}
			return true;
		}
	}
}
