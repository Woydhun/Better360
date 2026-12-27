using System.Runtime.InteropServices;
using X360.Other;

namespace X360.STFS
{
	[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 7)]
	internal class BlockRecord
	{
		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
		private byte[] xFlags;

		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
		private byte[] xThisBlock = new byte[3];

		[MarshalAs(UnmanagedType.I8)]
		private byte xLevel;

		public uint ThisBlock
		{
			get
			{
				return (uint)((xThisBlock[0] << 16) | (xThisBlock[1] << 8) | xThisBlock[2]);
			}
			set
			{
				xThisBlock[0] = (byte)((value >> 16) & 0xFF);
				xThisBlock[1] = (byte)((value >> 8) & 0xFF);
				xThisBlock[2] = (byte)(value & 0xFF);
			}
		}

		public TreeLevel ThisLevel
		{
			get
			{
				return (TreeLevel)xLevel;
			}
			set
			{
				xLevel = (byte)value;
			}
		}

		public byte Indicator
		{
			get
			{
				return (byte)(xFlags[0] >> 6);
			}
			set
			{
				xFlags[0] = (byte)((value & 3) << 6);
			}
		}

		public uint Flags
		{
			get
			{
				return (uint)((xFlags[0] << 24) | (xFlags[1] << 16) | (xFlags[2] << 8) | xFlags[3]);
			}
			set
			{
				xFlags = BitConv.GetBytes(value, true);
			}
		}

		public HashStatus Status
		{
			get
			{
				return (HashStatus)(xFlags[0] >> 6);
			}
			set
			{
				xFlags[0] = (byte)((uint)value << 6);
			}
		}

		public uint NextBlock
		{
			get
			{
				return (uint)((xFlags[1] << 16) | (xFlags[2] << 8) | xFlags[3]);
			}
			set
			{
				Flags = (uint)(xFlags[0] << 24) | (value & 0xFFFFFF);
			}
		}

		public byte Index
		{
			get
			{
				return (byte)(Indicator & 1);
			}
		}

		public HashFlag AllocationFlag
		{
			get
			{
				return (HashFlag)Indicator;
			}
			set
			{
				Indicator = (byte)value;
			}
		}

		public int BlocksFree
		{
			get
			{
				return (int)((Flags >> 15) & 0x7FFF);
			}
			set
			{
				if (value < 0)
				{
					value = 0;
				}
				Flags = (uint)((Indicator << 30) | (value << 15));
			}
		}

		public BlockRecord()
		{
			byte[] array = new byte[4];
			xFlags = array;
		}

		public BlockRecord(uint xFlagIn)
		{
			Flags = xFlagIn;
		}

		public BlockRecord(HashStatus xStatus, uint xNext)
		{
			Flags = ((uint)xStatus << 30) | (xNext & 0xFFFFFF);
		}

		public void MarkOld()
		{
			Status = HashStatus.Old;
			NextBlock = 16777215u;
		}

		public bool Switch()
		{
			try
			{
				switch (AllocationFlag)
				{
				case HashFlag.Unallocated:
					Flags = (uint)(0x40000000 | (BlocksFree << 15));
					return true;
				case HashFlag.AllocatedFree:
					Flags = (uint)(int.MinValue | (BlocksFree << 15));
					return true;
				case HashFlag.AllocatedInUseOld:
					Flags = (uint)(-1073741824 | (BlocksFree << 15));
					return true;
				case HashFlag.AllocatedInUseCurrent:
					Flags = (uint)(int.MinValue | (BlocksFree << 15));
					return true;
				default:
					return false;
				}
			}
			catch
			{
				return false;
			}
		}
	}
}
