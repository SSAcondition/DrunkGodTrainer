using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]
[assembly: AssemblyProduct("DrunkGodTrainer")]

static class Installer {
    const string GameExe="PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe";
    const string RuntimeSha="251AD0D1381A241750E036F5918CBF2B5D7EC58EBC608CB2DD09D459D0C81E45";
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static Stream Resource(string name) {
        var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(stream==null) throw new InvalidDataException("缺少内置安装文件："+name);
        return stream;
    }
    static string ModSource() {
        using(var stream=Resource("GlassVision.ModLua"))
        using(var reader=new StreamReader(stream,Encoding.UTF8)) return reader.ReadToEnd();
    }
    public static void VerifyBundle(string report) {
        using(var stream=Resource("GlassVision.UE4SS.zip"))
        using(var sha=SHA256.Create()) {
            string actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
            if(actual!=RuntimeSha) throw new InvalidDataException("内置 UE4SS 校验失败。");
        }
        using(var stream=Resource("GlassVision.UE4SS.zip"))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)) {
            foreach(string name in new[]{"dwmapi.dll","ue4ss/UE4SS.dll","ue4ss/UE4SS-settings.ini","ue4ss/LICENSE"})
                if(zip.GetEntry(name)==null) throw new InvalidDataException("运行库缺少文件："+name);
        }
        if(!ModSource().Contains("@@MOD_ROOT@@")) throw new InvalidDataException("模组安装模板无效。");
        if(!String.IsNullOrEmpty(report)) File.WriteAllText(report,"{\"ok\":true,\"runtime\":\"UE4SS v4.0.0\",\"embedded_resources\":true,\"version\":\"0.1.0\"}",Utf8);
    }
    static string BinUnder(string root) {
        if(String.IsNullOrEmpty(root)) return null;
        string bin=Path.Combine(root,"PUKEY_GODDESS_SHOT_TRICK","Binaries","Win64");
        return File.Exists(Path.Combine(bin,GameExe))?bin:null;
    }
    static string LocateBin(string savedFile) {
        foreach(string config in new[]{savedFile,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"game-bin.txt")}) {
            if(!File.Exists(config)) continue;
            string candidate=File.ReadAllText(config).Trim();
            if(File.Exists(Path.Combine(candidate,GameExe))) return candidate;
        }
        var steamRoots=new List<string>{@"D:\Steam",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")};
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
            if(key!=null && key.GetValue("SteamPath")!=null) steamRoots.Add(key.GetValue("SteamPath").ToString());
        var libraries=new List<string>(steamRoots);
        foreach(string steam in steamRoots) {
            string vdf=Path.Combine(steam,"steamapps","libraryfolders.vdf");
            if(!File.Exists(vdf)) continue;
            foreach(Match match in Regex.Matches(File.ReadAllText(vdf),"\"path\"\\s*\"([^\"]+)\""))
                libraries.Add(match.Groups[1].Value.Replace("\\\\","\\"));
        }
        foreach(string library in libraries) {
            string bin=BinUnder(Path.Combine(library,"steamapps","common","PUKEY_GODDESS_SHOT_TRICK"));
            if(bin!=null) return bin;
        }
        using(var picker=new OpenFileDialog()) {
            picker.Title="选择酒鬼女神的酒诡游戏 EXE";
            picker.Filter="游戏程序|PUKEY_GODDESS_SHOT_TRICK.exe;PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe";
            if(picker.ShowDialog()!=DialogResult.OK) return null;
            if(String.Equals(Path.GetFileName(picker.FileName),GameExe,StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(picker.FileName);
            return BinUnder(Path.GetDirectoryName(picker.FileName));
        }
    }
    public static string EnsureInstalled() {
        string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DrunkGodTrainer");
        string savedFile=Path.Combine(data,"game-bin.txt");
        string bin=LocateBin(savedFile);
        if(bin==null) return null;
        string installed=InstallIntoBin(bin);
        Directory.CreateDirectory(data); File.WriteAllText(savedFile,bin,Utf8);
        return installed;
    }
    public static string InstallIntoBin(string bin) {
        bin=Path.GetFullPath(bin);
        if(!File.Exists(Path.Combine(bin,GameExe))) throw new IOException("未找到目标游戏程序。");
        string runtime=Path.Combine(bin,"ue4ss"), mod=Path.Combine(runtime,"Mods","GlassVision");
        string proxy=Path.Combine(bin,"dwmapi.dll"), dll=Path.Combine(runtime,"UE4SS.dll");
        string script=Path.Combine(mod,"Scripts","main.lua"), cfg=Path.Combine(mod,"enabled.cfg");
        string list=Path.Combine(runtime,"Mods","mods.txt"), record=Path.Combine(mod,"install-record.json");
        if(mod.Contains("]]")) throw new IOException("游戏路径不能包含 ]]，请换用普通文件夹路径。");
        string source=ModSource().Replace("@@MOD_ROOT@@",mod.Replace('\\','/'));
        bool hasRuntime=File.Exists(dll);
        bool update=!File.Exists(script) || File.ReadAllText(script)!=source;
        if(!hasRuntime || update) {
            foreach(var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExe))) {
                try {
                    if(String.Equals(process.MainModule.FileName,Path.Combine(bin,GameExe),StringComparison.OrdinalIgnoreCase))
                        throw new IOException("首次安装或更新模组前，请先退出游戏，再重新打开修改器。");
                } finally { process.Dispose(); }
            }
        }
        bool owned=false;
        if(File.Exists(record)) {
            var old=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(record));
            if(old.ContainsKey("runtime_owned")) owned=Convert.ToBoolean(old["runtime_owned"]);
        }
        if(!hasRuntime) {
            if(File.Exists(proxy)) throw new IOException("游戏目录已有其他 dwmapi.dll，未覆盖现有文件。请先检查已有模组加载器。");
            VerifyBundle(null);
            using(var stream=Resource("GlassVision.UE4SS.zip"))
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)) {
                foreach(string name in new[]{"dwmapi.dll","ue4ss/UE4SS.dll","ue4ss/UE4SS-settings.ini","ue4ss/LICENSE"}) {
                    string target=Path.Combine(bin,name.Replace('/',Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using(var input=zip.GetEntry(name).Open())
                    using(var output=File.Create(target)) input.CopyTo(output);
                }
            }
            owned=true;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(script));
        if(update) File.WriteAllText(script,source,Utf8);
        if(!File.Exists(cfg)) File.WriteAllText(cfg,"1",Utf8);
        var lines=File.Exists(list)?File.ReadAllLines(list).Where(line=>!Regex.IsMatch(line,@"^\s*GlassVision\s*:")).ToList():new List<string>();
        lines.Add("GlassVision : 1"); File.WriteAllLines(list,lines.ToArray(),Utf8);
        var metadata=new Dictionary<string,object>{{"runtime_owned",owned},{"game_bin",bin},{"version","0.1.0"}};
        File.WriteAllText(record,new JavaScriptSerializer().Serialize(metadata),Utf8);
        return mod;
    }
}
