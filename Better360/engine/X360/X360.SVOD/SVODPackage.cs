using System;
using System.Runtime.CompilerServices;
using System.Threading;
using X360.IO;
using X360.Other;
using X360.Security.Cryptography;
using X360.STFS;

namespace X360.SVOD
{
	public sealed class SVODPackage
	{
		[CompilerGenerated]
		private HeaderData xHeaderData;

		[CompilerGenerated]
		private uint xBlockCount;

		[CompilerGenerated]
		private DJsIO[] xDataFiles;

		[CompilerGenerated]
		private uint xDeviation;

		[CompilerGenerated]
		private bool xIsShifted;

		[CompilerGenerated]
		private DJsIO IO;

		[CompilerGenerated]
		private bool xActive;

		private bool dataloaded
		{
			get
			{
				return xDataFiles != null;
			}
		}

		public HeaderData Header
		{
			get
			{
				return xHeaderData;
			}
		}

		public bool IsValid
		{
			get
			{
				return xHeaderData != null;
			}
		}

		public uint Deviation
		{
			get
			{
				return xDeviation;
			}
		}

		public string FileNameLong
		{
			get
			{
				return IO.FileNameLong;
			}
		}

		public string FileParentPath
		{
			get
			{
				return IO.FilePath;
			}
		}

		private bool ActiveCheck()
		{
			if (xActive)
			{
				return false;
			}
			return xActive = true;
		}

		private long GenerateDataOffset(uint xBlock)
		{
			return SVODFuncs.GenerateDataOffset(xBlock);
		}

		private long GenerateHashOffset(uint xBlock, byte xTree)
		{
			return SVODFuncs.GenerateHashOffset(xBlock, xTree);
		}

		public SVODPackage(DJsIO xHeaderIO, string xDataPath)
		{
			xActive = true;
			if (xDataPath != null && xDataPath != "")
			{
				xDataPath = xDataPath.Replace('\\', '/');
				if (xDataPath[xDataPath.Length - 1] == '/')
				{
					xDataPath = xDataPath.Substring(0, xDataPath.Length - 1);
				}
			}
			IO = xHeaderIO;
			xHeaderIO.Position = 0L;
			xHeaderIO.IsBigEndian = true;
			uint num = xHeaderIO.ReadUInt32();
			if (!Enum.IsDefined(typeof(PackageMagic), num) || num == 268435455)
			{
				return;
			}
			xHeaderIO.Position = 889L;
			if (xHeaderIO.ReadByte() != 36 && xHeaderIO.ReadByte() != 5 && xHeaderIO.ReadByte() != 5 && xHeaderIO.ReadByte() != 17)
			{
				return;
			}
			xHeaderData = new HeaderData(xHeaderIO, (PackageMagic)num);
			xHeaderIO.Position = 913L;
			xIsShifted = ((xHeaderIO.ReadByte() >> 6) & 1) == 1;
			xBlockCount = xHeaderIO.ReadUInt24();
			if (xIsShifted)
			{
				xDeviation = xHeaderIO.ReadUInt32(false);
			}
			if (xDataPath == null || xDataPath == "")
			{
				xActive = false;
				return;
			}
			try
			{
				xDataFiles = new DJsIO[xHeaderData.DataFileCount];
			}
			catch
			{
				throw SVODExcepts.Unknown;
			}
			if (xDataFiles.Length > 9999 || xDataFiles.Length == 0)
			{
				throw SVODExcepts.Count;
			}
			for (uint num2 = 0u; num2 < xDataFiles.Length; num2++)
			{
				xDataFiles[num2] = new DJsIO(xDataPath + SVODFuncs.formatstring(num2), DJFileMode.Open, true);
				if (!xDataFiles[num2].Accessed)
				{
					throw SVODExcepts.Access;
				}
			}
			xActive = false;
		}

		public SVODPackage(string FileLocale, string xDataPath)
			: this(new DJsIO(FileLocale, DJFileMode.Open, true), xDataPath)
		{
		}

		public bool ExtractData(DJsIO xIOOut)
		{
			if (!dataloaded || xIOOut == null || !xIOOut.Accessed || !ActiveCheck())
			{
				return false;
			}
			try
			{
				xIOOut.Position = 0L;
				for (uint num = 0u; num < xBlockCount; num++)
				{
					xDataFiles[num / Constants.SVODBL[1]].Position = GenerateDataOffset(num);
					xIOOut.Write(xDataFiles[num / Constants.SVODBL[1]].ReadBytes(4096));
				}
				xIOOut.Flush();
				return !(xActive = false);
			}
			catch
			{
				return xActive = false;
			}
		}

