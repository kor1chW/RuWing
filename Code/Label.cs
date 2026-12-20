using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RuWing {
    // All layout changes belong to one instance, never to the source prefab.
    internal sealed class Label {
        readonly Plugin plugin;
        readonly Graphic graphic;
        readonly TMP_Text tmp;
        readonly Text old;
        readonly RectTransform rect;
        RectTransform boundary,slider;
        bool skip,busy,changed,badge,filter,inSettings,instruments,mainNavigation,weaponOption;
        Transform tags;
        float usableRow=-1;
        string container;
        internal bool queued;
        string original,translated,previous;
        float width,height,limit,alpha;
        TextMeshProUGUI mirror;
        TMP_FontAsset font;
        Material material;
        TextWrappingModes wrap;
        TextOverflowModes overflow;
        Vector4 margin;
        float size,min,max;
        float charSpacing;
        bool mapObjective,auto, social,bookStats,bookBody,bookTitle,bookWeapon;
        FontStyles style;
        FontWeight weight;
        static readonly System.Text.RegularExpressions.Regex measurement=new System.Text.RegularExpressions.Regex(@"^([+-]?\d+(?:[.,]\d+)?)[ ]*(km/h|m/s|km|kg|kt|kT|Mt|m|g|t|s)?( TNT)?$");
        static string Units(string value){
            if(String.IsNullOrEmpty(value) || value.Length>40)return null;
            if(value[0]=='$' && value.Length>2 && (value.EndsWith("m") || value.EndsWith("k"))){
                string cost=value.Substring(1,value.Length-2);
                if(cost.EndsWith(".0"))cost=cost.Substring(0,cost.Length-2);
                return cost.Replace('.',',')+(value.EndsWith("m")?" млн $":" тыс. $");
            }
            var m=measurement.Match(value.Trim());
            if(!m.Success)return null;
            string unit=m.Groups[2].Value;
            switch(unit){
                case "km/h":unit="км/ч";break;case "m/s":unit="м/с";break;
                case "km":unit="км";break;case "m":unit="м";break;
                case "kg":unit="кг";break;case "t":unit="т";break;
                case "kt":case "kT":unit="кт";break;case "Mt":unit="Мт";break;
                case "s":unit="с";break;
            }
            return m.Groups[1].Value.Replace('.',',')+(unit==""?"":" "+unit)+(m.Groups[3].Success?" ТНТ":"");
        }

        public Label(Plugin owner,Graphic g){
            plugin=owner;graphic=g;tmp=g as TMP_Text;old=g as Text;rect=g.rectTransform;
        }
        public void Hook(){
            if(graphic.name.StartsWith("RuWing.",StringComparison.Ordinal)){skip=true;return;}
            var input=graphic.GetComponentInParent<TMP_InputField>();
            var classic=graphic.GetComponentInParent<InputField>();
            // Only localize the non-editable hint, never a value the player typed.
            if((input && input.placeholder!=graphic) || (classic && classic.placeholder!=graphic)){skip=true;return;}
            mapObjective=old && rect.parent && rect.parent.GetComponent<ObjectiveMarker>();
            var btn=graphic.GetComponentInParent<Button>();
            var toggle=graphic.GetComponentInParent<Toggle>();
            var slide=graphic.GetComponentInParent<Slider>();
            if(btn && btn.transform!=rect && rect.parent==btn.transform)boundary=btn.transform as RectTransform;
            if(toggle && toggle.transform!=rect && rect.parent==toggle.transform)boundary=toggle.transform as RectTransform;
            if(slide && rect.parent==slide.transform)slider=slide.transform as RectTransform;
            container=rect.parent?rect.parent.name:"";
            // TMP dropdown items are toggles. The general toggle padding must not
            // shift just the translated rows in the weapon selector.
            weaponOption=tmp && graphic.name=="Item Label" && graphic.GetComponentInParent<WeaponSelector>();
            if(tmp && container.StartsWith("MissionSelectItem",StringComparison.Ordinal))tags=rect.parent.Find("Tag List");
            for(var p=rect.transform;p!=null;p=p.parent){
                string key=p.name.ToLowerInvariant();
                if(key.StartsWith("tag badge",StringComparison.Ordinal))badge=true;
                if(key.StartsWith("chatsettings",StringComparison.Ordinal))social=true;
                if(key=="filter tags")filter=true;
                if(key=="menubuttonspanel")mainNavigation=true;
                if(key.StartsWith("tacscreen_",StringComparison.Ordinal))instruments=true;
                if(key.StartsWith("settingsmenu",StringComparison.Ordinal))inSettings=true;
                if(key.Contains("chatmessage") || key.Contains("chatlog") || key.Contains("chatline") ||
                   key.Contains("playername") || key.Contains("username") || key.Contains("servernam") ||
                   key.Contains("lobbyname") || key.Contains("callsign") || key.Contains("nickname") ||
                   key.Contains("playernametag") || key.Contains("authorname") || key.Contains("steamname")){skip=true;return;}
            }
            if(tmp && tmp.font && tmp.font.name.IndexOf("MaterialSymbols",StringComparison.OrdinalIgnoreCase)>=0){skip=true;return;}
            bookWeapon=tmp && container.StartsWith("WeaponStation",StringComparison.Ordinal) && graphic.name.EndsWith("_name",StringComparison.Ordinal) && rect.root.Find("LeftPanel/Tabs/Aircraft_Button");
            if(tmp && (container=="BottomPanel" || container.EndsWith("Panel",StringComparison.Ordinal)) && rect.root.Find("LeftPanel/Tabs/Aircraft_Button")){
                var right=rect.root.Find("RightPanel");bookStats=right && rect.IsChildOf(right);
                bookTitle=container=="BottomPanel" && graphic.name=="UnitName";
                bookBody=container=="BottomPanel" && graphic.name=="UnitDescription";
            }
            graphic.RegisterDirtyVerticesCallback(Dirty);
            Dirty();
        }
        public void Detach(){
            if(!skip){graphic.UnregisterDirtyVerticesCallback(Dirty);Revert(); if(mirror)UnityEngine.Object.Destroy(mirror.gameObject);}
        }
        void Dirty(){if(!busy && !skip)plugin.Queue(this);}
        // Badge positions are only known after the horizontal layout has run.
        // Reserve the entire occupied span, including the space between tags.
        public void CheckRow(){
            if(ReferenceEquals(tags,null) || !tags || !tmp || !tmp.isActiveAndEnabled)return;
            float available=rect.rect.width;
            for(int i=0;i<tags.childCount;i++){
                RectTransform tag=tags.GetChild(i) as RectTransform;
                if(!tag || !tag.gameObject.activeInHierarchy)continue;
                float x=rect.InverseTransformPoint(tag.TransformPoint(new Vector3(tag.rect.xMin,0,0))).x-rect.rect.xMin;
                if(x>30)available=Mathf.Min(available,x-9);
            }
            if(Mathf.Abs(available-usableRow)>.1f){usableRow=available;limit=-1;Dirty();}
        }
        string Content { get{return tmp?tmp.text:old.text;} set{if(tmp)tmp.text=value;else old.text=value;} }
        void Capture(){
            
            if(tmp){
                font=tmp.font;material=tmp.fontSharedMaterial;size=tmp.fontSize;
                wrap=tmp.textWrappingMode;overflow=tmp.overflowMode;margin=tmp.margin;
                auto=tmp.enableAutoSizing;min=tmp.fontSizeMin;max=tmp.fontSizeMax;
                charSpacing=tmp.characterSpacing;style=tmp.fontStyle;weight=tmp.fontWeight;
            }else{
                alpha=old.canvasRenderer.GetAlpha();size=old.fontSize;
                auto=old.resizeTextForBestFit;min=old.resizeTextMinSize;max=old.resizeTextMaxSize;
            }
        }
        public void Revert(){
            previous=null;
            if(!changed || graphic==null)return;
            busy=true;
            try{
                if(tmp) {
                    tmp.font=font;tmp.fontSharedMaterial=material;
                    tmp.enableAutoSizing=false;tmp.fontSize=size;
                    tmp.fontSizeMin=min;tmp.fontSizeMax=max;tmp.enableAutoSizing=auto;
                    tmp.textWrappingMode=wrap;tmp.overflowMode=overflow;tmp.margin=margin;
                    tmp.characterSpacing=charSpacing;tmp.fontStyle=style;tmp.fontWeight=weight;
                }else{
                    if(mirror)mirror.gameObject.SetActive(false);
                    old.canvasRenderer.SetAlpha(alpha);
                }
                if(tmp && Content==translated)Content=original;
                changed=false;original=translated=null;
            }finally{busy=false;}
        }
        public void Refresh(){
            if(!graphic || skip || !graphic.isActiveAndEnabled)return;
            string current=Content;
            float bound=boundary?boundary.rect.width:slider?slider.rect.width:0;
            if(!changed && current==previous)return;
            if(changed && (tmp ? current==translated && tmp.font==plugin.mono : current==original && mirror && mirror.gameObject.activeSelf && old.canvasRenderer.GetAlpha()==0 && old.color==mirror.color)
               && Mathf.Abs(rect.rect.width-width)<.05f && Mathf.Abs(rect.rect.height-height)<.05f && Mathf.Abs(limit-bound)<.05f)return;
            string source=changed && current==translated ? original : current;
            string ru=source==original?translated:plugin.words.Translate(source);
            bool uniform=source=="VTOL" || source=="PvE" || source=="PvP";
            if(filter && source!=null && (source.StartsWith("PvE (") || source.StartsWith("PvP (")))uniform=true;
            if(inSettings && !String.IsNullOrEmpty(source) && source.Length<15 && Char.IsDigit(source[0]) && ru==null)uniform=true;
            if(bookStats && !String.IsNullOrEmpty(source) && (Char.IsDigit(source[0]) || source[0]=='$')){
                ru=Units(source) ?? source;uniform=true;
            }else if(uniform)ru=source;
            if(bookWeapon && source=="12.7mm Rotary Machine Gun")ru="Многоств. пулемёт 12,7 мм";
            if(social && source=="Muted")ru="Без звука";
            if(social && source=="Blocked")ru="Скрытые";
            if(social && source=="Kicked")ru="Исключённые";
            if(social && source=="Banned")ru="Заблокированные";
            if(social && source=="Block Lists")ru="СПИСКИ ИГРОКОВ";
            if(social && source=="Player Name Settings")ru="ИМЕНА ИГРОКОВ";
            if(social && source=="Test TTS Speed")ru="Проверить озвучку";
            if(social && source=="Profanity filter")ru="Фильтр брани";
            if(social && source=="Text To Speech Enabled")ru="Озвучивать чат";
            if(inSettings && source=="HMD/HUD Text Scaling")ru="Текст ИЛС и НШИ";
            if(inSettings && source=="HMD SETTINGS")ru="НАСТРОЙКИ НШИ";
            if(inSettings && source=="Corner")ru="В углу";
            if(mainNavigation && source=="SINGLEPLAYER")ru="ОДИНОЧНАЯ ИГРА";
            if(source=="TWR" && !graphic.name.Contains("TWR"))ru="КДП";
            if(container.StartsWith("Killfeed_",StringComparison.Ordinal) && source=="Vehicles")ru="Техника";
            if(container.EndsWith("Selector",StringComparison.Ordinal)){
                if(source=="Enemy")ru="Враг";
                if(source=="Friendly")ru="Свои";
            }
            if((badge || filter) && ru!=null){
                ru=ru.Replace("Одиночная игра","Одиночная").Replace("Сетевая игра","Сеть")
                    .Replace("Архипелаг Игнус","Игнус").Replace("Нагорье Инверно","Инверно");
            }
            if(tags && ru!=null){
                ru=ru.Replace("Ground Control • ","GC • ").Replace("Свободный полёт • ","Полёт • ")
                     .Replace("Архипелаг Игнус","Игнус").Replace("Нагорье Инверно","Инверно")
                     .Replace(" (кооп., ", " (").Replace("Защита от ракет с РЛ-наведением","Защита от РЛ-ракет");
            }
            if(String.IsNullOrEmpty(ru) || (ru==source && !uniform)){
                if(changed)Revert();
                previous=current;return;
            }
            if(!changed)Capture();
            busy=true;
            try{
                changed=true;original=source;translated=ru;limit=bound;
                width=rect.rect.width;height=rect.rect.height;
                bool button=!weaponOption && boundary && bound>10 && height>10 && ru.IndexOf('\n')<0 && ru.Length<80;
                if(tmp){
                    tmp.font=plugin.mono;
                    tmp.fontSharedMaterial=plugin.TranslationMaterial(font,material);
                    tmp.characterSpacing=0;
                    if(social || bookStats || bookBody){
                        tmp.fontStyle=social && source=="Block Lists"?FontStyles.Bold:FontStyles.Normal;
                        tmp.fontWeight=FontWeight.Regular;
                    }
                    if(bookWeapon){
                        tmp.margin=new Vector4(margin.x,margin.y,Mathf.Max(82,margin.z),margin.w);
                        tmp.textWrappingMode=TextWrappingModes.NoWrap;
                        tmp.overflowMode=TextOverflowModes.Truncate;
                    }else if(tags){
                        tmp.margin=new Vector4(margin.x,margin.y,Mathf.Max(margin.z,usableRow>30?width-usableRow:0),margin.w);
                        tmp.textWrappingMode=TextWrappingModes.NoWrap;
                        tmp.overflowMode=TextOverflowModes.Truncate;
                    }else if(button){
                        float pad=Mathf.Max(0,(width-bound)*.5f)+Mathf.Clamp(bound*.05f,3,11);
                        tmp.margin=new Vector4(Mathf.Max(margin.x,pad),margin.y,Mathf.Max(margin.z,pad),margin.w);
                        tmp.textWrappingMode=TextWrappingModes.NoWrap;
                        tmp.overflowMode=TextOverflowModes.Truncate;
                    }
                    if(bookTitle){
                        tmp.enableAutoSizing=false;
                        tmp.fontSize=Mathf.Min(31.5f,795f/(.56f*Mathf.Max(1,ru.Length)));
                        tmp.textWrappingMode=TextWrappingModes.NoWrap;
                    }else if(height>8 && width>12 && (button || ru.Length<105 || graphic.name=="MissionDescription" || graphic.name=="UnitDescription" || (width>=350 && height>=90)) && !(graphic.GetComponent<ContentSizeFitter>())){
                        float top=auto&&max>0?max:size;
                        // Match the 12.40 unit advance of the native 24 pt Brass Mono TMP asset.
                        if(font && font.name.StartsWith("Brass Mono",StringComparison.OrdinalIgnoreCase))top*=.923f;
                        if(social && graphic.name!="ButtonLabel")top=source=="Block Lists"?19f:18.7f;
                        if(bookStats)top=18.7f;
                        if(mainNavigation)top=Mathf.Min(top,22);
                        if(top>2){
                            tmp.fontSize=top;
                            tmp.fontSizeMax=top;
                            tmp.fontSizeMin=Mathf.Min(top,Mathf.Max(8,top*(instruments ? .4f : .57f)));
                            tmp.enableAutoSizing=true;
                        }
                    }
                }else{
                    PaintLegacy(ru,button);
                }
                if(tmp && current!=ru)Content=ru;
            }finally{busy=false;}
        }
        // Keep the original text, its layout measurements and callbacks intact.
        // On Unity 6 a Font loaded from a path is unsuitable for uGUI BestFit.
        void PaintLegacy(string value,bool button){
            if(!mirror){
                var obj=new GameObject("RuWing.Caption",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI),typeof(LayoutElement));
                obj.GetComponent<LayoutElement>().ignoreLayout=true;
                obj.transform.SetParent(rect,false);
                mirror=obj.GetComponent<TextMeshProUGUI>();
                mirror.font=plugin.mono;mirror.raycastTarget=false;
                mirror.enableAutoSizing=true;
                mirror.richText=old.supportRichText;
                mirror.overflowMode=TextOverflowModes.Truncate;
            }
            int align=(int)old.alignment;
            float anchorX=(align%3)*.5f,anchorY=1-(align/3)*.5f;
            float sx=Mathf.Max(.01f,Mathf.Abs(rect.localScale.x));
            float sy=Mathf.Max(.01f,Mathf.Abs(rect.localScale.y));
            var parent=rect.parent as RectTransform;
            float parentWidth=parent?parent.rect.width:0;
            float w=width*sx,hh=height*sy;
            float em=old.fontSize*sy;
            if(old.font && old.font.name.StartsWith("regular",StringComparison.OrdinalIgnoreCase) && em>=26)em*=.44f;
            if(em>=26 && height<=48)em=20;
            if(button && limit>20)w=Mathf.Min(limit-12,Mathf.Max(w,limit*.88f));
            else if(slider && limit>100)w=limit-8;
            else if(old.horizontalOverflow==HorizontalWrapMode.Overflow && parentWidth>110){
                if(anchorX==.5f && Mathf.Abs(rect.anchoredPosition.x)<16)w=Mathf.Max(w,parentWidth-20);
                else if(anchorX==0)w=Mathf.Max(w,parentWidth*.59f);
                else if(anchorX==1)w=Mathf.Max(w,parentWidth*.35f);
            }
            // Map markers use a small local rect and are scaled by the map. Fit in local
            // units so the general minimum text size cannot clip the tail of a goal.
            if(mapObjective){
                float advance=.56f*Mathf.Max(1,value.Length);
                float point=Mathf.Min(Mathf.Clamp(old.fontSize,13f,18f),246f/advance);
                if(point<11f)point=12f;
                w=Mathf.Clamp(advance*point+8f,160f,256f)*sx;
                hh=Mathf.Max(20f,point*1.35f*Mathf.Ceil(advance*point/250f))*sy;
                em=point*sy;
            }
            if(graphic.name=="VersionNumber"){w=Mathf.Max(w,270);em=18;}
            if(inSettings){
                if(container.EndsWith("Selector",StringComparison.Ordinal)){w=72;em=17;}
                else if(container=="HUDTime" && anchorX==.5f){w=76;em=16;}
                else if(container=="HUDWeapons" && anchorX==.5f){w=72;em=17;}
                else if(container=="Handle Slide Area" && rect.anchoredPosition.y>1){w=74;em=17;}
                else if(container=="Handle Slide Area"){em=18;}
                else if(anchorX==0 && parentWidth>450 && parentWidth<590){
                    if(container.StartsWith("Killfeed_",StringComparison.Ordinal))w=166;
                    else if(container.EndsWith("Volume",StringComparison.Ordinal)){w=207;em=18;}
                    else if(container.EndsWith("Interval",StringComparison.Ordinal) ||
                            container.StartsWith("HMD",StringComparison.Ordinal) ||
                            container.EndsWith("Scaling",StringComparison.Ordinal))w=209;
                    else if(container=="Inertia" || container=="FieldOfView" || container=="ExternalFieldOfView" ||
                            container=="LandingCam" || container=="RadialMenuControl")w=212;
                    else if(container=="LagPip" || container=="Gauges")w=275;
                    else if(container=="InputSourceDropDown")w=360;
                    else if(boundary)w=parentWidth-82;
                }
                if(anchorX==1 && Mathf.Abs(rect.anchoredPosition.x)>100){w=125;em=17;}
            }
            bool line=button || slider || (hh<=52 && value.Length<100 && value.IndexOf('\n')<0);
            if(old.font && old.font.name.StartsWith("regular",StringComparison.OrdinalIgnoreCase))em*=.935f;
            if(inSettings && !slider && em>=15 && graphic.name!="label")em=18.7f;
            if(inSettings && (container=="HUDTime" || container=="HUDWeapons") && anchorX==.5f)em=17.5f;
            if(mapObjective)line=value.Length<=37;
            if(line)hh=Mathf.Max(hh,em*1.4f);
            var tr=mirror.rectTransform;
            tr.pivot=tr.anchorMin=tr.anchorMax=new Vector2(anchorX,anchorY);
            tr.anchoredPosition=Vector2.zero;
            tr.sizeDelta=new Vector2(Mathf.Max(10,w)/sx,Mathf.Max(10,hh)/sy);
            mirror.alignment=align==0?TextAlignmentOptions.TopLeft:align==1?TextAlignmentOptions.Top:
                             align==2?TextAlignmentOptions.TopRight:align==3?TextAlignmentOptions.MidlineLeft:
                             align==4?TextAlignmentOptions.Midline:align==5?TextAlignmentOptions.MidlineRight:
                             align==6?TextAlignmentOptions.BottomLeft:align==7?TextAlignmentOptions.Bottom:TextAlignmentOptions.BottomRight;
            mirror.fontSizeMax=em/sy;
            mirror.fontSizeMin=mapObjective?8f:Mathf.Min(em,Mathf.Max(8,em*.55f))/sy;
            if(mapObjective)mirror.overflowMode=TextOverflowModes.Overflow;
            mirror.textWrappingMode=line?TextWrappingModes.NoWrap:TextWrappingModes.Normal;
            mirror.color=old.color;
            mirror.fontStyle=(old.fontStyle==FontStyle.Italic || old.fontStyle==FontStyle.BoldAndItalic)?FontStyles.Italic:FontStyles.Normal;
            if(inSettings){
                bool heading=graphic.name.IndexOf("Header",StringComparison.OrdinalIgnoreCase)>=0 ||
                    (value.Length>4 && value==value.ToUpperInvariant() && Char.IsLetter(value[0]));
                mirror.fontStyle=heading?FontStyles.Bold:FontStyles.Normal;
            }else if(old.fontStyle==FontStyle.Bold || old.fontStyle==FontStyle.BoldAndItalic)mirror.fontStyle|=FontStyles.Bold;
            mirror.text=value;
            mirror.gameObject.SetActive(true);
            old.canvasRenderer.SetAlpha(0f);
        }
    }
}



