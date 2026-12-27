using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using X360.IO;
using X360.Other;

namespace X360.GDFX
{
	public class GDFImage
	{
		[CompilerGenerated]
		internal const ushort blocksize = 2048;

		[CompilerGenerated]
		internal DJsIO xIO;

		[CompilerGenerated]
		private byte[] unknown;

		[CompilerGenerated]
		private uint xDeviation;

		[CompilerGenerated]
		private GDFFolder xRoot;

		[CompilerGenerated]
		internal long baseoffset;

		[CompilerGenerated]
		internal bool xActive = true;

		public uint Deviation
		{
			get
			{
				return xDeviation;
			}
		}

		public bool Valid
		{
			get
			{
				return xIO != null;
			}
		}

		public GDFFolder Root
		{
			get
			{
				return xRoot;
			}
		}

		public string FileNameLong
		{
			get
			{
				return xIO.FileNameLong;
			}
		}

		internal bool ActiveCheck()
		{
			if (xIO == null || !xIO.Accessed || xActive)
			{
				return false;
			}
			return xActive = true;
		}

		public GDFImage(DJsIO xIOIn)
			: this(xIOIn, 0u)
		{
		}

		public GDFImage(string FileLocation)
			: this(FileLocation, 0u)
		{
		}

		public GDFImage(string FileLocation, uint Deviation)
			: this(new DJsIO(FileLocation, DJFileMode.Open, true), Deviation)
		{
		}

		public GDFImage(DJsIO xIOIn, uint Deviation)
		{
			if (!xIOIn.Accessed)
			{
				throw IOExcepts.AccessError;
			}
			xIOIn.Position = 0L;
			if (xIOIn.ReadUInt32() == 1481852442)
			{
				xIOIn.Position = (baseoffset = 65536L);
				if (xIOIn.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
				{
					throw GDFExceptions.NotGDF;
				}
			}
			else
			{
				xIOIn.Position = (baseoffset = 0L);
				if (xIOIn.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
				{
					if (xIOIn.Length < 129824)
					{
						throw GDFExceptions.NotGDF;
					}
					xIOIn.Position = (baseoffset = 129824L);
					if (xIOIn.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
					{
						if (xIOIn.Length < 198144)
						{
							throw GDFExceptions.NotGDF;
						}
						xIOIn.Position = (baseoffset = 198144L);
						if (xIOIn.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
						{
							if (xIO.Length < 265945088)
							{
								throw GDFExceptions.NotGDF;
							}
							xIOIn.Position = (baseoffset = 265945088L);
							if (xIOIn.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
							{
								throw GDFExceptions.NotGDF;
							}
						}
					}
				}
			}
			uint xBlock = xIOIn.ReadUInt32(false);
			int size = xIOIn.ReadInt32(false);
			unknown = xIOIn.ReadBytes(9);
			xIO = xIOIn;
			xRoot = new GDFFolder(size, xBlock, this);
			xDeviation = Deviation;
			xActive = false;
		}

		internal GDFImage(CreateGDF xSession, bool AllocateSecuritySector, string OutLocale)
		{
		}

		internal long GenerateDataOffset(uint xBlock)
		{
			long num = xBlock * 2048;
			if (xDeviation != 0)
			{
				num -= xDeviation - 1 << 12;
			}
			if (baseoffset > 65536)
			{
				num += baseoffset;
			}
			return num;
		}

		internal GDFContents ReadFolder(uint xBlock, int size)
		{
			List<GDFEntry> list = new List<GDFEntry>();
			ushort[] collection = new ushort[1];
			List<ushort> list2 = new List<ushort>(collection);
			long num = GenerateDataOffset(xBlock);
			long num2 = num + size;
			for (int i = 0; i < list2.Count; i++)
			{
				long num3 = num + 4 * list2[i];
				if (num3 <= num2)
				{
					xIO.Position = num3;
					ushort item = xIO.ReadUInt16(false);
					if (!list2.Contains(item))
					{
						list2.Add(item);
					}
					item = xIO.ReadUInt16(false);
					if (!list2.Contains(item))
					{
						list2.Add(item);
					}
					try
					{
						list.Add(new GDFEntry(this));
					}
					catch
					{
					}
				}
			}
			GDFContents gDFContents = new GDFContents();
			foreach (GDFEntry item2 in list)
			{
				if ((item2.EntryAttributes & GDFAttributes.Directory) == GDFAttributes.Directory)
				{
					gDFContents.xFolders.Add(new GDFFolder(item2));
				}
				else
				{
					gDFContents.xFiles.Add(new GDFFile(item2));
				}
			}
			return gDFContents;
		}

		public GDFFile GetFile(string Path, out GDFFolder Parent)
		{
			Parent = null;
			if (!ActiveCheck())
			{
				return null;
			}
			if (Path == null || Path == "")
			{
				xActive = false;
				return null;
			}
			Path = Path.xExtractLegitPath();
			List<string> list = Path.Split('/').ToList();
			foreach (string item in list)
			{
				try
				{
					item.IsValidXboxName();
				}
				catch
				{
					xActive = false;
					return null;
				}
			}
			string text = list[list.Count - 1];
			list.RemoveAt(list.Count - 1);
			Parent = Root;
			bool flag = false;
			for (int i = 0; i < list.Count; i++)
			{
				GDFContents gDFContents = Parent.xRead();
				flag = false;
				foreach (GDFFolder item2 in gDFContents.xFolders)
				{
					if (item2.Name.ToLower() == list[i].ToLower())
					{
						Parent = item2;
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					Parent = null;
					xActive = false;
					return null;
				}
			}
			GDFContents gDFContents2 = Parent.xRead();
			foreach (GDFFile item3 in gDFContents2.xFiles)
			{
				if (item3.Name.ToLower() == text.ToLower())
				{
					xActive = false;
					return item3;
				}
			}
			xActive = false;
			return null;
		}

		public bool Close()
		{
			if (!ActiveCheck())
			{
				return false;
			}
			xIO.Close();
			return true;
		}
	}
}
