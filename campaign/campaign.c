/* Zen port candidate; not yet live-tested. */
/* GOG Complete, original SHA-256 checked by the launcher. No game files patched.
   Campaign global 17 is unused by the shipped scripts (see global-audit.json).
   Its marker is serialized by the existing 20-word campaign-global save block. */
typedef unsigned int u32;
typedef unsigned short u16;
#define THIS __attribute__((thiscall))
typedef struct {u16 *wide; char *ascii; u32 length, capacity, growth, cached;} String;
#define MARK 0x43500000u
#ifdef CAMPAIGN_TEST
extern u32 test_count,test_globals[20];
extern void *test_api(u32);
#define API(addr,type) ((type)test_api(addr))
#define GLOBALS test_globals
#define COUNT test_count
extern u32 test_control;
#define USER_CONTROL test_control
#else
#define API(addr,type) ((type)(gamebase+(addr)-0x400000))
__declspec(dllexport) volatile u32 gamebase=0,original_load=0,original_position=0,original_fade=0;
#define GLOBALS (*(u32 **)(gamebase+0x410714))
#define COUNT (*(u32 *)(gamebase+0x410710))
#define USER_CONTROL (*(u32 *)(gamebase+0x3ed550))
#endif
typedef void (THIS *Fn0)(void*);
typedef int (THIS *Get0)(void*);
typedef void (THIS *Fn1)(void*,int);
typedef void (THIS *Fn2)(void*,int,int);
typedef void (THIS *Fade)(void*,float,float,float,float,float);
typedef void (THIS *Load)(void*,String*,String*,int,int);
static int equal(String *s,const char *expected) {
 if(!s || !s->wide)return 0;
 unsigned i=0;
 while(expected[i] && i<64) {if(s->wide[i]!=(u16)(unsigned char)expected[i])return 0;i++;}
 return !expected[i] && !s->wide[i];
}
/* A mission-local marker is saved with the existing 256 script globals. */
#define CARRY_MARK 0x43504800u
typedef void *(__attribute__((fastcall)) *Resolve)(u32,int);
typedef void (THIS *Create)(void*,u32,u32,u32*,float,float);
typedef void (THIS *Waypoint)(void*,u32,float*,float*);
typedef void (THIS *MovePosition)(void*,u32,float,float,int,int,int,int);
typedef void (THIS *MoveWaypoint)(void*,u32,u32,int,int,int,int);
static u32 word(void *p,u32 off) {return *(u32*)((char*)p+off);}
#ifdef CAMPAIGN_TEST
extern u32 test_keep[512];
#define KEEP ((char*)test_keep)
#else
#define KEEP ((char*)(gamebase+0x411bf0))
#endif
/* ActivateHero appends, even when the type is already registered. Keep a
   single slot and retain its summoned/pending state when repairing old saves. */
static int unique_hero(u32 type) {
 u32 *types=(u32*)(KEEP+0xf4),*active=(u32*)(KEEP+0x1e4),*ui=(u32*)(KEEP+0x2d4);
 int first=-1;
 for(int i=0;i<6;i++)if(types[i]==type) {
  if(first<0)first=i;
  else {
   active[first]|=active[i];ui[first]|=ui[i];
   types[i]=0xffffffff;active[i]=0;ui[i]=0;
  }
 }
 return first>=0;
}
static void register_hero(void *self,u32 type) {
 if(!unique_hero(type))API(0x4d81c6,Fn2)(self,0,type);
 API(0x4d8264,Fn2)(self,0,type);
}
#include "later_missions.h"
/* Extend the party's existing spacing by one place, without large offsets. */
static void spacing(float x,float y,float otherx,float othery,float *dx,float *dy) {
 float a=x-otherx,b=y-othery,d=a*a+b*b;
 if(d>=1.0f && d<=16.0f){*dx=a;*dy=b;}
 else {*dx=2.0f;*dy=0.0f;}
}
static int branch(void *self) {
 u32 event=word(self,8),setup=word(self,4);
 for(u32 i=0;i<sizeof(zen_missions)/sizeof(zen_missions[0]);i++) {
  u32 base=event-zen_missions[i].event;
  if((base&0xffffu) || setup!=base+zen_missions[i].setup)continue;
  if(*(u16*)base!=0x5a4d)continue;
  u32 pe=word((void*)base,0x3c);if(pe>0x1000)continue;
  if(word((void*)base,pe)!=0x4550)continue;
  if(word((void*)base,pe+8)==zen_missions[i].stamp && word((void*)base,pe+24+56)==zen_missions[i].size)return zen_missions[i].id;
 }
 return 0;
}
#define LATER_MARK 0x43504c00u
static int is_kenji(u32 t) {return t==92 || t==93 || t==95 || t==96 || t==97 || t==99 || t==100;}
static u32 object_id(void *p) {return word(p,4)>>16;}
/* Later scripts often choose just one hero, or only enable Keep summoning.
   Keep both recruited heroes in the starting party without duplicating an
   existing unit. Slots 232..243 are outside the audited mission globals. */