		private void takehash(long read, long write, int datafile)
		{
			xDataFiles[datafile].Position = read;
			byte[] xIn = SHA1Quick.ComputeHash(xDataFiles[datafile].ReadBytes(4096));
			xDataFiles[datafile].Position = write;
			xDataFiles[datafile].Write(xIn);
		}

		private void takehash(long read, DJsIO readio, long write, DJsIO writeio)
		{
			readio.Position = read;
			writeio.Position = write;
			writeio.Write(SHA1Quick.ComputeHash(readio.ReadBytes(4096)));
		}

		private bool RehashPackage()
		{
			try
			{
				if (xBlockCount == 0)
				{
					return true;
				}
				for (uint num = 0u; num < xBlockCount; num++)
				{
					takehash(GenerateDataOffset(num), GenerateHashOffset(num, 0), (int)(num / Constants.SVODBL[1]));
				}
				for (uint num2 = 0u; num2 < (xBlockCount - 1) / Constants.SVODBL[0] + 1; num2++)
				{
					uint num3 = num2 * Constants.SVODBL[0];
					takehash(GenerateHashOffset(num3, 0), GenerateHashOffset(num3, 1), (int)(num3 / Constants.SVODBL[1]));
				}
				for (uint num4 = (uint)(xDataFiles.Length - 1); num4 != 0; num4--)
				{
					takehash(0L, xDataFiles[num4], 4080L, xDataFiles[num4 - 1]);
				}
				takehash(0L, xDataFiles[0], 893L, IO);
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool LoadData(string xDataPath)
		{
			if (!ActiveCheck())
			{
				return false;
			}
			DJsIO[] array = null;
			try
			{
				array = new DJsIO[xHeaderData.DataFileCount];
				for (uint num = 0u; num < xHeaderData.DataFileCount; num++)
				{
					array[num] = new DJsIO(xDataPath + SVODFuncs.formatstring(num), DJFileMode.Open, true);
					if (!array[num].Accessed)
					{
						throw SVODExcepts.Access;
					}
				}
			}
			catch
			{
				if (array != null)
				{
					DJsIO[] array2 = array;
					foreach (DJsIO dJsIO in array2)
					{
						if (dJsIO != null)
						{
							dJsIO.Close();
						}
					}
				}
				return xActive = false;
			}
			if (dataloaded || xDataFiles != null)
			{
				DJsIO[] array3 = xDataFiles;
				foreach (DJsIO dJsIO2 in array3)
				{
					dJsIO2.Close();
				}
				xDataFiles = null;
			}
			xDataFiles = array;
			return !(xActive = false);
		}

		public bool WriteHeader(RSAParams xParams)
		{
			if (!xParams.Valid || !ActiveCheck())
			{
				return false;
			}
			return xWriteHeader(xParams) & !(xActive = false);
		}

		private bool xWriteHeader(RSAParams xParams)
		{
			try
			{
				DJsIO x = new DJsIO(true);
				xHeaderData.Write(ref x);
				x.SetLength(45056L);
				x.Position = 832L;
				x.Write(44302u);
				x.Position = 889L;
				x.Write(new byte[4] { 36, 5, 5, 17 });
				IO.Position = 893L;
				x.Write(IO.ReadBytes(20));
				x.Write((byte)((xIsShifted ? 1 : 0) << 6));
				x.WriteUInt24(xBlockCount);
				x.Write(xDeviation);
				x.Flush();
				x.Position = 836L;
				byte[] xIn = SHA1Quick.ComputeHash(x.ReadBytes((int)(x.Length - 836)));
				x.Position = 812L;
				x.Write(xIn);
				x.Flush();
				x.Position = 556L;
				xIn = SHA1Quick.ComputeHash(x.ReadBytes(280));
				x.Position = 4L;
				if (xParams.Type == PackageMagic.CON)
				{
					x.Write(xParams.Certificate);
					x.Write(ScrambleMethods.StockScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xIn), true));
				}
				else
				{
					x.Write(ScrambleMethods.DevScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xIn)));
					x.Write(new byte[296]);
				}
				x.IsBigEndian = true;
				x.Position = 0L;
				x.Write((uint)xParams.Type);
				x.Flush();
				xHeaderData.xMagic = xParams.Type;
				IO.Position = 0L;
				IO.Write(x.ReadStream());
				IO.Flush();
				x.Dispose();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool FixPackage(RSAParams xParams)
		{
			if (!xParams.Valid || !dataloaded || !ActiveCheck())
			{
				return false;
			}
			return (RehashPackage() && WriteHeader(xParams)) & !(xActive = false);
		}

		public bool Close()
		{
			if (!ActiveCheck())
			{
				return false;
			}
			IO.Close();
			if (dataloaded)
			{
				DJsIO[] array = xDataFiles;
				foreach (DJsIO dJsIO in array)
				{
					dJsIO.Close();
				}
			}
			return true;
		}
	}
}
