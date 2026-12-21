namespace Arpeggio
{
    public partial class Voices
    {
        // Shared simulation. Note 0 is the permanent voice. Rooms 1..4 own the other voices.
        int mode=0,room=0,mask=1,seen=1,choice=1,life=5,energy=2,face=1,jumps=0,well=0;
        int boss=12,armor=0,card=0,left=0,hits=0,index=0,die=0,turn=0,kills=0;
        bool bridge=false,guide=false,map=false,paused=false,mute=false,gold=false,ground=false;
        double x=0,y=0,vy=0,cam=0,clock=0,age=0,inv=0,cool=0,dash=0,slash=0,notice=0,flash=0,arc=0,ax=0,ay=0,goal=0,gy=0,played=0;
        string msg="",result="",hint="",song="423201203210121243201431234212134324320102124004";
        string[] city={"Sakura Avlusu","Koi Fenerleri","Şelale Tapınağı","Bambu Geçidi","Yastık Şehri","Sakura Zirvesi"};
        string[] notes={"Do","Re","Mi","Sol","La"};
        string[] keys={"D","F","Space","J","K"};
        string[] names={"Piyano ve çello","Flüt","Viyola","Yaylılar","Arp"};
        string[] stories={"Suyun altındaki taşları yalnız Do hatırlıyor.","Kayıkçılar siste birbirini flütle bulurdu. Şimdi kimse kıyıya dönemiyor.","Şelalenin kalbi durdu. Altın çanı uyandır, su yeniden ritmini bulsun.","Sessizlik seni takip ediyor. Rüzgârın sesini geri getir.","Yavrular rüyalarda kayboldu. Zırhlı bekçi son çanı koruyor."};
        string[] ends={"","Fenerler yandı. Kayıkçılar flütünü duyup eve dönüyor.","Suyun kalbi atıyor. Yağmur bile davula eşlik ediyor.","Rüzgâr ilk akoru çaldı. Bambu ormanı yeniden şarkı söylüyor.","Çanlar usulca çalıyor. Çocuklar sonunda uykuya daldı."};
        string[] attacks={"Hızlı Kesik","Sessizlik Dalgası","Ağır Darbe"};
        int[] bag={3,2,1};
        int[] far=new int[5];
        int action=0,target=-1;
        string[] jobs={"","Kiremit ve su","Üç altın çan","Ruhun takibi","Rüya bekçisi"};
        string[] rules={"","Çatılardan kayıklara atla. Son iskelede dev koi seni karşıya taşıyacak.",
            "Alçak çanlara J ile vur. Yüksekteki çan için K kullan. Şelalenin ardındaki geçidi aç.",
            "Ruh yaklaşırken koş. Çatlayan bambularda oyalanma. Yeşil çanlar seni fırlatır.",
            "Yastıklardan sek. Üç yavruyu E ile uyandır ve zırhlı bekçiyi Q ile savunmasız bırak."};
        int[] length={5,15,13,16,14};
        int[] heights={0,1,1,2,0,1,0,0,1,2,1,0,1,0,0,1,0};
        double[] crack=new double[18];
        int[] foes=new int[18];
        double[] ex=new double[18];
        double[] delay=new double[18];
        double[] arrow=new double[18];
        bool ready=false,escaped=false;
        int seals=0,wards=0,prize=0,omen=0,guard=0,combo=0,safe=0,rolls=0,crits=0,bossRolls=0,bossCrits=0,lotteries=0,wins=0;
        double timeIn=0,grace=0,fall=0,chase=0,spring=0,chain=0,showRoll=0,moving=0,boost=0;
        bool has(int i){return (mask&(1<<i))!=0;}
        int count(){int n=0;for(int i=0;i<5;i++)if(has(i))n++;return n;}
        void say(string s){msg=s;notice=2.1;}
        void state(int m){mode=m;age=0;guide=false;map=false;paused=false;notice=0;hint="";}
        int last(){return length[room];}
        double pos(int i){return 200+i*400;}
        int tile(double a){return clampInt((int)(a/400.0),0,last());}
        bool boat(int i){return room==1&&(i==4||i==5||i==6||i==11||i==12);}
        bool pillow(int i){return room==4&&(i==2||i==5||i==8||i==11);}
        bool chime(int i){return room==3&&(i==3||i==8||i==12);}
        bool roof(int i){return room==1&&(i==1||i==2||i==3||i==8||i==9||i==10);}
        bool isBell(int i){return room==2&&(i==3||i==7||i==11);}
        bool kitten(int i){return room==4&&(i==3||i==6||i==10);}
        bool solved(int i){return (seals&(1<<i))!=0;}
        int progress(){
            int n=0;for(int i=0;i<=last();i++)if(solved(i))n++;
            return n;
        }
        double surface(int i){
            if(room==0)return 536;
            if(boat(i))return 537+sin(timeIn*2+i)*14;
            if(roof(i))return 441-(i%3)*34;
            if(room==1&&i==14)return 329;
            if(i==last()||i==0||i==7||i==13)return 516;
            if(pillow(i)||chime(i))return 535;
            if(room==4&&kitten(i))return 351;
            return 520-heights[i]*49;
        }
        double center(int i){return pos(i)+(boat(i)?sin(timeIn*1.6+i)*43:0);}
        double radius(int i){
            if(i==0||i==last()||i==7||i==13)return 181;
            if(boat(i))return 127;
            if(chime(i)||pillow(i))return 149;
            return room==3?126:151;
        }
        void reset(){
            mask=1;seen=1;bridge=false;choice=1;played=0;hits=0;gold=false;kills=0;
            rolls=0;crits=0;lotteries=0;wins=0;bossRolls=0;bossCrits=0;
            for(int i=0;i<5;i++)far[i]=0;
            music(0);enter(0);
        }
        void enter(int r){
            room=r;seen|=1<<r;well=0;seals=0;prize=0;omen=0;
            state(2);ready=r==0;spawn();
        }
        // Equal expected value. A single draw per town survives retries.
        void shrine(bool gamble){
            omen=gamble?rnd(4)+1:0;
            prize=gamble?(omen>=3?2:0):1;wards=prize;
            if(gamble){lotteries++;if(prize==2)wins++;}
            ready=true;age=0;fx(prize>0?13:11);
            say((gamble?"d4 = "+omen+"   /   ":"Güvenli seçim   /   ")+prize+" koruma");
        }
        void resetMotion(){
            face=1;inv=1.1;cool=0;dash=0;slash=0;vy=0;arc=0;flash=0;ground=true;jumps=0;
            grace=.12;spring=0;boost=0;combo=0;chain=0;showRoll=0;moving=0;result="";
        }
        void spawn(){
            resetMotion();life=5;energy=3;timeIn=0;safe=well;wards=prize;escaped=false;
            x=pos(well);y=surface(well);cam=max(0,x-380);chase=x-610;
            guard=room==4?2:0;
            for(int i=0;i<=last();i++){
                ex[i]=pos(i)+38;crack[i]=0;arrow[i]=-2000;delay[i]=1.55;
                bool bandit=room==0?(i==2||i==4):room==1?(i==2||i==8||i==10):room==2?(i==2||i==9):false;
                foes[i]=i<=well?0:bandit?3:room==4&&i==13?7:0;
            }
        }
        void wound(int harm){
            if(inv>0||dash>0)return;
            inv=1.35;flash=.22;fx(12);
            if(mode==2&&wards>0){wards--;say("Koruma darbeyi emdi");return;}
            life-=harm;
            if(life<=0)state(mode==7?10:9);
        }
        void loseFooting(){
            inv=0;dash=0;wound(1);
            if(mode!=2)return;
            resetMotion();x=pos(safe);y=surface(safe);cam=max(0,x-380);
            chase=x-550;
            for(int i=0;i<=last();i++)crack[i]=0;
            say("Güvenli zemine döndün");
        }
        int direction(){return (held("D")||held("Right")?1:0)-(held("A")||held("Left")?1:0);}
        void timers(double dt){
            inv-=dt;cool-=dt;slash-=dt;flash-=dt;chain-=dt;showRoll-=dt;dash-=dt;boost-=dt;
        }
        void moveHero(double dt){
            int d=direction();
            if(d!=0&&dash<=0&&boost<=0)face=d;
            if(ground)grace=.11;else grace-=dt;
            if(grace<=0&&jumps==0)jumps=1;
            if((tap("Space")||tap("W")||tap("Up"))&&jumps<2&&boost<=0){
                vy=-667;jumps++;ground=false;grace=0;fx(14);
            }
            if(tap("L")&&dash<=-.3&&boost<=0){
                if(energy>0){energy--;dash=.20;inv=max(inv,.38);vy=0;fx(14);}
                else say("Enerji için J ile vur");
            }
            double speed=dash>0?face*865:boost>0?285:d*(room==3&&mode==2?313:283);
            x+=speed*dt;moving=abs(speed);
            if(dash<=0){vy+=dt*1640;y+=vy*dt;}
        }
        bool rollCrit(){
            die=rnd(4)+1;rolls++;bool critical=die>=(mode==7&&gold?3:4);
            if(critical){crits++;fx(15);}
            if(mode==7){bossRolls++;if(critical)bossCrits++;}
            showRoll=1.08;result=critical?"KRİTİK  ×2":"Kesik  −1";
            return critical;
        }
        void swing(int a){
            action=a;slash=a==3 ? 0.35:.24;cool=a==3 ? 0.72:.31;
            combo=a==1?(chain>0?combo%3+1:1):0;chain=.87;fx(14);
        }
        void strike(int i,int a){
            if(i<0||foes[i]<=0)return;
            if(a==1)energy=minInt(5,energy+1);
            if(room==4&&guard>0){
                if(a==3){guard--;delay[i]=2.55;say("Kalkan katmanı kırıldı   /   "+guard+" kaldı");fx(15);}
                else say("J ile enerji topla, Q ile kalkanı kır");
                return;
            }
            int harm=a==3?2:1;
            if(a==1){if(rollCrit())harm++;if(combo==3){harm++;result+="  +1 seri";}}
            foes[i]-=harm;fx(12);
            if(foes[i]<=0){arrow[i]=-2000;kills++;energy=minInt(5,energy+1);}
        }
        void ring(int i){
            seals|=1<<i;fx(15);say("Çan "+progress()+" / 3   •   Su çekiliyor");
        }
        void fieldCombat(double dt){
            int near=-1;double best=1000;
            for(int i=0;i<=last();i++){
                if(foes[i]<=0)continue;
                double d=abs(x-ex[i]);
                if(d<best){best=d;near=i;}
                bool archer=room==1&&i==10;
                if(d<475){
                    if(!archer&&d>64)ex[i]=min(pos(i)+94,max(pos(i)-95,ex[i]+(x>ex[i]?1:-1)*90*dt));
                    if(d<(archer?460:room==4?166:126)){
                        delay[i]-=dt;
                        if(delay[i]<=0){
                            if(archer)arrow[i]=ex[i];
                            else if(y>surface(i)-91)wound(room==4?2:1);
                            delay[i]=archer?2.1:1.7;
                        }
                    }
                }
                if(arrow[i]>0){arrow[i]-=320*dt;if(abs(arrow[i]-x)<35&&abs(y-surface(i))<54){wound(1);arrow[i]=-2000;}}
            }
            if(mode!=2)return;
            int t=tile(x);
            if(arc>0){
                arc-=dt;
                if(arc<=0){if(target==-2)ring(7);else strike(target,2);}
            }
            if(cool>0)return;
            if(tap("J")||tap("Q")){
                int a=tap("Q")?3:1;
                if(a==3&&energy<2){say("Akor için 2 enerji gerekli");return;}
                if(a==3)energy-=2;swing(a);
                if(isBell(t)&&t!=7&&abs(x-pos(t))<162&&!solved(t)){ring(t);return;}
                if(near>=0&&best<166&&abs(y-surface(near))<135){face=x<ex[near]?1:-1;strike(near,a);}
            }else if(tap("K")){
                bool high=room==2&&!solved(7)&&abs(x-pos(7))<465;
                if(high&&energy==0)energy=1;
                if(energy==0){say("Enerji için J ile vur");return;}
                energy--;fx(8);cool=.52;arc=.36;ax=x;ay=y-60;
                target=high?-2:best<602?near:-1;
                goal=high?pos(7):target<0?x+face*540:ex[target];gy=high?223:target<0?ay:surface(target)-63;
            }
        }
        void explore(double dt){
            if(!ready){
                if(tap("J")||tap("Enter"))shrine(false);else if(tap("K"))shrine(true);
                return;
            }
            if(tap("M"))map=!map;
            if(tap("H"))guide=!guide;
            if(map||guide)return;
            timeIn+=dt;timers(dt);fall=max(0,fall-dt);hint="";
            double old=y;moveHero(dt);
            x=min(pos(last())+85,max(35,x));
            if(room==0&&(!bridge||fall>0))x=min(x,318);
            if(room==1&&x>pos(13)+140&&!escaped)x=pos(13)+140;
            if(room==4&&foes[13]>0)x=min(x,pos(13)+114);
            if(room==2){
                for(int i=3;i<=11;i+=4)if(!solved(i))x=min(x,pos(i)+112);
            }
            int t=tile(x);ground=false;
            double v=surface(t);
            if(abs(x-center(t))<radius(t)&&old<=v+4&&y>=v-1&&vy>=0&&crack[t]<1){
                y=v;vy=0;ground=true;jumps=0;
                if(!boat(t)&&!pillow(t)&&!chime(t)&&room!=3&&foes[t]<=0)safe=t;
                if(chime(t)||pillow(t)){
                    vy=-1040;ground=false;jumps=1;energy=minInt(5,energy+1);fx(9);spring=.34;
                }
                if(room==3&&t>0&&t!=7&&t!=last()&&crack[t]==0)crack[t]=.01;
                if(room==1&&t==13&&!escaped&&x>=pos(13)-90){
                    escaped=true;boost=.9;vy=-1020;ground=false;jumps=1;fx(13);say("Koi seni sırtına aldı!");
                }
                if(room>0&&t==7&&well==0){
                    well=7;safe=7;energy=5;life=5;fx(13);say("Ruh Kuyusu   /   Can ve enerji yenilendi");
                }
            }
            spring-=dt;
            if(room==3){
                if(x>285||t>0||well>0)chase+=dt*221;
                for(int i=1;i<last();i++)if(crack[i]>0)crack[i]+=dt;
                if(chase>x-34){loseFooting();return;}
                if(energy<1)energy=1;
            }
            if(y>780){loseFooting();return;}
            far[room]=maxInt(far[room],t);
            cam+=(max(0,min(pos(last())-847,x-401))-cam)*min(1,dt*7);
            fieldCombat(dt);if(mode!=2)return;
            if(room==0&&!bridge){
                hint="E   •   Do çal, taşları sudan yükselt";
                if(tap("E")){bridge=true;fall=.55;fx(6);}
            }else if(room==0&&t<2)hint="D ile ilerle   •   Kenarda Space, havada tekrar Space";
            else if(isBell(t)&&!solved(t))hint=t==7?"K   •   Yüksekteki çanı Ruh Yayı ile vur":"J   •   Altın çana yaklaş ve vur";
            else if(kitten(t)&&!solved(t)&&ground){
                hint="E   •   Yavru kediyi uyandır";
                if(tap("E")){seals|=1<<t;fx(15);say("Yavru uyandı   "+progress()+" / 3");}
            }else if(room==4&&t==13&&foes[13]>0)hint=guard>0?"J enerji verir   /   Q bir kalkan katmanını kırar":"Bekçi açıkta! J veya K ile vur";
            else if(room==1&&t>=3&&t<=6)hint="Kayıkların hareketini izle   •   Çift zıpla";
            else if(room==3&&t<last())hint="Ruh yaklaşıyor   •   D ile koş, L ile atıl";
            else if(t==last()&&ground){
                if(room==4&&progress()<3){hint="Unuttuğun yavru var  •  E ile ilkine dön";if(tap("E")){
                    for(int i=1;i<last();i++)if(kitten(i)&&!solved(i)){x=pos(i);y=surface(i);break;}
                }}else{
                    hint=room==0?"E   •   Şehir yollarını aç":"E   •   "+notes[room]+" sesini geri ver";
                    if(tap("E")){if(room==0)state(3);else{mask|=1<<room;fx(13);state(4);}}
                }
            }
        }
        void rhythm(){state(5);hits=0;index=0;result="";flash=0;music(1);}
        // Sample remaining counts without replacement. Each six draws form a full deck.

        void drawCard(){
            if(left==0){bag[0]=3;bag[1]=2;bag[2]=1;left=6;}
            int r=rnd(left);card=r<bag[0]?0:r<bag[0]+bag[1]?1:2;
            bag[card]--;left--;turn++;
        }

        // Telegraph, strike, recovery. The bag controls intention, not the player's input.
        double bx=0,aim=0,phaseTime=0,wave=0,bossFlash=0,punish=0,cast=0;
        int phase=0,look=1;
        bool enraged=false,landed=false;
        void duel(){
            state(7);resetMotion();boss=12;armor=gold?0:2;energy=gold?5:3;life=5;left=0;turn=0;
            bossRolls=0;bossCrits=0;die=0;wards=0;bx=975;x=212;y=550;phase=0;phaseTime=2.1;
            wave=-900;enraged=false;bossFlash=0;punish=0;cast=0;look=-1;
            music(2);
        }
        void bossHit(int a){
            if(mode!=7)return;
            if(a==1)energy=minInt(5,energy+1);
            bossFlash=.19;fx(12);
            if(armor>0){
                if(a==3){armor--;say("Kırılan katman   •   Kalan zırh "+armor);fx(15);}
                else say("Zırh engelledi   /   J ile enerji, Q ile kır");
                return;
            }
            int harm=a==3?2:1;
            if(a==1){
                if(rollCrit())harm++;
                if(combo==3&&punish<=0){harm++;result+="  +1 seri";}
            }
            boss-=harm;
            if(boss<=0){boss=0;state(8);music(0);fx(13);return;}
            if(boss<=6&&!enraged){enraged=true;say("İKİNCİ EVRE   /   Muhafız hızlandı");fx(12);}
        }
        void fight(double dt){
            if(tap("H"))guide=!guide;
            if(guide)return;
            timers(dt);punish-=dt;bossFlash-=dt;
            moveHero(dt);x=min(1206,max(73,x));
            ground=false;if(y>=550){ground=true;y=550;jumps=0;vy=0;}
            phaseTime-=dt;
            if(phase==0){
                look=x>bx?1:-1;
                if(abs(x-bx)>183)bx+=look*dt*(enraged?242:192);
                if(phaseTime<=0){
                    drawCard();phase=1;cast=(card==2?1.36:1.05)*(enraged ? 0.79:1);
                    phaseTime=cast;aim=x;landed=false;fx(14);
                }
            }else if(phase==1){
                if(phaseTime>.45){aim=x;look=x>bx?1:-1;}
                if(phaseTime<=0){
                    phase=2;phaseTime=.38;fx(12);
                    if(card==1){wave=bx;phaseTime=1.65;}
                    if(card==2){
                        bx=aim;
                        if(abs(x-aim)<166&&dash<=0)wound(2);
                        else if(dash>0&&abs(x-aim)<265){
                            punish=.6;combo=0;slash=.29;action=1;face=x<bx?1:-1;
                            bossHit(1);say("Karşı kesik   /   Ücretsiz vuruş");
                        }
                    }
                }
            }else if(phase==2){
                if(card==0){
                    bx=min(1180,max(100,bx+look*dt*744));
                    if(abs(bx-x)<117&&!landed&&y>419&&dash<=0){wound(1);landed=true;}
                }
                if(card==1){
                    wave+=look*dt*705;
                    if(abs(wave-x)<67&&y>475&&!landed&&dash<=0){wound(1);landed=true;}
                }
                if(phaseTime<=0){phase=3;phaseTime=enraged ? 0.64:.98;wave=-900;}
            }else{
                bx=min(1160,max(120,bx+(bx>x?1:-1)*dt*168));
                if(phaseTime<=0){phase=0;phaseTime=enraged ? 0.72:1.12;}
            }
            if(mode!=7)return;
            if(arc>0){
                arc-=dt;
                if(arc<=0&&abs(bx-goal)<147)bossHit(2);
            }
            if(mode!=7||cool>0||dash>0)return;
            if(tap("K")){
                if(energy<=0){say("J ile enerji kazan");return;}
                energy--;cool=.56;arc=.38;ax=x;ay=y-74;face=x<bx?1:-1;
                goal=x+face*min(795,abs(bx-x));gy=451;fx(8);
            }else if(tap("J")||tap("Q")){
                int a=tap("J")?1:3;
                if(a==3&&energy<2){say("Q için 2 enerji gerekli");return;}
                if(a==3)energy-=2;
                swing(a);face=x<bx?1:-1;
                if(abs(x-bx)<(a==3?224:179)&&y>=389)bossHit(a);
            }
        }
        double gain(int i){
            if(mode==7||mode==10)return i==5?1:0;
            if(i==5||mode==0)return 0;
            if(mode==5)return i==1?0:(i==0?.72:1);
            return has(i)?1:0;
        }
        void tick(double dt){
            if(tap("V"))mute=!mute;
            if(tap("Escape")&&(mode==2||mode==7)){paused=!paused;map=false;guide=false;}
            if(paused){
                if(tap("R")){paused=false;state(0);music(0);}
                return;
            }
            age+=dt;clock+=dt;notice-=dt;
            if(mode>=2&&mode<=7)played+=dt;

            bool ok=tap("Enter")||tap("E");
            if(mode==0){if(ok||tap("Space")){reset();state(1);}return;}
            if(mode==1){if(ok||tap("Space"))enter(0);return;}
            if(mode==2){explore(dt);return;}
            if(mode==3){
                if(tap("A")||tap("Left"))choice=choice<=1?4:choice-1;
                if(tap("D")||tap("Right"))choice=choice>=4?1:choice+1;
                for(int i=1;i<=4;i++)if(tap(""+i)){choice=i;ok=true;}
                if(ok){
                    if(count()==5)rhythm();
                    else if(!has(choice))enter(choice);
                    else say("Bu şehir uyandı. Başka bir yol seç.");
                }
                return;
            }
            if(mode==4){
                if(ok&&age>.65){state(3);for(int i=1;i<=4;i++)if(!has(i)){choice=i;break;}}
                return;
            }
            if(mode==5){
                age=beatClock();flash-=dt;
                if(index<48&&age>=3){
                    double diff=age-(4.5+index*.75);
                    int k=-1;for(int i=0;i<5;i++)if(tap(keys[i]))k=i;
                    if(diff>.235||(k>=0&&diff>=-.235)){
                        int n=note(index);
                        bool good=k==n&&abs(diff)<=.235;
                        if(good){hits++;fx(6+n);result="Uyum  +1";}
                        else{fx(11);result=k<0?"Kaçtı":"Uyumsuz";}
                        index++;flash=.38;
                    }
                }
                if(index>=48&&age>40.4){gold=hits>=36;state(6);music(0);}
                return;
            }
            if(mode==6){if(age<.35)return;if(tap("R"))rhythm();else if(ok||tap("Space"))duel();return;}
            if(mode==7){fight(dt);return;}
            if(mode==8){if(age<.6)return;if(tap("R")||ok){state(0);music(0);}return;}
            if(mode==9&&ok){state(2);spawn();}
            if(mode==10&&ok)duel();
        }
        int note(int i){return (int)song[i]-48;}
        // Render in a 1280 x 720 design space, from distant skies to the foreground.
        string ink="#101426",white="#fff3db",golden="#ffd582",pink="#ff96ac",jade="#78edcf",violet="#bd9bff";
        string accent(int i){return i==1?"#ff9d79":i==2?"#78deff":i==3?jade:i==4?"#ffc2ee":golden;}

        void panel(double u,double v,double w,double h){
            box(u,v,w,h,ink,.90);box(u,v,w,2,golden,.59);
        }
        void label(string s,double u,double v,int size,string color){txt(s,u,v,size,color,1);}

        void bar(double u,double v,double w,double n,string color){
            box(u,v,w,9,"#44445c",1);box(u,v,w*max(0,min(1,n)),9,color,1);
        }

        void flakes(){
            for(int i=0;i<40;i++){
                double u=(i*163+clock*(18+i%19))%1330-25;
                double v=(i*87+clock*(19+i%28)+13*sin(clock+i))%780-30;
                oval(u,v,4+i%4,2+i%2,i%3==0?golden:pink,.72);
            }
        }

        void gate(double u,double v,double scale){
            for(int j=-1;j<=1;j+=2){
                box(u+j*80*scale-9*scale,v-209*scale,18*scale,210*scale,"#a03635",1);
                box(u+j*80*scale-11*scale,v-34*scale,22*scale,34*scale,ink,1);
            }
            box(u-116*scale,v-180*scale,232*scale,10*scale,"#cb5240",1);
            box(u-137*scale,v-213*scale,274*scale,18*scale,"#c84b38",1);
            box(u-144*scale,v-221*scale,288*scale,10*scale,ink,1);
            box(u-16*scale,v-208*scale,32*scale,45*scale,ink,1);
        }

        void lantern(double u,double v,string c){
            oval(u,v,39,41,c,.12);oval(u,v,19,25,c,.29);oval(u,v,12,18,c,1);
            box(u-9,v-20,18,5,ink,1);box(u-8,v+15,16,5,ink,1);box(u-1,v+20,2,12,c,1);
        }

        void landscape(){
            pic(room==2?2:room==4?3:room==1?4:1,-(cam*.066),-24,1760,821,false);
            box(0,0,1280,720,room==3?"#0b614b":room==4?"#8a5eab":ink,.19);
            for(int i=0;i<13;i++){
                double u=(i*167+3000-cam*.31)%1700-220;
                if(room==3){
                    for(int k=0;k<3;k++){
                        double a=u+k*29;box(a,0,12,650,"#102e32",.65);
                        for(int j=0;j<8;j++){box(a-2,j*94+k*17,16,4,jade,.41);oval(a+17,j*94+k*17,19,4,"#317360",.9);}
                    }
                }else if(room==4){
                    for(int k=0;k<5;k++)oval(u+k*33,476+i%3*62-28*sin(k),68,57,"#e9d4ff",.32);
                }else if(room==1){
                    double h=338+41*(i%3);
                    box(u,h,157,270,"#39273a",.91);
                    for(int k=0;k<6;k++)box(u+12+k*23,h+18,13,58,"#ffba71",.81);
                    for(int k=0;k<8;k++)box(u-20+k*8,h-k*6,196-k*16,7,ink,1);
                    lantern(u+24,h+44,"#ff5643");
                }else if(i%3==0)gate(u,550,.76);
            }
            if(room!=4){
                box(0,594,1280,126,"#12344b",.96);
                for(int i=0;i<62;i++)box((i*153+clock*66)%1400-100,598+(i*41)%123,20+i%7*9,2,"#8bdedc",.38);
                if(room==1)for(int i=0;i<6;i++){
                    double u=(clock*76+234*i)%1430-60;double v=622+32*sin(clock*2+i);
                    oval(u,v,27,9,white,1);oval(u+9,v,10,8,"#ef5538",1);oval(u-28,v+4*sin(clock*8),9,7,"#ff9661",1);
                }
            }
        }

        void hero(double u,double v,double scale){
            if(dash>0)for(int k=1;k<8;k++)oval(u-face*k*17,v-54,34,41,jade,.42-k*.05);
            double h=122*scale;
            double bob=ground?sin(clock*(moving>0?21:5))*(moving>0?5:2):0;
            oval(u,v,49*scale,9,ink,.49);
            if(inv<=0||sin(clock*28)>.0)pic(8,u-h*.49,v-h+bob,h*.98,h,face<0);
            if(slash>0){
                for(int k=0;k<23;k++){
                    double a=k*.14;
                    double len=action==3?190:136;
                    oval(u+face*(43+(len-43)*sin(a)),v-(combo==2?19+k*6:151-k*6),6+k*.23,5,action==3?golden:combo==3?pink:jade,.9);
                }
                if(combo>1)label("×"+combo,u,v-h-12,21,golden);
            }
            if(arc>0){
                double k=arc/(mode==7 ? .38:.36);
                for(int j=0;j<6;j++){
                    double p=min(1,k+j*.028);
                    oval(goal+(ax-goal)*p-(mode==7?0:cam),gy+(ay-gy)*p,22-j*3,13-j*1.8,jade,.93-j*.1);
                }
            }
            if(showRoll>0){
                panel(u-116,v-h-73,232,36);
                label("d4 "+die+"   "+result,u,v-h-55,15,die>=(mode==7&&gold?3:4)?golden:white);
            }
        }
        void offering(){
            landscape();box(0,0,1280,720,ink,.5);flakes();
            panel(95,76,1090,565);
            label(city[room]+"    /    "+notes[room],640,143,41,golden);
            label(stories[room],640,207,20,white);
            label(rules[room],640,253,18,accent(room));
            label("YOLA ÇIKMADAN ÖNCE BİR MUSKA SEÇ",640,320,18,golden);
            for(int j=0;j<2;j++){
                double u=401+j*478;
                box(u-216,356,432,174,j==0?jade:violet,.14);
                label(j==0?"J    /    Güvence":"K    /    Şans",u,398,27,j==0?jade:violet);
                label(j==0?"%100    •    1 koruma":"%50    •    2 koruma     /     %50    •    0",u,448,20,white);
                label(j==0?"Her seferinde aynı ödül":"d4    /    1–2 boş, 3–4 kazandırır",u,495,16,white);
            }
            label("Her koruma bir hasar olayını önler. İki seçeneğin ortalaması da 1.",640,588,18,golden);
        }
        void platform(int i,double u,double v,double w){
            if(boat(i)){
                oval(u,v+37,142,17,jade,.33);
                for(int j=0;j<9;j++)box(u-w+j*6,v+j*5,2*w-12*j,5,j==0?golden:"#853d32",1);
                box(u+82,v-112,5,113,ink,1);lantern(u+83,v-91,pink);return;
            }
            if(roof(i)){
                box(u-w+38,v,2*w-76,330,"#4a2236",1);
                for(int j=-3;j<=3;j++)box(u+j*26-9,v+61,18,94,golden,.79);
                for(int j=0;j<8;j++)box(u-w-3*j,v+5*j,2*w+6*j,6,j%2==1?"#182033":"#34354e",1);
                box(u-w-20,v+38,2*w+40,6,"#be4335",1);lantern(u-w+22,v+78,"#ff7856");
            }else if(room==3){
                for(int j=0;j<6;j++){
                    double z=u-w+j*w/3;
                    box(z,v+10,2*w/6-3,37,"#285745",1);
                    box(z,v+11,6,36,golden,.5);
                }
                if(chime(i))lantern(u,v-33,jade);
            }else if(room==4){
                for(int j=-2;j<=2;j++)oval(u+j*w*.37,v+42,65,51,"#d1a6da",1);
                box(u-w,v,2*w,21,pillow(i)?pink:"#fff1df",1);
                if(pillow(i)){label("↑",u,v+34,36,ink);oval(u,v+12,w,10,white,.43);}
            }else{
                box(u-w+11,v+15,w*2-22,276,"#192338",1);
                for(int j=0;j<7;j++)box(u-w+14+j*(w*2-26)/7,v+25,(w*2-26)/7-3,49+(j%3)*22,"#29354c",1);
                box(u-w,v,2*w,26,"#46536b",1);
            }
            box(u-w,v,2*w,6,crack[i]>0?pink:chime(i)?jade:golden,1);
        }
        void stage(){
            if(!ready){offering();return;}
            landscape();
            if(room==1){
                box(0,554,1280,166,"#113751",.81);
                double fish=pos(13)-cam+(escaped?max(0,.9-boost)*254:0);
                double up=boost>0?144*sin((.9-boost)*3.5):0;
                oval(fish,583-up,122,48,white,.95);oval(fish+33,579-up,58,39,"#f57348",1);
                oval(fish+89,575-up,8,8,ink,1);oval(fish-126,583-up,36,20,pink,1);
            }
            if(room==2){
                double depth=468-progress()*125;
                if(depth>100){
                    for(int j=0;j<22;j++)box(903+j*15,0,14,depth+12*sin(clock*7+j),j%3==0?jade:"#79cdf6",.54);
                    for(int j=0;j<20;j++)oval(910+j*16,depth,24,13,white,.35);
                }else gate(1050,480,1.48);
            }
            for(int i=0;i<=last();i++){
                double u=center(i)-cam;double v=surface(i);double w=radius(i);
                if(u< -225||u>1510||crack[i]>=1)continue;
                if(room==0&&i==1){
                    if(!bridge)continue;
                    for(int j=-2;j<=2;j++){
                        double a=v+max(0,fall*292-abs(j)*24);
                        box(u+j*61-30,a,60,92,"#394059",1);box(u+j*61-30,a,60,9,jade,1);
                    }
                    continue;
                }
                if(crack[i]>0)u+=6*sin(clock*65);
                platform(i,u,v,w);
                if(i==last()){
                    gate(u,v,1.16);oval(u,v-129,46,46,golden,.4);oval(u,v-129,34,34,ink,1);
                    label(room==0?"E":notes[room],u,v-129,28,golden);
                }else if(i==0||i==7){
                    oval(u,v-13,51,11,jade,.8);lantern(u,v-70,jade);
                }
                if(isBell(i)){
                    double a=i==7?223:v-84;
                    box(u-3,a-116,6,100,ink,1);oval(u,a,44,44,solved(i)?jade:golden,.38);
                    lantern(u,a,solved(i)?jade:golden);label(solved(i)?"✓":i==7?"K":"J",u,a-54,24,white);
                    if(!solved(i))for(int j=0;j<23;j++)oval(u+6*j,a+(v-a)*j/22+6*sin(clock*6+j*.45),4,4,j<11?golden:violet,.89);
                }
                if(kitten(i)&&!solved(i)){pic(8,u-38,v-75,76,76,true);label("E",u,v-103,24,golden);}
                if(foes[i]>0){
                    double e=ex[i]-cam;double h=room==4?177:113;
                    pic(room==4?12:room==1&&i==10?10:room==2?11:9,e-h*.5,v-h,h,h,x>ex[i]);
                    bar(e-48,v-h-27,96,foes[i]/(room==4?7.0:3.0),pink);
                    if(guard>0){oval(e,v-h*.5,h*.63,h*.61,violet,.32);label("Q ×"+guard,e,v-h-52,18,golden);}
                    if(delay[i]<.55)label("!",e,v-h-49,27,pink);
                }
                if(arrow[i]>0)oval(arrow[i]-cam,v-55,25,5,pink,1);
            }
            if(room==3){
                double a=chase-cam;
                if(a>0)box(0,0,a,720,ink,.67);
                pic(13,max(-219,a-176),172+sin(clock*3)*21,350,400,true);
                for(int j=0;j<21;j++)oval(a+24*sin(clock*4+j),j*34,63,60,violet,.19);
            }
            hero(x-cam,y,1);flakes();
            if(flash>0)box(0,0,1280,720,pink,flash);
            panel(23,19,365,97);label(city[room]+"    /    "+count()+" nota",206,48,21,white);
            label(room==2?"Altın çan   "+progress()+" / 3":room==4?"Uyanan yavru   "+progress()+" / 3":room==3?"Ruh   •   "+(x-chase<334?"YAKIN":"Geride"):"Kayıp Şehirlerin Ezgisi",206,86,17,golden);
            panel(912,19,345,97);
            label("J kritik    1/4 = %25     •     d4",1084,47,18,golden);
            label("Gerçekleşen  "+crits+" / "+rolls+"     •    Muska "+wards,1084,85,16,white);
            panel(317,618,625,89);
            label("CAN  "+life,381,643,16,pink);bar(432,639,135,life/5.0,pink);
            label("ENERJİ  "+energy,674,643,16,jade);bar(751,639,152,energy/5.0,jade);
            label("J   Kesik     K   Yay     L   Atıl     Q   Akor     E   Kullan     H   Rehber",630,680,17,white);
            if(hint!=""){panel(289,564,702,44);label(hint,640,586,18,golden);}
            mini();
            if(guide)help();
        }
        void mini(){
            double u=map?228:963;double v=map?217:609;double w=map?824:295;
            panel(u,v,w,map?246:98);label("M    •    "+city[room],u+w/2,v+24,16,golden);
            double gap=(w-50)/last();
            for(int j=0;j<=far[room];j++){
                double a=u+25+j*gap;
                if(j<far[room])box(a,v+64,gap,2,violet,.7);
                oval(a,v+65,5,5,solved(j)||j==0||j==7?jade:isBell(j)||kitten(j)||j==last()?golden:white,1);
            }
            oval(u+25+max(0,min(last(),(x-200)/400))*gap,v+54,7,7,pink,1);
            if(map){
                for(int j=1;j<=4;j++)label(has(j)?notes[j]+"  ✓":(seen&(1<<j))!=0?city[j]:"?",u+100+(j-1)*206,v+140,17,white);
                label("Altın  •  Görev      Yeşil  •  Kuyu veya tamamlanan görev       M  •  Kapat",640,v+197,17,jade);
            }
        }
        void help(){
            panel(171,159,938,395);
            label("KURO-NEKO   /   H ile kapat",640,210,26,golden);
            label("A / D  Yürü    •    Space  Çift zıpla    •    L  Atıl (−1)    •    E  Etkileşim",640,275,19,white);
            label("J  Yakın kesik (+1)    •    K  Uzak atış (−1)    •    Q  Zırh kır (−2)",640,320,19,white);
            label(mode==7?"Altın uyumda d4 zarı 3 veya 4 gelirse kritik. Diğer durumda yalnızca 4.":"Üç hızlı J vuruşunda son kesik fazladan bir hasar verir.",640,365,18,jade);
            label(mode==7?"6 kart   /   3 kesik, 2 dalga, 1 ağır. Çekilen kart deste bitene kadar dönmez.":"Yukarıdaki oran, kritik vuruşlarının toplam zar atışlarına oranıdır.",640,417,18,white);
            label("Esc  Duraklat     •     V  Ses     •     M  Keşif haritası",640,482,18,golden);
        }
        string odds(int n,int total){
            return ""+n+"/"+total+"  %"+whole(100.0*n/total+.5);
        }
        void battleView(){
            pic(3,0,0,1280,720,false);box(0,0,1280,720,ink,.38);flakes();
            box(0,550,1280,170,ink,.92);box(0,550,1280,6,golden,1);
            for(int j=0;j<16;j++)box(80*j,560,77,14,"#42354b",1);
            if(phase==1||phase==2){
                if(card==0)box(look>0?bx:bx-394,529,394,21,pink,.81);
                if(card==1)box(0,510,1280,40,violet,.32);
                if(card==2)oval(aim,544,166,26,pink,.81);
            }
            if(phase==2&&card==1){
                oval(wave,517,47,41,violet,.86);
                for(int j=0;j<9;j++)oval(wave-look*j*14,526+9*sin(j),18,21,violet,.58);
            }
            double top=550-241+(phase==1&&card==2?-68:0)+5*sin(clock*4);
            oval(bx,548,110,13,ink,.7);pic(13,bx-105,top,210,241,look>0);
            if(armor>0)oval(bx,427,128,138,violet,.32);
            if(bossFlash>0)oval(bx,429,89,109,white,bossFlash*2);
            if(phase==2&&card==0)for(int j=0;j<24;j++)oval(bx+look*(68+99*sin(j*.13)),353+j*8,13,6,pink,.94);
            if(phase==2&&card==2)oval(bx,516,177,67,golden,.45);
            hero(x,y,1.27);
            if(flash>0)box(0,0,1280,720,pink,flash);
            panel(18,18,350,124);panel(912,18,350,124);
            label("KURO-NEKO    /    "+life+" CAN",193,47,19,white);bar(44,70,297,life/5.0,jade);
            label("Enerji  "+energy+"/5    •    Kritik "+(gold?"%50":"%25"),193,108,17,golden);
            label("SESSİZLİK MUHAFIZI",1087,47,19,white);bar(938,70,297,boss/12.0,pink);
            label(boss+" / 12 CAN   •   Zırh "+armor+"   •   Evre "+(enraged?2:1),1087,108,17,golden);
            panel(382,18,516,124);
            label(phase==1||phase==2?attacks[card]:phase==3?"Saldırma fırsatı":"Muhafız yaklaşıyor",640,54,24,phase==1?pink:white);
            label(phase==1||phase==2?(card==1?"SPACE    /    Dalganın üzerinden atla":card==0?"L    /    Kırmızı alandan sıyrıl":"L    /    Son anda kaç ve karşılık ver"):armor>0?"J enerji verir   •   Q zırhı kırar":"J   Yakın dövüş       K   Uzaktan vur",640,95,17,jade);
            if(phase==1)bar(413,121,454,1-phaseTime/cast,pink);
            int n=left==0?6:left;
            label("SIRADAKİ ÇEKİLİŞ    /    "+n+" KART",295,605,17,golden);
            label("Kesik "+odds(left==0?3:bag[0],n)+"     Dalga "+odds(left==0?2:bag[1],n)+"     Ağır "+odds(left==0?1:bag[2],n),334,642,17,white);
            label("d4    •    "+(gold?"3–4 kritik":"4 kritik")+"     /     Gerçekleşen  "+bossCrits+" / "+bossRolls,946,618,19,jade);
            label("A / D   Yürü      Space   Zıpla      J   Kesik      K   Yay      L   Atıl      Q   Akor      H   Bilgi",640,686,18,golden);
            if(guide)help();
        }
        void button(string s){
            box(450,592,380,57,golden,1);label(s,640,621,19,ink);
        }

        void render(){
            box(0,0,1280,720,ink,1);
            if(mode==2)stage();
            else if(mode==0){
                pic(0,0,0,1280,720,false);
                for(int j=0;j<32;j++)box(j*28,0,29,720,ink,.92-j*.028);
                flakes();
                label("S A K U R A    •    V A D İ S İ",328,190,18,golden);
                label("ARPEGGIO",329,273,85,white);
                label("Kayıp Şehirlerin Ezgisi",330,357,30,pink);
                label("DÖRT ŞEHİR   /   TEK KILIÇ",330,403,15,jade);
                box(155,447,350,59,golden,1);label("ENTER    /    Yolculuğa başla",330,477,20,ink);
                label("V   Ses      •      Klavye ile oynanır",330,554,16,white);
            }else if(mode==1||mode==4||mode==8||mode>=9){
                pic(mode==1?5:mode==8?7:mode==4?(room==4?3:room==2?2:4):6,0,0,1280,720,false);
                box(0,0,1280,720,ink,.37);flakes();panel(122,327,1036,350);
                label(mode==1?"Bir tek Do kaldı":mode==4?city[room]+"   /   "+notes[room]:mode==8?"Vadi yeniden söylüyor":"Sessizlik çöktü",640,391,40,golden);
                label(mode==1?"Dört şehir her gece aynı ninniyi çalardı. Muhafız her birinden bir ses çaldı.":mode==4?ends[room]:mode==8?"Kuro-Neko flütünü indirdi. Ninni artık dört şehirden birden geliyordu.":"Kurtardığın sesler seninle. Yeniden dene.",640,462,22,white);
                label(mode==1?"A / D   Yürü     •     Space   Çift zıpla     •     E   Etkileşim     •     J   Vur     •     H   Yardım":mode==4?names[room]+" artık ninniye eşlik ediyor.":mode==8?"5 / 5 nota     •     "+hits+" / 48 uyum     •     "+turn+" saldırı     •     "+(int)played+" sn":mode==9?"Tekrar dene   /   "+city[room]:"Muhafız   /   Yeni deste",640,524,19,jade);
                if(mode==8)label("Kritik "+crits+" / "+rolls+"    •    Şans muskası "+wins+" / "+lotteries+"    •    Teorik kazanma %50",640,566,16,golden);
                button(mode==8?"R    /    Yeniden oyna":mode>=9?"ENTER    /    Tekrar dene":"ENTER    /    Devam et");
            }else if(mode==3){
                pic(1,0,0,1280,720,false);box(0,0,1280,720,ink,.65);flakes();
                label("S A K U R A    /    "+count()+"  •  5",640,91,18,golden);
                label(count()==5?"Zirvenin çağrısı":"Hangi şehir uyansın?",640,161,44,white);
                for(int j=1;j<=4;j++){
                    double a=78+285*(j-1);
                    bool sel=j==choice&&count()<5;
                    panel(a,243,268,252);box(a,243,268,sel?8:3,accent(j),1);
                    if(sel)box(a,251,268,245,accent(j),.16);
                    label(""+j+"  /  "+notes[j],a+134,292,24,accent(j));
                    label(city[j],a+134,355,23,white);label(jobs[j],a+134,402,18,accent(j));
                    label(has(j)?"UYANDI":sel?"SEÇİLDİ":"SESSİZ",a+134,461,15,has(j)?jade:golden);
                }
                label(count()==5?"D • F • SPACE • J • K    /    Yaprak halkaya geldiğinde çal":"1 – 4   Doğrudan git     /     A ve D   Yol seç",640,547,19,white);
                button(count()==5?"ENTER    /    Flütü çal":"ENTER    /    Yola çık");
            }else if(mode==5||mode==6){
                pic(3,0,0,1280,720,false);box(0,0,1280,720,ink,.68);flakes();
                label("VADİNİN NİNNİSİ     /     "+hits+" • 48",640,56,25,white);
                bar(330,91,620,hits/48.0,hits>=36?golden:jade);box(793,84,3,23,white,1);
                if(mode==5){
                    for(int j=0;j<5;j++){
                        double u=352+j*144;
                        box(u-1,155,2,392,white,.22);oval(u,543,42,42,golden,1);oval(u,543,39,39,ink,1);
                        label(keys[j],u,544,20,white);label(notes[j],u,615,20,golden);
                    }
                    for(int j=index;j<48;j++){
                        double v=543-(4.5+j*.75-age)*252;
                        if(v<134||age<3)break;
                        double u=352+note(j)*144;
                        oval(u,v,39,29,pink,1);label(keys[note(j)],u,v,19,ink);
                    }
                    if(age<3.6)label(age<3?""+(3-(int)age):"Hazır!",640,330,69,golden);
                    if(flash>0)label(result,1040,311,24,jade);
                    label("36 doğru   /   Altın uyum     •     Yaprak halkaya geldiğinde tuşa bas",640,682,18,white);
                }else{
                    label(gold?"Altın uyum":"Ninni tamamlandı",640,235,46,golden);
                    label(gold?"Zırh kırıldı    •    5 enerji    •    %50 kritik":"2 kat zırh    •    3 enerji    •    %25 kritik",640,339,25,white);
                    label("R   Tekrar çal     /     A / D hareket, J kesik, K uzak atış, L kaçış.",640,455,20,jade);
                    button("ENTER    /    Muhafızla yüzleş");
                }
            }else if(mode==7){battleView();}
            if(notice>0){panel(289,mode==7?157:131,702,49);label(msg,640,mode==7?181:155,18,golden);}
            if(mute)label("SES KAPALI",1197,690,14,white);
            if(paused){box(0,0,1280,720,ink,.85);label("Mola",640,316,42,white);label("Esc   Devam et      /      R   Ana menü",640,402,22,golden);}
        }
    }
}