static void carry_later(void *self) {
 if(COUNT!=20 || !GLOBALS || word(self,0x18)!=256 || branch(self)<10)return;
 u32 *g=GLOBALS,*sg=*(u32**)((char*)self+0x1c);
 if(!sg || sg[243] || g[12]!=1 || g[17]!=(MARK|3) || g[3]!=1 || g[6]!=1)return;
 /* Dragon 4G yields while the screen is black BEFORE it creates its native
    Arah/Garrin. Wait until Setup has bound Kenji, otherwise we could create
    Arah first and the original script would create her again. */
 if(branch(self)==15) {
  void *bound=API(0x4b4d84,Resolve)(sg[0],0);
  if(!bound || !is_kenji(word(bound,0x23c)) || word(bound,0x240)!=0)return;
 }
 void *kenji=0,*shinja=0,*otomo=0,*heroes[2]={0,0};
 for(u32 i=0;i<2000;i++) {
  void *p=API(0x4b4d84,Resolve)(i,1);
  if(!p || word(p,0x240)!=0)continue;
  u32 t=word(p,0x23c);
  if(is_kenji(t))kenji=p;
  if(t==107 || t==108)shinja=p;
  if(t==105 || t==106)otomo=p;
  if(t==85)heroes[0]=p;
  if(t==88)heroes[1]=p;
 }
 /* Mission 8's three branches (7I/7J/7K) follow Otomo and Shinja,
    without Kenji. Use that party's leader only in these known scripts. */
 int mission=branch(self);
 if(mission>=19 && mission<=21)kenji=shinja?shinja:(otomo?otomo:kenji);
 if(!kenji)return;
 float x=*(float*)((char*)kenji+0x28),y=*(float*)((char*)kenji+0x2c);
 if(!(x>0 && x<100000 && y>0 && y<100000))return;
 sg[243]=LATER_MARK;sg[238]=0;sg[239]=USER_CONTROL?1:0;sg[240]=object_id(kenji);
 sg[241]=sg[242]=0xffffffff;
 for(u32 i=0;i<2;i++) {
  u32 type=i?88:85,id=0xffffffff;
  float dx=i?2.5f:-2.5f,dy=0;
  ((float*)sg)[232+2*i]=dx;((float*)sg)[233+2*i]=dy;
  if(heroes[i])id=object_id(heroes[i]);
  else {
   API(0x4d8791,Create)(self,type,0,&id,x+dx,y+dy);
   void *h=API(0x4b4d84,Resolve)(id,0);
   if(!h || word(h,0x23c)!=type || word(h,0x240)!=0)continue;
   sg[238]|=1u<<i;
  }
  sg[241+i]=id;
  register_hero(self,type);
 }
 if(sg[241]==0xffffffff || sg[242]==0xffffffff)sg[243]=0;
}
static void later_move(void *self,u32 unit,float x,float y,int run,int queue,int force) {
 if(word(self,0x18)!=256 || branch(self)<10)return;
 u32 *sg=*(u32**)((char*)self+0x1c);
 if(!sg || sg[243]!=LATER_MARK || sg[239] || USER_CONTROL || sg[240]!=unit)return;
 for(u32 i=0;i<2;i++)if(sg[238]&(1u<<i)) {
  void *h=API(0x4b4d84,Resolve)(sg[241+i],0);
  if(h && word(h,0x23c)==(i?88u:85u) && word(h,0x240)==0)
   API(0x4d88a6,MovePosition)(self,sg[241+i],x+((float*)sg)[232+2*i],y+((float*)sg)[233+2*i],run,0,queue,force);
 }
}
static void carry_hero(void *self);
static void branch_move(void *self,u32 unit,float x,float y,int run,int queue,int force) {
 int map=branch(self);
 if((map!=3 && map!=4) || USER_CONTROL || word(self,0x18)!=256)return;
 carry_hero(self);
 u32 *sg=*(u32**)((char*)self+0x1c);
 if(!sg || sg[239] || sg[0]!=unit || (sg[243]&0xffffff00u)!=CARRY_MARK)return;
 void *h=API(0x4b4d84,Resolve)(sg[242],0);
 if(h && word(h,0x23c)==(sg[243]&255) && word(h,0x240)==0)
  API(0x4d88a6,MovePosition)(self,sg[242],x+((float*)sg)[232],y+((float*)sg)[233],run,0,queue,force);
}
__declspec(dllexport) void THIS carry_position(void *self,u32 unit,float x,float y,int run,int wait,int queue,int force) {
 carry_hero(self);
 later_move(self,unit,x,y,run,queue,force);
 branch_move(self,unit,x,y,run,queue,force);
 ((MovePosition)original_position)(self,unit,x,y,run,wait,queue,force);
}
static void carry_hero(void *self) {
 if(branch(self)>=10){carry_later(self);return;}
 if(COUNT!=20 || !GLOBALS || word(self,0x18)!=256)return;
 u32 *g=GLOBALS,*sg=*(u32**)((char*)self+0x1c);
 if(!sg || sg[243] || g[12]!=1 || g[15] || (g[17]&~3u)!=MARK)return;
 int map=branch(self);u32 type=0;
 if(map==4 && (g[17]&1) && g[3]==1)type=85;
 if(map==3 && (g[17]&2) && g[6]==1)type=88;
 if(!type)return;
 void *kenji=API(0x4b4d84,Resolve)(sg[0],0);
 if(!kenji || word(kenji,0x240)!=0)return;
 u32 kt=word(kenji,0x23c);
 if(kt!=0x5c && !(map==4 && kt==0x5d))return;
 float x=*(float*)((char*)kenji+0x28),y=*(float*)((char*)kenji+0x2c);
 if(!(x>-100000 && x<100000 && y>-100000 && y<100000))return;
 float dx=2.0f,dy=0.0f;
 void *shinja=API(0x4b4d84,Resolve)(sg[map==4?2:1],0);
 if(shinja && word(shinja,0x240)==0 && (word(shinja,0x23c)==0x6b || word(shinja,0x23c)==0x6c))
  spacing(x,y,*(float*)((char*)shinja+0x28),*(float*)((char*)shinja+0x2c),&dx,&dy);
 sg[243]=CARRY_MARK|type; /* Guard re-entrancy before entering engine code. */
 u32 id=0xffffffff;
 API(0x4d8791,Create)(self,type,0,&id,x+dx,y+dy);
 void *hero=API(0x4b4d84,Resolve)(id,0);
 if(!hero || word(hero,0x23c)!=type || word(hero,0x240)!=0){sg[243]=0;return;}
 sg[242]=id;sg[239]=0;
 ((float*)sg)[232]=dx;((float*)sg)[233]=dy;
 register_hero(self,type);
}
__declspec(dllexport) void THIS carry_move(void *self,u32 unit,u32 waypoint,int run,int wait,int queue,int force) {
 carry_hero(self);
 if(branch(self)) {
  float x=0,y=0;API(0x4d53d6,Waypoint)(self,waypoint,&x,&y);
  later_move(self,unit,x,y,run,queue,force);
  branch_move(self,unit,x,y,run,queue,force);
 }
 API(0x4d0e3b,MoveWaypoint)(*(void**)((char*)self+0x34),unit,waypoint,run,wait,queue,force);
}
__declspec(dllexport) void THIS carry_get(void *self) {
 API(0x4d4c06,Fn0)(self); /* Original per-frame script update, outside its iterator. */
 carry_hero(self);
 if(COUNT==20 && GLOBALS && GLOBALS[12]==1 && branch(self) && word(self,0x18)==256) {
  u32 *sg=*(u32**)((char*)self+0x1c);
  if(sg && (sg[243]==LATER_MARK || (sg[243]&0xffffff00u)==CARRY_MARK)) {
   unique_hero(85);unique_hero(88);
  }
 }
}
/* One initial guard order only; never replace subsequent player commands. */
static void accompany(void *self) {
 if(word(self,0x18)!=256 || !branch(self))return;
 u32 *sg=*(u32**)((char*)self+0x1c);
 if(!sg || sg[236])return;
 int later=sg[243]==LATER_MARK;
 if(!later && (sg[243]&0xffffff00u)!=CARRY_MARK)return;
 u32 leader=later?sg[240]:sg[0];
 void *l=API(0x4b4d84,Resolve)(leader,0);
 if(!l || word(l,0x240)!=0)return;
 sg[236]=1;sg[239]=1;
 for(u32 i=0;i<(later?2u:1u);i++) {
  if(later && !(sg[238]&(1u<<i)))continue;
  u32 id=later?sg[241+i]:sg[242],type=later?(i?88:85):(sg[243]&255);
  void *h=API(0x4b4d84,Resolve)(id,0);
  if(h && word(h,0x23c)==type && word(h,0x240)==0)API(0x4d8d27,Fn2)(self,id,leader);
 }
}
__declspec(dllexport) void THIS carry_control(void *self) {
 carry_hero(self);
 API(0x4d0008,Fn0)(self);
 accompany(self);
}
__declspec(dllexport) void THIS carry_fade(void *self,float r,float g,float b,float alpha,float duration) {
 if(alpha==0 && !USER_CONTROL)carry_hero(self);
 ((Fade)original_fade)(self,r,g,b,alpha,duration);
}
static void init_string(String *s,u16 *w,char *a) {
 unsigned i=0;while(a[i]) {w[i]=(unsigned char)a[i];i++;} w[i]=0;
 s->wide=w;s->ascii=a;s->length=i+1;s->capacity=i+1;s->growth=5;s->cached=1;
}
static void original(void *self,String *map,String *script,int a,int b) {
 ((Load)original_load)(self,map,script,a,b);
}
__declspec(dllexport) void THIS campaign_load(void *self,String *map,String *script,int a,int b) {
 u32 *g=GLOBALS;
 if(COUNT!=20 || !g || !equal(script,"Cinematic_3_4.dll") || g[12]!=1 || g[15]!=0 ||
    !((g[13]==1 && g[14]==0)||(g[13]==0 && g[14]==1))) {
  original(self,map,script,a,b);return;
 }
 u32 stored=g[17];
 /* Refuse unknown data in our otherwise unused slot. */
 if(stored && (stored&~3u)!=MARK) {original(self,map,script,a,b);return;}
 u32 done=(stored&3u) | (g[13]?1u:2u);
 g[17]=MARK|done;
 if(done==3) {original(self,map,script,a,b);return;}
 int sibling=(done==1)?4:3;
 API(0x4d9a53,Fn1)(self,1); /* Enter the original campaign map. */
 static const int owners[18]={0,0,0,3,4,2,4,2,3,3,2,2,2,4,4,4,3,2};
 for(int i=0;i<18;i++)API(0x4d9a9b,Fn2)(self,i,((i==3&&(done&1))||(i==4&&(done&2)))?0:owners[i]);
 API(0x4d9c54,Fn0)(self);
 API(0x4d9aed,Fn1)(self,sibling);
 API(0x4d9aed,Fn1)(self,6); /* Next mission remains optional. */
 API(0x4d9ac4,Fn2)(self,3,20);
 API(0x4d9ac4,Fn2)(self,4,30);
 /* Province 6 has no original selection tooltip at this stage. Leave its
    existing text rather than describing an unrelated province. */
 API(0x4d9a96,Fn0)(self);
 API(0x4d8313,Fade)(self,0,0,0,0,0);
 API(0x4d7aae,Fn0)(self);
 API(0x4d7a8e,Fn0)(self);
 API(0x4d7ad6,Fn0)(self);
 API(0x4d9be2,Fn1)(self,1);
 int selected=API(0x4d9c46,Get0)(self);
 API(0x4d9a63,Fn0)(self);
 API(0x4d7a93,Fn0)(self);
 API(0x4d7ac4,Fn0)(self);
 if(selected==sibling) {
  u16 mw[32],sw[32];String m,s;
  char *mn=sibling==3?"Dragon D.sam":"Dragon E.sam";
  char *sn=sibling==3?"Dragon 3D.dll":"Dragon 3E.dll";
  init_string(&m,mw,mn);init_string(&s,sw,sn);
  g[13]=sibling==3;g[14]=sibling==4;g[15]=0;
  API(0x4d7f7c,Fn2)(self,1,1);
  original(self,&m,&s,-1,-1);
 } else {
  /* Normal progression, including a cancelled map selection. */
  original(self,map,script,a,b);
 }
}

/* After the native Keep-load completion callback, clear only stale UI reservations. */
__declspec(dllexport) void keep_loaded(void) {
 API(0x4ffcbf,void(*)(void))();
 if(COUNT!=20 || !GLOBALS || GLOBALS[12]!=1)return;
 u32 *active=(u32*)(KEEP+0x1e4),*ui=(u32*)(KEEP+0x2d4),*types=(u32*)(KEEP+0xf4);
 for(int i=0;i<6;i++)if(types[i]!=0xffffffff && active[i]==0 && ui[i]==1)ui[i]=0;
}
