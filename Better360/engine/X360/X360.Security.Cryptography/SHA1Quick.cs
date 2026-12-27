using System.Diagnostics;
using System.Security.Cryptography;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class SHA1Quick
	{
		public static byte[] ComputeHash(byte[] xData)
		{
			return new SHA1CryptoServiceProvider().ComputeHash(xData);
		}
	}
}
