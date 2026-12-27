using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class CryptoExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xCryptoSign = new Exception("Error when taking the signature");

		[CompilerGenerated]
		private static readonly Exception xCryptoVeri = new Exception("Unknown error when trying to verify signature");

		[CompilerGenerated]
		private static readonly Exception xRC4KeyError = new Exception("Unknown error when trying to set key");

		[CompilerGenerated]
		private static readonly Exception xRC4AlgoError = new Exception("Unknown error when trying to run algorithm");

		[CompilerGenerated]
		private static readonly Exception xKVError = new Exception("Error Parsing Keyvault");

		[CompilerGenerated]
		private static readonly Exception xKVSize = new Exception("Keyvault not the correct size");

		[CompilerGenerated]
		private static readonly Exception xCertConflict = new Exception("Certificate not the same as the keys");

		[CompilerGenerated]
		private static readonly Exception xParamError = new Exception("Params invalid");

		public static Exception CryptoSign
		{
			get
			{
				return xCryptoSign;
			}
		}

		public static Exception CryptoVeri
		{
			get
			{
				return xCryptoVeri;
			}
		}

		public static Exception RC4KeyError
		{
			get
			{
				return xRC4KeyError;
			}
		}

		public static Exception RC4AlgoError
		{
			get
			{
				return xRC4AlgoError;
			}
		}

		public static Exception KVError
		{
			get
			{
				return xKVError;
			}
		}

		public static Exception KVSize
		{
			get
			{
				return xKVSize;
			}
		}

		public static Exception CertConflict
		{
			get
			{
				return xCertConflict;
			}
		}

		public static Exception ParamError
		{
			get
			{
				return xParamError;
			}
		}
	}
}
