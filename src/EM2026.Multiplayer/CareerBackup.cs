using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BepInEx;

namespace EM2026.Multiplayer;

internal static class CareerBackup
{
	private const int MaxBackupsPerSlot = 5;

	public static void TryBackupAsync(string slotId)
	{
		if (string.IsNullOrWhiteSpace(slotId))
		{
			return;
		}
		string sourceDir;
		try
		{
			sourceDir = MpSave.Folder();
		}
		catch
		{
			return;
		}
		if (string.IsNullOrEmpty(sourceDir) || !Directory.Exists(sourceDir))
		{
			return;
		}
		string backupRoot = Path.Combine(Paths.BepInExRootPath, "EM2026-Coop-Backups");
		string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
		string safeSlot = new string(slotId.Where((char c) => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
		if (string.IsNullOrEmpty(safeSlot))
		{
			safeSlot = "slot";
		}
		string destDir = Path.Combine(backupRoot, safeSlot + "_" + stamp);

		Task.Run(delegate
		{
			try
			{
				Directory.CreateDirectory(destDir);
				int copied = 0;
				foreach (string file in Directory.GetFiles(sourceDir))
				{
					string name = Path.GetFileName(file);
					if (name.StartsWith("SlotData", StringComparison.OrdinalIgnoreCase) ||
						name.StartsWith("MP_", StringComparison.OrdinalIgnoreCase) ||
						name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
						name.EndsWith(".msgpack", StringComparison.OrdinalIgnoreCase) ||
						name.EndsWith(".mpack", StringComparison.OrdinalIgnoreCase))
					{
						File.Copy(file, Path.Combine(destDir, name), overwrite: true);
						copied++;
					}
				}
				PruneOldBackups(backupRoot, safeSlot + "_");
				MpLog.Info($"[CareerBackup] Async backup saved ({copied} files) -> {destDir}");
			}
			catch (Exception ex)
			{
				MpLog.Warn("[CareerBackup] Backup skipped: " + ex.Message);
			}
		});
	}

	private static void PruneOldBackups(string backupRoot, string prefix)
	{
		try
		{
			if (!Directory.Exists(backupRoot))
			{
				return;
			}
			DirectoryInfo[] dirs = new DirectoryInfo(backupRoot)
				.GetDirectories(prefix + "*")
				.OrderByDescending((DirectoryInfo d) => d.CreationTimeUtc)
				.ToArray();
			for (int i = MaxBackupsPerSlot; i < dirs.Length; i++)
			{
				try
				{
					dirs[i].Delete(recursive: true);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}
}
