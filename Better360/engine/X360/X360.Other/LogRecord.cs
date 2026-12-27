using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace X360.Other
{
	[DebuggerStepThrough]
	public sealed class LogRecord
	{
		public delegate void OnLog(string xLog);

		[CompilerGenerated]
		private List<string> xLog = new List<string>();

		public string[] Log
		{
			get
			{
				return xLog.ToArray();
			}
		}

		public event OnLog WhenLogged;

		public LogRecord()
		{
			Control.CheckForIllegalCrossThreadCalls = false;
		}

		internal void DoLog(object xInput)
		{
			DoLog((string)xInput);
		}

		internal void DoLog(string xInput)
		{
			if (xInput != null && !(xInput == ""))
			{
				string text = "(" + DateTime.Now.ToString() + ") - " + xInput;
				if (text != null)
				{
					xLog.Add(text);
				}
				if (WhenLogged != null)
				{
					WhenLogged(text);
				}
			}
		}
	}
}
