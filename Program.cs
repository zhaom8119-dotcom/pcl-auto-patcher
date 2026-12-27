using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows.Forms;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace PclAutoPatcher
{
    // Options: --no-launch  patch only      --quiet  no message boxes
    //          --restore    put the newest matching original back
    //          --en         English messages (Chinese is the default)
    // Exit codes: 0 = patched / already patched / restored, 1 = failed (PCL left unchanged)
    static class Program
    {
        const string ExeName = "Plain Craft Launcher 2.exe";
        static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
        static readonly string Exe = Path.Combine(Dir, ExeName);
        static bool quiet, english;

        // Chinese is the default language; --en switches to English.
        internal static string T(string zh, string en) => english ? en : zh;

        [STAThread]
        static int Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                if (new AssemblyName(e.Name).Name != "Mono.Cecil") return null;
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mono.Cecil.dll"))
                using (var ms = new MemoryStream()) { stream.CopyTo(ms); return Assembly.Load(ms.ToArray()); }
            };
            quiet = args.Contains("--quiet");
            english = args.Contains("--en");
            try { return Run(args.Contains("--restore"), !args.Contains("--no-launch")); }
            catch (Exception ex)
            {
                Log("FAILED: " + ex);
                Show(ex.Message + T("\n\nPCL 未被改动。", "\n\nPCL was not changed."), MessageBoxIcon.Error);
                return 1;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Run(bool restore, bool launch)
        {
            if (!File.Exists(Exe)) throw new Exception(T("请把本程序放到“" + ExeName + "”所在的文件夹。", "Put this program in the same folder as \"" + ExeName + "\"."));
            bool running = IsPclRunning();
            CleanUp();
            if (restore) { Restore(running); return 0; }

            string temp = Exe + ".patching";
            bool changed;
            try
            {
                int count = Patcher.Patch(Exe, temp);
                changed = count > 0;
                if (changed)
                {
                    string version = FileVersionInfo.GetVersionInfo(Exe).FileVersion;
                    string backup = Swap(temp, version);
                    Log("Patched " + version + " (" + count + " checks). Original: " + Path.GetFileName(backup));
                }
                else Log("Already patched.");
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }

            if (running)
            {
                Show(changed ? T("补丁已应用。请关闭当前的 PCL 窗口并重新打开，即可使用下载功能。", "PCL is patched. Close the open PCL window and start it again to use downloads.")
                             : T("PCL 已经打过补丁。如果仍然无法下载，请关闭当前的 PCL 窗口并重新打开。", "PCL is already patched. If downloads are still blocked, close the open PCL window and start it again."), MessageBoxIcon.Information);
                return 0;
            }
            if (launch) Process.Start(new ProcessStartInfo(Exe) { WorkingDirectory = Dir, UseShellExecute = true });
            return 0;
        }

        // A running exe can be renamed but not overwritten, so the original is always moved aside.
        static string Swap(string replacement, string version)
        {
            string hash = Hash(Exe), backup = null, aside;
            for (int n = 1; backup == null; n++)
            {
                string candidate = Path.Combine(Dir, "Plain Craft Launcher 2.original-" + version + (n == 1 ? "" : "-" + n) + ".exe.bak");
                if (!File.Exists(candidate) || Hash(candidate) == hash) backup = candidate;
            }
            aside = File.Exists(backup) ? Exe + ".old-" + Guid.NewGuid().ToString("N") : backup;
            Replace(replacement, aside);
            CleanUp();
            return backup;
        }

        static void Replace(string replacement, string aside)
        {
            File.Move(Exe, aside);
            try { File.Move(replacement, Exe); }
            catch { File.Move(aside, Exe); throw; }
        }

        static void Restore(bool running)
        {
            string version = FileVersionInfo.GetVersionInfo(Exe).FileVersion;
            string backup = Directory.GetFiles(Dir, "Plain Craft Launcher 2.original-" + version + "*.exe.bak")
                .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (backup == null) throw new Exception(T("没有找到版本 " + version + " 的原版备份。", "No original of version " + version + " was found."));
            string temp = Exe + ".patching";
            try { File.Copy(backup, temp, true); Replace(temp, Exe + ".old-" + Guid.NewGuid().ToString("N")); CleanUp(); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            Log("Restored " + Path.GetFileName(backup));
            Show(T("已恢复原版 PCL " + version + "。" + (running ? "请重新启动 PCL。" : ""), "The original PCL " + version + " is back." + (running ? " Restart PCL to use it." : "")), MessageBoxIcon.Information);
        }

        // Only removes this tool's own moved-aside copies; one still in use is left for next time.
        static void CleanUp()
        {
            foreach (var f in Directory.GetFiles(Dir, ExeName + ".old-*"))
                try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        static bool IsPclRunning()
        {
            foreach (var p in Process.GetProcesses())
                try { if (p.MainModule.FileName.StartsWith(Path.Combine(Dir, "Plain Craft Launcher 2."), StringComparison.OrdinalIgnoreCase)) return true; }
                catch { } // system processes cannot be inspected
            return false;
        }

        static string Hash(string file)
        {
            using (var sha = SHA256.Create()) using (var f = File.OpenRead(file)) return BitConverter.ToString(sha.ComputeHash(f));
        }

        static void Log(string text)
        {
            try { File.AppendAllText(Path.Combine(Dir, "PCL Auto Patcher.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        static void Show(string text, MessageBoxIcon icon)
        {
            if (!quiet) MessageBox.Show(text, T("PCL 自动补丁", "PCL Auto Patcher"), MessageBoxButtons.OK, icon);
        }
    }

    static class Patcher
    {
        const string BlockedText = "不再提供 MC 下载功能";

        // Writes a patched copy and returns how many checks were removed; 0 means already patched (nothing written).
        public static int Patch(string source, string destination)
        {
            var changed = new List<string>();
            using (var resolver = new EmbeddedResolver())
            using (var asm = AssemblyDefinition.ReadAssembly(source, new ReaderParameters { AssemblyResolver = resolver }))
            {
                resolver.Load(asm);
                var methods = Methods(asm);
                var page = methods.Where(m => Key(m) == "PCL.PageDownloadInstall::LoaderInit").ToList();
                var pack = methods.Where(m => Key(m) == "PCL.ModModpack::ModpackInstall").ToList();
                bool gated = page.Any(HasGate) && pack.Any(HasGate);
                if (!gated)
                {
                    bool blockCodeLeft = pack.Any(HasBlockedText) && page.Any(m => m.Body.Instructions.Any(i => (i.Operand as FieldReference)?.Name == "DlClientListLoader"));
                    if (blockCodeLeft && !page.Any(HasGate) && !pack.Any(HasGate)) return 0;
                    throw new Exception(Program.T("此 PCL 版本（" + asm.Name.Version + "）限制下载的方式无法识别，暂不支持。", "This PCL version (" + asm.Name.Version + ") blocks downloads in a way this patcher does not know."));
                }
                foreach (var m in methods.Where(IsDownloadMethod))
                    foreach (var i in m.Body.Instructions.Where(IsGate).ToList())
                    {
                        i.OpCode = OpCodes.Ldc_I4_1; i.Operand = null; // "allowed" instead of asking for a developer key
                        changed.Add(Key(m));
                    }
                asm.Write(destination);
            }
            Verify(source, destination, changed.Count);
            return changed.Count;
        }

        // Developer-key checks anywhere else are deliberately left alone.
        static bool IsDownloadMethod(MethodDefinition m)
        {
            switch (Key(m))
            {
                case "PCL.PageDownloadInstall::LoaderInit":
                case "PCL.ModModpack::ModpackInstall":
                case "PCL.PageDownloadModify::LoadInstanceFinished":
                case "PCL.PageDownloadResourceDetail::InitializeStackResourceVersions": return true;
                default: return HasBlockedText(m);
            }
        }

        static void Verify(string source, string patched, int expected)
        {
            using (var a = AssemblyDefinition.ReadAssembly(source))
            using (var b = AssemblyDefinition.ReadAssembly(patched))
            {
                var x = Methods(a); var y = Methods(b);
                bool ok = x.Count == y.Count; int differences = 0;
                for (int k = 0; ok && k < x.Count; k++)
                {
                    var p = x[k].Body.Instructions; var q = y[k].Body.Instructions;
                    ok = x[k].FullName == y[k].FullName && p.Count == q.Count;
                    for (int j = 0; ok && j < p.Count; j++)
                        if (p[j].OpCode != q[j].OpCode) { differences++; ok = IsGate(p[j]) && q[j].OpCode == OpCodes.Ldc_I4_1; }
                }
                if (!ok || differences != expected) throw new Exception(Program.T("打补丁后的文件未通过检查。", "The patched file did not pass its check."));
            }
        }

        static bool IsGate(Instruction i) =>
            i.OpCode == OpCodes.Call && i.Operand is MethodReference r && r.Name == "get_HasDeveloperKey" && r.DeclaringType.FullName == "PCL.ModSecret";
        static bool HasGate(MethodDefinition m) => m.Body.Instructions.Any(IsGate);
        static bool HasBlockedText(MethodDefinition m) => m.Body.Instructions.Any(i => i.Operand is string s && s.Contains(BlockedText));
        static string Key(MethodDefinition m) => m.DeclaringType.FullName + "::" + m.Name;
        static List<MethodDefinition> Methods(AssemblyDefinition a) => a.MainModule.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).ToList();
    }

    // PCL carries its libraries inside its own resources.
    sealed class EmbeddedResolver : DefaultAssemblyResolver
    {
        readonly Dictionary<string, byte[]> data = new Dictionary<string, byte[]>();
        readonly Dictionary<string, AssemblyDefinition> cache = new Dictionary<string, AssemblyDefinition>();
        public void Load(AssemblyDefinition host)
        {
            foreach (var r in host.MainModule.Resources.OfType<EmbeddedResource>().Where(r => r.Name == "PCL.Resources.resources"))
                using (var reader = new ResourceReader(r.GetResourceStream()))
                    foreach (System.Collections.DictionaryEntry e in reader)
                        if (e.Value is byte[] bytes) data[(string)e.Key] = bytes;
        }
        public override AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            if (cache.TryGetValue(name.Name, out var found)) return found;
            if (data.TryGetValue(name.Name, out var bytes))
                return cache[name.Name] = AssemblyDefinition.ReadAssembly(new MemoryStream(bytes), new ReaderParameters { AssemblyResolver = this });
            return base.Resolve(name);
        }
    }
}
