using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace X360.Other
{
	[DebuggerStepThrough]
	public static class Imaging
	{
		public static Image BytesToImage(this byte[] xBytes)
		{
			MemoryStream memoryStream = new MemoryStream(xBytes);
			Image image = null;
			try
			{
				image = Image.FromStream(memoryStream);
			}
			catch (Exception ex)
			{
				throw ex;
			}
			memoryStream.Dispose();
			return image;
		}

		public static byte[] ImageToBytes(this Image xImage, ImageFormat xFormat)
		{
			MemoryStream memoryStream = new MemoryStream();
			xImage.Save(memoryStream, xFormat);
			byte[] result = memoryStream.ToArray();
			memoryStream.Dispose();
			return result;
		}
	}
}
