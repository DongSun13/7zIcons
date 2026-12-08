using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MoreModern7Zip
{
    internal static class Paths
    {
        public static string Work
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "7zIcons");
                Directory.CreateDirectory(p);
                return p;
            }
        }
        public static string AssetDir
        {
            get { string p = Path.Combine(Work, "assets"); Directory.CreateDirectory(p); return p; }
        }
        public static string SnapshotFile { get { return Path.Combine(Work, "filetype-icons-before.txt"); } }
    }

    internal static class Res
    {
        public static string Extract(string resName, string destRel)
        {
            string dest = Path.Combine(Paths.AssetDir, destRel);
            string dir = Path.GetDirectoryName(dest);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (!File.Exists(dest))
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
                {
                    if (s == null) throw new Exception("missing embedded resource: " + resName);
                    using (FileStream f = File.Create(dest)) s.CopyTo(f);
                }
            }
            return dest;
        }

        public static void ExtractAll()
        {
            foreach (string n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            {
                string rel;
                if (n.StartsWith("FI.")) rel = Path.Combine("fileicons", n.Substring(3));
                else if (n.StartsWith("TB48.")) rel = Path.Combine("toolbar48", n.Substring(5));
                else if (n.StartsWith("TB24.")) rel = Path.Combine("toolbar24", n.Substring(5));
                else if (n.StartsWith("PI.")) rel = Path.Combine("progicons", n.Substring(3));
                else if (n.StartsWith("RPI.")) rel = Path.Combine("restore-progicons", n.Substring(4));
                else if (n.StartsWith("RTB48.")) rel = Path.Combine("restore-toolbar48", n.Substring(6));
                else if (n.StartsWith("RTB24.")) rel = Path.Combine("restore-toolbar24", n.Substring(6));
                else continue;
                Extract(n, rel);
            }
        }

        public static string[] NamesStartingWith(string prefix)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceNames()
                .Where(n => n.StartsWith(prefix)).ToArray();
        }
    }

    internal static class SevenZip
    {
        // 7-Zip 安装时会把路径写进注册表，优先用它；读不到再退回标准安装目录。
        static string FromRegistry(RegistryKey hive, string subKey)
        {
            try
            {
                using (RegistryKey k = hive.OpenSubKey(subKey))
                {
                    if (k == null) return null;
                    object v = k.GetValue("Path");
                    if (v == null) return null;
                    string p = v.ToString().Trim().TrimEnd('\\');
                    if (p.Length > 0 && File.Exists(Path.Combine(p, "7zFM.exe"))) return p;
                }
            }
            catch { }
            return null;
        }

        public static string Detect()
        {
            string[] regKeys = new string[]
            {
                @"Software\7-Zip",
                @"SOFTWARE\7-Zip",
                @"SOFTWARE\WOW6432Node\7-Zip"
            };
            foreach (string sk in regKeys)
            {
                string p = FromRegistry(Registry.CurrentUser, sk);
                if (p != null) return p;
                p = FromRegistry(Registry.LocalMachine, sk);
                if (p != null) return p;
            }

            string[] cands = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "7-Zip"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\7-Zip")
            };
            foreach (string c in cands)
            {
                if (string.IsNullOrEmpty(c)) continue;
                try { if (File.Exists(Path.Combine(c, "7zFM.exe"))) return c; } catch { }
            }
            return "";
        }

        public static bool Valid(string dir)
        {
            try { return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "7zFM.exe")); }
            catch { return false; }
        }

        public static void CloseRunning()
        {
            foreach (string n in new string[] { "7zFM", "7zG" })
            {
                foreach (Process p in Process.GetProcessesByName(n))
                {
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
            }
            System.Threading.Thread.Sleep(400);
        }
    }

    internal static class Win32Res
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr BeginUpdateResourceW(string file, [MarshalAs(UnmanagedType.Bool)] bool del);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool UpdateResourceW(IntPtr h, IntPtr type, IntPtr name, ushort lang, byte[] data, int cb);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool EndUpdateResourceW(IntPtr h, [MarshalAs(UnmanagedType.Bool)] bool discard);
        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int ev, uint flags, IntPtr a, IntPtr b);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowW(string cls, string title);

        const ushort LANG = 0x0409;

        class Img { public int W; public int H; public int Bpp; public byte[] Data; }

        static List<Img> ReadIco(string path)
        {
            byte[] f = File.ReadAllBytes(path);
            int count = BitConverter.ToUInt16(f, 4);
            List<Img> list = new List<Img>();
            for (int i = 0; i < count; i++)
            {
                int off = 6 + i * 16;
                int w = f[off]; if (w == 0) w = 256;
                int h = f[off + 1]; if (h == 0) h = 256;
                int bpp = BitConverter.ToUInt16(f, off + 6);
                int size = BitConverter.ToInt32(f, off + 8);
                int dataOff = BitConverter.ToInt32(f, off + 12);
                byte[] d = new byte[size];
                Array.Copy(f, dataOff, d, 0, size);
                Img im = new Img(); im.W = w; im.H = h; im.Bpp = bpp; im.Data = d;
                list.Add(im);
            }
            return list;
        }

        static byte[] Scale32(byte[] src, int sw, int sh, int dw, int dh)
        {
            int srcStride = sw * 4;
            byte[] outDib = new byte[40 + dw * 4 * dh];
            BitConverter.GetBytes(40).CopyTo(outDib, 0);
            BitConverter.GetBytes(dw).CopyTo(outDib, 4);
            BitConverter.GetBytes(dh * 2).CopyTo(outDib, 8);
            BitConverter.GetBytes((short)1).CopyTo(outDib, 12);
            BitConverter.GetBytes((short)32).CopyTo(outDib, 14);
            BitConverter.GetBytes(dw * 4 * dh).CopyTo(outDib, 20);
            for (int y = 0; y < dh; y++)
            {
                int sy0 = y * sh / dh;
                int sy1 = Math.Max(sy0 + 1, (y + 1) * sh / dh);
                for (int x = 0; x < dw; x++)
                {
                    int sx0 = x * sw / dw;
                    int sx1 = Math.Max(sx0 + 1, (x + 1) * sw / dw);
                    double sumA = 0, sumR = 0, sumG = 0, sumB = 0;
                    int n = 0;
                    for (int sy = sy0; sy < sy1 && sy < sh; sy++)
                    {
                        int rowOff = 40 + (sh - 1 - sy) * srcStride;
                        for (int sx = sx0; sx < sx1 && sx < sw; sx++)
                        {
                            int p = rowOff + sx * 4;
                            double a = src[p + 3] / 255.0;
                            sumA += a; sumB += src[p] * a; sumG += src[p + 1] * a; sumR += src[p + 2] * a; n++;
                        }
                    }
                    int o = 40 + (dh - 1 - y) * dw * 4 + x * 4;
                    if (n == 0 || sumA <= 0.0001)
                    {
                        outDib[o] = 0; outDib[o + 1] = 0; outDib[o + 2] = 0; outDib[o + 3] = 0;
                    }
                    else
                    {
                        outDib[o] = (byte)Math.Min(255.0, Math.Round(sumB / sumA));
                        outDib[o + 1] = (byte)Math.Min(255.0, Math.Round(sumG / sumA));
                        outDib[o + 2] = (byte)Math.Min(255.0, Math.Round(sumR / sumA));
                        outDib[o + 3] = (byte)Math.Min(255.0, Math.Round(sumA * 255.0 / n));
                    }
                }
            }
            return outDib;
        }

        public static string PatchIconGroup(string exe, int groupId, string icoPath, int firstId)
        {
            int[] targets = new int[] { 16, 24, 32, 48, 64, 80, 128, 256 };
            List<Img> imgs = ReadIco(icoPath);
            if (imgs.Count == 0) return "empty ico";
            List<byte[]> outImgs = new List<byte[]>();
            List<int> outSizes = new List<int>();
            foreach (int target in targets)
            {
                Img best = null;
                foreach (Img im in imgs)
                    if (im.W >= target && im.H >= target && (best == null || im.W < best.W)) best = im;
                if (best == null) foreach (Img im in imgs) if (best == null || im.W > best.W) best = im;
                if (best == null) continue;
                byte[] data;
                if (best.Bpp == 32 && best.Data.Length >= 40) data = (best.W == target) ? best.Data : Scale32(best.Data, best.W, best.H, target, target);
                else { if (best.W != target) continue; data = best.Data; }
                outImgs.Add(data); outSizes.Add(target);
            }
            if (outImgs.Count == 0) return "no usable image";
            MemoryStream grp = new MemoryStream();
            BinaryWriter bw = new BinaryWriter(grp);
            bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)outImgs.Count);
            for (int i = 0; i < outImgs.Count; i++)
            {
                int s = outSizes[i];
                byte dim = (byte)(s >= 256 ? 0 : s);
                bw.Write(dim); bw.Write(dim); bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write(outImgs[i].Length); bw.Write((ushort)(firstId + i));
            }
            bw.Flush();
            byte[] gb = grp.ToArray();
            IntPtr h = BeginUpdateResourceW(exe, false);
            if (h == IntPtr.Zero) return "BeginUpdateResource failed err=" + Marshal.GetLastWin32Error();
            bool ok = true;
            for (int i = 0; i < outImgs.Count; i++)
                if (!UpdateResourceW(h, (IntPtr)3, (IntPtr)(firstId + i), LANG, outImgs[i], outImgs[i].Length)) ok = false;
            if (!UpdateResourceW(h, (IntPtr)14, (IntPtr)groupId, LANG, gb, gb.Length)) ok = false;
            int err = Marshal.GetLastWin32Error();
            bool end = EndUpdateResourceW(h, !ok);
            return (ok && end) ? ("ok images=" + outImgs.Count) : ("failed err=" + err);
        }

        public static string PatchBmp(string exe, int id, string bmpPath)
        {
            byte[] f = File.ReadAllBytes(bmpPath);
            int skip = (f.Length > 2 && f[0] == 66 && f[1] == 77) ? 14 : 0;
            if (f.Length - skip < 40) return "bmp too small";
            byte[] dib = new byte[f.Length - skip];
            Array.Copy(f, skip, dib, 0, dib.Length);
            IntPtr h = BeginUpdateResourceW(exe, false);
            if (h == IntPtr.Zero) return "BeginUpdateResource failed err=" + Marshal.GetLastWin32Error();
            bool ok = UpdateResourceW(h, (IntPtr)2, (IntPtr)id, LANG, dib, dib.Length);
            int err = Marshal.GetLastWin32Error();
            bool end = EndUpdateResourceW(h, !ok);
            return (ok && end) ? "ok" : ("failed err=" + err);
        }
    }

    internal static class FileTypeIcons
    {
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "bzip2", "bz2" }, { "gzip", "gz" }, { "taz", "tar" }, { "tbz", "bz2" },
            { "tbz2", "bz2" }, { "tgz", "gz" }, { "tpz", "gz" }, { "txz", "xz" }, { "tzst", "zst" }
        };

        public static List<string> ProgIds()
        {
            List<string> list = new List<string>();
            using (RegistryKey k = Registry.ClassesRoot)
                foreach (string n in k.GetSubKeyNames())
                    if (n.StartsWith("7-Zip.", StringComparison.OrdinalIgnoreCase)) list.Add(n);
            list.Sort();
            return list;
        }

        public static string ReadCurrent(string progId)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + progId + @"\DefaultIcon"))
            {
                if (k == null) return "";
                object v = k.GetValue("");
                return v == null ? "" : v.ToString();
            }
        }

        public static void WriteCurrent(string progId, string value)
        {
            string path = @"Software\Classes\" + progId + @"\DefaultIcon";
            if (string.IsNullOrEmpty(value))
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(path, false); } catch { }
                return;
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(path)) k.SetValue("", value);
        }

        public static void SaveSnapshotIfMissing(Action<string> log)
        {
            if (File.Exists(Paths.SnapshotFile)) return;
            StringBuilder sb = new StringBuilder();
            foreach (string p in ProgIds()) sb.AppendLine(p + "\t" + ReadCurrent(p));
            File.WriteAllText(Paths.SnapshotFile, sb.ToString(), Encoding.UTF8);
            log("已记录改动前的图标映射 -> " + Paths.SnapshotFile);
        }

        public static int Apply(string icoDir, Action<string> log)
        {
            SaveSnapshotIfMissing(log);
            int done = 0;
            List<string> missing = new List<string>();
            foreach (string progId in ProgIds())
            {
                string ext = progId.Substring(6);
                string ico = Path.Combine(icoDir, ext + ".ico");
                if (!File.Exists(ico) && Alias.ContainsKey(ext)) ico = Path.Combine(icoDir, Alias[ext] + ".ico");
                if (!File.Exists(ico)) { missing.Add(ext); continue; }
                WriteCurrent(progId, ico + ",0");
                done++;
            }
            if (missing.Count > 0) log("没有对应图标的后缀：" + string.Join(", ", missing.ToArray()));
            return done;
        }

        public static int Revert(Action<string> log)
        {
            if (!File.Exists(Paths.SnapshotFile)) { log("没有快照文件，跳过文件类型图标还原"); return 0; }
            int n = 0;
            foreach (string line in File.ReadAllLines(Paths.SnapshotFile, Encoding.UTF8))
            {
                if (line.Trim().Length == 0) continue;
                string[] parts = line.Split('\t');
                if (parts.Length < 2) continue;
                WriteCurrent(parts[0], parts[1]);
                n++;
            }
            return n;
        }
    }

    internal static class Theme
    {
        public static readonly string[] ButtonOrder = new string[] { "add", "extract", "test", "copy", "move", "delete", "info" };

        public static void Apply(string sevenZip, bool fileTypes, bool progIcon, bool toolbar, Action<string> log)
        {
            Res.ExtractAll();
            if (fileTypes)
            {
                int n = FileTypeIcons.Apply(Path.Combine(Paths.AssetDir, "fileicons"), log);
                log("文件类型图标：已写入 " + n + " 个 ProgID");
            }
            if (progIcon || toolbar)
            {
                SevenZip.CloseRunning();
                string fm = Path.Combine(sevenZip, "7zFM.exe");
                string gz = Path.Combine(sevenZip, "7zG.exe");
                if (progIcon)
                {
                    string pi = Path.Combine(Paths.AssetDir, "progicons");
                    log("程序图标 7zFM：" + Win32Res.PatchIconGroup(fm, 1, Path.Combine(pi, "7zFM.ico"), 2001));
                    log("程序图标 7zG ：" + Win32Res.PatchIconGroup(gz, 1, Path.Combine(pi, "7zG.ico"), 2001));
                }
                if (toolbar)
                {
                    int ok = 0;
                    for (int i = 0; i < ButtonOrder.Length; i++)
                    {
                        string b48 = Path.Combine(Paths.AssetDir, @"toolbar48\" + ButtonOrder[i] + ".bmp");
                        string b24 = Path.Combine(Paths.AssetDir, @"toolbar24\" + ButtonOrder[i] + ".bmp");
                        if (File.Exists(b48) && Win32Res.PatchBmp(fm, 100 + i, b48) == "ok") ok++;
                        if (File.Exists(b24) && Win32Res.PatchBmp(fm, 150 + i, b24) == "ok") ok++;
                    }
                    log("工具栏位图：已写入 " + ok + "/14");
                }
            }
            Win32Res.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        public static void Restore(string sevenZip, bool fileTypes, Action<string> log)
        {
            Res.ExtractAll();
            SevenZip.CloseRunning();
            string fm = Path.Combine(sevenZip, "7zFM.exe");
            string gz = Path.Combine(sevenZip, "7zG.exe");
            string rpi = Path.Combine(Paths.AssetDir, "restore-progicons");
            log("还原 7zFM 图标：" + Win32Res.PatchIconGroup(fm, 1, Path.Combine(rpi, "7zFM.ico"), 2001));
            log("还原 7zG  图标：" + Win32Res.PatchIconGroup(gz, 1, Path.Combine(rpi, "7zG.ico"), 2001));
            int ok = 0;
            for (int i = 0; i < ButtonOrder.Length; i++)
            {
                string b48 = Path.Combine(Paths.AssetDir, @"restore-toolbar48\" + ButtonOrder[i] + ".bmp");
                string b24 = Path.Combine(Paths.AssetDir, @"restore-toolbar24\" + ButtonOrder[i] + ".bmp");
                if (File.Exists(b48) && Win32Res.PatchBmp(fm, 100 + i, b48) == "ok") ok++;
                if (File.Exists(b24) && Win32Res.PatchBmp(fm, 150 + i, b24) == "ok") ok++;
            }
            log("还原工具栏：" + ok + "/14");
            if (fileTypes) log("还原文件类型图标：恢复 " + FileTypeIcons.Revert(log) + " 条注册表映射");
            Win32Res.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        public static string Refresh(bool restartExplorer, Action<string> log)
        {
            Win32Res.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            if (!restartExplorer) { log("已通知外壳刷新图标（未重启资源管理器）"); return "ok"; }
            log("正在重启资源管理器…");
            foreach (Process p in Process.GetProcessesByName("explorer")) { try { p.Kill(); } catch { } }
            System.Threading.Thread.Sleep(2500);
            try { Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")); } catch { }
            System.Threading.Thread.Sleep(3500);
            bool up = Win32Res.FindWindowW("Shell_TrayWnd", null) != IntPtr.Zero;
            log(up ? "资源管理器已重启，任务栏正常" : "警告：任务栏窗口未出现，请手动运行 explorer.exe");
            return up ? "ok" : "warn";
        }
    }

    internal static class Cli
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int processId);

        static void HookConsole()
        {
            if (!AttachConsole(-1)) return;
            try
            {
                StreamWriter so = new StreamWriter(Console.OpenStandardOutput());
                so.AutoFlush = true;
                Console.SetOut(so);
            }
            catch { }
        }

        public static int Run(string[] args)
        {
            HookConsole();
            string cliLog = Path.Combine(Paths.Work, "cli.log");
            Action<string> log = m =>
            {
                Console.WriteLine(m);
                try { File.AppendAllText(cliLog, m + Environment.NewLine, Encoding.UTF8); } catch { }
            };
            try { File.AppendAllText(cliLog, "=== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " :: " + string.Join(" ", args) + Environment.NewLine, Encoding.UTF8); } catch { }
            string sevenZip = SevenZip.Detect();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--path", StringComparison.OrdinalIgnoreCase)) sevenZip = args[i + 1];
            string mode = args[0].ToLowerInvariant();
            try
            {
                if (mode == "--status")
                {
                    log("7-Zip: " + (SevenZip.Valid(sevenZip) ? sevenZip : "(not found)"));
                    log("progids: " + FileTypeIcons.ProgIds().Count);
                    log("snapshot: " + (File.Exists(Paths.SnapshotFile) ? Paths.SnapshotFile : "(none)"));
                    log("log: " + cliLog);
                    return 0;
                }
                if (mode == "--refresh") { Theme.Refresh(false, log); return 0; }
                if (!SevenZip.Valid(sevenZip)) { log("7-Zip not found; use --path <dir>"); return 2; }
                if (mode == "--apply") { log("7-Zip: " + sevenZip); Theme.Apply(sevenZip, true, true, true, log); log("done"); return 0; }
                if (mode == "--restore") { log("7-Zip: " + sevenZip); Theme.Restore(sevenZip, true, log); log("done"); return 0; }
                log("usage: 7zIcons.exe [--apply|--restore|--refresh|--status] [--path <7-Zip dir>]");
                return 1;
            }
            catch (Exception ex)
            {
                log("ERROR: " + ex.Message);
                return 3;
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args != null && args.Length > 0) return Cli.Run(args);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }

    internal class MainForm : Form
    {
        readonly TextBox _path = new TextBox();
        readonly CheckBox _cbFile = new CheckBox();
        readonly CheckBox _cbProg = new CheckBox();
        readonly CheckBox _cbBar = new CheckBox();
        readonly TextBox _log = new TextBox();
        readonly Label _status = new Label();

        public MainForm()
        {
            Text = "7-Zip 图标美化 · MoreModern7Zip";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(660, 520);
            MinimumSize = new Size(660, 520);
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = Color.FromArgb(250, 250, 250);

            Label title = new Label();
            title.Text = "7-Zip 图标美化";
            title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(18, 14);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "文件类型图标 · 程序图标 · 工具栏图标   |   无需管理员权限，随时可还原";
            sub.ForeColor = Color.Gray;
            sub.AutoSize = true;
            sub.Location = new Point(20, 48);
            Controls.Add(sub);

            GroupBox gbPath = new GroupBox();
            gbPath.Text = "7-Zip 安装位置";
            gbPath.Location = new Point(18, 78);
            gbPath.Size = new Size(624, 62);
            Controls.Add(gbPath);

            _path.Location = new Point(14, 25);
            _path.Size = new Size(490, 25);
            _path.Text = SevenZip.Detect();
            gbPath.Controls.Add(_path);

            Button browse = new Button();
            browse.Text = "浏览…";
            browse.Location = new Point(514, 24);
            browse.Size = new Size(96, 27);
            browse.Click += (s, e) =>
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "选择 7-Zip 安装目录（内含 7zFM.exe）";
                    if (Directory.Exists(_path.Text)) d.SelectedPath = _path.Text;
                    if (d.ShowDialog() == DialogResult.OK) _path.Text = d.SelectedPath;
                }
            };
            gbPath.Controls.Add(browse);

            GroupBox gbOpt = new GroupBox();
            gbOpt.Text = "要修改的项目";
            gbOpt.Location = new Point(18, 150);
            gbOpt.Size = new Size(624, 62);
            Controls.Add(gbOpt);

            _cbFile.Text = "文件类型图标（30 种压缩包后缀）";
            _cbFile.Checked = true;
            _cbFile.AutoSize = true;
            _cbFile.Location = new Point(16, 26);
            gbOpt.Controls.Add(_cbFile);

            _cbProg.Text = "程序图标（7zFM / 7zG）";
            _cbProg.Checked = true;
            _cbProg.AutoSize = true;
            _cbProg.Location = new Point(270, 26);
            gbOpt.Controls.Add(_cbProg);

            _cbBar.Text = "工具栏图标";
            _cbBar.Checked = true;
            _cbBar.AutoSize = true;
            _cbBar.Location = new Point(490, 26);
            gbOpt.Controls.Add(_cbBar);

            int x = 18;
            Button bApply = MakeButton("应用主题", x, 224, 140, Color.FromArgb(0, 120, 212), Color.White);
            bApply.Click += (s, e) => RunApply();
            x += 150;
            Button bRefresh = MakeButton("刷新图标", x, 224, 110, Color.White, Color.Black);
            bRefresh.Click += (s, e) => RunRefresh();
            x += 120;
            Button bRestore = MakeButton("还原原版", x, 224, 110, Color.White, Color.Black);
            bRestore.Click += (s, e) => RunRestore();
            x += 120;
            Button bAbout = MakeButton("关于 / 说明", x, 224, 120, Color.White, Color.Black);
            bAbout.Click += (s, e) => ShowAbout();

            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.Location = new Point(18, 270);
            _log.Size = new Size(624, 210);
            _log.BackColor = Color.White;
            _log.Font = new Font("Consolas", 9f);
            Controls.Add(_log);

            _status.Text = "就绪";
            _status.AutoSize = true;
            _status.ForeColor = Color.DimGray;
            _status.Location = new Point(18, 490);
            Controls.Add(_status);

            Append("欢迎使用 7-Zip 图标美化工具。");
            if (SevenZip.Valid(_path.Text)) Append("已找到 7-Zip：" + _path.Text);
            else Append("没有自动找到 7-Zip，请点“浏览…”指定目录。");
        }

        Button MakeButton(string text, int x, int y, int w, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 34);
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatStyle = FlatStyle.System;
            Controls.Add(b);
            return b;
        }

        void Append(string line)
        {
            _log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line + Environment.NewLine);
        }

        void SetBusy(bool busy, string status)
        {
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            foreach (Control c in Controls)
                if (c is Button) c.Enabled = !busy;
            _status.Text = status;
            Application.DoEvents();
        }

        void RunApply()
        {
            string dir = _path.Text.Trim();
            if (!SevenZip.Valid(dir)) { MessageBox.Show(this, "这个目录里找不到 7zFM.exe。\n请确认 7-Zip 安装位置。", "路径无效", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            bool any = _cbFile.Checked || _cbProg.Checked || _cbBar.Checked;
            if (!any) { MessageBox.Show(this, "至少要勾选一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            SetBusy(true, "正在应用…");
            try
            {
                Theme.Apply(dir, _cbFile.Checked, _cbProg.Checked, _cbBar.Checked, Append);
                Append("应用完成。若资源管理器里图标没变，点“刷新图标”。");
                _status.Text = "应用完成";
                MessageBox.Show(this, "主题已应用。\n\n如果资源管理器里图标没变，点“刷新图标”。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { Append("错误：" + ex.Message); MessageBox.Show(this, ex.Message, "出错了", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { SetBusy(false, _status.Text); }
        }

        void RunRestore()
        {
            string dir = _path.Text.Trim();
            if (!SevenZip.Valid(dir)) { MessageBox.Show(this, "这个目录里找不到 7zFM.exe。", "路径无效", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "将把 7-Zip 还原成出厂外观（程序图标 + 工具栏 + 文件类型图标）。继续？", "确认还原", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            SetBusy(true, "正在还原…");
            try
            {
                Theme.Restore(dir, true, Append);
                Append("还原完成。");
                _status.Text = "已还原";
                MessageBox.Show(this, "已还原成原版外观。\n图标未刷新的话点“刷新图标”。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { Append("错误：" + ex.Message); MessageBox.Show(this, ex.Message, "出错了", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { SetBusy(false, _status.Text); }
        }

        void RunRefresh()
        {
            if (MessageBox.Show(this, "刷新图标会重启资源管理器：\n已打开的文件夹窗口会关掉，正在运行的程序不受影响。\n\n继续？", "刷新图标", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                Append("仅发送外壳刷新通知（不重启资源管理器）");
                Win32Res.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            SetBusy(true, "正在刷新…");
            try { Theme.Refresh(true, Append); _status.Text = "已刷新"; }
            catch (Exception ex) { Append("错误：" + ex.Message); }
            finally { SetBusy(false, _status.Text); }
        }

        void ShowAbout()
        {
            string msg =
                "7zIcons  v1.0.0\r\n\r\n" +
                "· 文件类型图标：30 种压缩包后缀（写 HKCU 注册表，不改 7z.dll）\r\n" +
                "· 程序图标：7zFM.exe / 7zG.exe 资源组\r\n" +
                "· 工具栏图标：7zFM.exe 位图资源 #100-106 / #150-156\r\n\r\n" +
                "数据目录：" + Paths.Work + "\r\n" +
                "命令行：7zIcons.exe --apply | --restore | --refresh | --status [--path 目录]";
            MessageBox.Show(this, msg, "关于", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
