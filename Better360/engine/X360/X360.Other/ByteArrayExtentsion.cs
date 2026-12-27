using System;
using System.Diagnostics;

namespace X360.Other
{
	[DebuggerStepThrough]
	internal static class ByteArrayExtentsion
	{
		public static string HexString(this byte[] x)
		{
			return BitConverter.ToString(x).Replace("-", "");
		}
	}
}
