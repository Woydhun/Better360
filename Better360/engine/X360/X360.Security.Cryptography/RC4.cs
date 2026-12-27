using System.Diagnostics;
using System.Text;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public sealed class RC4
	{
		private byte[] xKeyRC4_Bb;

		private byte[] xKeyRC4_Ba;

		public string KeyASCII
		{
			get
			{
				return Encoding.ASCII.GetString(xKeyRC4_Bb);
			}
			set
			{
				KeyBinary = Encoding.ASCII.GetBytes(value);
			}
		}

		public byte[] KeyBinary
		{
			get
			{
				return xKeyRC4_Bb;
			}
			set
			{
				if (xKeyRC4_Bb != value)
				{
					xKeyRC4_Bb = value;
					xKeyRC4_Ba = new byte[256];
					int num = 0;
					for (short num2 = 0; num2 < 256; num2++)
					{
						xKeyRC4_Ba[num2] = (byte)num2;
					}
					for (short num3 = 0; num3 < 256; num3++)
					{
						num = (num + xKeyRC4_Ba[num3] + value[num3 % value.Length]) % 256;
						swap(ref xKeyRC4_Ba, num3, num);
					}
				}
			}
		}

		public RC4(byte[] xKey)
		{
			KeyBinary = xKey;
		}

		public RC4(string xKey)
		{
			KeyASCII = xKey;
		}

		private void swap(ref byte[] xIn, int i, int j)
		{
			byte b = xIn[i];
			xIn[i] = xIn[j];
			xIn[j] = b;
		}

		public byte[] RunAlgorithm(byte[] xData)
		{
			int num = 0;
			int num2 = 0;
			byte[] array = new byte[xData.Length];
			byte[] xIn = new byte[256];
			xKeyRC4_Ba.CopyTo(xIn, 0);
			for (int i = 0; i < xData.Length; i++)
			{
				num = (num + 1) % 256;
				num2 = (num2 + xIn[num]) % 256;
				swap(ref xIn, num, num2);
				array[i] = (byte)(xData[i] ^ xIn[(xIn[num] + xIn[num2]) % 256]);
			}
			return array;
		}
	}
}
