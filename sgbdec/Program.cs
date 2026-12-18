using BioLib;
using BioLib.Streams;
using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace sgbdec {
	class Program {
		private static readonly byte[] CURRENT_MAGIC = Encoding.ASCII.GetBytes("SGBDAT");
		private static readonly byte[] LEGACY_MAGIC = Encoding.ASCII.GetBytes("YUKARPKG");
		private static readonly byte[] ZIP_MAGIC = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x00, 0x00 };
		private static readonly byte[] ARCHIVE_KEY = new byte[] { 72, 9, 20, 154, 48, 169, 84, 225, 0, 8, 14, 9, 20, 60, 66, 70 };
		private static readonly byte[] FILE_KEY = new byte[] { 0x00, 0x0e, 0x08, 0x1e, 0x18, 0x37, 0x12, 0x00, 0x48, 0x87, 0x46, 0x0b, 0x9c, 0x68, 0xa8, 0x4b };
		private const string PROMPT_ID = "sgbdec_overwrite";

		private static string inputPath;
		private static string outputDirectory;

		static void Main(string[] args) {
			Bio.Header("sgbdec", "2.0.0", "2020-2021", "An unpacker for Smile Game Builder archives (.sgbpack)", "<archive> [<output_directory>]");
			if (Bio.HasCommandlineSwitchHelp(args)) return;

			ParseCommandLine(args);

			byte[] archiveContent = null;
			Bio.Cout("Reading archive");

			try {
				archiveContent = File.ReadAllBytes(inputPath);
			}
			catch (Exception e) {
				Bio.Error("Failed to read input file: " + e.Message, Bio.EXITCODE.IO_ERROR);
			}

			var archiveVersion = 0;
			// Current archives are 'encrypted' zip archives
			if (Bio.MatchPattern(archiveContent, CURRENT_MAGIC)) {
				archiveVersion = BitConverter.ToInt16(new byte[] { archiveContent[7], archiveContent[6] }, 0);
				Decrypt(ref archiveContent, true);
			}
			// Older archives were simply zip files with a modified header
			else if (!Bio.MatchPattern(archiveContent, LEGACY_MAGIC)) {
				Bio.Error("Input file is not a valid SGBPACK archive", Bio.EXITCODE.INVALID_PARAMETER);
			}

			Bio.Cout("Archive version: " + archiveVersion);

			using (var memoryStream = new MemoryStream(archiveContent)) {
				memoryStream.Write(ZIP_MAGIC, 0, ZIP_MAGIC.Length);
				memoryStream.MoveToStart();

				using (var zipArchive = new ZipArchive(memoryStream)) {
					var i = 1;
					var totalFiles = zipArchive.Entries.Count;

					foreach (var current in zipArchive.Entries) {
						Bio.Progress(current.FullName, i++, totalFiles);
						var path = Bio.GetSafeOutputPath(outputDirectory, current.FullName);
						var isDirectory = current.Name == "";

						Directory.CreateDirectory(isDirectory? path: Path.GetDirectoryName(path));
						if (isDirectory) continue;

						path = Bio.EnsureFileDoesNotExist(path, PROMPT_ID);
						if (path == null) continue;

						using (var ms = new MemoryStream()) {
							using (var zipStream = current.Open()) {
								zipStream.CopyTo(ms);
							}

							var buffer = ms.ToArray();
							if (archiveVersion > 0) Decrypt(ref buffer, false);
							File.WriteAllBytes(path, buffer);
						}
					}
				}
			}

			Bio.Pause();
		}

		// Based on information from https://zenhax.com/viewtopic.php?t=8374
		private static void Decrypt(ref byte[] archiveContent, bool isArchive) {
			// The only protection used is a simple rotation based on static keys
			for (var i = 0; i < archiveContent.Length; i++) {
				if (isArchive) {
					// The main archive uses a different key. The first 8 bytes are file magic
					// and version and must be skipped.
					archiveContent[i] -= ARCHIVE_KEY[(i + 8) % ARCHIVE_KEY.Length];
				}
				else {
					// Each file inside the zip archive is protected by another key-based rotation 
					archiveContent[i] -= FILE_KEY[i % FILE_KEY.Length];
				}
			}
		}

		static void ParseCommandLine(string[] args) {
			if (args.Length < 1) Bio.Error("Please specify the path to a .sgbpack file to extract.", Bio.EXITCODE.INVALID_PARAMETER);

			inputPath = args[0];
			if (!File.Exists(inputPath)) Bio.Error("Input file could not be found. Please make sure the path to the archive is correct.", Bio.EXITCODE.IO_ERROR);

			outputDirectory = args.Length > 1? args[1]: Path.Combine(Path.GetDirectoryName(inputPath), Path.GetFileNameWithoutExtension(inputPath));
		}

		// Different logic: use the same library the game engine uses.
		// Different library versions lead to incompatibilities, though.
		//static void LoadDll() {
		//	var inputFolder = Path.GetDirectoryName(inputPath);
		//	var dllPath = Path.Combine(inputFolder, "SharpKmyCore.dll");
		//	if (!File.Exists(dllPath)) Bio.Error("Failed to find SharpKmyCore.dll in input directory. This file should be part of the game files and is neccessary to extract the archive.", Bio.EXITCODE.IO_ERROR);

		//	try {
		//		var dllAssembly = Assembly.LoadFrom(dllPath);
		//		Bio.Debug(dllAssembly.GetExportedTypes());
		//		resourceServerType = dllAssembly.GetType("SharpKmyBase.StdResourceServer");
		//	}
		//	catch (Exception e) {
		//		Bio.Error("Failed to load SharpKmyCore.dll: " + e.Message, Bio.EXITCODE.RUNTIME_ERROR);
		//	}
		//}

		//static void SetArchiveVersion(int version) {
		//	Bio.Debug(resourceServerType.GetFields());
		//	var field = resourceServerType.GetField("dataVersionNo");
		//	field.SetValue(null, (UInt16) version);
		//}

		//static void Decrypt(byte[] buffer, bool isMainArchive) {
		//	var method = resourceServerType.GetMethod("CheckData", new[] { typeof(byte[]), typeof(bool) });
		//	method.Invoke(null, new object[] { buffer, isMainArchive });
		//}
	}
}
