using System;
using System.Diagnostics;
using X360.IO;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class ScrambleMethods
	{
		public static byte[] StockScramble(byte[] xPiece, bool xReverse)
		{
			if (xPiece.Length % 8 != 0)
			{
				throw new Exception("Input not divisible by 8");
			}
			DJsIO dJsIO = new DJsIO(xPiece, true);
			for (int i = 0; i < xPiece.Length / 2; i += 8)
			{
				dJsIO.Position = i;
				byte[] xIn = dJsIO.ReadBytes(8);
				dJsIO.Position = xPiece.Length - i - 8;
				byte[] xIn2 = dJsIO.ReadBytes(8);
				dJsIO.Position = i;
				dJsIO.Write(xIn2);
				dJsIO.Position = xPiece.Length - i - 8;
				dJsIO.Write(xIn);
				dJsIO.Flush();
			}
			if (xReverse)
			{
				for (int j = 0; j < xPiece.Length; j += 8)
				{
					Array.Reverse(xPiece, j, 8);
				}
			}
			return xPiece;
		}

		public static byte[] DevScramble(byte[] xPiece)
		{
			Array.Reverse(xPiece);
			return xPiece;
		}

		public static byte[] DJScramble(byte[] xPiece)
		{
			if (xPiece.Length % 8 != 0)
			{
				throw new Exception("Input not divisible by 8");
			}
			int num = 5;
			int num2 = 5;
			DJsIO dJsIO = new DJsIO(xPiece, true);
			dJsIO.Position = 0L;
			byte[] xIn = dJsIO.ReadBytes(xPiece.Length / 2);
			byte[] xIn2 = dJsIO.ReadBytes(xPiece.Length / 2);
			dJsIO.Position = 0L;
			dJsIO.Write(xIn2);
			dJsIO.Write(xIn);
			dJsIO.Flush();
			dJsIO.Close();
			for (int i = 0; i < xPiece.Length; i += num2)
			{
				Array.Reverse(xPiece, i, num);
				num2 = num;
				num = ((num != 5) ? 5 : 3);
			}
			return xPiece;
		}
	}
}
