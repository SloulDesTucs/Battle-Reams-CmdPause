using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Foundations
{
	private const int Base = 805306368;

	[DllImport("kernel32", SetLastError = true)]
	private static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr address, UIntPtr size, uint allocation, uint protection);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool VirtualProtectEx(IntPtr h, IntPtr address, UIntPtr size, uint protection, out uint previous);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool ReadProcessMemory(IntPtr h, IntPtr address, byte[] bytes, IntPtr size, out IntPtr count);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool WriteProcessMemory(IntPtr h, IntPtr address, byte[] bytes, IntPtr size, out IntPtr count);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool FlushInstructionCache(IntPtr h, IntPtr address, UIntPtr size);

	private static byte[] Read(IntPtr h, int a, int n)
	{
		byte[] array = new byte[n];
		IntPtr count;
		if (!ReadProcessMemory(h, (IntPtr)a, array, (IntPtr)n, out count) || count.ToInt64() != n)
		{
			throw new Win32Exception();
		}
		return array;
	}

	private static void Write(IntPtr h, int a, byte[] b)
	{
		UIntPtr size = (UIntPtr)(uint)b.Length;
		uint previous;
		if (!VirtualProtectEx(h, (IntPtr)a, size, 64u, out previous))
		{
			throw new Win32Exception();
		}
		try
		{
			IntPtr count;
			if (!WriteProcessMemory(h, (IntPtr)a, b, (IntPtr)b.Length, out count) || count.ToInt64() != b.Length || !FlushInstructionCache(h, (IntPtr)a, size))
			{
				throw new Win32Exception();
			}
			if (!Read(h, a, b.Length).SequenceEqual(b))
			{
				throw new IOException("Foundation patch verification failed.");
			}
		}
		finally
		{
			uint previous2;
			if (!VirtualProtectEx(h, (IntPtr)a, size, previous, out previous2))
			{
				throw new Win32Exception();
			}
		}
	}

	public static void Enable(Process game, string dir)
	{
		byte[] array = File.ReadAllBytes(Program.Exe(dir));
		if (Program.Hash(array) != Program.Data.patched_sha256)
		{
			return;
		}
		IntPtr handle = game.Handle;
		EnableOrderRelink(handle);
		int[] array2 = new int[5] { 5290848, 5291049, 4557670, 5290063, 4553214 };
		int[] array3 = new int[5] { 5, 5, 6, 7, 7 };
		int[] array4 = new int[5] { 805310604, 805310604, 805310577, 805310976, 805310464 };
		byte[][] array5 = new byte[array2.Length][];
		for (int i = 0; i < array2.Length; i++)
		{
			array5[i] = Read(handle, array2[i], array3[i]);
			if (!array5[i].SequenceEqual(array.Skip(array2[i] - 4194304).Take(array3[i])))
			{
				throw new IOException("Game code differs from the supported version.");
			}
		}
		byte[] array6;
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("foundation.bin"))
		{
			using (BinaryReader binaryReader = new BinaryReader(stream))
			{
				array6 = binaryReader.ReadBytes((int)stream.Length);
			}
		}
		if (VirtualAllocEx(handle, (IntPtr)805306368, (UIntPtr)12288u, 12288u, 4u) != (IntPtr)805306368)
		{
			throw new IOException("The foundation patch address is unavailable.");
		}
		int num = BitConverter.ToInt32(array6, 60);
		int num2 = num + 24 + BitConverter.ToUInt16(array6, num + 20);
		for (int i = 0; i < BitConverter.ToUInt16(array6, num + 6); i++)
		{
			int num3 = num2 + i * 40;
			int num4 = 805306368 + BitConverter.ToInt32(array6, num3 + 12);
			int num5 = BitConverter.ToInt32(array6, num3 + 16);
			int count = BitConverter.ToInt32(array6, num3 + 20);
			Write(handle, num4, array6.Skip(count).Take(num5).ToArray());
			uint previous;
			if (i == 0 && !VirtualProtectEx(handle, (IntPtr)num4, (UIntPtr)(uint)num5, 32u, out previous))
			{
				throw new Win32Exception();
			}
		}
		byte[] array7 = Program.Hex("803d002000300074066856b85000c333c06830bc5000c3");
		if (Read(handle, 805310976, array7.Length).Any((byte value) => value != 0))
		{
			throw new IOException("The fog placement hook space is occupied.");
		}
		Write(handle, 805310976, array7);
		uint previous2;
		if (!VirtualProtectEx(handle, (IntPtr)805310976, (UIntPtr)(uint)array7.Length, 32u, out previous2))
		{
			throw new Win32Exception();
		}
		int num6 = 0;
		try
		{
			for (int i = 0; i < array2.Length; i++)
			{
				byte[] array8 = Enumerable.Repeat((byte)144, array3[i]).ToArray();
				array8[0] = (byte)((i < 2) ? 232u : 233u);
				BitConverter.GetBytes(array4[i] - array2[i] - 5).CopyTo(array8, 1);
				num6 = i + 1;
				Write(handle, array2[i], array8);
			}
		}
		catch
		{
			while (num6 > 0)
			{
				num6--;
				Write(handle, array2[num6], array5[num6]);
			}
			throw;
		}
	}

	private static void EnableOrderRelink(IntPtr handle)
	{
		const int target = 0x50b7ad;
		byte[] original = Program.Hex("558bec83ec68");
		if (!Read(handle, target, original.Length).SequenceEqual(original))
			throw new IOException("Building order code differs from the supported version.");

		// Saved movement orders can retain a pointer to the old build-order
		// allocation. Reconnect only the building callback, only when its
		// argument matches the current move node, and only when the previous
		// node is a build order with a reciprocal link. Direct build calls
		// (including paused foundations) follow the original code unchanged.
		byte[] body = Program.Hex("5051528b4424108b88f002000085c9742f833902752a817930adb7500075218b51343b54241875188b515085d27411833a12750c394a4c7507895424188951345a5958558bec83ec68");
		IntPtr allocation = VirtualAllocEx(handle, IntPtr.Zero, (UIntPtr)4096u, 0x3000u, 4u);
		if (allocation == IntPtr.Zero)
			throw new Win32Exception();
		int address = allocation.ToInt32();
		byte[] code = new byte[body.Length + 5];
		body.CopyTo(code, 0);
		code[body.Length] = 0xe9;
		BitConverter.GetBytes(unchecked(target + original.Length - address - code.Length)).CopyTo(code, body.Length + 1);
		Write(handle, address, code);
		uint previous;
		if (!VirtualProtectEx(handle, allocation, (UIntPtr)(uint)code.Length, 0x20u, out previous))
			throw new Win32Exception();
		byte[] hook = Program.Hex("e90000000090");
		BitConverter.GetBytes(unchecked(address - target - 5)).CopyTo(hook, 1);
		try
		{
			Write(handle, target, hook);
		}
		catch
		{
			Write(handle, target, original);
			throw;
		}
	}
}
