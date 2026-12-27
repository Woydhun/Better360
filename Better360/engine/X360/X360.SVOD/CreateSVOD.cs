using System;
using System.Runtime.CompilerServices;
using X360.GDFX;
using X360.IO;
using X360.Other;
using X360.Security.Cryptography;
using X360.STFS;

namespace X360.SVOD
{
	public class CreateSVOD
	{
		[CompilerGenerated]
		private HeaderData xHeader;

		[CompilerGenerated]
		private GDFImage BaseImage;

		[CompilerGenerated]
		private bool xActive = true;

		[CompilerGenerated]
		private uint Deviation;

		[CompilerGenerated]
		public string OutLocation { get; set; }

		public HeaderData PackageHeader
		{
			get
			{
				return xHeader;
			}
		}

		public CreateSVOD(GDFImage Image, string OutFolder, HeaderData HeaderInfo)
		{
			if (Image.Valid)
			{
				BaseImage = Image;
				OutLocation = OutFolder;
				xHeader = HeaderInfo;
				if (Image.Deviation == 0 && Image.baseoffset != 0)
				{
					Deviation = (uint)(Image.baseoffset / 4096 + 1);
				}
				else
				{
					Deviation = Image.Deviation;
				}
				xActive = false;
			}
		}

		public bool Create(RSAParams xParams, PackageType ContentType)
		{
			if (BaseImage == null)
			{
				throw new Exception("No image");
			}
			if (!xParams.Valid)
			{
				throw CryptoExcepts.ParamError;
			}
			if (ContentType != PackageType.HDDInstalledGame && ContentType != PackageType.OriginalXboxGame && ContentType != PackageType.GamesOnDemand && ContentType != PackageType.SocialTitle)
			{
				return false;
			}
			if (xActive)
			{
				return false;
			}
			xActive = true;
			DJsIO dJsIO = null;
			DJsIO x = null;
			try
			{
				string text = OutLocation.Replace('\\', '/');
				if (text[text.Length - 1] == '/')
				{
					text = text.Substring(0, text.Length - 1);
				}
				string text2 = text;
				object obj = '/';
				uint num = (uint)ContentType;
				text = string.Concat(text2, obj, num.ToString("X8"));
				string text3 = text + "/" + xHeader.TitleID.ToString("X8") + ".data";
				if (!VariousFunctions.xCheckDirectory(OutLocation))
				{
					throw IOExcepts.CreateError;
				}
				if (!VariousFunctions.xCheckDirectory(text3))
				{
					throw IOExcepts.CreateError;
				}
				uint num2 = 0u;
				uint num3 = 0u;
				long num4 = 0L;
				BaseImage.xIO.Position = BaseImage.baseoffset;
				while (BaseImage.xIO.Position < BaseImage.xIO.Length)
				{
					if (num2 % Constants.SVODBL[1] == 0)
					{
						if (dJsIO != null)
						{
							for (int i = 0; i < 203; i++)
							{
								dJsIO.Position = SVODFuncs.GenerateHashOffset((uint)(i * Constants.SVODBL[0]), 0);
								byte[] xIn = SHA1Quick.ComputeHash(dJsIO.ReadBytes(4096));
								dJsIO.Position = SVODFuncs.GenerateHashOffset((uint)(i * Constants.SVODBL[0]), 1);
								dJsIO.Write(xIn);
							}
							dJsIO.Flush();
							num4 += dJsIO.Length;
							dJsIO.Close();
						}
						dJsIO = new DJsIO(text3 + SVODFuncs.formatstring(num3), DJFileMode.Create, true);
						num3++;
					}
					dJsIO.Position = SVODFuncs.GenerateDataOffset(num2);
					byte[] array = BaseImage.xIO.ReadBytes(4096);
					dJsIO.Write(array);
					dJsIO.Position = SVODFuncs.GenerateHashOffset(num2, 0);
					dJsIO.Write(SHA1Quick.ComputeHash(array));
					num2++;
				}
				if (num2 == 0)
				{
					dJsIO.Close();
					return xActive = false;
				}
				dJsIO.Flush();
				num4 += dJsIO.Length;
				int num5 = (int)((num2 % Constants.SVODBL[1] - 1) / Constants.SVODBL[0] + 1);
				for (int j = 0; j < num5; j++)
				{
					dJsIO.Position = SVODFuncs.GenerateHashOffset((uint)(j * Constants.SVODBL[0]), 0);
					byte[] xIn2 = SHA1Quick.ComputeHash(dJsIO.ReadBytes(4096));
					dJsIO.Position = SVODFuncs.GenerateHashOffset((uint)(j * Constants.SVODBL[0]), 1);
					dJsIO.Write(xIn2);
				}
				dJsIO.Flush();
				dJsIO.Close();
				byte[] array2 = null;
				for (int num6 = (int)(num3 - 1); num6 >= 0; num6--)
				{
					dJsIO = new DJsIO(text3 + SVODFuncs.formatstring((uint)num6), DJFileMode.Open, true);
					if (array2 != null)
					{
						dJsIO.Position = 4080L;
						dJsIO.Write(array2);
						dJsIO.Flush();
					}
					dJsIO.Position = 0L;
					array2 = SHA1Quick.ComputeHash(dJsIO.ReadBytes(4096));
				}
				xHeader.DataFileSize = num4;
				xHeader.DataFileCount = num3;
				xHeader.xThisType = ContentType;
				x = new DJsIO(text + "/" + xHeader.TitleID.ToString("X8"), DJFileMode.Create, true);
				xHeader.Write(ref x);
				x.SetLength(45056L);
				x.Position = 832L;
				x.Write(44302u);
				x.Position = 889L;
				x.Write(new byte[4] { 36, 5, 5, 17 });
				x.Write(array2);
				x.Write((byte)((Deviation != 0) ? 64u : 0u));
				x.WriteUInt24(num2);
				x.Write(Deviation, false);
				x.Position = 836L;
				byte[] xIn3 = SHA1Quick.ComputeHash(x.ReadBytes((int)(x.Length - 836)));
				x.Position = 812L;
				x.Write(xIn3);
				x.Flush();
				x.Position = 556L;
				xIn3 = SHA1Quick.ComputeHash(x.ReadBytes(280));
				x.Position = 4L;
				if (xParams.Type == PackageMagic.CON)
				{
					x.Write(xParams.Certificate);
					x.Write(ScrambleMethods.StockScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xIn3), true));
				}
				else
				{
					x.Write(ScrambleMethods.DevScramble(RSAQuick.SignatureGenerate(xParams.RSAKeys, xIn3)));
					x.Write(new byte[296]);
				}
				x.IsBigEndian = true;
				x.Position = 0L;
				x.Write((uint)xParams.Type);
				xHeader.xMagic = xParams.Type;
				x.Flush();
				x.Close();
				return !(xActive = false);
			}
			catch
			{
				if (dJsIO != null)
				{
					dJsIO.Close();
				}
				if (x != null)
				{
					x.Close();
				}
				return xActive = false;
			}
		}
	}
}
