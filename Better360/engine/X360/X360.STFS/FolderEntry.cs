using System.Collections.Generic;
using X360.IO;
using X360.Other;

namespace X360.STFS
{
	public sealed class FolderEntry : ItemEntry
	{
		internal FolderEntry(ItemEntry xEntry)
			: base(xEntry)
		{
		}

		internal FolderEntry(string NameIn, int SizeIn, ushort xID, ushort xFolder, STFSPackage xPackageIn)
			: base(NameIn, SizeIn, true, xID, xFolder, xPackageIn)
		{
		}

		internal bool folderextract(bool xInclude, string xOut)
		{
			try
			{
				if (!VariousFunctions.xCheckDirectory(xOut))
				{
					return false;
				}
				foreach (FileEntry item in xPackage.xFileDirectory)
				{
					if (item.FolderPointer == xEntryID)
					{
						DJsIO dJsIO = new DJsIO(VariousFunctions.xGetUnusedFile(xOut + "/" + item.Name), DJFileMode.Create, true);
						if (dJsIO.Accessed)
						{
							item.xExtract(dJsIO);
							dJsIO.Dispose();
						}
					}
				}
				foreach (FolderEntry item2 in xPackage.xFolderDirectory)
				{
					if (item2.FolderPointer == EntryID)
					{
						item2.folderextract(xInclude, xOut + "/" + item2.Name);
					}
				}
				xPackage.AddToLog(Name + " Extracted");
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool Extract(string xOutLocale, bool xIncludeSubItems)
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			if (xOutLocale[xOutLocale.Length - 1] == '/' || xOutLocale[xOutLocale.Length - 1] == '\\')
			{
				xOutLocale = xOutLocale.Substring(0, xOutLocale.Length - 1);
			}
			xPackage.AddToLog("Checking Directory");
			if (!VariousFunctions.xCheckDirectory(xOutLocale))
			{
				xPackage.AddToLog("Directory error");
				return false;
			}
			xPackage.AddToLog("Extracting payload");
			folderextract(xIncludeSubItems, xOutLocale);
			return true;
		}

		public bool Extract(bool xIncludeSubItems, string xDescription)
		{
			if (!xPackage.ActiveCheck())
			{
				return false;
			}
			string userFolderLocale = VariousFunctions.GetUserFolderLocale("Select a save location");
			if (userFolderLocale != null)
			{
				return folderextract(xIncludeSubItems, userFolderLocale);
			}
			return false;
		}

		public FolderEntry[] GetSubFolders()
		{
			if (!xPackage.ActiveCheck())
			{
				return null;
			}
			FolderEntry[] result = xGetFolders();
			xPackage.xActive = false;
			return result;
		}

		internal FolderEntry[] xGetFolders()
		{
			List<FolderEntry> list = new List<FolderEntry>();
			foreach (FolderEntry item in xPackage.xFolderDirectory)
			{
				if (item.FolderPointer == EntryID)
				{
					list.Add(item);
				}
			}
			return list.ToArray();
		}

		public FileEntry[] GetSubFiles()
		{
			if (!xPackage.ActiveCheck())
			{
				return null;
			}
			FileEntry[] result = xGetFiles();
			xPackage.xActive = false;
			return result;
		}

		internal FileEntry[] xGetFiles()
		{
			List<FileEntry> list = new List<FileEntry>();
			foreach (FileEntry item in xPackage.xFileDirectory)
			{
				if (item.FolderPointer == EntryID)
				{
					list.Add(item);
				}
			}
			return list.ToArray();
		}
	}
}
