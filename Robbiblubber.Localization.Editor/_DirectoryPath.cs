namespace Robbiblubber.Localization.Editor;

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

using Microsoft.Win32.SafeHandles;



/// <summary>This class compares Windows directories across drive letters, junctions and mounted volumes.</summary>
internal static class _DirectoryPath
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Opens an existing directory, following reparse points.</summary>
	/// <param name="path">Directory name.</param>
	/// <param name="access">Requested access rights.</param>
	/// <param name="share">Allowed sharing modes.</param>
	/// <param name="security">Optional security attributes.</param>
	/// <param name="creation">Creation disposition.</param>
	/// <param name="flags">Open flags.</param>
	/// <param name="template">Optional template file.</param>
	/// <returns>Returns the directory handle.</returns>
	[DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
	private static extern SafeFileHandle _Open(string path, uint access, FileShare share, IntPtr security, uint creation, uint flags, IntPtr template);


	/// <summary>Reads the resolved Windows path of a directory handle.</summary>
	/// <param name="directory">Open directory.</param>
	/// <param name="buffer">Path buffer.</param>
	/// <param name="length">Buffer size in characters.</param>
	/// <param name="flags">Path format flags.</param>
	/// <returns>Returns the character count or the required buffer size.</returns>
	[DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
	private static extern uint _ReadPath(SafeFileHandle directory, StringBuilder buffer, uint length, uint flags);


	/// <summary>Resolves the existing part of a path to its NT device name.</summary>
	/// <param name="path">Absolute directory name, which may have a new suffix.</param>
	/// <returns>Returns the resolved path including a trailing separator.</returns>
	private static string _Resolve(string path)
	{
		Stack<string> suffix = new();
		string existing = path;
		while(!Directory.Exists(existing))
		{
			suffix.Push(Path.GetFileName(existing));
			existing = Path.GetDirectoryName(existing) ?? throw new DirectoryNotFoundException(path);
		}

		const uint OPEN_EXISTING = 3;
		const uint FILE_FLAG_BACKUP_SEMANTICS = 0x02000000;
		const uint VOLUME_NAME_NT = 2;
		using SafeFileHandle directory = _Open(existing, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero,
											   OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS, IntPtr.Zero);
		if(directory.IsInvalid) { throw new Win32Exception(Marshal.GetLastWin32Error()); }
		StringBuilder buffer = new(512);
		while(true)
		{
			uint length = _ReadPath(directory, buffer, (uint) buffer.Capacity, VOLUME_NAME_NT);
			if(length == 0) { throw new Win32Exception(Marshal.GetLastWin32Error()); }
			if(length < buffer.Capacity) { break; }
			buffer.EnsureCapacity(checked((int) length + 1));
		}

		string rval = buffer.ToString();
		foreach(string i in suffix) { rval = Path.Combine(rval, i); }
		return Path.TrimEndingDirectorySeparator(rval) + Path.DirectorySeparatorChar;
	}


	/// <summary>Checks whether either directory contains the other, including aliases for the same location.</summary>
	/// <param name="source">Absolute source directory.</param>
	/// <param name="target">Absolute destination directory.</param>
	/// <returns>Returns TRUE for equal or nested directories.</returns>
	internal static bool _Overlap(string source, string target)
	{
		string left = _Resolve(source);
		string right = _Resolve(target);
		return left.StartsWith(right, StringComparison.OrdinalIgnoreCase) || right.StartsWith(left, StringComparison.OrdinalIgnoreCase);
	}
}
