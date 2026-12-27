using X360.IO;
using X360.Other;

namespace X360.GDFX
{
	public class GDFFolder : GDFEntry
	{
		internal GDFFolder(GDFEntry xIn)
			: base(xIn)
		{
		}

		internal GDFFolder(int size, uint xBlock, GDFImage Ref)
		{
			xSize = size;
			xStartBlock = xBlock;
			xref = Ref;
		}

		public GDFContents Read()
		{
			if (!xref.ActiveCheck())
			{
				return new GDFContents();
			}
			GDFContents result = xRead();
			xref.xActive = false;
			return result;
		}

		internal GDFContents xRead()
		{
			return xref.ReadFolder(xStartBlock, xSize);
		}

		public bool Extract(string OutLocation, bool SubItems)
		{
			if (!xref.ActiveCheck())
			{
				return false;
			}
			return xExtract(OutLocation, SubItems) & !(xref.xActive = false);
		}

		internal bool xExtract(string OutLocation, bool SubItems)
		{
			if (OutLocation == null || OutLocation == "")
			{
				return false;
			}
			OutLocation = OutLocation.xExtractLegitPath();
			if (!VariousFunctions.xCheckDirectory(OutLocation))
			{
				return false;
			}
			GDFContents gDFContents = xRead();
			GDFFile[] files = gDFContents.Files;
			foreach (GDFFile gDFFile in files)
			{
				DJsIO dJsIO = new DJsIO(true);
				try
				{
					if (gDFFile.xExtract(dJsIO))
					{
						dJsIO.Close();
						VariousFunctions.MoveFile(dJsIO.FileNameLong, OutLocation + "/" + gDFFile.Name);
					}
				}
				catch
				{
					dJsIO.Close();
				}
				VariousFunctions.DeleteFile(dJsIO.FileNameLong);
			}
			foreach (GDFFolder item in gDFContents.xFolders)
			{
				try
				{
					item.xExtract(OutLocation + "/" + item.Name, SubItems);
				}
				catch
				{
				}
			}
			return true;
		}
	}
}
