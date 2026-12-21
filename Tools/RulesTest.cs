using System;
namespace Arpeggio {
public partial class Voices {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 public static void Main(){
 var h=new TestHost();
 var g=new Voices(h);
 g.reset();
 Check(g.count()==1 && g.room==0,"new game");
 for(int i=0;i<1000;i++){
  g.enter(1);g.shrine(false);Check(g.wards==1,"safe");
  g.enter(2);g.shrine(true);Check(g.omen>=1&&g.omen<=4&&g.wards==(g.omen>=3?2:0),"risk");
  g.duel();int[] cards=new int[3];
  for(int j=0;j<6;j++){g.drawCard();cards[g.card]++;Check(g.left==5-j,"remaining");}
  Check(cards[0]==3&&cards[1]==2&&cards[2]==1,"deck");
 }
 for(int n=0;n<=48;n++){
  g.rhythm();
  for(int j=0;j<48;j++){
   h.time=4.5+j*.75;h.key=g.keys[(g.note(j)+(j<n?0:1))%5];g.Step(.01);
  }
  h.key="";h.time=40.6;g.Step(.01);
  Check(g.hits==n&&g.gold==(n>=36)&&g.mode==6,"harmony");
  g.duel();Check(g.armor==(g.gold?0:2),"armor");
 }
 for(int i=0;i<240;i++)g.Step(.01);
 Check(g.turn==1,"automatic attack");
 g.gold=false;g.duel();g.bossHit(1);Check(g.boss==12,"blocked");
 g.bossHit(3);g.bossHit(3);Check(g.armor==0,"break");
 g.x=g.bx-100;h.key="J";g.Step(.01);Check(g.boss<12,"melee");
 g.boss=1;g.bossHit(1);Check(g.mode==8,"victory");
 Console.WriteLine("PASS 1000 decks, shrines, 49 scores, automatic attack, armor, melee, victory");
 }
}
class TestHost:IStage{
 public string key="",hold="";
 public double time;
 public bool Press(string s){return s==key;}
 public bool Held(string s){return s==hold;}
 public double BeatClock(){return time;}
 public void Music(int p){}
 public void Sound(int i){}
 public void Shape(double x,double y,double w,double h,string c,double a,bool e){}
 public void Picture(int i,double x,double y,double w,double h,bool f){}
 public void Text(string s,double x,double y,int z,string c){}
}
}
