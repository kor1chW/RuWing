using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace RuWing {
    // All lookups run on the Unity main thread. Long source texts are keyed by
    // their digest so that we don't distribute mission and encyclopedia files.
    public sealed class Lexicon {
        readonly Dictionary<string,string> exact = new Dictionary<string,string>(StringComparer.Ordinal);
        readonly Dictionary<string,string> folded = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly List<Template> templates = new List<Template>();
        readonly SHA256 sha = SHA256.Create();
        static readonly Regex spaces = new Regex(@"\s+");
        static readonly Regex markup = new Regex(@"^(<(?:(?:color|size|b|i|u|link|smallcaps|mark)(?:=[^>]+)?)>)(.+)(</[a-z]+>)$", RegexOptions.Singleline);
        static readonly Regex options = new Regex(@"^(.+?)\s*(\([-+0-9.,% ]+\)|\[[0-9]+\]|[:：])$");
        static readonly Regex counters = new Regex(@"^(.{2,65}?)(\s*(?:[:+]| -)?\s+[-+$]?\d[\d.,:/%° ]*(?:ms|px|FPS|s|m|km|kg)?)$");
        static readonly Regex slots = new Regex(@"<bind=[^>]+>|\{\d+(?:[,:][^}]*)?\}");
        static readonly Regex segments = new Regex(@"(\r?\n|\v|<br>|</?(?:b|u|i|size|color|link|smallcaps|mark)(?:=[^>]+)?>)");
        static readonly Regex whitespaceOnly = new Regex(@"^\s*$");
        static readonly Regex spaceAtEnd = new Regex(@"\s+$");
        static readonly Regex spaceAtStart = new Regex(@"^\s+");
        public int Count { get {return exact.Count + templates.Count;} }
        public Lexicon() {
            Assembly asm=typeof(Lexicon).Assembly;
            foreach(string res in asm.GetManifestResourceNames()) {
                if(!res.EndsWith(".tsv",StringComparison.Ordinal)) continue;
                using(var reader=new StreamReader(asm.GetManifestResourceStream(res),Encoding.UTF8)) {
                    string line;
                    while((line=reader.ReadLine())!=null) {
                        var tab=line.IndexOf('\t');
                        if(tab<1 || line.Length<=tab+1) continue;
                        string k=line.Substring(0,tab).Replace("\\n","\n");
                        string ru=line.Substring(tab+1).Replace("\\n","\n");
                        if(k.StartsWith("@@",StringComparison.Ordinal)) {
                            templates.Add(new Template(k.Substring(2),ru)); continue;
                        }
                        exact[k]=ru;
                        if(!folded.ContainsKey(k) || k!=k.ToUpperInvariant()) folded[k]=ru;
                    }
                }
            }
        }
        // Literal sections must match in their entirety. Captures contain actual
        // controls supplied by Rewired, dynamic numbers, or other UI arguments.
        sealed class Template {
            readonly Regex regex;
            readonly string start, required, ru;
            readonly Dictionary<string,int> group = new Dictionary<string,int>();
            public Template(string key,string target) {
                ru=target;
                var m=slots.Match(key);
                start=m.Success ? key.Substring(0,m.Index) : key;
                required="";
                foreach(string part in slots.Split(key))if(part.Length>required.Length)required=part;
                int index=0, pos=0;
                var source=new StringBuilder("^");
                foreach(Match token in slots.Matches(key)){
                    source.Append(Regex.Escape(key.Substring(pos,token.Index-pos)));
                    source.Append("(.{0,800}?)");
                    group[token.Value]=++index;
                    pos=token.Index+token.Length;
                }
                source.Append(Regex.Escape(key.Substring(pos))+"$");
                regex=new Regex(source.ToString(),RegexOptions.Singleline,TimeSpan.FromMilliseconds(10));
            }
            public string Try(string key) {
                if(!key.StartsWith(start,StringComparison.Ordinal) || (start!=required && key.IndexOf(required,StringComparison.Ordinal)<0))return null;
                Match match;
                try {match=regex.Match(key);} catch(RegexMatchTimeoutException){return null;}
                if(!match.Success)return null;
                return slots.Replace(ru,delegate(Match item){
                    int n;return group.TryGetValue(item.Value,out n) ? match.Groups[n].Value : item.Value;
                });
            }
        }
        public static string Clean(string s) {
            return spaces.Replace(s.Trim()," ");
        }
        string Lookup(string key) {
            if(key.Length==0)return null;
            string result;
            if(exact.TryGetValue(key,out result))return result;
            if(key.Length>100){
                string id="#"+Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(key)));
                if(exact.TryGetValue(id,out result))return result;
            }
            if(folded.TryGetValue(key,out result))return key.ToUpperInvariant()==key?result.ToUpperInvariant():result;
            return null;
        }
        string MatchKey(string s){
            var result=Lookup(s);
            if(result!=null)return result;
            if(s.Length<4)return null;
            foreach(var t in templates){
                if((result=t.Try(s))!=null)return result;
            }
            return null;
        }
        string Fragment(string s) {
            var hit=MatchKey(s);
            if(hit!=null)return hit;
            if(s.Length>240 || s.Length<3)return null;
            var m=options.Match(s);
            if(m.Success){
                hit=Lookup(m.Groups[1].Value.Trim());
                if(hit!=null)return hit+(m.Groups[2].Value.StartsWith(":")?"":" ")+m.Groups[2].Value;
            }
            if(s.Length<120 && (m=counters.Match(s)).Success){
                hit=Lookup(m.Groups[1].Value);
                if(hit!=null)return hit+m.Groups[2].Value;
            }
            return null;
        }
        static string Preserve(string s,string text){
            return spaceAtStart.Match(s).Value+text+spaceAtEnd.Match(s).Value;
        }
        public string Translate(string raw){
            if(String.IsNullOrEmpty(raw)||raw.Length>24000)return null;
            bool latin=false;
            foreach(char c in raw)if((c>='a'&&c<='z')||(c>='A'&&c<='Z')){latin=true;break;}
            if(!latin)return null;
            if(raw.Length<40 && Char.IsDigit(raw[0]) && raw.IndexOf(' ')<0 && raw.IndexOf('-')<0 && raw.IndexOf('<')<0)return Lookup(raw);
            var key=Clean(raw);
            string result=Fragment(key);
            if(result!=null)return Preserve(raw,result);
            if(raw.IndexOfAny(new[]{'<','\n','\v'})<0)return null;
            var outer=markup.Match(raw.Trim());
            if(outer.Success){
                string body=MatchKey(Clean(outer.Groups[2].Value));
                if(body!=null)return Preserve(raw,outer.Groups[1].Value+body+outer.Groups[3].Value);
            }
            var parts=segments.Split(raw);
            bool changed=false;
            for(int i=0;i<parts.Length;i+=2){
                if(whitespaceOnly.IsMatch(parts[i]))continue;
                result=Fragment(Clean(parts[i]));
                if(result!=null){parts[i]=Preserve(parts[i],result);changed=true;}
            }
            return changed?String.Concat(parts):null;
        }
    }
}
