using System.Diagnostics;
using X360.Security.Cryptography.Kerberos;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class RC4Quick
	{
		public static byte[] RunAlgorithm(byte[] xKey, byte[] xData)
		{
			RC4 rC = new RC4(xKey);
			return rC.RunAlgorithm(xData);
		}

		public static bool RunKerberosDecrypt(byte[] xKey, byte[] xData, out byte[] xConfounder, int xConLen, out byte[] xPayload)
		{
			RC4 x = new RC4(xKey);
			return x.KerberosDecrypt(xData, out xConfounder, xConLen, out xPayload);
		}

		public static byte[] RunKerberosEncrypt(byte[] xKey, ref byte[] xConfounder, ref byte[] xPayload)
		{
			RC4 x = new RC4(xKey);
			return x.KerberosEncrypt(ref xConfounder, ref xPayload);
		}
	}
}
