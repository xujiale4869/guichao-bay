using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Deepsea {
 public sealed partial class SeaLifeUI:MonoBehaviour {
  SeaLifeRuntime game;Canvas canvas;RectTransform root,panel,activity,noticePanel,persistentToolbar;TMP_FontAsset font;TextMeshProUGUI status,hint,notice,activityTitle,toolALabel,toolBLabel,boardLabel;Image progressFill,tensionFill;Button toolA,toolB,boardButton;bool hud=true;
  readonly Color ink=new Color(.93f,.95f,.92f),dim=new Color(.65f,.76f,.75f),gold=new Color(.96f,.79f,.48f),bg=new Color(.035f,.09f,.11f,.96f),button=new Color(.09f,.19f,.21f,1);
  public void Initialize(SeaLifeRuntime g){game=g;font=Resources.Load<TMP_FontAsset>("SeaLifeV21/SeaLifeChinese");if(font==null)font=Resources.Load<TMP_FontAsset>("UI/ChineseUI");
   var go=new GameObject("海湾生活 · 统一界面",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;root=go.GetComponent<RectTransform>();go.transform.SetParent(transform,false);var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
   if(FindObjectOfType<EventSystem>()==null)new GameObject("生活界面输入",typeof(EventSystem),typeof(StandaloneInputModule));
   var head=Surface(root,"场所与收藏",new Vector2(590,106),new Vector2(24,-24),new Vector2(0,1),new Vector2(0,1));Text(head,"深海灯塔  /  海湾生活",28,gold,new Rect(20,13,550,38));status=Text(head,"",20,ink,new Rect(20,57,550,35));
   var hints=Surface(root,"情境操作",new Vector2(1040,64),new Vector2(0,104),new Vector2(.5f,0),new Vector2(.5f,0));hint=Text(hints,"",22,ink,new Rect(20,10,1000,45));hint.alignment=TextAlignmentOptions.Center;
   var toolbar=Surface(root,"主要行动",new Vector2(1040,62),new Vector2(0,24),new Vector2(.5f,0),new Vector2(.5f,0));persistentToolbar=toolbar;toolA=Button(toolbar,"1  钓竿",()=>{if(game.InRoom)game.OpenPanel(1);else game.SelectTool(0);},new Rect(10,8,185,46));toolB=Button(toolbar,"2  挂钩",()=>{if(game.InRoom)game.ToggleCloseView();else game.SelectTool(1);},new Rect(205,8,185,46));Button(toolbar,"Tab  活鱼箱",()=>game.OpenPanel(2),new Rect(400,8,205,46));boardButton=Button(toolbar,"F  上下船",()=>game.ToggleBoard(),new Rect(615,8,205,46));Button(toolbar,"Esc  暂停",()=>{game.Paused=!game.Paused;Time.timeScale=game.Paused?0:1;RebuildPanel();},new Rect(830,8,200,46));
   toolALabel=toolA.GetComponentInChildren<TextMeshProUGUI>();toolBLabel=toolB.GetComponentInChildren<TextMeshProUGUI>();boardLabel=boardButton.GetComponentInChildren<TextMeshProUGUI>();
   noticePanel=Surface(root,"短时反馈",new Vector2(780,80),new Vector2(120,-24),new Vector2(.5f,1),new Vector2(.5f,1));notice=Text(noticePanel,"",21,gold,new Rect(18,10,744,60));notice.alignment=TextAlignmentOptions.MidlineLeft;
   activity=Surface(root,"钓鱼反馈",new Vector2(650,160),new Vector2(0,190),new Vector2(.5f,0),new Vector2(.5f,0));activityTitle=Text(activity,"",22,gold,new Rect(20,12,610,32));Text(activity,"收线",18,ink,new Rect(20,58,74,28));Text(activity,"张力",18,ink,new Rect(20,103,74,28));progressFill=Meter(activity,new Rect(96,62,530,18),new Color(.34f,.72f,.69f));tensionFill=Meter(activity,new Rect(96,107,530,18),new Color(.93f,.66f,.32f));activity.gameObject.SetActive(false);
  }
  RectTransform Node(Transform parent,string name){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return go.GetComponent<RectTransform>();}
  void Anchor(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 size,Vector2 position){r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.sizeDelta=size;r.anchoredPosition=position;}
  void Position(RectTransform r,Rect rect){Anchor(r,new Vector2(0,1),new Vector2(0,1),rect.size,new Vector2(rect.x,-rect.y));}
  RectTransform Surface(Transform parent,string name,Vector2 size,Vector2 position,Vector2 anchor,Vector2 pivot){var r=Node(parent,name);Anchor(r,anchor,pivot,size,position);var image=r.gameObject.AddComponent<Image>();image.color=bg;SkinSurfaceV29(image);return r;}
  TextMeshProUGUI Text(Transform parent,string value,int size,Color color,Rect rect){var r=Node(parent,"文字");Position(r,rect);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=Mathf.Min(size,18);t.fontSizeMax=size;t.text=value;t.color=color;t.enableWordWrapping=true;t.overflowMode=TextOverflowModes.Ellipsis;t.raycastTarget=false;return t;}
  Button Button(Transform parent,string title,Action action,Rect rect,bool enabled=true){var r=Node(parent,title);Position(r,rect);var image=r.gameObject.AddComponent<Image>();image.color=button;SkinButtonV29(image);var b=r.gameObject.AddComponent<Button>();var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.75f,.91f,.88f);c.pressedColor=new Color(.60f,.76f,.72f);c.disabledColor=new Color(.55f,.62f,.62f,.7f);b.colors=c;b.targetGraphic=r.GetComponent<Image>();b.interactable=enabled;b.onClick.AddListener(()=>{game.Cue();action();});var t=Text(r,title,20,enabled?ink:dim,new Rect(8,5,rect.width-16,rect.height-8));t.alignment=TextAlignmentOptions.Center;return b;}
  Image Meter(Transform parent,Rect rect,Color color){var r=Node(parent,"进度背景");Position(r,rect);r.gameObject.AddComponent<Image>().color=new Color(.13f,.24f,.25f);var fill=Node(r,"进度");fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;var image=fill.gameObject.AddComponent<Image>();image.color=color;return image;}
  public bool PointerOverUi(){return SeaWaterArtUpgradeV26.PointerOverTuningPanelV262||(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject());}
  public void Refresh(){
   if(Input.GetKeyDown(KeyCode.F10)){hud=!hud;canvas.enabled=hud;}
   bool reeling=game.fishingStage==4;
   if(activity.gameObject.activeSelf!=reeling)activity.gameObject.SetActive(reeling);
   if(reeling){if(activityTitle.text!=game.Hint)activityTitle.text=game.Hint;progressFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(game.catchProgress/100),1);tensionFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(game.tension/100),1);}
   if(persistentToolbar!=null&&!persistentToolbar.gameObject.activeSelf)return;
   status.text=(game.InRoom?"海洋小馆":game.OnFoot?"红枫码头":"红枫海岬")+"   ·   活鱼 "+game.CarryCount+" / "+game.MaxCarryCount+"   ·   金币 "+game.save.coins;
   if(hint.text!=game.Hint)hint.text=game.Hint;
   string nText=Time.unscaledTime<game.NoticeTime?game.Notice:"";
   if(notice.text!=nText)notice.text=nText;
   if(noticePanel.gameObject.activeSelf!=(nText.Length>0))noticePanel.gameObject.SetActive(nText.Length>0);
   string aText=game.InRoom?"B  布置展室":"1  钓竿",bText=game.InRoom?(game.CloseView?"V  返回房间":"V  近景观赏"):"2  挂钩",fText=game.InRoom?"F  返回码头":game.OnFoot?"F  登船":"F  下船";
   if(toolALabel.text!=aText)toolALabel.text=aText;
   if(toolBLabel.text!=bText)toolBLabel.text=bText;
   toolA.interactable=toolB.interactable=game.InRoom||!game.OnFoot;
   if(boardLabel.text!=fText)boardLabel.text=fText;
  }
  public void RebuildPanel(){if(panel!=null){panel.gameObject.SetActive(false);Destroy(panel.gameObject);}if(game.Panel==0&&!game.Paused)return;
   panel=Surface(root,"当前窗口",new Vector2(470,780),new Vector2(-24,0),new Vector2(1,.5f),new Vector2(1,.5f));if(game.Panel!=3)Button(panel,"关闭  ×",()=>{game.Panel=0;game.BuildMode=false;if(game.Paused){game.Paused=false;Time.timeScale=1;}RebuildPanel();},new Rect(330,16,120,44));
   if(game.Paused){Text(panel,"暂时停泊",30,gold,new Rect(24,24,280,48));Text(panel,"休息片刻。\n出海收获和展室布置会自动保存。",22,ink,new Rect(24,100,420,140));Button(panel,"继续游玩",()=>{game.Paused=false;Time.timeScale=1;RebuildPanel();},new Rect(24,280,420,56));Button(panel,"保存",()=>game.SaveNow(),new Rect(24,350,420,56));Button(panel,"保存并退出",()=>{game.SaveNow();Application.Quit();},new Rect(24,420,420,56));return;}
   if(game.Panel==3){Text(panel,"捕获成功",30,gold,new Rect(24,24,280,48));Text(panel,game.PendingFishName,32,ink,new Rect(24,120,420,56));Text(panel,"鱼已被拉到船边。选择留作收藏，或者放回海湾。",22,dim,new Rect(24,195,420,100));Button(panel,"收进活鱼箱",()=>game.KeepCatch(),new Rect(24,330,420,60),game.CarryCount<game.MaxCarryCount);Button(panel,"当场放流",()=>game.ReleaseCatch(),new Rect(24,410,420,60));return;}
   Text(panel,game.Panel==1?"展室布置":"活鱼箱与展缸",28,gold,new Rect(24,24,295,48));
   if(game.InRoom){for(int i=0;i<3;i++){int n=i;Button(panel,((char)('A'+i))+"位\n"+(game.save.tanks[i].built?game.TankCount(i)+"条":"空地"),()=>game.PickTank(n),new Rect(24+i*143,90,132,68));}}
   if(game.Panel==1){Text(panel,"当前选择："+(char)('A'+game.SelectedTank)+"位",24,ink,new Rect(24,185,420,45));Text(panel,"固定落位保留行走通道。\n首缸免费，新缸35金币。",21,dim,new Rect(24,236,420,82));Button(panel,game.save.tanks[game.SelectedTank].built?"此处已有展缸":"确认摆放实体鱼缸 · "+game.BuildCost+"金币",()=>game.BuildTank(),new Rect(24,330,420,62),!game.save.tanks[game.SelectedTank].built&&game.save.coins>=game.BuildCost);Button(panel,"切换沙地 / 海带布景",()=>game.ChangeTankTheme(),new Rect(24,410,420,54),game.save.tanks[game.SelectedTank].built);Button(panel,"管理缸内的鱼",()=>game.OpenPanel(2),new Rect(24,480,420,54),game.save.tanks[game.SelectedTank].built);Button(panel,game.save.shellDisplay?"收起贝壳摆件":"摆放带回的贝壳",()=>game.ToggleShellDisplay(),new Rect(24,550,420,54),game.save.shells.Any(x=>x));Button(panel,game.save.anchorDisplay?"收起旧船锚":"展示打捞的旧船锚",()=>game.ToggleAnchorDisplay(),new Rect(24,620,420,54),game.save.salvaged);Button(panel,"返回码头",()=>game.LeaveRoom(),new Rect(24,700,420,52));return;}
   Text(panel,game.InRoom?"随身 "+game.CarryCount+" / "+game.MaxCarryCount+"  ·  展缸"+(char)('A'+game.SelectedTank)+" "+game.TankCount(game.SelectedTank)+" / 6":"随身活鱼 "+game.CarryCount+" / "+game.MaxCarryCount,21,ink,new Rect(24,game.InRoom?178:100,420,40));
   var content=Scroll(panel,new Rect(24,game.InRoom?232:160,422,420));
   foreach(var fish in game.save.fish.Where(f=>f.tank<0||game.InRoom&&f.tank==game.SelectedTank)){var current=fish;var row=Node(content,"收藏鱼 "+fish.id);var le=row.gameObject.AddComponent<LayoutElement>();le.preferredHeight=82;le.minHeight=82;row.gameObject.AddComponent<Image>().color=new Color(.07f,.15f,.17f);Text(row,SeaLifeRuntime.FishDisplayName(fish)+(fish.tank<0?" · 随身":" · 缸内"),22,ink,new Rect(12,8,275,30));Text(row,fish.area??"海岬",17,dim,new Rect(12,44,275,26));if(game.InRoom)Button(row,fish.tank<0?"放入":"取回",()=>game.MoveFish(current.id,current.tank<0?game.SelectedTank:-1),new Rect(300,16,94,50),fish.tank>=0||game.save.tanks[game.SelectedTank].built&&game.TankCount(game.SelectedTank)<6);}
   if(game.save.fish.Count==0)Text(content,"鱼箱还是空的。\n到有鱼影的水面停船，按E准备钓鱼。",22,dim,new Rect(0,0,390,110));
   if(game.InRoom){Button(panel,"B  布置展室",()=>game.OpenPanel(1),new Rect(24,678,205,58));Button(panel,"V  近景观赏",()=>game.ToggleCloseView(),new Rect(241,678,205,58),game.save.tanks[game.SelectedTank].built);}else Button(panel,"码头出售随身鱼",()=>game.SellCarried(),new Rect(24,680,420,58),game.CarryCount>0&&Vector3.Distance(game.ActivePosition,game.dockFeet)<9);
  }
  RectTransform Scroll(Transform parent,Rect rect){var outer=Node(parent,"物品列表");Position(outer,rect);outer.gameObject.AddComponent<Image>().color=bg;outer.gameObject.AddComponent<RectMask2D>();var scroll=outer.gameObject.AddComponent<ScrollRect>();var content=Node(outer,"列表内容");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.offsetMin=content.offsetMax=Vector2.zero;var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=10;layout.childControlHeight=true;layout.childControlWidth=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;var fit=content.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;scroll.viewport=outer;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;return content;}
 }
}

