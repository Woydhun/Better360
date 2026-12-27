using System.Collections.Generic;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.GDFX
{
	internal class CreateGDF
	{
		[CompilerGenerated]
		internal List<CGDFFile> xFiles = new List<CGDFFile>();

		[CompilerGenerated]
		internal List<CGDFEntry> xFolders = new List<CGDFEntry>();

		private bool parentavailable(string path)
		{
			int num = path.LastIndexOf('/');
			if (num == -1)
			{
				return true;
			}
			string text = path.Substring(0, num);
			foreach (CGDFEntry item in xFolders)
			{
				if (item.parent.ToLower() == text.ToLower())
				{
					return true;
				}
			}
			return false;
		}

		public bool AddFile(string GDFFilePath, string FileLocation)
		{
			GDFFilePath = GDFFilePath.xExtractLegitPath();
			if (!parentavailable(GDFFilePath))
			{
				return false;
			}
			xFiles.Add(new CGDFFile(GDFFilePath, FileLocation));
			return true;
		}

		public bool AddFolder(string GDFFolderPath)
		{
			GDFFolderPath = GDFFolderPath.xExtractLegitPath();
			if (!parentavailable(GDFFolderPath))
			{
				return false;
			}
			xFolders.Add(new CGDFEntry(GDFFolderPath));
			return true;
		}

		public bool DeleteFile(string GDFPath)
		{
			GDFPath = GDFPath.xExtractLegitPath();
			for (int i = 0; i < xFiles.Count; i++)
			{
				if (xFiles[i].gdfpath.ToLower() == GDFPath.ToLower())
				{
					xFiles.RemoveAt(i);
					return true;
				}
			}
			return false;
		}

		public bool DeleteFolder(string GDFFolder)
		{
			GDFFolder = GDFFolder.xExtractLegitPath();
			for (int i = 0; i < xFolders.Count; i++)
			{
				if (xFolders[i].parent.ToLower() == GDFFolder.ToLower())
				{
					DeleteFolder(xFolders[i].gdfpath);
				}
			}
			for (int j = 0; j < xFiles.Count; j++)
			{
				if (xFiles[j].parent.ToLower() == GDFFolder.ToLower())
				{
					xFiles.RemoveAt(j--);
				}
			}
			return true;
		}
	}
}
