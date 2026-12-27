using System.Diagnostics;
using System.Reflection;

namespace X360.Other
{
	[DebuggerStepThrough]
	public static class AssemblyFunctions
	{
		public static string GrabParentProcessName()
		{
			try
			{
				return Process.GetProcessById((int)new PerformanceCounter("Process", "Creating Process ID", Process.GetCurrentProcess().ProcessName).NextValue()).ProcessName;
			}
			catch
			{
				return null;
			}
		}

		public static string GrabCallerVersion()
		{
			return Assembly.GetCallingAssembly().GetName().Version.ToString();
		}
	}
}
