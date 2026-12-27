using System;
using X360.IO;
using X360.Other;

namespace X360.GDFX
{
	public class GDFFile : GDFEntry
	{
		internal GDFFile(GDFEntry xIn)
			: base(xIn)
		{
		}

		internal bool xExtract(DJsIO xIO)
		{
			if (xSize == 0)
			{
				return true;
			}
			try
			{
				xIO.Position = 0L;
				xref.xIO.Position = xref.GenerateDataOffset(xStartBlock);
				int num = (xSize - 1) / 2048 + 1;
				for (int i = 0; i < num - 1; i++)
				{
					xIO.Write(xref.xIO.ReadBytes(2048));
				}
				xIO.Write(xref.xIO.ReadBytes((xSize - 1) % 2048 + 1));
				xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Extract(string OutLocale)
		{
			if (!xref.ActiveCheck())
			{
				return false;
			}
			DJsIO dJsIO = new DJsIO(true);
			if (!xExtract(dJsIO))
			{
				dJsIO.Close();
				VariousFunctions.DeleteFile(dJsIO.FileNameLong);
				return xref.xActive = false;
			}
			dJsIO.Close();
			bool flag = VariousFunctions.MoveFile(dJsIO.FileNameLong, OutLocale);
			VariousFunctions.DeleteFile(dJsIO.FileNameLong);
			return flag & !(xref.xActive = false);
		}

		public bool Inject(DJsIO xIO)
		{
			if (!xref.ActiveCheck())
			{
				return false;
			}
			return xInject(xIO) & !(xref.xActive = false);
		}

		public bool Inject(string FileLocale)
		{
			if (!xref.ActiveCheck())
			{
				return false;
			}
			DJsIO dJsIO = null;
			bool flag = false;
			try
			{
				dJsIO = new DJsIO(FileLocale, DJFileMode.Open, true);
				if (!dJsIO.Accessed)
				{
					throw new Exception();
				}
				flag = xInject(dJsIO);
			}
			catch
			{
				flag = false;
			}
			if (dJsIO != null)
			{
				dJsIO.Dispose();
			}
			return flag & !(xref.xActive = false);
		}

		internal bool xInject(DJsIO xIO)
		{
			try
			{
				if (xIO.Length == 0)
				{
					return true;
				}
				xIO.Position = 0L;
				xref.xIO.Position = xref.GenerateDataOffset(xStartBlock);
				int num = (int)((xIO.Length - 1) / 2048 + 1);
				for (int i = 0; i < num; i++)
				{
					if (i < num - 1)
					{
						xref.xIO.Write(xIO.ReadBytes(2048));
					}
					else
					{
						xref.xIO.Write(xIO.ReadBytes((int)((xIO.Length - 1) % 2048 + 1)));
					}
				}
				xref.xIO.Position = entryoffset + 4;
				xref.xIO.Write((int)xIO.Length, false);
				xref.xIO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
