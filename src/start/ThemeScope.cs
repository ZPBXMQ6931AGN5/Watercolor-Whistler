using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;
namespace Whistler {
    internal enum Edition { None, Light, Dark }

    // This registry key is opened read-only. A different or ambiguous theme must
    // always produce None. No user option can disable the theme check.
    internal static class ThemeScope {
        const string Key=@"Software\Microsoft\Windows\CurrentVersion\Themes";
        static readonly StringComparer Eq=StringComparer.OrdinalIgnoreCase;
        static string Leaf(string s){
            if(String.IsNullOrEmpty(s))return "";
            int i=s.LastIndexOfAny(new char[]{'\\','/'});
            return s.Substring(i+1);
        }
        static string Value(Dictionary<string,string> d,string key){
            string s;return d.TryGetValue(key,out s)?s:"";
        }
        internal static Edition Identify(string ini){
            if(String.IsNullOrEmpty(ini) || ini.Length>262144)return Edition.None;
            var settings=new Dictionary<string,string>(Eq);
            string section="";
            using(var input=new StringReader(ini)){
                string line;
                while((line=input.ReadLine())!=null) {
                    line=line.Trim();
                    if(line.Length==0 || line[0]==';')continue;
                    if(line[0]=='[' && line.EndsWith("]")) {
                        section=line.Substring(1,line.Length-2).Trim();continue;
                    }
                    int equals=line.IndexOf('=');
                    if(equals<1)continue;
                    string key=section+"|"+line.Substring(0,equals).Trim();
                    if(settings.ContainsKey(key)) return Edition.None;
                    settings[key]=line.Substring(equals+1).Trim().Trim('"');
                }
            }
            if(!Eq.Equals(Leaf(Value(settings,"VisualStyles|Path")),"aero.msstyles") ||
               !String.IsNullOrEmpty(Value(settings,"VisualStyles|HighContrast")) && Value(settings,"VisualStyles|HighContrast")!="0")
                return Edition.None;
            string name=Value(settings,"Theme|DisplayName"),id=Value(settings,"Theme|ThemeId");
            foreach(bool dark in new bool[]{false,true}){
                string mode=dark?"Dark":"Light", label="Watercolor Whistler "+mode, shortName="Whistler-"+mode;
                bool manual=Eq.Equals(name,label+" Local");
                if(!manual&&!Eq.Equals(name,label)&&!Eq.Equals(name,shortName))continue;
                string expected=manual?
                  (dark?"3408FCCC-D9BB-5799-8179-05D131818EC0":"896CF2D6-D4BA-5B78-85AD-46D2C96EB100"):
                  (dark?"BA88A6DF-7A7E-55A9-8E9A-37EB549CC57C":"5EC147F9-6512-5609-9365-AF41EFFE983D");
                Guid actual;
                if(!Guid.TryParse(id,out actual) || actual!=new Guid(expected))continue;
                if(!Eq.Equals(mode,Value(settings,"VisualStyles|SystemMode")) ||
                   !Eq.Equals(mode,Value(settings,"VisualStyles|AppMode")))continue;
                string wall=Leaf(Value(settings,@"Control Panel\Desktop|Wallpaper"));
                string pointer=Leaf(Value(settings,@"Control Panel\Cursors|Arrow"));
                string icon=Leaf(Value(settings,@"CLSID\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon"));
                string prefix=dark?"WSD2-":"WSL2-";
                if(!Eq.Equals(wall,shortName+".png"))continue;
                if(!Eq.Equals(pointer,prefix+"Arrow.cur")&&!Eq.Equals(icon,prefix+"Computer.ico"))continue;
                return dark?Edition.Dark:Edition.Light;
            }
            return Edition.None;
        }
        internal static Edition ForFile(string file){
            try{
                if(String.IsNullOrEmpty(file))return Edition.None;
                file=Environment.ExpandEnvironmentVariables(file.Trim().Trim('"'));
                if(file.Length<4 || file[1]!=':' || file[2]!='\\' || !file.EndsWith(".theme",StringComparison.OrdinalIgnoreCase))return Edition.None;
                if(new DriveInfo(file.Substring(0,3)).DriveType!=DriveType.Fixed)return Edition.None;
                if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return Edition.None;
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    if(stream.Length>524288 || stream.Length==0)return Edition.None;
                    using(var reader=new StreamReader(stream,Encoding.UTF8,true))return Identify(reader.ReadToEnd());
                }
            }catch{return Edition.None;}
        }
        internal static Edition Current(){
            try{
                using(var key=Registry.CurrentUser.OpenSubKey(Key,false)){
                    if(key==null)return Edition.None;
                    return ForFile(key.GetValue("CurrentTheme",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string);
                }
            }catch{return Edition.None;}
        }
    }
    // State used both by the running UI and by the switch tests.
    internal sealed class Gate {
        public Edition Active=Edition.None;
        public int Misses=0;
        public bool ShouldQuit{get{return Misses>=10;}}
        public bool Update(Edition detected){
            Active=detected;
            Misses=detected==Edition.None?Misses+1:0;
            return detected!=Edition.None;
        }
    }
}
