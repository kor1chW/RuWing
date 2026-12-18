using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;

static class Check {
    static Func<string,string> translate;
    static int checks,errors;
    static void Expect(string en,string ru) {
        string actual=translate(en);
        if(ru!=actual){errors++; Console.WriteLine("Unexpected result for "+en+" => "+actual+" expected "+ru);}
        checks++;
    }
    static int Main(string[] args) {
        var dll=Assembly.LoadFrom(args[0]);
        var lexType=dll.GetType("RuWing.Lexicon",true);
        object lex=Activator.CreateInstance(lexType);
        translate=(Func<string,string>)Delegate.CreateDelegate(typeof(Func<string,string>),lex,lexType.GetMethod("Translate"));
        int entries=(int)lexType.GetProperty("Count").GetValue(lex,null);
        var used=new HashSet<string>();
        var tokens=new Regex(@"<bind=[^>]+>|\{\d+(?:[,:][^}]*)?\}");
        int hashed=0,templates=0;
        using(var reader=new StreamReader(dll.GetManifestResourceStream("ru.tsv"),Encoding.UTF8)){
            string line;
            while((line=reader.ReadLine())!=null) {
                var fields=line.Split('\t');
                if(fields.Length!=2 || !used.Add(fields[0]) || String.IsNullOrWhiteSpace(fields[1]))
                    throw new Exception("Malformed or duplicate entry: "+fields[0]);
                string k=fields[0],v=fields[1].Replace("\\n","\n");
                if(k.StartsWith("#") && k.Length==45){hashed++;continue;}
                if(k.StartsWith("@@")){
                    templates++;
                    k=k.Substring(2);
                    foreach(Match token in tokens.Matches(k)){
                        string sample=token.Value.StartsWith("<bind")?"<sprite name=\"controller/keyboard/left_shift\">":"42";
                        k=k.Replace(token.Value,sample);
                        v=v.Replace(token.Value,sample);
                    }
                }
                Expect(k,v);
            }
        }
        if(entries!=used.Count)throw new Exception("Count mismatch");
        Expect("  SETTINGS  ","  НАСТРОЙКИ  ");
        Expect("Button Hold Delay (0.73)","Время удержания кнопки (0.73)");
        Expect("Press <sprite name=\"controller/mouse/button_5\">","Нажмите <sprite name=\"controller/mouse/button_5\">");
        Expect("<b>SETTINGS</b>","<b>НАСТРОЙКИ</b>");
        Expect("SINGLEPLAYER\nSETTINGS","ОДИНОЧНАЯ\nНАСТРОЙКИ");
        Expect("AIRCRAFT","АВИАЦИЯ");
        Expect("VEHICLES","ТЕХНИКА");
        Expect("SHIPS","КОРАБЛИ");
        Expect("BUILDINGS","ЗДАНИЯ");
        Expect("MISSILES","РАКЕТЫ");
        Expect("Length:","Длина:");
        Expect("RCS:","ЭПР:");
        Expect("The first group is on board. ", "Первая группа на борту. ");
        Expect("If you need to, reverse to give yourself some extra take-off room.\nTake off fast now!", "Если не хватает места для разбега, сдайте назад.\nСрочно взлетайте!");
        Expect("Extend gear.\nThat must be enough space. Punch it!", "Выпустите шасси.\nДля разбега хватит. Полный газ!");
        Expect("Destroy aircraft factories", "Уничтожить авиазаводы");
        Expect("Мой позывной",null);
        Expect("SFB-81 Darkreach",null);
        Expect("Whatever_999",null);
        Expect("100%",null);
        if(args.Length>1){
            foreach(string line in File.ReadAllLines(args[1],Encoding.UTF8)){
                var pair=line.Split('\t');
                Expect(pair[0].Replace("\\n","\n"),pair[1].Replace("\\n","\n"));
            }
        }
        if(errors>0){Console.WriteLine("Failures: "+errors);return 1;} Console.WriteLine("OK. Entries: "+entries+"; templates: "+templates+"; digests: "+hashed+"; comparisons: "+checks);
        return 0;
    }
}


