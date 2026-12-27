using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public sealed class CRC32
	{
		[CompilerGenerated]
		private const uint bitsfilled = uint.MaxValue;

		[CompilerGenerated]
		private int[] crctable = new int[256];

		[CompilerGenerated]
		private uint crc;

		public uint CRC
		{
			get
			{
				return crc ^ 0xFFFFFFFFu;
			}
		}

		public CRC32()
			: this(3988292384u)
		{
		}

		public CRC32(uint Polynomial)
		{
			for (uint num = 0u; num < crctable.Length; num++)
			{
				crc = num;
				for (int i = 0; i < 8; i++)
				{
					if ((crc & 1) == 1)
					{
						crc = (crc >> 1) ^ Polynomial;
					}
					else
					{
						crc >>= 1;
					}
				}
				crctable[num] = (int)crc;
			}
			crc = uint.MaxValue;
		}

		public void AddToCRC(byte xAdd)
		{
			crc = (uint)((uint)((int)(crc >> 8) & -1) ^ crctable[(crc ^ xAdd) & 0xFF]);
		}

		public void AddToCRC(byte[] xAdd)
		{
			foreach (byte b in xAdd)
			{
				crc = (uint)((uint)((int)(crc >> 8) & -1) ^ crctable[(crc ^ b) & 0xFF]);
			}
		}
	}
}
