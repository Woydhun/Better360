using System.Collections.Generic;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.STFS
{
	public sealed class STFSDescriptor
	{
		[CompilerGenerated]
		internal byte[] xStruct;

		[CompilerGenerated]
		private uint[] xSpaceBetween = new uint[3];

		[CompilerGenerated]
		private byte xBaseByte;

		[CompilerGenerated]
		internal uint xBlockCount;

		[CompilerGenerated]
		internal BlockRecord TopRecord = new BlockRecord();

		internal byte Shift;

		internal uint[] SpaceBetween
		{
			get
			{
				return xSpaceBetween;
			}
		}

		public uint BlockCount
		{
			get
			{
				return xBlockCount;
			}
		}

		public ushort DirectoryBlockCount
		{
			get
			{
				return (ushort)((xStruct[1] << 8) | xStruct[0]);
			}
		}

		internal ushort xDirectoryBlockCount
		{
			set
			{
				xStruct[0] = (byte)(value & 0xFF);
				xStruct[1] = (byte)((value >> 8) & 3);
			}
		}

		public uint DirectoryBlock
		{
			get
			{
				return (uint)((xStruct[4] << 16) | (xStruct[3] << 8) | xStruct[2]);
			}
		}

		internal uint xDirectoryBlock
		{
			set
			{
				List<byte> list = new List<byte>();
				list.AddRange(BitConv.GetBytes(value, false));
				for (int i = 0; i < 3; i++)
				{
					xStruct[2 + i] = list[i];
				}
			}
		}

		internal ushort BaseBlock
		{
			get
			{
				return (ushort)(xBaseByte << 12);
			}
		}

		public STFSType ThisType
		{
			get
			{
				return (STFSType)Shift;
			}
		}

		public uint OldBlockCount
		{
			get
			{
				return (uint)TopRecord.BlocksFree;
			}
		}

		private uint[] BlockLevel
		{
			get
			{
				return Constants.BlockLevel;
			}
		}

		internal STFSDescriptor(STFSType xType, uint xTotalBlocks)
		{
			XSetStructure(xType);
			byte[] array = new byte[5];
			xStruct = array;
			if (xTotalBlocks > SpaceBetween[2])
			{
				xStruct = null;
				throw STFSExcepts.MaxOver;
			}
			xBlockCount = xTotalBlocks;
			xBaseByte = (byte)((ThisType == STFSType.Type0) ? 11u : 10u);
		}

		private void XSetStructure(STFSType xType)
		{
			switch (xType)
			{
			case STFSType.Type0:
				xSpaceBetween[0] = 171u;
				xSpaceBetween[1] = 29071u;
				xSpaceBetween[2] = 1042394u;
				Shift = 0;
				break;
			case STFSType.Type1:
				xSpaceBetween[0] = 172u;
				xSpaceBetween[1] = 29242u;
				xSpaceBetween[2] = 1036299u;
				Shift = 1;
				break;
			}
		}

		internal STFSDescriptor(byte[] xDescriptor, uint xTotalBlocks, uint xOldBlocks, byte xType)
		{
			xStruct = xDescriptor;
			XSetStructure((STFSType)(xType & 1));
			TopRecord = new BlockRecord((uint)(xType >> 1 << 30) | (xOldBlocks << 15));
			if (xTotalBlocks > SpaceBetween[2])
			{
				xStruct = null;
				return;
			}
			xBlockCount = xTotalBlocks;
			xBaseByte = (byte)((ThisType == STFSType.Type0) ? 11u : 10u);
			xOldBlocks = 0u;
		}

		internal STFSDescriptor(STFSPackage xPackage)
		{
			xPackage.xIO.Position = 832L;
			xPackage.xIO.IsBigEndian = true;
			int num = xPackage.xIO.ReadInt32();
			xBaseByte = (byte)(((num + 4095) & 0xF000) >> 12);
			xPackage.xIO.Position = 889L;
			if (xPackage.xIO.ReadByte() != 36)
			{
				throw STFSExcepts.Type;
			}
			if (xPackage.xIO.ReadByte() != 0)
			{
				throw STFSExcepts.Type;
			}
			byte b = (byte)(xPackage.xIO.ReadByte() & 3);
			xStruct = xPackage.xIO.ReadBytes(5);
			xPackage.xIO.Position = 917L;
			xBlockCount = xPackage.xIO.ReadUInt32();
			uint num2 = xPackage.xIO.ReadUInt32();
			if (xBaseByte == 11)
			{
				if (b != 1)
				{
					throw STFSExcepts.Type;
				}
				XSetStructure(STFSType.Type0);
			}
			else
			{
				if (xBaseByte != 10)
				{
					throw STFSExcepts.Type;
				}
				if (b != 0 && b != 2)
				{
					throw STFSExcepts.Type;
				}
				XSetStructure(STFSType.Type1);
			}
			if (xBlockCount > SpaceBetween[2])
			{
				throw STFSExcepts.MaxOver;
			}
			TopRecord = new BlockRecord((uint)(((b >> 1) & 1) << 30) | (num2 << 15));
			for (uint num3 = xBlockCount - 1; num3 >= 0; num3--)
			{
				xBlockCount = num3 + 1;
				if (GenerateDataOffset(num3) < xPackage.xIO.Length)
				{
					break;
				}
			}
		}

		internal uint GenerateDataBlock(uint xBlock)
		{
			if (xBlock >= 4913000)
			{
				return 16777215u;
			}
			try
			{
				uint num = (xBlock / BlockLevel[0] + 1 << (int)Shift) + xBlock;
				if (xBlock < BlockLevel[0])
				{
					return num;
				}
				num += xBlock / BlockLevel[1] + 1 << (int)Shift;
				if (xBlock < BlockLevel[1])
				{
					return num;
				}
				return num + (uint)(1 << (int)Shift);
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal uint GenerateHashBlock(uint xBlock, TreeLevel xTree)
		{
			if (xBlock >= 4913000)
			{
				return 16777215u;
			}
			try
			{
				switch (xTree)
				{
				case TreeLevel.L0:
				{
					uint num = xBlock / BlockLevel[0] * SpaceBetween[0];
					if (xBlock >= BlockLevel[0])
					{
						num += xBlock / BlockLevel[1] + 1 << (int)Shift;
						if (xBlock >= BlockLevel[1])
						{
							num += (uint)(1 << (int)Shift);
						}
					}
					return num;
				}
				case TreeLevel.L1:
					if (xBlock < BlockLevel[1])
					{
						return xSpaceBetween[0];
					}
					return (uint)(SpaceBetween[1] * (xBlock / BlockLevel[1]) + (1 << (int)Shift));
				case TreeLevel.L2:
					return SpaceBetween[1];
				default:
					return 16777215u;
				}
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal long GenerateHashOffset(uint xBlock, TreeLevel xTree)
		{
			if (xBlock >= 4913000)
			{
				return 16777215L;
			}
			try
			{
				uint xBlock2 = GenerateHashBlock(xBlock, xTree);
				long num = BlockToOffset(xBlock2);
				switch (xTree)
				{
				case TreeLevel.L0:
					num += 24 * (xBlock % BlockLevel[0]);
					break;
				case TreeLevel.L1:
					num += 24 * (xBlock / BlockLevel[0] % BlockLevel[0]);
					break;
				case TreeLevel.L2:
					num += 24 * (xBlock / BlockLevel[1] % BlockLevel[0]);
					break;
				}
				return num;
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal long GenerateDataOffset(uint xBlock)
		{
			try
			{
				if (xBlock >= 4913000)
				{
					return 16777215L;
				}
				return BlockToOffset(GenerateDataBlock(xBlock));
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal long BlockToOffset(uint xBlock)
		{
			try
			{
				long num = 0L;
				return num + (xBlock * 4096 + BaseBlock);
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal long GenerateBaseOffset(uint xBlock, TreeLevel xTree)
		{
			try
			{
				return BlockToOffset(GenerateHashBlock(xBlock, xTree));
			}
			catch
			{
				throw STFSExcepts.General;
			}
		}

		internal byte[] GetData()
		{
			byte item = 1;
			if (ThisType == STFSType.Type1)
			{
				item = (byte)(TopRecord.Index << 1);
			}
			List<byte> list = new List<byte>();
			list.AddRange(new byte[2] { 36, 0 });
			list.Add(item);
			list.AddRange(xStruct);
			list.AddRange(new byte[20]);
			list.AddRange(BitConv.GetBytes(xBlockCount, true));
			list.AddRange(BitConv.GetBytes(TopRecord.BlocksFree, true));
			return list.ToArray();
		}
	}
}
