using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Media
{
	[DebuggerStepThrough]
	public static class MusicExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xNotMusic = new Exception("Invalid music package input");

		public static Exception NotMusic
		{
			get
			{
				return xNotMusic;
			}
		}
	}
}
