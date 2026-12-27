/* Legacy 1.50q: replace only the portrait tooltip dispatch target.
   Runs on the UI thread; never changes combat, selection or pause state. */
typedef unsigned int u32;
typedef unsigned short wchar;
#define THIS __attribute__((thiscall))
#define U(a) (*(u32*)(a))
#define P(a) (*(void**)(a))
#define AT(p,o) ((char*)(p)+(o))
typedef void (*VoidFn)(void);
typedef float (THIS *DamageFn)(void*,int,void*,void*);
typedef int (THIS *TypeFn)(void*,int,void*);
typedef float (THIS *ResistanceFn)(void*,void*);
typedef int (THIS *MaxHealthFn)(void*,void*);
typedef void* (*StringFormat)(void*,const wchar*,...);
typedef void (THIS *StringFree)(void*);
typedef void (THIS *Append)(void*,void*,int);
typedef void (THIS *Color)(void*,float,float,float);
static const wchar *types[]={L"Blunt",L"Cutting",L"Explosive",L"Fire",L"Magical",L"Piercing"};
static const u32 resistanceFunctions[]={0x4b1c47,0x4b1b1f,0x4b1d6f,0x4b1cdb,0x4b1df2,0x4b1bb3};
static const float colors[][3]={{0.56f,0.78f,1.0f},{0.65f,0.93f,0.65f},{1.0f,0.90f,0.25f},{1.0f,0.63f,0.20f},{1.0f,0.28f,0.25f}};
/* Diagnostic snapshot, read-only from the companion test script. */
volatile u32 samples;
volatile u32 lastUnit;
volatile float damage[2];
volatile int damageType[2];
volatile float resistance[6];
static u32 previewUnit[0x740/4],previewGear[8],previewEffect[0x200/4];
static u32 previewNodes[65][3];
/* Snapshot only: queued gear is never activated in the real simulation.
   Native stat getters mutate their list cursor, so that cursor and the affected
   gear effect must belong to this private copy as well. */
static void *queued_preview(void *unit,int *queued) {
 *queued=0;
 u32 wanted=U(AT(unit,0x1d4));
 if(wanted>1||wanted==U(AT(unit,0x1d0))||U(AT(unit,0x604))||U(AT(unit,0x608)))return unit;
 void *gear=P(AT(unit,0x1cc));
 if(!gear||!P(AT(gear,0x10)))return unit;
 void *effect=P(AT(gear,0x10)),*data=P(AT(effect,0x1f4));
 if(!data||!U(AT(data,0x2c)))return unit; /* Only reversible toggle abilities. */
 for(int i=0;i<0x740/4;i++)previewUnit[i]=U(AT(unit,i*4));
 for(int i=0;i<8;i++)previewGear[i]=U(AT(gear,i*4));
 for(int i=0;i<0x200/4;i++)previewEffect[i]=U(AT(effect,i*4));
 void *node=P(AT(unit,0x1e4));int n=0,found=0;
 while(node&&n<64) {
  previewNodes[n][0]=0;previewNodes[n][1]=n?(u32)previewNodes[n-1]:0;
  void *value=P(AT(node,8));
  if(value==effect){value=previewEffect;found=1;}
  previewNodes[n][2]=(u32)value;
  if(n)previewNodes[n-1][0]=(u32)previewNodes[n];
  n++;node=P(node);
 }
 if(node)return unit; /* Unexpected list: retain verified live stats. */
 if(!found) {
  previewNodes[n][0]=0;previewNodes[n][1]=n?(u32)previewNodes[n-1]:0;
  previewNodes[n][2]=(u32)previewEffect;
  if(n)previewNodes[n-1][0]=(u32)previewNodes[n];n++;
 }
 previewUnit[0x1cc/4]=(u32)previewGear;
 previewUnit[0x1d0/4]=wanted;
 previewUnit[0x1e4/4]=(u32)previewNodes;
 previewUnit[0x1f8/4]=0;
 previewGear[3]=wanted;previewGear[4]=(u32)previewEffect;
 previewEffect[0x178/4]=wanted;
 *queued=1;return previewUnit;
}
static void append(void *widget,u32 *string) {
 ((Append)0x5f5508)(widget,string,1);
 ((StringFree)0x66b752)(string);
}
void portrait_tooltip(void) {
 ((VoidFn)0x4dd3cc)(); /* Preserve the localized unit name and ordinary guards. */
 void *hover=P(0x752068),*widget=P(0x751ecc);
 if(!hover||!widget||U(0x752064)!=8||!(U(AT(hover,0x7c))&2))return;
 u32 slot=U(AT(hover,0x80))-0x2be;
 if(slot>=8)return;
 void *unit=0;
 if(U(0x752060)==2) {
  /* Towers display their occupant in portrait slot 4; the normal selected-unit
     list and its count do not describe this building HUD. */
  void *building=P(0x752090);
  if(slot!=4||hover!=P(0x751a88)||!building)return;
  unit=P(AT(building,0x650));
 } else {
  if(slot>=U(0x752088))return;
  u32 skip=U(0x75208c)+slot;
  if(skip>1024)return;
  void *node=P(0x73e718+0x28);
  while(node&&skip--)node=P(node);
  if(!node)return;
  unit=P(AT(node,8));
 }
 if(!unit||!P(AT(unit,0x74))||U(AT(unit,0x23c))!=U(0x751a14+slot*36))return;
 u32 savedColor[5];
 for(int i=0;i<5;i++)savedColor[i]=U(AT(widget,0x18c+i*4));
 u32 string[6];
 lastUnit=(u32)unit;
 /* Health is 16.16 fixed point; show positive fractions as one remaining HP.
    Read the real unit before constructing a queued-gear preview. */
 int rawHealth=(int)U(AT(unit,0x400));
 int currentHealth=rawHealth>0?(int)(((u32)rawHealth+65535u)>>16):0;
 int maxHealth=((MaxHealthFn)0x4b1a84)(unit,unit);
 ((StringFormat)0x66b125)(string,L"Health = %d / %d",currentHealth,maxHealth);
 append(widget,string);
 int queued=0;
 unit=queued_preview(unit,&queued);
 if(queued) {((StringFormat)0x66b125)(string,L"Queued gear setting (on resume)");append(widget,string);}
 for(int i=0;i<2;i++) {
  float d=((DamageFn)0x4b205f)(unit,i,unit,0);
  int t=((TypeFn)0x4b234c)(unit,i,unit);
  if(t<0||t>=6){d=0;t=-1;}
  damage[i]=d;damageType[i]=t;
  ((StringFormat)0x66b125)(string,i?L"Ranged Damage = %.4g (%s)":L"Melee Damage = %.4g (%s)",(double)d,t<0?L"none":types[t]);
  append(widget,string);
 }
 ((StringFormat)0x66b125)(string,L"Resistances");append(widget,string);
 for(int i=0;i<6;i++) {
  float r=((ResistanceFn)resistanceFunctions[i])(unit,unit);
  resistance[i]=r;
  int tier=r<=0.5f?0:r<=0.75f?1:r<=1.0f?2:r<=1.5f?3:4;
  ((Color)0x66d0d6)(AT(widget,0x18c),colors[tier][0],colors[tier][1],colors[tier][2]);
  ((StringFormat)0x66b125)(string,L"%s: %.4gx",types[i],(double)r);append(widget,string);
 }
 for(int i=0;i<5;i++)U(AT(widget,0x18c+i*4))=savedColor[i];
 ((VoidFn)0x4dedb7)();
 samples++;
}
