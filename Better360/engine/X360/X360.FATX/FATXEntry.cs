using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using X360.IO;
using X360.Other;

namespace X360.FATX
{
	public class FATXEntry
	{
		[CompilerGenerated]
		internal byte xNLen;

		[CompilerGenerated]
		internal string xName;

		[CompilerGenerated]
		internal int xSize;

		[CompilerGenerated]
		internal uint xStartBlock;

		[CompilerGenerated]
		internal int xT1;

		[CompilerGenerated]
		internal int xT2;

		[CompilerGenerated]
		internal int xT3;

		[CompilerGenerated]
		internal bool xIsValid;

		[CompilerGenerated]
		internal bool xIsFolder;

		[CompilerGenerated]
		private FATXPartition xPart;

		[CompilerGenerated]
		internal long xOffset;

		[CompilerGenerated]
		internal FATXDrive xDrive;

		public int Size
		{
			get
			{
				if (!xIsValid)
				{
					throw FATXExcepts.ValidExcept;
				}
				return xSize;
			}
		}

		public uint StartBlock
		{
			get
			{
				if (!xIsValid)
				{
					throw FATXExcepts.ValidExcept;
				}
				return xStartBlock;
			}
		}

		public bool IsFolder
		{
			get
			{
				if (!xIsValid)
				{
					throw FATXExcepts.ValidExcept;
				}
				return xIsFolder;
			}
		}

		public string Name
		{
			get
			{
				if (!xIsValid)
				{
					throw FATXExcepts.ValidExcept;
				}
				return xName;
			}
			set
			{
				if (value.Length > 42)
				{
					value = value.Substring(0, 42);
				}
				xName = value;
				if (xNLen != 229)
				{
					xNLen = (byte)value.Length;
				}
			}
		}

		public FATXPartition Partition
		{
			get
			{
				return xPart;
			}
		}

		internal FATXEntry(ref FATXEntry xEntry, ref FATXDrive xdrive)
		{
			xOffset = xEntry.xOffset;
			xNLen = xEntry.xNLen;
			xName = xEntry.xName;
			xStartBlock = xEntry.xStartBlock;
			xSize = xEntry.xSize;
			xT1 = xEntry.xT1;
			xT2 = xEntry.xT2;
			xT3 = xEntry.xT3;
			xIsValid = xEntry.xIsValid;
			xIsFolder = xEntry.IsFolder;
			xPart = xEntry.xPart;
			xDrive = xEntry.xDrive;
		}

		internal FATXEntry(long Pos, byte[] xData, ref FATXDrive xdrive)
		{
			xDrive = xdrive;
			xOffset = Pos;
			try
			{
				DJsIO dJsIO = new DJsIO(xData, true);
				xNLen = dJsIO.ReadByte();
				if (xNLen == 229 || xNLen == byte.MaxValue || xNLen == 0 || xNLen > 42)
				{
					return;
				}
				byte b = (byte)((dJsIO.ReadByte() >> 4) & 1);
				byte xStringSize = (byte)(xNLen & 0x3F);
				xName = dJsIO.ReadString(StringForm.ASCII, xStringSize);
				xName.IsValidXboxName();
				dJsIO.Position = 44L;
				xStartBlock = dJsIO.ReadUInt32();
				if (xStartBlock != uint.MaxValue)
				{
					xSize = dJsIO.ReadInt32();
					xT1 = dJsIO.ReadInt32();
					xT2 = dJsIO.ReadInt32();
					xT3 = dJsIO.ReadInt32();
					if (b == 1)
					{
						xIsFolder = true;
					}
					else if (xSize == 0)
					{
						return;
					}
					xIsValid = true;
				}
			}
			catch
			{
				xIsValid = false;
			}
		}

		internal FATXEntry(string xNameIn, uint xStart, int xSizeIn, long xPosition, bool xFolder, ref FATXDrive xdrive)
		{
			xT3 = (xT2 = (xT1 = TimeStamps.FatTimeInt(DateTime.Now)));
			Name = xNameIn;
			xStartBlock = xStart;
			xSize = ((!(xIsFolder = xFolder)) ? xSizeIn : 0);
			xOffset = xPosition;
			xIsValid = true;
			xDrive = xdrive;
		}

		internal void SetAtts(FATXPartition Part)
		{
			xPart = Part;
		}

		internal byte[] GetData()
		{
			List<byte> list = new List<byte>();
			list.Add(xNLen);
			list.Add((byte)((IsFolder ? 1 : 0) << 4));
			list.AddRange(Encoding.ASCII.GetBytes(xName));
			list.AddRange(new byte[42 - xName.Length]);
			list.AddRange(BitConv.GetBytes(xStartBlock, true));
			list.AddRange(BitConv.GetBytes(xSize, true));
			list.AddRange(BitConv.GetBytes(xT1, true));
			list.AddRange(BitConv.GetBytes(xT2, true));
			list.AddRange(BitConv.GetBytes(xT3, true));
			return list.ToArray();
		}

		internal bool xWriteEntry()
		{
			try
			{
				byte[] data = GetData();
				xDrive.GetIO();
				xDrive.xIO.Position = xOffset;
				xDrive.xIO.Write(data);
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool WriteEntry()
		{
			if (xDrive.ActiveCheck())
			{
				return false;
			}
			bool flag = xWriteEntry();
			bool flag2 = (xDrive.xActive = false);
			return flag & !flag2;
		}
	}
}
