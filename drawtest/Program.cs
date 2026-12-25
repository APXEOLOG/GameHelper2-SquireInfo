// Draws the small window with sample data into drawtest.png and clicks its button. No game or overlay involved.
// Run in this folder: dotnet run -c Release
using System.Drawing; using System.Numerics; using System.Reflection; using ImGuiNET; using GameHelper.RemoteEnums; using SquireInfo;
var A=typeof(SquireInfoCore).Assembly; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
Type T(string n)=>A.GetType("SquireInfo."+n)!; void Set(object o,string f,object v)=>o.GetType().GetField(f,F)!.SetValue(o,v);
System.Collections.IList L(Type t)=>(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(t))!;
GameStats H=GameStats.hundred_times_average_damage_per_hit,S=GameStats.hundred_times_attacks_per_second;
object Make(bool full,bool linked,bool alive){ var sq=Activator.CreateInstance(T("Squire"),true)!; Set(sq,"Life",(1432,1919)); Set(sq,"Level",94); Set(sq,"IsAlive",alive);
 var k=L(T("Skill")); void Sk(string id,string n,params (GameStats,int)[] s)=>k.Add(Activator.CreateInstance(T("Skill"),id,n,s.ToDictionary(x=>x.Item1,x=>x.Item2)));
 Sk("Melee","Basic attack",(H,3390372),(S,388)); Sk("NewSunder","Sunder",(H,15497600),(S,146)); Sk("MoltenForgeFall","Molten Forge",(H,7514800),(S,209),(GameStats.skill_cooldown_time_ms,6000)); Set(sq,"Skills",k);
 var b=L(T("Buff")); void B(string n,float t,float l,int c)=>b.Add(Activator.CreateInstance(T("Buff"),n,t,l,c)); if(linked) B("flame_link_target",float.PositiveInfinity,float.PositiveInfinity,0);
 if(full){ Set(sq,"Shield",(285,285)); Set(sq,"Ward",(156,156)); Set(sq,"Rage",22); B("soul_eater",4,3.2f,9); foreach(var l in new[]{55.4f,55.4f,31f,12.3f}) B("stolen_mods_buff",60,l,0); } Set(sq,"Buffs",b); return sq; }
var rd=Activator.CreateInstance(T("RageDrain"),true)!; for(double t=0;t<3;t+=.1) T("RageDrain").GetMethod("Update")!.Invoke(rd,[30-(int)Math.Max(0,(t-1)*4),t]);
const int W=560,Hh=800; ImGui.CreateContext(); var io=ImGui.GetIO(); io.DisplaySize=new(W,Hh); unsafe{ io.NativePtr->IniFilename=null; }
io.Fonts.AddFontFromFileTTF(@"C:\Windows\Fonts\segoeui.ttf",18); io.Fonts.GetTexDataAsAlpha8(out IntPtr px,out int fw,out int fh); io.Fonts.SetTexID(1);
var ids=new Dictionary<string,IntPtr>(); var tx=new Dictionary<IntPtr,Bitmap>(); foreach(var n in A.GetManifestResourceNames()){ ids[n]=10+ids.Count; tx[ids[n]]=new Bitmap(A.GetManifestResourceStream(n)!); }
Console.WriteLine("icons: "+string.Join(", ",ids.Keys)); var buf=new Vector4[W*Hh]; Array.Fill(buf,new Vector4(.24f,.31f,.24f,1)); int n0=0; var m=T("SquireInfoCore").GetMethod("DrawCompact",F)!;
unsafe Vector2 Right(){ var dd=ImGui.GetDrawData(); float r=0; for(int n=0;n<dd.CmdListsCount;n++) for(int i=0;i<dd.CmdLists[n].VtxBuffer.Size;i++) r=Math.Max(r,dd.CmdLists[n].VtxBuffer[i].pos.X); return new(r,280); }
foreach(var (full,locked,basic,alive,linked,icons,showLink) in new[]{(true,false,false,true,true,true,true),(true,true,true,true,false,true,true),(false,false,false,true,false,false,true),(false,true,false,true,false,true,false),(false,false,false,false,false,true,true)}){
 var core=new SquireInfoCore(); var c=core.Settings; c.Locked=locked; c.ShowBasicAttack=basic; c.ShowIcons=icons; c.ShowLink=showLink; Set(core,"rage",rd); foreach(var (k,v) in ids) ((Dictionary<string,IntPtr>)T("SquireInfoCore").GetField("icons",F)!.GetValue(core)!)[k]=v; var sq=Make(full,linked,alive);
 void Frame(Vector2 mouse,bool down){ io.DeltaTime=.016f; io.MousePos=mouse; io.MouseDown[0]=down; ImGui.NewFrame(); m.Invoke(core,[sq]); ImGui.Render(); }
 for(int f=0;f<8;f++) Frame(new(-1,-1),false); var at=Right(); Draw(n0++*160-270);
 for(int f=0;f<6;f++) Frame(at+new Vector2(-30,17),f==3); Console.WriteLine($"full={full} locked={locked} alive={alive}: width {at.X-20:0}, button works={c.ShowDetails}"); }
