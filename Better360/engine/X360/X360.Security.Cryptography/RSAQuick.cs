using System;
using System.Diagnostics;
using System.Security.Cryptography;

namespace X360.Security.Cryptography
{
	[DebuggerStepThrough]
	public static class RSAQuick
	{
		public static byte[] SignatureGenerate(RSAParameters xParam, byte[] xHash)
		{
			RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider();
			RSAPKCS1SignatureFormatter rSAPKCS1SignatureFormatter = new RSAPKCS1SignatureFormatter();
			try
			{
				rSACryptoServiceProvider.ImportParameters(xParam);
			}
			catch (Exception ex)
			{
				throw ex;
			}
			rSAPKCS1SignatureFormatter.SetHashAlgorithm("SHA1");
			rSAPKCS1SignatureFormatter.SetKey(rSACryptoServiceProvider);
			try
			{
				return rSAPKCS1SignatureFormatter.CreateSignature(xHash);
			}
			catch
			{
				throw CryptoExcepts.CryptoSign;
			}
		}

		public static bool SignatureVerify(RSAParameters xParam, byte[] xHash, byte[] xSignature)
		{
			RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider();
			RSAPKCS1SignatureDeformatter rSAPKCS1SignatureDeformatter = new RSAPKCS1SignatureDeformatter();
			try
			{
				rSACryptoServiceProvider.ImportParameters(xParam);
			}
			catch (Exception ex)
			{
				throw ex;
			}
			rSAPKCS1SignatureDeformatter.SetHashAlgorithm("SHA1");
			rSAPKCS1SignatureDeformatter.SetKey(rSACryptoServiceProvider);
			try
			{
				return rSAPKCS1SignatureDeformatter.VerifySignature(xHash, xSignature);
			}
			catch
			{
				throw CryptoExcepts.CryptoVeri;
			}
		}

		public static RSAParameters CreateKeys()
		{
			CspParameters parameters = new CspParameters();
			RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider(parameters);
			return rSACryptoServiceProvider.ExportParameters(true);
		}
	}
}
