using System.IO;
using System.Runtime.CompilerServices;

namespace X360.STFS
{
	public sealed class CFileEntry : CItemEntry
	{
		[CompilerGenerated]
		private string filelocale = "";

		public string FileLocale
		{
			get
			{
				return filelocale;
			}
		}

		public uint BlockCount()
		{
			return CreateTools.BlockCount(filelocale);
		}

		public int GetLength()
		{
			return (int)new FileInfo(filelocale).Length;
		}

		internal CFileEntry(string xFile, string path, CreateSTFS xCreate)
			: base(path, ref xCreate)
		{
			filelocale = xFile;
		}

		internal CFileEntry(string xFile, string path, ref CreateSTFS xCreate)
			: base(path, ref xCreate)
		{
			filelocale = xFile;
		}
	}
}
