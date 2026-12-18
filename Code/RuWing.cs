using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using TMPro;
using Object=UnityEngine.Object;

[assembly: AssemblyVersion("0.2.3.0")]
[assembly: AssemblyFileVersion("0.2.3.0")]
[assembly: AssemblyTitle("RuWing")]
[assembly: AssemblyDescription("Russian interface for Nuclear Option")]
namespace RuWing {
    [BepInPlugin("com.ruwing.nuclearoption","RuWing","0.2.3")]
    [BepInProcess("NuclearOption.exe")]
    public sealed class Plugin:BaseUnityPlugin {
        internal Font regular;
        internal TMP_FontAsset mono;
        internal Lexicon words;
        ConfigEntry<bool> russian;
        readonly Dictionary<Graphic,Label> labels=new Dictionary<Graphic,Label>();
        readonly List<Graphic> expired=new List<Graphic>();
        readonly Queue<Label> pending=new Queue<Label>();
        readonly Dictionary<Canvas,int> counts=new Dictionary<Canvas,int>();
        readonly List<Button> switches=new List<Button>();
        Canvas[] canvases=new Canvas[0];
        float checkScenes,checkObjects;
        bool active,ready;
        int errors;
        void Awake(){
            if(Application.isBatchMode){enabled=false;return;}
            russian=Config.Bind("Language","Russian",true,"Enable Russian UI. Change using the language button in Settings.");
            active=russian.Value;
            words=new Lexicon();
            Logger.LogInfo("Unity "+Application.unityVersion+" / Nuclear Option "+Application.version+" / "+words.Count+" entries.");
        }
        // Unity loads the font directly from this private cache. No system
        // installation, DLL patch, external path, or download is required.
        string Extract(string name){
            string folder=Path.Combine(Paths.CachePath,"RuWing");
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,name);
            using(var s=typeof(Plugin).Assembly.GetManifestResourceStream(name))
            using(var m=new MemoryStream()){
                s.CopyTo(m);byte[] bytes=m.ToArray();
                if(!File.Exists(file) || !Same(File.ReadAllBytes(file),bytes))File.WriteAllBytes(file,bytes);
            }
            return file;
        }
        static bool Same(byte[] a,byte[] b){
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
        void Start(){
            if(words==null)return;
            try{
                Extract("OFL.txt"); Extract("AUTHORS.txt");
                regular=new Font(Extract("RuWingMono-Regular.ttf"));
                regular.name="RuWing Mono";regular.hideFlags=HideFlags.HideAndDontSave;
                // File-backed Font is a TextCore source only. Legacy BestFit cannot render it on 6000.3.
                mono=TMP_FontAsset.CreateFontAsset(regular,64,7,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
                mono.name="RuWing Mono SDF";mono.hideFlags=HideFlags.HideAndDontSave;
                mono.material.hideFlags=HideFlags.HideAndDontSave;
                mono.atlasTexture.hideFlags=HideFlags.HideAndDontSave;
                string missing;
                if(!mono.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,/:;()?!+-«»—–°%…",out missing,false))
                    throw new Exception("Missing glyphs: "+missing);
                SceneManager.sceneLoaded+=Loaded;
                ready=true;
                Logger.LogInfo("RuWing Mono ready. Russian="+active);
            }catch(Exception e){Logger.LogError("RuWing disabled, no labels modified: "+e); enabled=false;}
        }
        void Loaded(Scene scene,LoadSceneMode mode){checkScenes=checkObjects=0;}
        void SwitchLanguage(){
            russian.Value=!active;
            Apply(russian.Value);
        }
        void Apply(bool on){
            active=on;
            for(int i=0;i<switches.Count;i++)if(switches[i])DrawLanguage(switches[i]);
            foreach(var pair in labels)if(pair.Key!=null) {
                try {if(on)Queue(pair.Value);else pair.Value.Revert();}
                catch(Exception e){Warn(e);}
            }
            checkScenes=checkObjects=0;
            Logger.LogInfo("Russian="+active);
        }
        void Warn(Exception e){if(errors++<4)Logger.LogWarning(e);}
        internal void Queue(Label label){
            if(label.queued || !active)return;
            label.queued=true;pending.Enqueue(label);
        }
        void LateUpdate(){
            if(!ready)return;
            float now=Time.unscaledTime;
            if(now>=checkScenes){
                checkScenes=now+.35f;
                canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                counts.Clear();
                foreach(var pair in labels)if(pair.Key==null)expired.Add(pair.Key);
                foreach(var key in expired)labels.Remove(key);
                expired.Clear();
                for(int i=switches.Count-1;i>=0;i--)if(!switches[i])switches.RemoveAt(i);
                foreach(var menu in Object.FindObjectsByType<SettingsMenu>(FindObjectsSortMode.None)){
                    try{AddLanguage(menu.transform.Find("LeftPanel"));}catch(Exception e){Warn(e);}
                }
            }
            if(!active)return;
            bool full=now>=checkObjects;
            if(full)checkObjects=now+.24f;
            foreach(var canvas in canvases){
                if(!canvas||!canvas.isActiveAndEnabled)continue;
                IList<Graphic> list=GraphicRegistry.GetGraphicsForCanvas(canvas);
                int seen;
                if(!full && counts.TryGetValue(canvas,out seen) && seen==list.Count)continue;
                counts[canvas]=list.Count;
                for(int i=0;i<list.Count;i++){
                    var graphic=list[i];
                    if(!(graphic is TMP_Text || graphic is Text)||!graphic)continue;
                    Label known;
                    if(labels.TryGetValue(graphic,out known)){if(full)known.CheckRow();continue;}
                    try{
                        Label label=new Label(this,graphic);
                        labels.Add(graphic,label);
                        label.Hook();
                    }catch(Exception e){Warn(e);}
                }
            }
            int amount=pending.Count;
            for(int i=0;i<amount;i++){
                var label=pending.Dequeue();
                label.queued=false;
                try{label.Refresh();}catch(Exception e){Warn(e);}
            }
        }
        void AddLanguage(Transform left){
            if(!left || left.Find("RuWing.Language"))return;
            var go=new GameObject("RuWing.Language",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            var rect=(RectTransform)go.transform;
            rect.SetParent(left,false);
            rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(-32,46);rect.anchoredPosition=new Vector2(0,-18);
            var bt=go.GetComponent<Button>();
            var bg=go.GetComponent<Image>();bt.targetGraphic=bg;
            var colors=bt.colors;
            colors.highlightedColor=new Color(1.22f,1.22f,1.22f);
            colors.pressedColor=new Color(.8f,.8f,.8f);
            colors.selectedColor=Color.white;colors.fadeDuration=.09f;bt.colors=colors;
            var title=new GameObject("RuWing.Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
            var rt=(RectTransform)title.transform;
            rt.SetParent(rect,false);rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;
            rt.sizeDelta=new Vector2(-10,0);rt.anchoredPosition=Vector2.zero;
            var txt=title.GetComponent<TextMeshProUGUI>();txt.font=mono;txt.fontSize=18;
            txt.alignment=TextAlignmentOptions.Center; txt.color=Color.white;txt.raycastTarget=false;
            txt.textWrappingMode=TextWrappingModes.NoWrap;txt.enableAutoSizing=true;
            txt.fontSizeMin=12;txt.fontSizeMax=18;
            bt.onClick.AddListener(SwitchLanguage);switches.Add(bt);DrawLanguage(bt);
        }
        void DrawLanguage(Button b){
            b.GetComponent<Image>().color=active?new Color(.19f,.39f,.39f,.96f):new Color(.33f,.37f,.40f,.96f);
            b.GetComponentInChildren<TextMeshProUGUI>().text=active?"ЯЗЫК   [RU] / EN":"ЯЗЫК    RU / [EN]";
        }
        void OnDestroy(){
            if(!ready)return;
            ready=false;
            SceneManager.sceneLoaded-=Loaded;
            foreach(var kv in labels)if(kv.Key!=null){try{kv.Value.Detach();}catch(Exception e){Warn(e);}}
            foreach(var b in switches)if(b)Destroy(b.gameObject);
            if(mono){Destroy(mono.material);foreach(var tex in mono.atlasTextures)if(tex)Destroy(tex);Destroy(mono);}
            if(regular)Destroy(regular);
        }
    }
}



