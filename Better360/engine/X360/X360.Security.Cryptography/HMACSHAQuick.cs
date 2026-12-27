using System.Diagnostics;
using System.Security.Cryptography;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class HMACSHAQuick
	{
		public static byte[] ComputeHash(byte[] xKey, byte[] xData)
		{
			HMACSHA1 hMACSHA = new HMACSHA1(xKey);
			return hMACSHA.ComputeHash(xData);
		}
	}
}
