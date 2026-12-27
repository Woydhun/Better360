using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows.Forms;
using X360.GDFX;
using X360.IO;
using X360.STFS;

namespace X360.Other
{
	[DebuggerStepThrough]
	public static class VariousFunctions
	{
		private static Random rand = new Random();

		public static long IDToConsoleID(long ID)
		{
			string text = ID.ToString();
			text = text.Substring(0, text.Length - 1);
			byte b = 0;
			string text2 = text;
			for (int i = 0; i < text2.Length; i++)
			{
				b = (byte)((byte.Parse(text2[i].ToString()) + b) % 10);
			}
			return (long.Parse(text) << 4) | b;
		}

		public static long ConsoleIDToID(long ConsoleID)
		{
			string text = (ConsoleID >> 4).ToString();
			byte b = 0;
			string text2 = text;
			for (int i = 0; i < text2.Length; i++)
			{
				b = (byte)((byte.Parse(text2[i].ToString()) + b) % 10);
			}
			return long.Parse(text + b);
		}

		public static string GetFilter(string File)
		{
			string text = "";
			for (int num = File.Length - 1; num >= 0; num--)
			{
				if (File.Substring(num, 1) == ".")
				{
					text = File.Substring(num, File.Length - num);
				}
			}
			for (int i = 0; i < text.Length; i++)
			{
				if (text.Substring(i, 1) == "/" || text.Substring(i, 0) == "\\")
				{
					return "";
				}
			}
			if (text.Length == 0)
			{
				return text;
			}
			return text.Substring(1).ToUpper() + "|*" + text;
		}

		public static bool DeleteTempFiles()
		{
			string path = Path.GetTempPath() + "X360/";
			if (!Directory.Exists(path))
			{
				return true;
			}
			string[] directories = Directory.GetDirectories(path);
			string[] array = directories;
			foreach (string path2 in array)
			{
				try
				{
					Directory.Delete(path2, true);
				}
				catch
				{
				}
			}
			string[] files = Directory.GetFiles(path);
			string[] array2 = files;
			foreach (string xLongFileName in array2)
			{
				DeleteFile(xLongFileName);
			}
			return true;
		}

		public static string GetTempFileLocale()
		{
			string text = Path.GetTempPath() + "X360/";
			if (!xCheckDirectory(text))
			{
				return null;
			}
			return text + System.Guid.NewGuid().ToString("N") + ".tmp";
		}


		public static bool DeleteFile(string xLongFileName)
		{
			try
			{
				File.Delete(xLongFileName);
				return true;
			}
			catch
			{
				return false;
			}
		}

		public static byte[] HexToBytes(this string xInput)
		{
			xInput = xInput.Replace(" ", "");
			xInput = xInput.Replace("-", "");
			xInput = xInput.Replace("0x", "");
			xInput = xInput.Replace("0X", "");
			if (xInput.Length % 2 != 0)
			{
				xInput = "0" + xInput;
			}
			byte[] array = new byte[xInput.Length / 2];
			try
			{
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = Convert.ToByte(xInput.Substring(i * 2, 2), 16);
				}
				return array;
			}
			catch
			{
				throw VariousExcepts.ByteInput;
			}
		}