using var bmp=new Bitmap(W,Hh); for(int i=0;i<buf.Length;i++) bmp.SetPixel(i%W,i/W,Color.FromArgb((int)(buf[i].X*255),(int)(buf[i].Y*255),(int)(buf[i].Z*255))); bmp.Save("drawtest.png");
unsafe void Draw(int dy){ byte* tex=(byte*)px; var dd=ImGui.GetDrawData(); for(int n=0;n<dd.CmdListsCount;n++){ var cl=dd.CmdLists[n]; for(int c=0;c<cl.CmdBuffer.Size;c++){ var cmd=cl.CmdBuffer[c]; for(int i=0;i<cmd.ElemCount;i+=3){ var v=new ImDrawVertPtr[3]; for(int k=0;k<3;k++) v[k]=cl.VtxBuffer[(int)(cl.IdxBuffer[(int)cmd.IdxOffset+i+k]+cmd.VtxOffset)];
 Vector2 a=v[0].pos,b=v[1].pos,d=v[2].pos; float E(Vector2 p,Vector2 q,Vector2 r)=>(q.X-p.X)*(r.Y-p.Y)-(q.Y-p.Y)*(r.X-p.X); float ar=E(a,b,d); if(ar==0) continue;
 for(int y=(int)Math.Min(a.Y,Math.Min(b.Y,d.Y));y<=Math.Max(a.Y,Math.Max(b.Y,d.Y));y++)for(int x=(int)Math.Min(a.X,Math.Min(b.X,d.X));x<=Math.Max(a.X,Math.Max(b.X,d.X));x++){ var p=new Vector2(x+.5f,y+.5f); float w0=E(b,d,p)/ar,w1=E(d,a,p)/ar,w2=1-w0-w1; if(w0<0||w1<0||w2<-1e-6||x<0||x>=W||y+dy<0||y+dy>=Hh) continue;
 var uv=v[0].uv*w0+v[1].uv*w1+v[2].uv*w2; var col=ImGui.ColorConvertU32ToFloat4(v[0].col); if(tx.TryGetValue(cmd.TextureId,out var bm)){ var q=bm.GetPixel(Math.Clamp((int)(uv.X*64),0,63),Math.Clamp((int)(uv.Y*64),0,63)); buf[(y+dy)*W+x]=new(q.R/255f,q.G/255f,q.B/255f,1); continue; }
 float al=col.W*tex[Math.Clamp((int)(uv.Y*fh),0,fh-1)*fw+Math.Clamp((int)(uv.X*fw),0,fw-1)]/255f; ref var o=ref buf[(y+dy)*W+x]; o=o*(1-al)+new Vector4(col.X,col.Y,col.Z,1)*al; } }}}}
