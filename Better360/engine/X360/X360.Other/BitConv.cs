using System.Diagnostics;

namespace X360.Other
{
	[DebuggerStepThrough]
	internal static class BitConv
	{
		public unsafe static short ToInt16(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(short*)ptr;
			}
		}

		public unsafe static ushort ToUInt16(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(ushort*)ptr;
			}
		}

		public unsafe static int ToInt32(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(int*)ptr;
			}
		}

		public unsafe static uint ToUInt32(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(uint*)ptr;
			}
		}

		public unsafe static long ToInt64(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(long*)ptr;
			}
		}

		public unsafe static ulong ToUInt64(byte[] value, bool BigEndian)
		{
			if (BigEndian)
			{
				value.EndianConvert();
			}
			fixed (byte* ptr = &value[0])
			{
				return *(ulong*)ptr;
			}
		}

		public unsafe static float ToSingle(byte[] value, bool BigEndian)
		{
			int num = ToInt32(value, BigEndian);
			return *(float*)(&num);
		}

		public unsafe static double ToDouble(byte[] value, bool BigEndian)
		{
			long num = ToInt64(value, BigEndian);
			return *(double*)num;
		}

		public unsafe static byte[] GetBytes(short value, bool BigEndian)
		{
			byte[] array = new byte[2];
			fixed (byte* ptr = array)
			{
				*(short*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(ushort value, bool BigEndian)
		{
			byte[] array = new byte[2];
			fixed (byte* ptr = array)
			{
				*(ushort*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(int value, bool BigEndian)
		{
			byte[] array = new byte[4];
			fixed (byte* ptr = array)
			{
				*(int*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(uint value, bool BigEndian)
		{
			byte[] array = new byte[4];
			fixed (byte* ptr = array)
			{
				*(uint*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(long value, bool BigEndian)
		{
			byte[] array = new byte[8];
			fixed (byte* ptr = array)
			{
				*(long*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(ulong value, bool BigEndian)
		{
			byte[] array = new byte[8];
			fixed (byte* ptr = array)
			{
				*(ulong*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(float value, bool BigEndian)
		{
			byte[] array = new byte[4];
			fixed (byte* ptr = array)
			{
				*(float*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}

		public unsafe static byte[] GetBytes(double value, bool BigEndian)
		{
			byte[] array = new byte[8];
			fixed (byte* ptr = array)
			{
				*(double*)ptr = value;
			}
			if (BigEndian)
			{
				array.EndianConvert();
			}
			return array;
		}
	}
}
