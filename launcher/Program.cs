using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class Program
{
	public struct DevMode
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmDeviceName;

		public short dmSpecVersion;

		public short dmDriverVersion;

		public short dmSize;

		public short dmDriverExtra;

		public int dmFields;

		public short dmOrientation;

		public short dmPaperSize;

		public short dmPaperLength;

		public short dmPaperWidth;

		public short dmScale;

		public short dmCopies;

		public short dmDefaultSource;

		public short dmPrintQuality;

		public short dmColor;

		public short dmDuplex;

		public short dmYResolution;

		public short dmTTOption;

		public short dmCollate;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmFormName;

		public short dmLogPixels;

		public int dmBitsPerPel;

		public int dmPelsWidth;

		public int dmPelsHeight;

		public int dmDisplayFlags;

		public int dmDisplayFrequency;

		public int dmICMMethod;

		public int dmICMIntent;

		public int dmMediaType;

		public int dmDitherType;

		public int dmReserved1;

		public int dmReserved2;

		public int dmPanningWidth;

		public int dmPanningHeight;
	}

	private const uint KEYEVENTF_KEYUP = 2u;

	public const string DefaultDir = "C:\\Program Files\\GOG Galaxy\\Games\\Battle Realms Complete";

	public const string Legacy = "4f7cff1177af2131538126f96576722cf5121dc310705c3bb9934390c5d3eb53";

	public const int IntroCallOffset = 970576;

	public static byte[] IntroOriginal = Hex("e8");

	public static Spec Data;

	private static readonly int[] ModeOffsets = new int[9] { 2326907, 2326917, 2326929, 2327315, 2327324, 2377399, 2377409, 2377876, 2377885 };

	private static readonly int[] ModeDefaults = new int[9] { 1600, 900, 1200, 1600, 1200, 1600, 1200, 1600, 1200 };

	private static string SettingsFile
	{
		get
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Battle Realms - CmdPause", "settings.txt");
		}
	}

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

	public static string FindGameFolder()
	{
		string text = "";
		try
		{
			text = File.ReadAllText(SettingsFile).Trim();
		}
		catch
		{
		}
		if (IsSupportedFolder(text))
		{
			return text;
		}
		string[] array = new string[5]
		{
			"C:\\Program Files\\GOG Galaxy\\Games\\Battle Realms Complete",
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "GOG Galaxy\\Games\\Battle Realms Complete"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GOG Galaxy\\Games\\Battle Realms Complete"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "GOG Galaxy\\Games\\Battle Realms"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "GOG Galaxy\\Games\\Battle Realms")
		};
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			if (IsSupportedFolder(text2))
			{
				return text2;
			}
		}
		return "C:\\Program Files\\GOG Galaxy\\Games\\Battle Realms Complete";
	}

	internal static bool IsSupportedFolder(string folder)
	{
		try
		{
			string text = Hash(File.ReadAllBytes(Exe(folder)));
			return text == Data.original_sha256 || text == Data.patched_sha256 || text == "c74f845a179c8c460a4095991ef580bd06ce940b1797a1cfaad5c80057ade7b7" || text == "4f7cff1177af2131538126f96576722cf5121dc310705c3bb9934390c5d3eb53";
		}
		catch
		{
			return false;
		}
	}

	public static void RememberGameFolder(string folder)
	{
		string settingsFile = SettingsFile;
		Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
		File.WriteAllText(settingsFile, folder);
	}

	public static string ReadResolutionChoice()
	{
		try {
			string mode = File.ReadAllText(Path.Combine(Path.GetDirectoryName(SettingsFile), "resolution-option.txt")).Trim();
			if (Array.IndexOf(DisplayModes(), mode) >= 0) return mode;
		} catch (IOException) { }
		catch (UnauthorizedAccessException) { }
		return "1680 x 1050";
	}

	public static void RememberResolutionChoice(string mode)
	{
		if (Array.IndexOf(DisplayModes(), mode) < 0) return;
		string dir = Path.GetDirectoryName(SettingsFile);
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "resolution-option.txt"), mode);
	}

	public static bool ReadHorseChoice()
	{
		try {
			bool enabled;
			return bool.TryParse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(SettingsFile), "horse-option.txt")).Trim(), out enabled) && enabled;
		} catch (IOException) { return false; }
		catch (UnauthorizedAccessException) { return false; }
	}

	public static void RememberHorseChoice(bool enabled)
	{
		string dir = Path.GetDirectoryName(SettingsFile);
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "horse-option.txt"), enabled ? "true" : "false");
	}

	public static bool ReadCampaignChoice()
	{
		try {
			bool enabled;
			return bool.TryParse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(SettingsFile), "campaign-option.txt")).Trim(), out enabled) && enabled;
		} catch (IOException) { return false; }
		catch (UnauthorizedAccessException) { return false; }
	}

	public static void RememberCampaignChoice(bool enabled)
	{
		string dir = Path.GetDirectoryName(SettingsFile);
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "campaign-option.txt"), enabled ? "true" : "false");
	}

	[DllImport("user32.dll", CharSet = CharSet.Ansi)]
	private static extern bool EnumDisplaySettings(string device, int mode, ref DevMode dm);

	public static string[] DisplayModes()
	{
		return new string[] { "1600 x 900", "1680 x 1050", "1920 x 1080", "1920 x 1200", "2048 x 1080", "2048 x 1152", "2560 x 1080", "2560 x 1440", "In-game resolution" };
	}

	public static void SetResolution(string dir, string mode)
	{
		Match match = Regex.Match(mode, "^(\\d+) x (\\d+)$");
		if (!match.Success)
		{
			throw new Exception("Choose a listed resolution.");
		}
		string path = Path.Combine(dir, "Battle_Realms.ini");
		string input = File.ReadAllText(path);
		input = Regex.Replace(input, "(?im)^(\\s*Width\\s*=\\s*)\\d+", "${1}" + match.Groups[1].Value);
		input = Regex.Replace(input, "(?im)^(\\s*Height\\s*=\\s*)\\d+", "${1}" + match.Groups[2].Value);
		File.WriteAllText(path, input);
	}

	public static void SkipOpeningCinematics(Process game)
	{
		ThreadPool.QueueUserWorkItem(delegate
		{
			try
			{
				IntPtr intPtr = IntPtr.Zero;
				DateTime dateTime = DateTime.UtcNow.AddSeconds(20.0);
				while (DateTime.UtcNow < dateTime && !game.HasExited)
				{
					game.Refresh();
					intPtr = game.MainWindowHandle;
					if (intPtr != IntPtr.Zero)
					{
						break;
					}
					Thread.Sleep(100);
				}
				if (!(intPtr == IntPtr.Zero) && !game.HasExited)
				{
					Thread.Sleep(250);
					SendEscape(intPtr);
					Thread.Sleep(1800);
					if (!game.HasExited)
					{
						SendEscape(intPtr);
					}
				}
			}
			catch
			{
			}
		});
	}

	private static void SendEscape(IntPtr hwnd)
	{
		SetForegroundWindow(hwnd);
		Thread.Sleep(100);
		keybd_event(27, 0, 0u, UIntPtr.Zero);
		Thread.Sleep(60);
		keybd_event(27, 0, 2u, UIntPtr.Zero);
	}

	public static void SetRendererMode(string dir, string mode)
	{
		if (Running())
		{
			throw new Exception("Close Battle Realms first.");
		}
		byte[] array = File.ReadAllBytes(Exe(dir));
		string text = Hash(array);
		if (text != Data.original_sha256 && text != Data.patched_sha256)
		{
			throw new Exception("Unsupported game version.");
		}
		Match match = Regex.Match(mode, "^(\\d+) x (\\d+)$");
		if (!match.Success || Array.IndexOf(DisplayModes(), mode) < 0)
		{
			throw new Exception("Invalid resolution.");
		}
		int num = int.Parse(match.Groups[1].Value);
		int num2 = int.Parse(match.Groups[2].Value);
		if (num < 1024 || num2 < 600 || num > 16384 || num2 > 16384)
		{
			throw new Exception("Invalid resolution.");
		}
		for (int i = 0; i < ModeOffsets.Length; i++)
		{
			Array.Copy(BitConverter.GetBytes((ModeDefaults[i] == 1600) ? num : num2), 0, array, ModeOffsets[i], 4);
		}
		array[752620] = 32;
		// Scale the horizontal camera span from the approved 1680-pixel view.
		float cameraSpan = 36f * num / 1680f;
		Array.Copy(BitConverter.GetBytes(cameraSpan), 0, array, 2828172, 4);
        // The wheel maps its angle range (30..50) to 24..26 via
        // 24 + 2*(angle-30)/20. Keep the close-up endpoint, but let
        // zoom-out return to the selected resolution's default span.
        // Private float in verified .text padding, after the pause gates.
        float zoomDivisor = 40f / (cameraSpan - 24f);
        Array.Copy(BitConverter.GetBytes(zoomDivisor), 0, array, 0x2b1e30, 4);
        Array.Copy(BitConverter.GetBytes(0x6b1e30), 0, array, 0x4852d, 4);
		File.WriteAllBytes(Exe(dir), array);
		SetResolution(dir, mode);
	}

	public static string Hash(byte[] b)
	{
		if (b.Length == 2998272)
		{
			b = (byte[])b.Clone();
            // Normalize only our recognized wheel operand; an unrelated
            // executable modification must still fail hash validation.
            if (BitConverter.ToInt32(b, 0x4852d) == 0x6b1e30) {
                Array.Copy(BitConverter.GetBytes(0x6b2488), 0, b, 0x4852d, 4);
                Array.Clear(b, 0x2b1e30, 4);
            }
			b[752620] = 16;
			Array.Copy(BitConverter.GetBytes(26f), 0, b, 2828172, 4);
			for (int i = 0; i < ModeOffsets.Length; i++)
			{
				Array.Copy(BitConverter.GetBytes(ModeDefaults[i]), 0, b, ModeOffsets[i], 4);
			}
		}
		using (SHA256 sHA = SHA256.Create())
		{
			return BitConverter.ToString(sHA.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
		}
	}

	public static byte[] Hex(string s)
	{
		return (from i in Enumerable.Range(0, s.Length / 2)
			select Convert.ToByte(s.Substring(i * 2, 2), 16)).ToArray();
	}

	public static string Exe(string dir)
	{
		return Path.Combine(dir, "Battle_Realms_F.exe");
	}

	public static bool Running()
	{
		return Process.GetProcessesByName("Battle_Realms_F").Length > 0;
	}

	public static void Change(string dir, bool install, bool checkRunning)
	{
		if (checkRunning && Running())
		{
			throw new Exception("Please close Battle Realms first, then try again. Your current match will not be closed automatically.");
		}
		string text = Exe(dir);
		string path = text + ".before-tactical-pause.bak";
		byte[] array = File.ReadAllBytes(text);
		string text2 = Hash(array);
		string text3 = (install ? Data.patched_sha256 : Data.original_sha256);
		if (text2 == text3)
		{
			return;
		}
		if (text2 != Data.original_sha256 && text2 != Data.patched_sha256 && text2 != "c74f845a179c8c460a4095991ef580bd06ce940b1797a1cfaad5c80057ade7b7" && text2 != "4f7cff1177af2131538126f96576722cf5121dc310705c3bb9934390c5d3eb53")
		{
			throw new Exception("This game version is not supported. No game files were changed.");
		}
		byte[] array2;
		if (text2 == Data.original_sha256)
		{
			array2 = array;
		}
		else
		{
			if (!File.Exists(path))
			{
				throw new Exception("The original backup is missing. Restore the game through GOG before installing or removing this mod.");
			}
			array2 = File.ReadAllBytes(path);
		}
		if (Hash(array2) != Data.original_sha256)
		{
			throw new Exception("The original backup could not be verified. No game files were changed.");
		}
		if (File.Exists(path) && Hash(File.ReadAllBytes(path)) != Data.original_sha256)
		{
			throw new Exception("An existing backup belongs to a different version. It has been left untouched.");
		}
		byte[] array3 = (byte[])array2.Clone();
		if (install)
		{
			Patch[] patches = Data.patches;
			foreach (Patch patch in patches)
			{
				byte[] array4 = Hex(patch.original);
				byte[] array5 = Hex(patch.patched);
				if (array4.Length != array5.Length || patch.offset < 0 || patch.offset + array4.Length > array3.Length)
				{
					throw new Exception("Invalid patch data.");
				}
				for (int j = 0; j < array4.Length; j++)
				{
					if (array3[patch.offset + j] != array4[j])
					{
						throw new Exception("The game does not match the patch.");
					}
				}
				Array.Copy(array5, 0, array3, patch.offset, array5.Length);
			}
		}
		if (Hash(array3) != text3)
		{
			throw new Exception("The patch could not be verified. No game files were changed.");
		}
		if (!File.Exists(path))
		{
			using (FileStream fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
			{
				fileStream.Write(array2, 0, array2.Length);
				fileStream.Flush(true);
			}
		}
		string text4 = text + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (FileStream fileStream = new FileStream(text4, FileMode.CreateNew, FileAccess.Write))
			{
				fileStream.Write(array3, 0, array3.Length);
				fileStream.Flush(true);
			}
			if (Hash(File.ReadAllBytes(text)) != text2)
			{
				throw new Exception("The game file changed during installation. Please try again.");
			}
			try
			{
				File.Replace(text4, text, null);
			}
			catch (PlatformNotSupportedException)
			{
				File.Copy(text4, text, true);
				File.Delete(text4);
			}
		}
		finally
		{
			if (File.Exists(text4))
			{
				File.Delete(text4);
			}
		}
		if (!(Hash(File.ReadAllBytes(text)) != text3))
		{
			return;
		}
		throw new Exception("The final file could not be verified.");
	}

	[STAThread]
	private static int Main(string[] args)
	{
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch.json"))
		{
			using (StreamReader streamReader = new StreamReader(stream))
			{
				Data = new JavaScriptSerializer().Deserialize<Spec>(streamReader.ReadToEnd());
			}
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==5 && args[0]=="--zen-launch"){
            try{ZenLaunch.Start(Path.GetFullPath(args[1]),args[2]=="skip",args[3]=="campaign",args[4]=="horses");return 0;}
            catch(Exception ex){MessageBox.Show(ex.Message,"Battle Realms - CmdPause");return 1;}
        }
		if (args.Length == 3 && args[0] == "--resolution")
		{
			try
			{
				SetRendererMode(Path.GetFullPath(args[1]), args[2]);
				return 0;
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "CmdPause");
				return 1;
			}
		}
		if (args.Length == 3 && args[0] == "--apply")
		{
			try
			{
				if (args[1] != "install" && args[1] != "restore")
				{
					throw new Exception("Invalid action.");
				}
				Change(Path.GetFullPath(args[2]), args[1] == "install", true);
				return 0;
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Battle Realms launcher", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return 1;
			}
		}
		if (args.Length == 2 && args[0] == "--self-test")
		{
			try
			{
				string text = args[1];
				Change(text, true, false);
				if (Hash(File.ReadAllBytes(Exe(text))) != Data.patched_sha256)
				{
					throw new Exception("Install failed");
				}
				Change(text, true, false);
				Change(text, false, false);
				Change(text, false, false);
				if (Hash(File.ReadAllBytes(Exe(text))) != Data.original_sha256)
				{
					throw new Exception("Restore failed");
				}
				byte[] array = File.ReadAllBytes(Exe(text));
				array[0] ^= 1;
				File.WriteAllBytes(Exe(text), array);
				bool flag = false;
				try
				{
					Change(text, true, false);
				}
				catch
				{
					flag = true;
				}
				if (!flag || Hash(File.ReadAllBytes(Exe(text))) != Hash(array))
				{
					throw new Exception("Unknown-version protection failed");
				}
				File.WriteAllText(Path.Combine(text, "test-result.txt"), "PASS: install, repeat install, restore, repeat restore, unknown-version refusal.");
				return 0;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(args[1], "test-result.txt"), "FAIL: " + ex);
				return 1;
			}
		}
		Application.Run(new Launcher());
		return 0;
	}
}
