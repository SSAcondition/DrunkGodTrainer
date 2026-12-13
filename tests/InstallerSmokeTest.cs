using System;
using System.IO;
using System.Linq;
using System.Reflection;

class InstallerSmokeTest {
    static void Require(bool condition,string message) { if(!condition) throw new Exception(message); }
    static string Fixture(string root,string name) {
        string bin=Path.Combine(root,name); Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin,"PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe"),"Non-executable installation fixture");
        return bin;
    }
    static int Main(string[] args) {
        try {
            var assembly=Assembly.LoadFrom(Path.GetFullPath(args[0]));
            var installer=assembly.GetType("Installer",true);
            var install=installer.GetMethod("InstallIntoBin",BindingFlags.Public|BindingFlags.Static);
            installer.GetMethod("VerifyBundle",BindingFlags.Public|BindingFlags.Static).Invoke(null,new object[]{Path.Combine(args[1],"bundle.json")});
            string bin=Fixture(args[1],"fresh-game");
            string mods=Path.Combine(bin,"ue4ss","Mods"); Directory.CreateDirectory(mods);
            string list=Path.Combine(mods,"mods.txt"); File.WriteAllText(list,"OtherMod : 1\n");
            string mod=(string)install.Invoke(null,new object[]{bin});
            foreach(string relative in new[]{"dwmapi.dll","ue4ss/UE4SS.dll","ue4ss/UE4SS-settings.ini","ue4ss/LICENSE","ue4ss/Mods/GlassVision/Scripts/main.lua"})
                Require(File.Exists(Path.Combine(bin,relative)),"Fresh install missing "+relative);
            string source=File.ReadAllText(Path.Combine(mod,"Scripts","main.lua"));
            Require(!source.Contains("@@MOD_ROOT@@"),"Lua path was not substituted");
            File.WriteAllText(Path.Combine(mod,"enabled.cfg"),"0");
            install.Invoke(null,new object[]{bin});
            Require(File.ReadAllLines(list).Count(line=>line=="GlassVision : 1")==1,"Mod entry duplicated");
            Require(File.ReadAllText(list).Contains("OtherMod : 1"),"Existing mod entry lost");
            Require(File.ReadAllText(Path.Combine(mod,"enabled.cfg"))=="0","Existing toggle overwritten");
            string foreign=Fixture(args[1],"foreign-proxy");
            string proxy=Path.Combine(foreign,"dwmapi.dll"); File.WriteAllText(proxy,"Do not replace this existing loader");
            bool rejected=false;
            try { install.Invoke(null,new object[]{foreign}); }
            catch(TargetInvocationException e) { rejected=e.InnerException is IOException; }
            Require(rejected,"Existing foreign proxy not rejected");
            Require(File.ReadAllText(proxy)=="Do not replace this existing loader","Foreign proxy overwritten");
            Require(!File.Exists(Path.Combine(foreign,"ue4ss","UE4SS.dll")),"Partial runtime written before collision check");
            Console.WriteLine("PASS: embedded bundle; fresh install; repeat install; preserved configuration; loader collision.");
            return 0;
        } catch(Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
