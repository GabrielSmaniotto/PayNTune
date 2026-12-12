// Pay 'n' Tune (antigo Otimizador de Jogos) - programa nativo Windows (WinForms / .NET Framework 4.x)
// Este arquivo: modelo, utilidades de sistema e catalogo de otimizacoes. Interface: Ui.cs
// Compilar com build.ps1. Requer administrador (manifesto).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OtimizadorJogos
{
    // ------------------------------------------------------------------ modelo
    class Op
    {
        public string Category, Title, Desc;
        public bool Reboot;
        public bool On = true;
        public bool Risky;   // reduz seguranca: pede confirmacao extra
        public Action<Log> Apply;
        public Action<Log> Restore; // null = acao unica, sem restauracao
    }

    class Log
    {
        readonly Action<string, Color> sink;
        readonly StreamWriter file;
        public readonly string FilePath;
        public int Errors, Warnings;

        public Log(Action<string, Color> sink, string path)
        {
            this.sink = sink;
            FilePath = path;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                file = new StreamWriter(path, false, new UTF8Encoding(true));
                file.AutoFlush = true;
            }
            catch { file = null; }
        }

        void W(string tag, string s, Color c)
        {
            sink(s, c);
            if (file != null) try { file.WriteLine(DateTime.Now.ToString("HH:mm:ss") + " " + tag + " " + s); } catch { }
        }
        public void Head(string s) { W("===", s, Color.FromArgb(255, 92, 170)); }
        public void Info(string s) { W("   ", s, Color.Gainsboro); }
        public void Ok(string s)   { W("OK ", "  ✔ " + s, Color.FromArgb(152, 195, 121)); }
        public void Warn(string s) { Warnings++; W("!! ", "  ⚠ " + s, Color.FromArgb(229, 192, 123)); }
        public void Err(string s)  { Errors++; W("ERR", "  ✖ " + s, Color.FromArgb(224, 108, 117)); }
        public void Cmd(string s)  { W(">  ", "  > " + s, Color.FromArgb(198, 120, 221)); }
        public void Dim(string s)  { W("   ", "    " + s, Color.FromArgb(128, 133, 145)); }
        public void Close() { if (file != null) try { file.Dispose(); } catch { } }
    }

    // ------------------------------------------------------------------ utilidades de sistema
    static class Sys
    {
        public static readonly RegistryKey LM = Registry.LocalMachine;
        public static readonly RegistryKey CU = Registry.CurrentUser;
        const RegistryValueKind DW = RegistryValueKind.DWord;

        static string Hive(RegistryKey r) { return r == LM ? "HKLM" : "HKCU"; }

        static string Fmt(object v)
        {
            if (v is int) { int i = (int)v; return i == -1 ? "0xFFFFFFFF" : i.ToString(); }
            if (v is byte[]) return BitConverter.ToString((byte[])v);
            return "\"" + v + "\"";
        }

        public static void RSet(Log l, RegistryKey root, string path, string name, object val, RegistryValueKind kind)
        {
            try
            {
                using (var k = root.CreateSubKey(path)) k.SetValue(name, val, kind);
                l.Ok("[Registro] " + Hive(root) + "\\" + path + "  " + name + " = " + Fmt(val));
            }
            catch (Exception ex) { l.Err("[Registro] " + Hive(root) + "\\" + path + "  " + name + ": " + ex.Message); }
        }
        public static void RSet(Log l, RegistryKey root, string path, string name, int val) { RSet(l, root, path, name, val, DW); }
        public static void RStr(Log l, RegistryKey root, string path, string name, string val) { RSet(l, root, path, name, val, RegistryValueKind.String); }

        public static void RDel(Log l, RegistryKey root, string path, string name)
        {
            try
            {
                using (var k = root.OpenSubKey(path, true))
                {
                    if (k != null && k.GetValue(name) != null)
                    {
                        k.DeleteValue(name, false);
                        l.Ok("[Registro] removido " + Hive(root) + "\\" + path + "  " + name + " (volta ao padrão)");
                    }
                    else l.Dim("[Registro] " + name + " já está no padrão");
                }
            }
            catch (Exception ex) { l.Err("[Registro] " + name + ": " + ex.Message); }
        }

        public static int Run(Log l, string exe, string args, out string output, bool echo = true)
        {
            l.Cmd(exe + " " + args);
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
            };
            try
            {
                var enc = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                psi.StandardOutputEncoding = enc; psi.StandardErrorEncoding = enc;
            }
            catch { }
            try
            {
                using (var p = Process.Start(psi))
                {
                    var errTask = p.StandardError.ReadToEndAsync();
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    output = o + "\n" + errTask.Result;
                    if (echo)
                        foreach (var line in output.Split('\n'))
                        {
                            var t = line.Trim();
                            if (t.Length > 0) l.Dim(t);
                        }
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { output = ""; l.Err("Falha ao executar " + exe + ": " + ex.Message); return -1; }
        }
        public static int Run(Log l, string exe, string args) { string o; return Run(l, exe, args, out o); }

        // ---- servicos
        static bool SvcExists(string n)
        {
            using (var k = LM.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + n)) return k != null;
        }
        static string ModeName(string m)
        {
            switch (m) { case "auto": return "Automático"; case "delayed-auto": return "Automático (atraso)"; case "demand": return "Manual"; case "disabled": return "Desativado"; }
            return m;
        }
        public static void Svc(Log l, string n, string mode)
        {
            if (!SvcExists(n)) { l.Dim("Serviço " + n + " não existe neste PC - ignorado"); return; }
            if (mode == "disabled" || mode == "demand")
            {
                try
                {
                    using (var sc = new ServiceController(n))
                        if (sc.Status != ServiceControllerStatus.Stopped)
                        {
                            l.Info("  Parando " + n + "...");
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                        }
                }
                catch (Exception ex) { l.Warn(n + " não parou agora (" + ex.Message.Trim() + ") - para de vez após reiniciar"); }
            }
            string o;
            int rc = Run(l, "sc.exe", "config \"" + n + "\" start= " + mode, out o, false);
            if (rc == 0) l.Ok("Serviço " + n + " → " + ModeName(mode));
            else l.Err("Falha ao configurar " + n + " (código " + rc + "): " + o.Trim());
            if (rc == 0 && (mode == "auto" || mode == "delayed-auto"))
                try { using (var sc = new ServiceController(n)) if (sc.Status == ServiceControllerStatus.Stopped) sc.Start(); } catch { }
        }
        // Para um servico sem mudar o tipo de inicializacao (ex.: instancias por usuario como cbdhsvc_xxxx)
        public static void StopOnly(Log l, string n)
        {
            try
            {
                using (var sc = new ServiceController(n))
                    if (sc.Status != ServiceControllerStatus.Stopped)
                    {
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                        l.Ok("Serviço " + n + " parado");
                    }
            }
            catch (Exception ex) { l.Warn(n + " não parou agora (" + ex.Message.Trim() + ") - para de vez após reiniciar"); }
        }

        public static IEnumerable<string> SvcLike(string prefix)
        {
            using (var k = LM.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                return k.GetSubKeyNames().Where(x => x.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        // ---- tarefas agendadas
        public static void Task(Log l, string t, bool enable)
        {
            string o;
            int rc = Run(l, "schtasks.exe", "/Change /TN \"" + t + "\" " + (enable ? "/Enable" : "/Disable"), out o, false);
            if (rc == 0) l.Ok("Tarefa " + (enable ? "reativada" : "desativada") + ": " + t);
            else l.Dim("Tarefa não existe neste PC: " + t);
        }

        // ---- ponto de restauracao
        public static bool RestorePoint(Log l, string desc)
        {
            const string k = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
            RSet(l, LM, k, "SystemRestorePointCreationFrequency", 0);
            string drive = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:") + "\\";
            string ps = "try { Enable-ComputerRestore -Drive '" + drive + "' -ErrorAction Stop; " +
                        "Checkpoint-Computer -Description '" + desc + "' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; exit 0 } " +
                        "catch { Write-Output $_.Exception.Message; exit 1 }";
            l.Info("  Criando ponto de restauração (pode levar até 1 minuto)...");
            int rc = Run(l, "powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"");
            try { using (var key = LM.OpenSubKey(k, true)) key.DeleteValue("SystemRestorePointCreationFrequency", false); } catch { }
            if (rc == 0) l.Ok("Ponto de restauração criado: \"" + desc + "\"");
            else l.Err("Não foi possível criar o ponto de restauração.");
            return rc == 0;
        }

        // ---- processos / arquivos
        public static void Kill(Log l, string name)
        {
            var ps = Process.GetProcessesByName(name);
            if (ps.Length == 0) { l.Dim(name + ": não está rodando"); return; }
            int n = 0;
            foreach (var p in ps) try { p.Kill(); n++; } catch { }
            l.Ok(name + ": " + n + " processo(s) fechado(s)");
        }

        public static void CleanDir(Log l, string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            int ok = 0, busy = 0;
            var di = new DirectoryInfo(dir);
            l.Info("  Limpando " + dir);
            foreach (var f in di.GetFiles())
                try { f.Attributes = FileAttributes.Normal; f.Delete(); ok++; } catch { busy++; }
            foreach (var d in di.GetDirectories())
                try
                {
                    if ((d.Attributes & FileAttributes.ReparsePoint) != 0) d.Delete(false); // so o link, nunca o destino
                    else d.Delete(true);
                    ok++;
                }
                catch { busy++; }
            l.Ok(dir + ": " + ok + " item(ns) removido(s)" + (busy > 0 ? ", " + busy + " em uso (mantidos)" : ""));
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint param, int[] vparam, uint winIni);
        public static void Mouse(Log l, int t1, int t2, int speed)
        {
            bool ok = SystemParametersInfo(0x0004 /*SPI_SETMOUSE*/, 0, new[] { t1, t2, speed }, 0x01 | 0x02);
            if (ok) l.Ok("Mouse: MouseSpeed=" + speed + ", Threshold1=" + t1 + ", Threshold2=" + t2 + " (aplicado na hora)");
            else l.Err("Falha ao ajustar o mouse (erro " + Marshal.GetLastWin32Error() + ")");
        }

        // ---- limpeza de memoria RAM (mesma tecnica do RAMMap / ISLC)
        [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int infoClass, ref int info, int length);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetSystemFileCacheSize(IntPtr min, IntPtr max, int flags);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string system, string name, out long luid);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TokenPriv state, int len, IntPtr prev, IntPtr retLen);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TokenPriv { public int Count; public long Luid; public int Attr; }

        static bool EnablePrivilege(string name)
        {
            IntPtr tok;
            if (!OpenProcessToken(Process.GetCurrentProcess().Handle, 0x0020 | 0x0008, out tok)) return false;
            try
            {
                var tp = new TokenPriv { Count = 1, Attr = 0x2 };
                if (!LookupPrivilegeValue(null, name, out tp.Luid)) return false;
                return AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
            }
            finally { CloseHandle(tok); }
        }

        static long Counter(string name)
        {
            try { using (var pc = new PerformanceCounter("Memory", name, true)) return (long)pc.NextValue(); } catch { return -1; }
        }

        static void MemReport(Log l, string when)
        {
            long free = Counter("Free & Zero Page List Bytes");
            long standby = Counter("Standby Cache Normal Priority Bytes") + Counter("Standby Cache Reserve Bytes") + Counter("Standby Cache Core Bytes");
            long modified = Counter("Modified Page List Bytes");
            double avail = new Microsoft.VisualBasic.Devices.ComputerInfo().AvailablePhysicalMemory / 1048576.0;
            if (free >= 0)
                l.Info("  " + when + ": livre " + (free / 1048576) + " MB  •  cache em espera (standby) " + (standby / 1048576) + " MB  •  modificada " + (modified / 1048576) + " MB");
            else
                l.Info("  " + when + ": disponível " + Math.Round(avail) + " MB");
        }

        public static void PurgeRam(Log l)
        {
            MemReport(l, "Antes ");
            if (!EnablePrivilege("SeProfileSingleProcessPrivilege")) l.Warn("Sem o privilégio SeProfileSingleProcessPrivilege");
            if (!EnablePrivilege("SeIncreaseQuotaPrivilege")) l.Warn("Sem o privilégio SeIncreaseQuotaPrivilege");

            // 1) cache de arquivos do sistema
            if (SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0)) l.Ok("Cache de arquivos do sistema esvaziado");
            else l.Warn("Cache de arquivos: erro " + Marshal.GetLastWin32Error());

            // 2) SystemMemoryListInformation (80): 2=esvaziar working sets, 3=gravar lista modificada, 4=limpar lista em espera
            var steps = new[] {
                new KeyValuePair<int, string>(2, "Memória ociosa dos programas devolvida ao sistema (working sets)"),
                new KeyValuePair<int, string>(3, "Lista de páginas modificadas gravada"),
                new KeyValuePair<int, string>(4, "Cache em espera (standby list) limpo") };
            foreach (var s in steps)
            {
                int cmd = s.Key;
                int st = NtSetSystemInformation(80, ref cmd, 4);
                if (st == 0) l.Ok(s.Value);
                else l.Err(s.Value + " - falhou (NTSTATUS 0x" + st.ToString("X8") + ")");
            }
            Thread.Sleep(500);
            MemReport(l, "Depois");
        }

        public static string SysInfo()
        {
            var parts = new List<string>();
            try { using (var k = LM.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) parts.Add(((string)k.GetValue("ProcessorNameString")).Trim()); } catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    // ignora adaptadores virtuais (Parsec, Microsoft Basic, etc.) e prefere a placa real
                    var names = s.Get().Cast<ManagementObject>().Select(m => (string)m["Name"]).Where(n => !string.IsNullOrEmpty(n)).ToList();
                    var real = names.FirstOrDefault(n => Regex.IsMatch(n, "NVIDIA|GeForce|Radeon|Arc", RegexOptions.IgnoreCase))
                               ?? names.FirstOrDefault(n => !Regex.IsMatch(n, "Virtual|Parsec|Basic|Remote|Mirror", RegexOptions.IgnoreCase))
                               ?? names.FirstOrDefault();
                    if (real != null) parts.Add(real);
                }
            }
            catch { }
            try { parts.Add(Math.Round(new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory / 1073741824.0) + " GB RAM"); } catch { }
            try { parts.Add(Process.GetProcesses().Length + " processos rodando"); } catch { }
            return string.Join("   •   ", parts);
        }
    }

    // ------------------------------------------------------------------ catalogo de otimizacoes
    static class Ops
    {
        public const string RamTitle = "Limpar memória RAM (cache em espera)";
        const string ULT = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        const string BAL = "381b4222-f694-41f0-9685-ff5bb260df2e";
        const string GUIDRX = "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";
        const string MM = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        const string IFACES = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
        const string CDM = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string APPROVED = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        // servico -> modo padrao do Windows (usado no Restaurar)
        static readonly string[,] SvcNonEssential = {
            {"PcaSvc","auto"}, {"InventorySvc","auto"}, {"wuqisvc","demand"}, {"CDPSvc","auto"},
            {"MapsBroker","delayed-auto"}, {"lfsvc","demand"}, {"RetailDemo","demand"}, {"Fax","demand"},
            {"WerSvc","demand"}, {"diagsvc","demand"}, {"WMPNetworkSvc","demand"}, {"PhoneSvc","demand"},
            {"wisvc","demand"}, {"SEMgrSvc","demand"}, {"WpcMonSvc","demand"} };
        static readonly string[,] SvcDiag = { {"DPS","auto"}, {"WdiSystemHost","demand"}, {"WdiServiceHost","demand"}, {"TrkWks","auto"} };
        static readonly string[,] SvcTelemetry = { {"DiagTrack","auto"}, {"dmwappushservice","demand"} };

        static readonly string[] Tasks = {
            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp",
            @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
            @"\Microsoft\Windows\Application Experience\StartupAppTask",
            @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
            @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
            @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
            @"\Microsoft\Windows\Feedback\Siuf\DmClient",
            @"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
            @"\Microsoft\Windows\Windows Error Reporting\QueueReporting",
            @"\Microsoft\Windows\Maps\MapsUpdateTask",
            @"\Microsoft\Windows\Maps\MapsToastTask",
            @"\Microsoft\Windows\Autochk\Proxy" };

        static void SvcSet(Log l, string[,] list, bool restore)
        {
            for (int i = 0; i < list.GetLength(0); i++) Sys.Svc(l, list[i, 0], restore ? list[i, 1] : "disabled");
        }

        static List<string> ActiveIfaces(bool all)
        {
            var r = new List<string>();
            using (var root = Sys.LM.OpenSubKey(IFACES))
                foreach (var n in root.GetSubKeyNames())
                    using (var k = root.OpenSubKey(n))
                    {
                        if (all) { r.Add(n); continue; }
                        var dhcp = k.GetValue("DhcpIPAddress") as string;
                        var ip = k.GetValue("IPAddress") as string[];
                        bool active = (!string.IsNullOrEmpty(dhcp) && dhcp != "0.0.0.0") ||
                                      (ip != null && ip.Any(x => !string.IsNullOrEmpty(x) && x != "0.0.0.0"));
                        if (active) r.Add(n);
                    }
            return r;
        }

        static List<string> StartupNames()
        {
            var r = new List<string>();
            using (var k = Sys.CU.OpenSubKey(RUN))
                if (k != null)
                    foreach (var n in k.GetValueNames())
                        if (n.StartsWith("MicrosoftEdgeAutoLaunch", StringComparison.OrdinalIgnoreCase) ||
                            n.Equals("Opera GX Browser Assistant", StringComparison.OrdinalIgnoreCase))
                            r.Add(n);
            return r;
        }

        static void PowerPlan(Log l)
        {
            string o;
            Sys.Run(l, "powercfg.exe", "/list", out o);
            string guid = null;
            foreach (var line in o.Split('\n'))
            {
                var m = Regex.Match(line, GUIDRX);
                if (m.Success && (line.IndexOf(ULT, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  Regex.IsMatch(line, "Ultimate|Desempenho M.ximo", RegexOptions.IgnoreCase)))
                { guid = m.Value; break; }
            }
            if (guid == null)
            {
                l.Info("  Plano Desempenho Máximo não existe, criando...");
                Sys.Run(l, "powercfg.exe", "-duplicatescheme " + ULT, out o);
                var m = Regex.Match(o, GUIDRX);
                if (m.Success) guid = m.Value;
            }
            if (guid == null) { l.Err("Não foi possível obter o plano Desempenho Máximo."); return; }
            string[][] s = {
                new[] { "2a737441-1930-4402-8d77-b2bebba308a3", "48e6b7a6-50f5-4782-a5d4-53bb8f07e226", "0",   "Suspensão seletiva USB: desligada" },
                new[] { "501a4d13-42af-4429-9fd1-a8218c268e20", "ee12f906-d277-404b-b6da-e5fa1a576df5", "0",   "Economia de energia PCIe: desligada" },
                new[] { "54533251-82be-4824-96c1-47b60b740d00", "893dee8e-2bef-41e0-89c6-b55d0929964c", "100", "Processador mínimo: 100%" },
                new[] { "54533251-82be-4824-96c1-47b60b740d00", "bc5038f7-23e0-4960-96da-33abaf5935ec", "100", "Processador máximo: 100%" },
                new[] { "0012ee47-9041-4b5d-9b77-535fba8b1442", "6738e2c4-e8a5-4a42-b16a-e040e769756e", "0",   "Desligar disco: nunca" } };
            foreach (var x in s)
                if (Sys.Run(l, "powercfg.exe", "/setacvalueindex " + guid + " " + x[0] + " " + x[1] + " " + x[2]) == 0) l.Ok(x[3]);
            if (Sys.Run(l, "powercfg.exe", "/setactive " + guid) == 0) l.Ok("Plano Desempenho Máximo ativo (" + guid + ")");
        }

        static void CleanTemp(Log l)
        {
            var drive = new DriveInfo(Environment.GetEnvironmentVariable("SystemDrive") ?? "C:");
            long before = drive.AvailableFreeSpace;
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            Sys.CleanDir(l, Path.GetTempPath().TrimEnd('\\'));
            Sys.CleanDir(l, Path.Combine(win, "Temp"));
            Sys.CleanDir(l, Path.Combine(win, @"SoftwareDistribution\Download"));
            Sys.Run(l, "powershell.exe", "-NoProfile -Command \"Delete-DeliveryOptimizationCache -Force\"");
            drive = new DriveInfo(drive.Name);
            double gb = Math.Max(0, drive.AvailableFreeSpace - before) / 1073741824.0;
            l.Ok("Espaço liberado: " + gb.ToString("0.00") + " GB");
        }

        static Op N(string cat, string title, string desc, Action<Log> apply, Action<Log> restore, bool reboot = false)
        {
            return new Op { Category = cat, Title = title, Desc = desc, Apply = apply, Restore = restore, Reboot = reboot };
        }

        public static List<Op> Build()
        {
            const string E = "Energia e processador", G = "Jogos e placa de vídeo", I = "Interface e entrada",
                         R = "Rede", S = "Serviços e processos em segundo plano", L = "Limpeza (ação única, sem restauração)";
            var LM = Sys.LM; var CU = Sys.CU;
            var ops = new List<Op>();

            // ---------------- energia
            ops.Add(N(E, "Plano de energia Desempenho Máximo",
                "Ativa o plano Ultimate Performance, CPU sempre a 100%, sem economia em USB, PCIe e disco.",
                PowerPlan,
                l => { if (Sys.Run(l, "powercfg.exe", "/setactive " + BAL) == 0) l.Ok("Plano Equilibrado (padrão) ativo"); }));
            ops.Add(N(E, "Desligar hibernação",
                "Libera alguns GB no SSD (arquivo hiberfil.sys). Desliga também a inicialização rápida.",
                l => { if (Sys.Run(l, "powercfg.exe", "-h off") == 0) l.Ok("Hibernação desligada"); },
                l => { if (Sys.Run(l, "powercfg.exe", "-h on") == 0) l.Ok("Hibernação ligada (padrão)"); }));
            ops.Add(N(E, "Prioridade para o programa em primeiro plano",
                "Dá mais tempo de CPU ao jogo que está na tela (Win32PrioritySeparation = 0x26).",
                l => Sys.RSet(l, LM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 0x26),
                l => Sys.RSet(l, LM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 2)));

            // ---------------- jogos / gpu
            ops.Add(N(G, "Ativar Modo de Jogo",
                "O Windows prioriza o jogo e adia atualizações enquanto você joga.",
                l => { Sys.RSet(l, CU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1); Sys.RSet(l, CU, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1); },
                l => { Sys.RDel(l, CU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled"); Sys.RDel(l, CU, @"Software\Microsoft\GameBar", "AllowAutoGameMode"); }));
            ops.Add(N(G, "Desligar gravação em segundo plano (Game DVR)",
                "Para a gravação contínua do Xbox Game Bar, que consome GPU e disco.",
                l => { Sys.RSet(l, CU, @"System\GameConfigStore", "GameDVR_Enabled", 0); Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0); },
                l => { Sys.RSet(l, CU, @"System\GameConfigStore", "GameDVR_Enabled", 1); Sys.RDel(l, CU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled"); }));
            ops.Add(N(G, "Agendamento de GPU acelerado por hardware (HAGS)",
                "Reduz latência e é necessário para o DLSS Frame Generation em placas RTX 40.",
                l => Sys.RSet(l, LM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2),
                l => Sys.RDel(l, LM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode"), true));
            ops.Add(N(G, "Otimizações para jogos em janela",
                "Usa o modo de apresentação moderno do DirectX em jogos em janela/sem borda (menos latência).",
                l => Sys.RStr(l, CU, @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings", "SwapEffectUpgradeEnable=1;"),
                l => Sys.RDel(l, CU, @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings")));
            ops.Add(N(G, "Prioridade de jogos no agendador multimídia",
                "Reserva menos CPU para tarefas de fundo e dá prioridade alta de CPU, GPU e disco aos jogos.",
                l => {
                    Sys.RSet(l, LM, MM, "SystemResponsiveness", 10);
                    Sys.RSet(l, LM, MM + @"\Tasks\Games", "GPU Priority", 8);
                    Sys.RSet(l, LM, MM + @"\Tasks\Games", "Priority", 6);
                    Sys.RStr(l, LM, MM + @"\Tasks\Games", "Scheduling Category", "High");
                    Sys.RStr(l, LM, MM + @"\Tasks\Games", "SFIO Priority", "High");
                },
                l => {
                    Sys.RSet(l, LM, MM, "SystemResponsiveness", 20);
                    Sys.RSet(l, LM, MM + @"\Tasks\Games", "GPU Priority", 8);
                    Sys.RSet(l, LM, MM + @"\Tasks\Games", "Priority", 2);
                    Sys.RStr(l, LM, MM + @"\Tasks\Games", "Scheduling Category", "Medium");
                    Sys.RStr(l, LM, MM + @"\Tasks\Games", "SFIO Priority", "Normal");
                }));

            // ---------------- interface
            ops.Add(N(I, "Desligar aceleração do mouse",
                "Movimento 1:1 do mouse, mira mais precisa em jogos.",
                l => Sys.Mouse(l, 0, 0, 0),
                l => Sys.Mouse(l, 6, 10, 1)));
            ops.Add(N(I, "Efeitos visuais leves",
                "Desliga transparência e animações de janelas e da barra de tarefas.",
                l => {
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0);
                    Sys.RStr(l, CU, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
                },
                l => {
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1);
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 1);
                    Sys.RStr(l, CU, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "1");
                }));
            ops.Add(N(I, "Bloquear apps da Loja em segundo plano",
                "Apps da Microsoft Store não ficam rodando quando estão fechados.",
                l => Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1),
                l => Sys.RDel(l, CU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled")));
            ops.Add(N(I, "Desligar dicas e sugestões do Windows",
                "Remove dicas, sugestões e o processo SoftLandingTask.",
                l => { Sys.RSet(l, CU, CDM, "SoftLandingEnabled", 0); Sys.RSet(l, CU, CDM, "SubscribedContent-338389Enabled", 0); Sys.RSet(l, CU, CDM, "SystemPaneSuggestionsEnabled", 0); },
                l => { Sys.RSet(l, CU, CDM, "SoftLandingEnabled", 1); Sys.RSet(l, CU, CDM, "SubscribedContent-338389Enabled", 1); Sys.RSet(l, CU, CDM, "SystemPaneSuggestionsEnabled", 1); }));

            // ---------------- rede
            ops.Add(N(R, "Rede com menor latência",
                "Desliga o algoritmo de Nagle nas placas de rede ativas e o limite de tráfego multimídia.",
                l => {
                    Sys.RSet(l, LM, MM, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF));
                    foreach (var i in ActiveIfaces(false))
                    {
                        Sys.RSet(l, LM, IFACES + "\\" + i, "TcpAckFrequency", 1);
                        Sys.RSet(l, LM, IFACES + "\\" + i, "TCPNoDelay", 1);
                    }
                },
                l => {
                    Sys.RSet(l, LM, MM, "NetworkThrottlingIndex", 10);
                    foreach (var i in ActiveIfaces(true))
                    {
                        using (var k = LM.OpenSubKey(IFACES + "\\" + i))
                            if (k.GetValue("TcpAckFrequency") == null && k.GetValue("TCPNoDelay") == null) continue;
                        Sys.RDel(l, LM, IFACES + "\\" + i, "TcpAckFrequency");
                        Sys.RDel(l, LM, IFACES + "\\" + i, "TCPNoDelay");
                    }
                }));
            ops.Add(N(R, "Windows Update sem compartilhamento P2P",
                "O PC não usa sua internet para enviar atualizações a outros computadores.",
                l => Sys.RSet(l, LM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0),
                l => Sys.RDel(l, LM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode")));

            // ---------------- servicos
            ops.Add(N(S, "Agrupar serviços em menos processos (svchost)",
                "Junta serviços em menos processos svchost. Maior redução no número de processos.",
                l => Sys.RSet(l, LM, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", 67108864),
                l => Sys.RSet(l, LM, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", 3670016), true));
            ops.Add(N(S, "Desativar telemetria",
                "Serviços DiagTrack e dmwappushservice (envio de dados de uso para a Microsoft).",
                l => SvcSet(l, SvcTelemetry, false), l => SvcSet(l, SvcTelemetry, true), true));
            ops.Add(N(S, "Desativar tarefas agendadas de telemetria",
                "Tarefas de compatibilidade, CEIP, feedback e mapas que causam picos de CPU durante o jogo.",
                l => { foreach (var t in Tasks) Sys.Task(l, t, false); },
                l => { foreach (var t in Tasks) Sys.Task(l, t, true); }));
            ops.Add(N(S, "Desativar serviços não essenciais",
                "Compatibilidade, inventário, relatório de erros, dispositivos conectados, mapas, localização, controle parental, Insider e outros.",
                l => SvcSet(l, SvcNonEssential, false), l => SvcSet(l, SvcNonEssential, true), true));
            ops.Add(N(S, "Desativar serviços de diagnóstico",
                "DPS, WdiSystemHost, WdiServiceHost e TrkWks. Solucionadores de problemas do Windows param de funcionar.",
                l => SvcSet(l, SvcDiag, false), l => SvcSet(l, SvcDiag, true), true));
            ops.Add(N(S, "Desativar SysMain e indexador de pesquisa",
                "Pré-carregamento (desnecessário em SSD) e indexação. A busca continua funcionando, um pouco mais lenta.",
                l => { Sys.Svc(l, "SysMain", "disabled"); Sys.Svc(l, "WSearch", "disabled"); },
                l => { Sys.Svc(l, "SysMain", "auto"); Sys.Svc(l, "WSearch", "delayed-auto"); }, true));
            ops.Add(N(S, "Desativar serviço de impressão",
                "Desmarque se você usa impressora. O \"Microsoft Print to PDF\" também para.",
                l => Sys.Svc(l, "Spooler", "disabled"), l => Sys.Svc(l, "Spooler", "auto"), true));
            ops.Add(N(S, "Serviços de terceiros e extras no modo manual",
                "TeamViewer, Google Updater, componentes de IA e Health Experiences não iniciam sozinhos.",
                l => { foreach (var s in new[] { "TeamViewer", "WSAIFabricSvc", "whesvc" }.Concat(Sys.SvcLike("GoogleUpdater"))) Sys.Svc(l, s, "demand"); },
                l => { foreach (var s in new[] { "TeamViewer", "WSAIFabricSvc", "whesvc" }.Concat(Sys.SvcLike("GoogleUpdater"))) Sys.Svc(l, s, "auto"); }, true));
            ops.Add(N(S, "Desligar o recurso \"Continuar\" (CrossDeviceResume)",
                "Para de continuar no PC tarefas do celular/OneDrive. Remove o processo CrossDeviceResume, que volta a cada boot.",
                l => {
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\CrossDeviceResume\Configuration", "IsResumeAllowed", 0);
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\CrossDeviceResume\Configuration", "IsOneDriveResumeAllowed", 0);
                    Sys.Kill(l, "CrossDeviceResume");
                },
                l => {
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\CrossDeviceResume\Configuration", "IsResumeAllowed", 1);
                    Sys.RSet(l, CU, @"Software\Microsoft\Windows\CurrentVersion\CrossDeviceResume\Configuration", "IsOneDriveResumeAllowed", 1);
                }));
            ops.Add(N(S, "Desativar gerenciamento de rádio (modo avião)",
                "Serviço RmSvc. Para PCs de mesa com cabo; em notebook o botão de modo avião deixa de funcionar.",
                l => Sys.Svc(l, "RmSvc", "disabled"), l => Sys.Svc(l, "RmSvc", "demand"), true));
            var clip = N(S, "Desativar histórico da área de transferência (Win+V)",
                "Serviço cbdhsvc. Ctrl+C / Ctrl+V continuam funcionando; só o histórico Win+V para.",
                l => { Sys.Svc(l, "cbdhsvc", "disabled"); foreach (var s in Sys.SvcLike("cbdhsvc_")) Sys.StopOnly(l, s); },
                l => Sys.Svc(l, "cbdhsvc", "auto"), true);
            clip.On = false; ops.Add(clip);
            var nv = N(S, "NVIDIA Container no modo manual",
                "Remove 2 processos nvcontainer. Desliga a sobreposição do NVIDIA App (Alt+Z), gravação e avisos de driver.",
                l => Sys.Svc(l, "NvContainerLocalSystem", "demand"), l => Sys.Svc(l, "NvContainerLocalSystem", "auto"), true);
            nv.On = false; ops.Add(nv);
            ops.Add(N(S, "Edge sem rodar em segundo plano",
                "Desliga o Startup Boost e o modo em segundo plano do Microsoft Edge.",
                l => { Sys.RSet(l, LM, @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", 0); Sys.RSet(l, LM, @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0); },
                l => { Sys.RDel(l, LM, @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled"); Sys.RDel(l, LM, @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled"); }));
            ops.Add(N(S, "Tirar Edge e Opera Assistant da inicialização",
                "Eles deixam de abrir junto com o Windows (pode reativar no Gerenciador de Tarefas).",
                l => {
                    var names = StartupNames();
                    if (names.Count == 0) l.Dim("Nenhum item do Edge/Opera Assistant na inicialização");
                    var data = new byte[] { 3, 0, 0, 0 }.Concat(BitConverter.GetBytes(DateTime.Now.ToFileTime())).ToArray();
                    foreach (var n in names) Sys.RSet(l, CU, APPROVED, n, data, RegistryValueKind.Binary);
                },
                l => {
                    var names = StartupNames();
                    if (names.Count == 0) l.Dim("Nenhum item do Edge/Opera Assistant na inicialização");
                    foreach (var n in names) Sys.RSet(l, CU, APPROVED, n, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
                }));

            // ---------------- seguranca (desmarcado por padrao)
            const string V = "Segurança (reduz a proteção do PC - desmarcado por padrão)";
            const string DG = @"SYSTEM\CurrentControlSet\Control\DeviceGuard";
            const string DGP = @"SOFTWARE\Policies\Microsoft\Windows\DeviceGuard";
            const string LSA = @"SYSTEM\CurrentControlSet\Control\Lsa";
            var vbs = N(V, "Desligar VBS, Integridade de Memória e Credential Guard",
                "ATENÇÃO: travou o Call of Duty (anti-cheat Ricochet) neste PC. Remove a VBS (\"VBS fantasma\"): +5 a 15% de FPS, PC menos protegido.",
                l => {
                    Sys.RSet(l, LM, DG + @"\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0);
                    using (var k = LM.OpenSubKey(DG + @"\Scenarios\KernelShadowStacks"))
                        if (k != null) Sys.RSet(l, LM, DG + @"\Scenarios\KernelShadowStacks", "Enabled", 0);
                    Sys.RSet(l, LM, DG, "EnableVirtualizationBasedSecurity", 0);
                    Sys.RSet(l, LM, LSA, "LsaCfgFlags", 0);
                    Sys.RSet(l, LM, DGP, "EnableVirtualizationBasedSecurity", 0);
                    Sys.RSet(l, LM, DGP, "LsaCfgFlags", 0);
                    l.Info("  O hipervisor continua ligado (usado por apps como o Claude, WSL e Hyper-V).");
                },
                l => {
                    Sys.RSet(l, LM, DG + @"\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 1);
                    Sys.RDel(l, LM, DG, "EnableVirtualizationBasedSecurity");
                    Sys.RDel(l, LM, LSA, "LsaCfgFlags");
                    Sys.RDel(l, LM, DGP, "EnableVirtualizationBasedSecurity");
                    Sys.RDel(l, LM, DGP, "LsaCfgFlags");
                }, true);
            vbs.On = false;
            vbs.Risky = true;
            ops.Add(vbs);

            // ---------------- limpeza
            ops.Add(N(L, "Fechar programas desnecessários em segundo plano",
                "Fecha Edge em segundo plano (se não houver janela aberta), Opera Assistant, relator de erros do Opera e CrossDeviceResume.",
                l => {
                    var edge = Process.GetProcessesByName("msedge");
                    bool hasWindow = edge.Any(p => { try { return p.MainWindowHandle != IntPtr.Zero; } catch { return false; } });
                    if (hasWindow) l.Info("  msedge: Edge está aberto com janela, mantido");
                    else Sys.Kill(l, "msedge");
                    foreach (var n in new[] { "browser_assistant", "opera_crashreporter", "CrossDeviceResume" }) Sys.Kill(l, n);
                }, null));
            ops.Add(N(L, Ops.RamTitle,
                "Libera o cache em espera e a memória ociosa dos programas. Use antes de abrir o jogo (atalho: PayNTune.exe --limpar-ram).",
                Sys.PurgeRam, null));
            ops.Add(N(L, "Limpar arquivos temporários",
                "Apaga temporários do usuário e do Windows, downloads antigos do Windows Update e o cache de entrega.",
                CleanTemp, null));

            return ops;
        }
    }

}
