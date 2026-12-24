using System;
using System.Collections.Generic;
using System.IO;

namespace BersihDisk
{
    public class Target
    {
        public string Name;
        public string Effect;     // akibat kalau dihapus
        public string Path;
        public bool Default;      // dicentang dari awal
        public int MinAgeDays;    // > 0: hanya item yang tidak berubah selama N hari

        public Target(string name, string effect, string path, bool isDefault, int minAgeDays)
        {
            Name = name; Effect = effect; Path = path; Default = isDefault; MinAgeDays = minAgeDays;
        }
    }

    public class Result
    {
        public long Bytes;    // ukuran (pindai) atau yang terhapus (bersihkan)
        public int Skipped;   // gagal dihapus: sedang dipakai atau tidak ada izin
    }

    public static class Cleaner
    {
        // Daftar tetap. Tidak ada input path dari pengguna.
        public static List<Target> Targets(string profile, string local, string windows)
        {
            Func<string, string, string> j = System.IO.Path.Combine;
            var list = new List<Target>();
            list.Add(new Target("File sementara (Temp), lebih dari 2 hari", "Aman", j(local, "Temp"), true, 2));
            list.Add(new Target("File sementara Windows, lebih dari 2 hari", "Aman; sebagian butuh Run as administrator", j(windows, "Temp"), true, 2));
            list.Add(new Target("File crash (CrashDumps)", "Aman", j(local, "CrashDumps"), true, 0));
            list.Add(new Target("Cache npm", "Diunduh ulang saat dibutuhkan", j(local, @"npm-cache\_cacache"), true, 0));
            list.Add(new Target("Cache pip", "Diunduh ulang saat dibutuhkan", j(local, @"pip\cache"), true, 0));
            list.Add(new Target("Cache Yarn", "Diunduh ulang saat dibutuhkan", j(local, @"Yarn\Cache"), true, 0));
            list.Add(new Target("Cache uv (Python)", "Tutup program Python dulu", j(local, @"uv\cache"), false, 0));
            list.Add(new Target("Cache shader NVIDIA", "Game bisa patah-patah di awal", j(local, @"NVIDIA\DXCache"), false, 0));
            list.Add(new Target("Cache Gradle (Android)", "Build pertama jadi lama", j(profile, @".gradle\caches"), false, 0));
            list.Add(new Target("Browser Playwright", "Harus diinstal ulang", j(local, "ms-playwright"), false, 0));
            list.Add(new Target("Model HuggingFace", "Model AI harus diunduh ulang", j(profile, @".cache\huggingface"), false, 0));
            list.Add(new Target("Emulator Android (AVD)", "DATA DI EMULATOR HILANG", j(profile, @".android\avd"), false, 0));
            return list;
        }

        // Prefix \\?\ supaya path lebih dari 260 karakter tetap bisa dihapus.
        static string Long(string p)
        {
            if (p.StartsWith(@"\\")) return p;
            return @"\\?\" + p;
        }

        static bool IsLink(FileSystemInfo i)
        {
            return (i.Attributes & FileAttributes.ReparsePoint) != 0;
        }

        static FileSystemInfo[] Children(DirectoryInfo d, Result r)
        {
            try { return d.GetFileSystemInfos(); }
            catch (IOException) { r.Skipped++; }
            catch (UnauthorizedAccessException) { r.Skipped++; }
            return new FileSystemInfo[0];
        }

        // Hanya ISI folder yang diproses; foldernya sendiri dibiarkan.
        public static Result Run(Target t, bool delete)
        {
            var r = new Result();
            var root = new DirectoryInfo(Long(t.Path));
            // Folder cache yang dipindah lewat junction tidak disentuh.
            if (!root.Exists || IsLink(root)) return r;

            DateTime cutoff = DateTime.UtcNow.AddDays(-t.MinAgeDays);
            foreach (var item in Children(root, r))
            {
                if (t.MinAgeDays > 0)
                {
                    // claude* = folder kerja sesi Claude yang mungkin masih berjalan
                    if (item.Name.StartsWith("claude", StringComparison.OrdinalIgnoreCase)) continue;
                    if (ChangedSince(item, cutoff)) continue;
                }
                Walk(item, delete, r);
            }
            return r;
        }

        static bool ChangedSince(FileSystemInfo i, DateTime cutoff)
        {
            if (i.LastWriteTimeUtc > cutoff) return true;
            var d = i as DirectoryInfo;
            if (d == null || IsLink(d)) return false;
            var r = new Result();
            foreach (var c in Children(d, r))
                if (ChangedSince(c, cutoff)) return true;
            return r.Skipped > 0; // tidak bisa dibaca: anggap masih dipakai
        }

        static void Walk(FileSystemInfo item, bool delete, Result r)
        {
            var dir = item as DirectoryInfo;
            var file = item as FileInfo;
            // Junction/symlink tidak pernah ditelusuri: hanya link-nya yang dilepas.
            if (dir != null && !IsLink(dir))
                foreach (var c in Children(dir, r)) Walk(c, delete, r);

            long size = (file != null && !IsLink(file)) ? file.Length : 0;
            if (!delete) { r.Bytes += size; return; }

            try
            {
                if ((item.Attributes & FileAttributes.ReadOnly) != 0)
                    item.Attributes &= ~FileAttributes.ReadOnly;
                item.Delete(); // folder: hanya kalau sudah kosong
                r.Bytes += size;
            }
            catch (IOException) { if (file != null) r.Skipped++; }
            catch (UnauthorizedAccessException) { r.Skipped++; }
        }
    }
}