		public static long BinaryToLong(string xInput)
		{
			try
			{
				return Convert.ToInt64(xInput, 2);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public static string BytesToHex(byte[] xInput)
		{
			return BitConverter.ToString(xInput).Replace("-", "");
		}

		public static byte[] BytePiece(this byte[] xInput, int xOffset, int xSize)
		{
			byte[] array = new byte[xSize];
			Array.Copy(xInput, xOffset, array, 0, xSize);
			return array;
		}

		public static byte[] EndianConvert(this byte[] xInput)
		{
			Array.Reverse(xInput);
			return xInput;
		}

		public static bool ByteArrayCombine(ref byte[] xArray, byte[] xAdd)
		{
			try
			{
				List<byte> list = xArray.ToList();
				list.AddRange(xAdd);
				xArray = list.ToArray();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public static bool MoveFile(string Source, string Dest)
		{
			try
			{
				DeleteFile(Dest);
				File.Move(Source, Dest);
				return true;
			}
			catch
			{
				return false;
			}
		}

		internal static void xSetByteArray(ref byte[] xOutput, byte[] xInput)
		{
			if (xInput.Length >= xOutput.Length)
			{
				Array.Copy(xInput, 0, xOutput, 0, xOutput.Length);
			}
			else
			{
				Array.Copy(xInput, 0, xOutput, 0, xInput.Length);
			}
		}

		internal static string xGetUnusedFile(string xIn)
		{
			long num = 0L;
			int length = xIn.Length - 1;
			string text = "";
			for (int i = 0; i < xIn.Length; i++)
			{
				if (xIn[i] == '.')
				{
					text = xIn.Substring(i, xIn.Length - i);
					xIn = xIn.Substring(0, i);
					length = i;
					break;
				}
			}
			while (File.Exists(xIn + text))
			{
				xIn = xIn.Substring(0, length) + "(" + num++ + ")";
			}
			return xIn + text;
		}

		internal static bool xCheckDirectory(string xOutLocale)
		{
			if (!Directory.Exists(xOutLocale))
			{
				try
				{
					Directory.CreateDirectory(xOutLocale);
				}
				catch
				{
				}
				if (!Directory.Exists(xOutLocale))
				{
					return false;
				}
			}
			return true;
		}

		internal static string xExtractLegitPath(this string xin)
		{
			if (xin == null || xin == "")
			{
				return "";
			}
			xin = xin.Replace('\\', '/');
			if (xin[0] == '/')
			{
				xin = xin.Substring(1, xin.Length - 1);
			}
			if (xin[xin.Length - 1] == '/')
			{
				xin = xin.Substring(0, xin.Length - 1);
			}
			return xin;
		}

		internal static string xExtractName(this string xin)
		{
			int num = xin.LastIndexOf('/');
			if (num == -1)
			{
				return xin;
			}
			return xin.Substring(num + 1, xin.Length - num - 1);
		}

		internal static int xPathCount(this string xin)
		{
			return xin.Split('/').Length;
		}

		public static bool IsValidXboxName(this string x)
		{
			if (x != null && x != "")
			{
				List<char> list = new List<char>();
				for (byte b = 0; b < 32; b++)
				{
					list.Add((char)b);
				}
				list.Add('"');
				list.Add('*');
				list.Add('/');
				list.Add(':');
				list.Add('<');
				for (byte b2 = 62; b2 < 64; b2++)
				{
					list.Add((char)b2);
				}
				list.Add('\\');
				list.Add('|');
				for (byte b3 = 127; b3 < byte.MaxValue; b3++)
				{
					list.Add((char)b3);
				}
				list.Add('ÿ');
				if (x.IndexOfAny(list.ToArray()) == -1)
				{
					return true;
				}
			}
			throw STFSExcepts.InvalChars;
		}

		public static string GetUserFileLocale(string Title, string Filter, bool IsOpen)
		{
			return GetUserFileLocale(Title, Filter, "", IsOpen);
		}

		public static string GetUserFileLocale(string Title, string Filter, string StartingFileName, bool IsOpen)
		{
			if (IsOpen)
			{
				OpenFileDialog openFileDialog = new OpenFileDialog();
				openFileDialog.Title = Title;
				openFileDialog.Filter = Filter;
				if (openFileDialog.ShowDialog() != DialogResult.OK)
				{
					return null;
				}
				return openFileDialog.FileName;
			}
			SaveFileDialog saveFileDialog = new SaveFileDialog();
			saveFileDialog.Title = Title;
			saveFileDialog.Filter = Filter;
			if (saveFileDialog.ShowDialog() != DialogResult.OK)
			{
				return null;
			}
			return saveFileDialog.FileName;
		}

		public static string GetUserFolderLocale(string Description)
		{
			return GetUserFolderLocale(Description, "");
		}

		public static string GetUserFolderLocale(string Description, string StartPath)
		{
			FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
			folderBrowserDialog.Description = Description;
			if (StartPath != null && StartPath != "")
			{
				folderBrowserDialog.SelectedPath = StartPath;
			}
			if (folderBrowserDialog.ShowDialog() != DialogResult.OK)
			{
				return null;
			}
			return folderBrowserDialog.SelectedPath;
		}

		public static XboxFileType ReadFileType(string FileLocale)
		{
			DJsIO dJsIO = new DJsIO(FileLocale, DJFileMode.Open, true);
			try
			{
				XboxFileType xboxFileType = XboxFileType.None;
				dJsIO.Position = 0L;
				switch (dJsIO.ReadUInt32())
				{
				case 1129270816u:
				case 1279874629u:
				case 1346982483u:
					if (dJsIO.Length >= 892)
					{
						dJsIO.Position = 889L;
						byte[] array = dJsIO.ReadBytes(3);
						if (array[0] == 36 && array[1] == 0 && (array[2] == 0 || array[2] == 1 || array[2] == 2))
						{
							xboxFileType = XboxFileType.STFS;
						}
						else if (array[0] == 36 && array[1] == 5 && array[2] == 5)
						{
							xboxFileType = XboxFileType.SVOD;
						}
					}
					break;
				case 1179470157u:
					xboxFileType = XboxFileType.Music;
					break;
				case 1480868422u:
					xboxFileType = XboxFileType.GPD;
					break;
				case 0u:
					if (dJsIO.Length >= 5115674628L)
					{
						dJsIO.Position = 5115674624L;
						if (dJsIO.ReadUInt32() == 1481916742)
						{
							xboxFileType = XboxFileType.FATX;
						}
					}
					break;
				case 1481852442u:
					xboxFileType = XboxFileType.GDF;
					break;
				}
				if (xboxFileType == XboxFileType.None)
				{
					try
					{
						dJsIO.Position = 0L;
						if (dJsIO.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
						{
							dJsIO.Position = 129824L;
							if (dJsIO.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
							{
								dJsIO.Position = 198144L;
								if (dJsIO.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
								{
									dJsIO.Position = 8384512L;
									if (dJsIO.ReadUInt32() != 1481916742)
									{
										dJsIO.Position = 265945088L;
										if (dJsIO.ReadBytes(20).HexString() != GDFMagic.XMedia.HexString())
										{
											dJsIO.Position = 5115674624L;
											if (dJsIO.ReadUInt32() == 1481916742)
											{
												xboxFileType = XboxFileType.FATX;
											}
										}
										else
										{
											xboxFileType = XboxFileType.GDF;
										}
									}
									else
									{
										xboxFileType = XboxFileType.FATX;
									}
								}
								else
								{
									xboxFileType = XboxFileType.GDF;
								}
							}
							else
							{
								xboxFileType = XboxFileType.GDF;
							}
						}
						else
						{
							xboxFileType = XboxFileType.GDF;
						}
					}
					catch
					{
					}
				}
				dJsIO.Dispose();
				return xboxFileType;
			}
			catch (Exception ex)
			{
				dJsIO.Close();
				throw ex;
			}
		}

		public static StreamReader GetWebPageResponse(string URL)
		{
			return new StreamReader(WebRequest.Create(URL).GetResponse().GetResponseStream());
		}

		public static string GetFriendlySize(long xSize)
		{
			double num = (double)xSize / 1024.0;
			if (num < 1.0)
			{
				return xSize.ToString("#.00") + " Bytes";
			}
			if (num / 1024.0 < 1.0)
			{
				return num.ToString("#.00") + " KB";
			}
			num /= 1024.0;
			if (num / 1024.0 < 1.0)
			{
				return num.ToString("#.00") + " MB";
			}
			num /= 1024.0;
			if (num / 1024.0 < 1.0)
			{
				return num.ToString("#.00") + " GB";
			}
			return (num / 1024.0).ToString("#.00") + " TB";
		}
	}
}
