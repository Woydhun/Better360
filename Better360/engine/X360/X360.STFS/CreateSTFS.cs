using System.Collections.Generic;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.STFS
{
	public sealed class CreateSTFS
	{
		[CompilerGenerated]
		private uint[] xBckStp = new uint[3] { 170u, 28900u, 0u };

		[CompilerGenerated]
		internal List<CFileEntry> xFileDirectory = new List<CFileEntry>();

		[CompilerGenerated]
		internal List<CFolderEntry> xFolderDirectory = new List<CFolderEntry>();

		[CompilerGenerated]
		private STFSType xStruct;

		[CompilerGenerated]
		public HeaderData HeaderData = new HeaderData();

		[CompilerGenerated]
		private ThemeParams xtheme = new ThemeParams();

		[CompilerGenerated]
		private CFolderEntry root;

		public CFolderEntry RootPath
		{
			get
			{
				return root;
			}
		}

		public STFSType STFSType
		{
			get
			{
				return xStruct;
			}
			set
			{
				if (value == STFSType.Type0 || value == STFSType.Type1)
				{
					xStruct = value;
				}
				else
				{
					xStruct = STFSType.Type0;
				}
			}
		}

		internal uint[] BlockStep
		{
			get
			{
				xBckStp[2] = ((xStruct == STFSType.Type0) ? 1042394u : 1036299u);
				return xBckStp;
			}
		}

		public ThemeParams ThemeSettings
		{
			get
			{
				return xtheme;
			}
		}

		internal byte GetDirectoryCount
		{
			get
			{
				return (byte)((xFileDirectory.Count + xFolderDirectory.Count - 1) / 64 + 1);
			}
		}

		private short UppedDirectCount
		{
			get
			{
				return (byte)((xFileDirectory.Count + xFolderDirectory.Count - 1) / 64 + 1);
			}
		}

		internal uint TotalBlocks
		{
			get
			{
				uint num = GetDirectoryCount;
				foreach (CFileEntry item in xFileDirectory)
				{
					num += item.BlockCount();
				}
				return num;
			}
		}

		private uint UppedTotalBlocks(uint xFileAdd)
		{
			return (uint)(UppedDirectCount + xFileAdd);
		}

		public CreateSTFS()
		{
			root = new CFolderEntry("", this);
		}

		public bool AddFile(string FileLocation, string FilePath)
		{
			if (UppedDirectCount >= 1023 || UppedTotalBlocks(CreateTools.BlockCount(FileLocation)) > BlockStep[2] || FilePath == null || FilePath == "")
			{
				return false;
			}
			FilePath = FilePath.xExtractLegitPath();
			if (containsfile(FilePath))
			{
				return false;
			}
			xFileDirectory.Add(new CFileEntry(FileLocation, FilePath, this));
			return true;
		}

		public bool AddFolder(string FolderPath)
		{
			if (FolderPath == null)
			{
				return false;
			}
			FolderPath = FolderPath.xExtractLegitPath();
			if (FolderPath == "")
			{
				return false;
			}
			int num = FolderPath.LastIndexOf('/');
			string text = "";
			if (num == -1)
			{
				text = FolderPath;
			}
			else
			{
				text = FolderPath.Substring(num + 1, FolderPath.Length - 1 - num);
				string path = FolderPath.Substring(0, num);
				if (!containspath(path))
				{
					return false;
				}
			}
			if (containspath(FolderPath))
			{
				return false;
			}
			text.IsValidXboxName();
			xFolderDirectory.Add(new CFolderEntry(FolderPath, this));
			return true;
		}

		private bool containspath(string path)
		{
			foreach (CFolderEntry item in xFolderDirectory)
			{
				if (item.xthispath.ToLower() == path.ToLower())
				{
					return true;
				}
			}
			return false;
		}

		private bool containsfile(string path)
		{
			foreach (CFolderEntry item in xFolderDirectory)
			{
				if (item.xthispath.ToLower() == path.ToLower())
				{
					return true;
				}
			}
			return false;
		}

		public bool DeleteFolder(string FolderPath)
		{
			FolderPath = FolderPath.xExtractLegitPath();
			if (!containspath(FolderPath))
			{
				return false;
			}
			for (int i = 0; i < xFolderDirectory.Count; i++)
			{
				if (xFolderDirectory[i].getparentpath() == FolderPath.ToLower())
				{
					DeleteFolder(xFolderDirectory[i].xthispath);
				}
			}
			for (int j = 0; j < xFileDirectory.Count; j++)
			{
				if (xFileDirectory[j].getparentpath() == FolderPath.ToLower())
				{
					xFileDirectory.RemoveAt(j--);
				}
			}
			return true;
		}

		public bool DeleteFile(string FilePath)
		{
			FilePath = FilePath.xExtractLegitPath();
			for (int i = 0; i < xFileDirectory.Count; i++)
			{
				if (xFileDirectory[i].xthispath == FilePath.ToLower())
				{
					xFileDirectory.RemoveAt(i--);
				}
			}
			return true;
		}

		public CFileEntry GetFile(string FilePath)
		{
			FilePath = FilePath.xExtractLegitPath();
			foreach (CFileEntry item in xFileDirectory)
			{
				if (item.Path.ToLower() == FilePath.ToLower())
				{
					return item;
				}
			}
			return null;
		}

		public CFolderEntry GetFolder(string FolderPath)
		{
			FolderPath = FolderPath.xExtractLegitPath();
			if (FolderPath == "")
			{
				return root;
			}
			foreach (CFolderEntry item in xFolderDirectory)
			{
				if (item.Path.ToLower() == FolderPath.ToLower())
				{
					return item;
				}
			}
			return null;
		}
	}
}
