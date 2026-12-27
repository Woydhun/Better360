using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using X360.IO;
using X360.Other;
using X360.Properties;
using X360.Security.Cryptography;

namespace X360.STFS
{
	[DebuggerStepThrough]
	public sealed class RSAParams
	{
		[CompilerGenerated]
		private byte[] xC;

		[CompilerGenerated]
		private RSAParameters xK = default(RSAParameters);

		[CompilerGenerated]
		private PackageMagic xM;

		[CompilerGenerated]
		private bool xV;

		public byte[] Certificate
		{
			get
			{
				return xC;
			}
		}

		public RSAParameters RSAKeys
		{
			get
			{
				return xK;
			}
		}

		public PackageMagic Type
		{
			get
			{
				return xM;
			}
		}

		public bool Valid
		{
			get
			{
				return xV;
			}
		}

		private void XLoadCON(DJsIO xKV)
		{
			int num = 0;
			if (xKV.Length == 16384)
			{
				num = 16;
			}
			else if (xKV.Length != 16368)
			{
				throw CryptoExcepts.KVSize;
			}
			xM = PackageMagic.CON;
			xKV.Position = 2488 + num;
			xC = xKV.ReadBytes(424);
			xK.D = Resources.XK0;
			xKV.Position = 652 + num;
			xK.Exponent = xKV.ReadBytes(4);
			xKV.Position = 664 + num;
			xK.Modulus = ScrambleMethods.StockScramble(xKV.ReadBytes(128), false);
			xK.P = ScrambleMethods.StockScramble(xKV.ReadBytes(64), false);
			xK.Q = ScrambleMethods.StockScramble(xKV.ReadBytes(64), false);
			xK.DP = ScrambleMethods.StockScramble(xKV.ReadBytes(64), false);
			xK.DQ = ScrambleMethods.StockScramble(xKV.ReadBytes(64), false);
			xK.InverseQ = ScrambleMethods.StockScramble(xKV.ReadBytes(64), false);
			byte[] xPiece = xC.BytePiece(40, 128);
			if (BitConverter.ToString(ScrambleMethods.StockScramble(xPiece, false)) != BitConverter.ToString(xK.Modulus))
			{
				throw CryptoExcepts.CertConflict;
			}
			try
			{
				RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider();
				rSACryptoServiceProvider.ImportParameters(xK);
			}
			catch (Exception ex)
			{
				throw ex;
			}
			xV = true;
		}

		public RSAParams(DJsIO xKV)
		{
			XLoadCON(xKV);
		}

		public RSAParams(string xKVLocation)
		{
			DJsIO dJsIO = new DJsIO(xKVLocation, DJFileMode.Open, true);
			if (!dJsIO.Accessed)
			{
				throw STFSExcepts.IOAccess;
			}
			XLoadCON(dJsIO);
			dJsIO.Close();
		}

		public RSAParams(StrongSigned xTypeIn)
		{
			DJsIO dJsIO = null;
			switch (xTypeIn)
			{
			case StrongSigned.LIVE:
				dJsIO = new DJsIO(Resources.XK4, true);
				break;
			case StrongSigned.PIRS:
				dJsIO = new DJsIO(Resources.XK5, true);
				break;
			default:
				throw STFSExcepts.NotStrong;
			}
			xK.Exponent = new byte[4] { 0, 0, 0, 3 };
			xK.D = Resources.XK3;
			dJsIO.Position = 0L;
			xK.Modulus = dJsIO.ReadBytes(256);
			xK.P = dJsIO.ReadBytes(128);
			xK.Q = dJsIO.ReadBytes(128);
			xK.DP = dJsIO.ReadBytes(128);
			xK.DQ = dJsIO.ReadBytes(128);
			xK.InverseQ = dJsIO.ReadBytes(128);
			dJsIO.Dispose();
			if (xTypeIn == StrongSigned.LIVE)
			{
				xM = PackageMagic.LIVE;
			}
			else
			{
				xM = PackageMagic.PIRS;
			}
			xV = true;
		}
	}
}
