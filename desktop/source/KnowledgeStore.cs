using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace OpenDot {
    public class MemoryLink {
        public string Id, Project, Condition, Note, Kind;
        public bool Confirmed;
        public string IndexedIntent, IndexedState;
    }
    public class PatternChoice {
        public string Key, Choice;
        public DateTime Updated;
    }
    public class SkillPair {
        public string Source, Pattern, Operation, Version;
    }
    public class AgendaItem {
        public string Id, Title;
        public DateTime Day;
    }
    public class KnowledgeStore {
        public List<MemoryLink> Memory=new List<MemoryLink>();
        public List<PatternChoice> Choices=new List<PatternChoice>();
        public List<SkillPair> Pairs=new List<SkillPair>();
        public List<AgendaItem> Agenda=new List<AgendaItem>();
        public bool NotifyBrief, PauseDream;
        public int DreamPosition;
        public int Morning=9, Evening=18;
        public string MorningKey, EveningKey, Cursor;
        public DateTime Indexed;
        public static KnowledgeStore Read(string file){
            if(!File.Exists(file))return new KnowledgeStore();
            using(var stream=File.OpenRead(file))return (KnowledgeStore)new XmlSerializer(typeof(KnowledgeStore)).Deserialize(stream);
        }
        public void Save(string file){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var stream=File.Create(temp)){new XmlSerializer(typeof(KnowledgeStore)).Serialize(stream,this);stream.Flush(true);}
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public void Forget(string id){
            Memory.RemoveAll(x=>x.Id==id); Pairs.RemoveAll(x=>x.Source==id);
        }
        public List<Entry> Allowed(IEnumerable<Entry> rows){
            var ids=new HashSet<string>(Memory.Select(x=>x.Id),StringComparer.Ordinal);
            return rows.Where(x=>!x.Demo && ids.Contains(x.Id)).GroupBy(x=>x.Id).Select(g=>g.First()).OrderByDescending(x=>x.Created).ToList();
        }
        static bool Has(string s,params string[] words){return words.Any(w=>s.Contains(w));}
        public static string Intent(Entry row){
            string s=(row.Prompt??row.Title??"").Trim().ToLowerInvariant();
            if(Has(s,"번역","translate"))return "번역";
            if(Has(s,"중복","공통 행","교집합","duplicate","overlap"))return "공통 행 찾기";
            if(Has(s,"비교","차이","변경","달라","바뀐","추가","삭제","compare","diff") && Has(s,"점검표","목록","표","행","리스트","list","table"))return "목록 변경 비교";
            if(Has(s,"인수인계","교대") && Has(s,"메모","요약","정리"))return "인수인계 요약";
            return s;
        }
        public IEnumerable<IGrouping<string,Entry>> Groups(IEnumerable<Entry> rows,DateTime now){
            return Allowed(rows).Where(e=>e.Created<=now && e.Created>=now.AddDays(-14) && !String.IsNullOrWhiteSpace(Intent(e)))
                .GroupBy(Intent).Where(g=>g.Count()>=2).OrderByDescending(g=>g.Count());
        }
        public static string Key(string intent){
            using(var hash=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(intent)));
        }
        public void Decide(string intent,string value,DateTime when){
            var key=Key(intent);
            Choices.RemoveAll(x=>x.Key==key);
            Choices.Add(new PatternChoice{Key=key,Choice=value,Updated=when});
        }
        public string Decision(string intent){var row=Choices.Find(x=>x.Key==Key(intent));return row==null?"":row.Choice;}
        public void Register(Entry source,string operation){
            if(source==null || source.Demo || source.State!="done" || !Memory.Any(x=>x.Id==source.Id) ||
                operation!=Intent(source) || (operation!="목록 변경 비교" && operation!="공통 행 찾기"))throw new InvalidOperationException(Localization.Text("확인된 성공 출처와 허용 연산을 선택하세요."));
            if(!Pairs.Any(x=>x.Source==source.Id && x.Operation==operation))Pairs.Add(new SkillPair{Source=source.Id,Pattern=Key(operation),Operation=operation,Version="1"});
        }
        public string Invoke(SkillPair pair,IEnumerable<Entry> rows,string a,string b){
            var source=Allowed(rows).FirstOrDefault(e=>e.Id==pair.Source && e.State=="done");
            if(!Pairs.Contains(pair) || source==null || pair.Version!="1" || pair.Pattern!=Key(pair.Operation) || Intent(source)!=pair.Operation)
                throw new InvalidOperationException(Localization.Text("정의 또는 근거가 변경되어 다시 승인해야 합니다."));
            if(a.Length>24000 || b.Length>24000)throw new InvalidOperationException(Localization.Text("입력은 목록당 24,000자까지입니다."));
            if(pair.Operation=="목록 변경 비교")return Journal.Compare(a,b);
            if(pair.Operation!="공통 행 찾기")throw new InvalidOperationException(Localization.Text("등록된 연산만 실행할 수 있습니다."));
            Func<string,IEnumerable<string>> lines=s=>s.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(x=>x.Length>0);
            var common=lines(a).Intersect(lines(b),StringComparer.Ordinal).ToArray();
            return common.Length==0?Localization.Text("공통 행 없음"):String.Join("\n",common);
        }
        public static bool Pending(Entry e){return e.State!="done" && e.State!="rejected";}
        public static string Improve(string original){
            if(String.IsNullOrWhiteSpace(original))return "";
            if((original.Contains("버전") || original.Contains("시각")) && original.Length<=25)return original;
            var lines=new List<string>{original};
            if(!Has(original,"폴더","대상","점검표","입력"))lines.Add(Localization.Text("대상과 허용 범위: [사용할 입력을 지정]"));
            if(!Has(original,"형식","목록","요약","표로"))lines.Add(Localization.Text("결과 형식: [원하는 형식을 지정]"));
            if(!Has(original,"검증","확인"))lines.Add(Localization.Text("완료 기준: [결과를 확인할 방법을 지정]"));
            return String.Join("\n",lines);
        }
        public int IdleBatch(IEnumerable<Entry> rows,bool foreground,bool idle,int budget,DateTime now){
            if(foreground || !idle || PauseDream || budget<1 || Memory.Count==0)return 0;
            int count=Math.Min(Math.Min(budget,16),Memory.Count);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int indexed=0;
            for(int i=0;i<count && timer.ElapsedMilliseconds<80;i++){
                if(DreamPosition<0 || DreamPosition>=Memory.Count)DreamPosition=0;
                var link=Memory[DreamPosition++];
                var source=rows.FirstOrDefault(e=>e.Id==link.Id && !e.Demo);
                if(source==null){Forget(link.Id);DreamPosition--;if(Memory.Count==0)break;continue;}
                var key=Key(Intent(source));
                if(key==link.IndexedIntent && source.State==link.IndexedState)continue;
                link.IndexedIntent=key;link.IndexedState=source.State;indexed++;
            }
            if(indexed>0)Indexed=now;return indexed;
        }
        public static string Manifest(string operation){
            if(operation!="공통 행 찾기" && operation!="목록 변경 비교")throw new InvalidOperationException(Localization.Text("허용하지 않은 정의입니다."));
            return "OpenDot-Skill/1\nAgent="+operation+"\nSkill="+operation+"\nInputs=two-text-lists\nPermission=memory-only";
        }
        public static string ReadManifest(string text){
            foreach(var name in new[]{"공통 행 찾기","목록 변경 비교"})if(text==Manifest(name))return name;
            throw new InvalidOperationException(Localization.Text("정의 형식 또는 요청 권한을 확인하세요. 허용된 로컬 정의만 가져올 수 있습니다."));
        }
        public string BriefDue(DateTime now){
            string key=now.ToString("yyyy-MM-dd");
            if(!NotifyBrief)return null;
            if(now.Hour>=Evening){if(EveningKey==key)return null;EveningKey=key;return "퇴근";}
            if(now.Hour>=Morning && MorningKey!=key){MorningKey=key;return "출근";}
            return null;
        }
    }
}

