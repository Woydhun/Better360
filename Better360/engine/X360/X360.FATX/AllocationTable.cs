using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using X360.IO;
using X360.Other;

namespace X360.FATX
{
	internal class AllocationTable
	{
		[CompilerGenerated]
		public DJsIO xAllocTable;

		[CompilerGenerated]
		public uint BlockCount;

		[CompilerGenerated]
		private FATXType PartitionType;

		public AllocationTable(DJsIO xIOIn, uint xCount, FATXType xType)
		{
			xAllocTable = xIOIn;
			BlockCount = xCount;
			PartitionType = xType;
		}

		internal bool DC(ref uint[] xChain)
		{
			if (PartitionType == FATXType.None)
			{
				return false;
			}
			try
			{
				for (int i = 0; i < xChain.Length; i++)
				{
					if (xChain[i] < BlockCount && xChain[i] != 0)
					{
						// The original wrote its zeros wherever the table was read last and so damaged other files.
						xAllocTable.Position = (long)xChain[i] * (int)PartitionType;
						xAllocTable.Write(new byte[(int)PartitionType]);
					}
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		private uint GetNextBlock(uint xBlock)
		{
			if (PartitionType == FATXType.None)
			{
				return uint.MaxValue;
			}
			xAllocTable.Position = (uint)((int)xBlock * (int)PartitionType);
			List<byte> list = xAllocTable.ReadBytes((int)PartitionType).ToList();
			for (int i = (int)PartitionType; i < 4; i++)
			{
				list.Insert(0, 0);
			}
			return BitConv.ToUInt32(list.ToArray(), true);
		}

		internal uint[] GetBlocks(uint xBlock)
		{
			List<uint> list = new List<uint>();
			while (xBlock < BlockCount && xBlock != 0)
			{
				switch (PartitionType)
				{
				case FATXType.FATX16:
					if (xBlock == 65535)
					{
						return list.ToArray();
					}
					break;
				case FATXType.FATX32:
					if (xBlock == uint.MaxValue)
					{
						return list.ToArray();
					}
					break;
				default:
					return list.ToArray();
				}
				if (list.Contains(xBlock))
				{
					break;
				}
				list.Add(xBlock);
				xBlock = GetNextBlock(xBlock);
			}
			return list.ToArray();
		}

		internal bool WriteChain(ref uint[] xChain)
		{
			if (PartitionType == FATXType.None)
			{
				return false;
			}
			try
			{
				for (int i = 0; i < xChain.Length; i++)
				{
					xAllocTable.Position = (uint)((int)xChain[i] * (int)PartitionType);
					uint num = ((i < xChain.Length - 1) ? xChain[i + 1] : uint.MaxValue);
					switch (PartitionType)
					{
					case FATXType.FATX16:
						xAllocTable.Write((ushort)num);
						break;
					case FATXType.FATX32:
						xAllocTable.Write(num);
						break;
					}
				}
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal uint[] GetNewBlockChain(uint xCount, uint xBlockStart)
		{
			List<uint> list = new List<uint>();
			for (uint num = xBlockStart; num < BlockCount; num++)
			{
				if (list.Count == xCount)
				{
					return list.ToArray();
				}
				xAllocTable.Position = (uint)((int)PartitionType * (int)num);
				uint num2 = uint.MaxValue;
				switch (PartitionType)
				{
				case FATXType.FATX16:
					num2 = xAllocTable.ReadUInt16();
					break;
				case FATXType.FATX32:
					num2 = xAllocTable.ReadUInt32();
					break;
				}
				if (num2 == 0)
				{
					list.Add(num);
				}
			}
			return new uint[0];
		}
	}
}
