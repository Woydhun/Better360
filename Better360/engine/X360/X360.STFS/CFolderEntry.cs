using System.Collections.Generic;

namespace X360.STFS
{
	public sealed class CFolderEntry : CItemEntry
	{
		internal CFolderEntry(string path, CreateSTFS xCreate)
			: base(path, ref xCreate)
		{
		}

		internal CFolderEntry(string path, ref CreateSTFS xCreate)
			: base(path, ref xCreate)
		{
		}

		public CFileEntry[] GetFiles()
		{
			List<CFileEntry> list = new List<CFileEntry>();
			foreach (CFileEntry item in create.xFileDirectory)
			{
				if (item.getparentpath() == xthispath.ToLower())
				{
					list.Add(item);
				}
			}
			return list.ToArray();
		}
	}
}
