using System.Runtime.CompilerServices;

namespace X360
{
	public sealed class UpdateReturn
	{
		[CompilerGenerated]
		internal string newvers = "";

		[CompilerGenerated]
		internal string link = "";

		[CompilerGenerated]
		internal bool reachedserver;

		[CompilerGenerated]
		internal bool needsup;

		[CompilerGenerated]
		internal string notes = "";

		public string NewVersion
		{
			get
			{
				return newvers;
			}
		}

		public string DownloadLink
		{
			get
			{
				return link;
			}
		}

		public bool ServerReached
		{
			get
			{
				return reachedserver;
			}
		}

		public bool NeedsUpdate
		{
			get
			{
				return needsup;
			}
		}

		public string UpdateNotes
		{
			get
			{
				return notes;
			}
		}

		internal UpdateReturn()
		{
		}
	}
}
