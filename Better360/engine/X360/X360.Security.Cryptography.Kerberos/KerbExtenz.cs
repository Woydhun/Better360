using System;
using System.Collections.Generic;
using System.Diagnostics;
using X360.IO;

namespace X360.Security.Cryptography.Kerberos
{
	[DebuggerStepThrough]
	public static class KerbExtenz
	{
		public static bool KerberosDecrypt(this RC4 x, byte[] xData, out byte[] xConfounder, int xConLen, out byte[] xPayload)
		{
			xPayload = new byte[0];
			xConfounder = new byte[0];
			try
			{
				DJsIO dJsIO = new DJsIO(x.RunAlgorithm(xData), true);
				dJsIO.Position = 0L;
				xConfounder = dJsIO.ReadBytes(xConLen);
				xPayload = dJsIO.ReadBytes(xData.Length - xConLen);
				dJsIO.Dispose();
			}
			catch
			{
				return false;
			}
			return true;
		}

		public static byte[] KerberosEncrypt(this RC4 x, ref byte[] xConfounder, ref byte[] xPayload)
		{
			List<byte> list = new List<byte>();
			list.AddRange(xConfounder);
			list.AddRange(xPayload);
			return x.RunAlgorithm(list.ToArray());
		}

		public static byte[] NewConfounder(this RC4 x, long ConLen)
		{
			byte[] array = new byte[ConLen];
			Random random = new Random();
			for (int i = 0; i < 8; i++)
			{
				array[i] = (byte)random.Next(0, 255);
			}
			return array;
		}
	}
}
