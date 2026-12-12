using System;
using System.Linq;
namespace OpenDot {
    internal static class KnowledgeTests {
        internal static void Run(){
            var k=new KnowledgeStore();var j=new Journal();
            var a=j.Add("a","목록 비교","done","결과",false);var b=j.Add("b","목록 비교","done","결과",false);
            if(k.Groups(j.Items,DateTime.Now).Any())throw new Exception("knowledge consent");
            foreach(var e in j.Items)k.Memory.Add(new MemoryLink{Id=e.Id,Project="test"});
            if(k.Groups(j.Items,DateTime.Now).Single().Count()!=2)throw new Exception("knowledge discovery");
            k.Register(a,"목록 변경 비교");var pair=k.Pairs.Single();
            if(k.Invoke(pair,j.Items,"A","B")!=Journal.Compare("A","B"))throw new Exception("skill result");
            k.Forget(a.Id);
            if(k.Pairs.Any() || k.Allowed(j.Items).Count!=1)throw new Exception("memory revocation");
        }
    }
}
