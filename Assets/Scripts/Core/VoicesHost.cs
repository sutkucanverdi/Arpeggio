using System;
namespace Arpeggio
{
public interface IStage
{
 bool Press(string key);
 bool Held(string key);
 double BeatClock();
 void Music(int phase);
 void Sound(int sound);
 void Shape(double x,double y,double w,double h,string color,double alpha,bool ellipse);
 void Picture(int id,double x,double y,double w,double h,bool flip);
 void Text(string value,double x,double y,int size,string color);
}
public partial class Voices
{
 readonly IStage host;
 readonly Random dice=new Random();
 public Voices(IStage stage){host=stage;}
 public void Step(double elapsed){tick(elapsed);}
 public void Paint(){render();}
 public double Volume(int layer){return mute?0:gain(layer);}
 public bool FastDrums => mode==7 && enraged;
 public bool Muted => mute;
 public int Phase => mode;
 public int CurrentRoom => room;
 public int CurrentTile => tile(x);
 public int Opened => mask;
 public int Harmony => hits;
 public int Card => card;
 public int Energy => energy;
 public int Armor => armor;
 public bool Airborne => !ground;
 public double Position => x;
 bool tap(string k){return host.Press(k);}
 bool held(string k){return host.Held(k);}
 double beatClock(){return host.BeatClock();}
 void music(int m){host.Music(m);}
 void fx(int i){if(!mute)host.Sound(i);}
 int rnd(int n){return dice.Next(n);}
 int whole(double a){return (int)a;}
 double sin(double n){return Math.Sin(n);}
 double abs(double n){return Math.Abs(n);}
 double max(double a,double b){return Math.Max(a,b);}
 double min(double a,double b){return Math.Min(a,b);}
 int maxInt(int a,int b){return Math.Max(a,b);}
 int minInt(int a,int b){return Math.Min(a,b);}
 int clampInt(int a,int b,int c){return Math.Max(b,Math.Min(a,c));}
 void pic(int i,double u,double v,double w,double h,bool f){host.Picture(i,u,v,w,h,f);}
 void box(double u,double v,double w,double h,string c,double a){host.Shape(u,v,w,h,c,a,false);}
 void oval(double u,double v,double w,double h,string c,double a){host.Shape(u-w,v-h,2*w,2*h,c,a,true);}
 void txt(string s,double u,double v,int z,string c,double a){host.Text(s,u,v,z,c);}
}
}
