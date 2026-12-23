using System;
using System.Linq;
namespace Gridforge.Core {
    [Serializable] public sealed class SoundSample {
        public string profile,name,path,category,view,sha256;
        public float seconds;public int channels,bytes;
    }
    [Serializable] public sealed class SoundPackEvent {
        public string path,mapping,status;
    }
    public enum ContactSurface { Asphalt, Pit, Kerb, Grass, Gravel, Sand, ArtificialTurf }
    [Serializable] public sealed class SoundPackCatalog {
        public int version;public SoundSample[] samples;public SoundPackEvent[] events;
        public const int ExpectedSamples=685;
        public static readonly string[] Profiles={"ausgprb-ford","ferrari chinagp","mclaren","merc","rbv2","audi","ferrari v3","aston"};
        public void Validate(){
            if(version!=1||samples==null||samples.Length!=ExpectedSamples||
                samples.Select(s=>s.path).Distinct(StringComparer.Ordinal).Count()!=ExpectedSamples)
                throw new ArgumentException("Incorrect sound pack index");
            if(events==null||events.Length!=36||events.Any(e=>e==null||string.IsNullOrEmpty(e.path)||string.IsNullOrEmpty(e.mapping)||string.IsNullOrEmpty(e.status))||events.Select(e=>e.path).Distinct().Count()!=events.Length)
                throw new ArgumentException("Incorrect event audit");
            foreach(var s in samples){
                if(s==null||!Profiles.Contains(s.profile)||string.IsNullOrEmpty(s.path)||!s.path.StartsWith(s.profile+"/",StringComparison.Ordinal)||
                    s.path.Contains("..")||s.path.Contains("\\")||!s.path.EndsWith(".ogg",StringComparison.OrdinalIgnoreCase)||
                    s.path.Substring(s.profile.Length+1).Contains("/")||s.bytes<=0||s.seconds<=0||(s.channels!=1&&s.channels!=2)||
                    string.IsNullOrEmpty(s.category)||s.sha256==null||s.sha256.Length!=64)
                    throw new ArgumentException("Invalid sample index entry");
            }
        }
        public SoundSample Choose(string profile,string category,bool external,int index){
            var pool=samples.Where(s=>s.profile==profile&&s.category==category).ToArray();
            if(pool.Length==0)return null;
            var view=pool.Where(s=>s.view==(external?"external":"internal")||s.view=="both").ToArray();
            if(view.Length!=0)pool=view;
            return pool[(int)((uint)index%(uint)pool.Length)];
        }
    }
    public static class SoundPackRouting {
        public static string Profile(string team){
            switch(team){
                case "team-red-bull-racing":return "rbv2";
                case "team-racing-bulls":return "ausgprb-ford";
                case "team-ferrari":return "ferrari v3";
                case "team-haas":case "team-cadillac":return "ferrari chinagp";
                case "team-mclaren":return "mclaren";
                case "team-audi":return "audi";
                case "team-aston-martin":return "aston";
                default:return "merc";
            }
        }
        public static ContactSurface Surface(Track track,float d,float lane,int pit){
            if(pit>=2)return ContactSurface.Pit;
            float edge=track.width*.5f,abs=Math.Abs(lane);
            float kerb=track.HasKerbAtlas?track.KerbAllowance(d,lane):Math.Min(1,Math.Abs(track.routeCurvature(d))*105);
            if(abs<edge-.72f)return ContactSurface.Asphalt;
            if(kerb>.18f&&abs<edge+.75f)return ContactSurface.Kerb;
            if(abs<edge+.18f)return ContactSurface.Asphalt;
            if(track.style=="desert")return ContactSurface.Sand;
            if(track.style=="coast"||track.style=="city")return ContactSurface.ArtificialTurf;
            return Math.Abs(track.routeCurvature(d))>.009f?ContactSurface.Gravel:ContactSurface.Grass;
        }
        public static float SurfaceGain(ContactSurface surface,float speed){
            if(surface==ContactSurface.Asphalt)return 0;
            float level=surface==ContactSurface.Pit?.11f:surface==ContactSurface.Kerb?.32f:surface==ContactSurface.Gravel?.36f:surface==ContactSurface.Sand?.29f:.23f;
            return level*RaceSim.clamp(speed/32,0,1);
        }
        public static string EngineCategory(float speed,float acceleration,int gear,bool launch){
            if(speed<2&&!launch)return "idle";
            if(launch)return "high";
            if(acceleration< -3)return "coast";
            float rpm=EngineTone.Rpm(speed,gear);
            if(rpm<6900)return "low";
            if(rpm<9600)return "mid";
            return acceleration>1.5f?"power":"high";
        }
    }
}
