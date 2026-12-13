using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace OpenDot {
    internal sealed class SessionEvents {
        readonly HashSet<string> activeTools=new HashSet<string>(StringComparer.Ordinal);
        bool final;
        internal string State { get {return final?"done":activeTools.Count>0?"working":"thinking";} }
        internal void ToolStarted(string id){if(!final)activeTools.Add(id);}
        internal void ToolEnded(string id){activeTools.Remove(id);}
        internal bool Finish(){
            if(final)return false;
            final=true;activeTools.Clear();return true;
        }
    }
    public class Entry {
        public string Prompt { get; set; }
        public string Thread { get; set; }
        public string Id { get; set; }
        public string Title { get; set; }
        public string State { get; set; }
        public string Body { get; set; }
        public bool Demo { get; set; }
        public bool Unread { get; set; }
        public DateTime Created { get; set; }
    }
    public class Journal {
        public List<Entry> Items = new List<Entry>();
        public bool Quiet;
        public string ChatThread, ChatProject, EngineSession;
        public double X = -1, Y = -1;
        public static Journal Load(string path) {
            if (!File.Exists(path)) return new Journal();
            using (var input = File.OpenRead(path)) return (Journal)new XmlSerializer(typeof(Journal)).Deserialize(input);
        }
        public void Save(string path) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            using (var file = File.Create(temp)) {
                new XmlSerializer(typeof(Journal)).Serialize(file, this);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
        public Entry Add(string id, string name, string state, string body, bool demo) {
            var existing = Items.Find(x => x.Id == id);
            if (existing != null) return existing;
            var item = new Entry { Id=id, Title=name, State=state, Body=body, Demo=demo,
                Created=DateTime.Now, Unread=state=="done" };
            Items.Insert(0,item);
            return item;
        }
        public string Ring {
            get {
                if (Items.Any(x=>x.State=="working")) return "working";
                if (Items.Any(x=>x.State=="thinking")) return "thinking";
                return Items.Any(x=>x.State=="done" && x.Unread) ? "done" : "idle";
            }
        }
        public static string Compare(string before,string after) {
            var a = Lines(before); var b = Lines(after);
            var added = b.Except(a,StringComparer.Ordinal).ToArray();
            var removed = a.Except(b,StringComparer.Ordinal).ToArray();
            return String.Format(Localization.Text("추가 {0}개 · 삭제 {1}개 · 유지 {2}개"), added.Length, removed.Length, a.Count-removed.Length)
                + Section(Localization.Text("추가된 항목"),added) + Section(Localization.Text("삭제된 항목"),removed);
        }
        static List<string> Lines(string text) {
            return text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                .Select(s=>s.Trim()).Where(s=>s.Length>0).Distinct(StringComparer.Ordinal).ToList();
        }
        static string Section(string title,string[] rows) {
            return "\n\n"+title+"\n"+(rows.Length==0 ? Localization.Text("없음") : String.Join("\n",rows));
        }
    }
}
