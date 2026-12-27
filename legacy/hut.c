/* Synchronize local single-player hut intent with the simulation flags.
   UI updates +658 immediately; queued commands toggle +654 later. Saves or
   last-hut fallback can leave these out of phase. Never use local UI for AI
   players or network matches. Original spawning/timers/caps remain intact. */
typedef unsigned int u32;
#define THIS __attribute__((thiscall))
#ifdef HUT_TEST
extern u32 test_mode,test_local;
extern void *hut_api(u32);
#define MODE test_mode
#define LOCAL test_local
#define API(a,t) ((t)hut_api(a))
#else
#define MODE (*(u32*)0x718734)
#define LOCAL (*(u32*)0x73e8c0)
#define API(a,t) ((t)(a))
#endif
typedef void (THIS *Ensure)(void*,u32,u32);
typedef void *(THIS *Find)(void*,u32,u32);
typedef int (THIS *Invalid)(void*);
static u32 *field(void *p,u32 off){return (u32*)((char*)p+off);}
static int sync_huts(void *manager,u32 owner,u32 type) {
 if(MODE || owner>=9 || owner!=LOCAL || (type!=6 && type!=46 && type!=32 && type!=59))return 0;
 void *p=*(void**)((char*)manager+(owner*0x6f+type)*16+0x1538);
 for(u32 i=0;p && i<500;i++,p=*(void**)((char*)p+0x540)) {
  if(*field(p,0x84)==owner && *field(p,0x78)==type && *field(p,0x658)<=1 && !API(0x41a0a1,Invalid)(p))
   *field(p,0x654)=*field(p,0x658);
 }
 return 1;
}
void THIS hut_toggle(void *manager,u32 owner,u32 type) {
 sync_huts(manager,owner,type);
 API(0x421edb,Ensure)(manager,owner,type);
}
void *THIS hut_select(void *manager,u32 owner,u32 type) {
 if(sync_huts(manager,owner,type))API(0x421edb,Ensure)(manager,owner,type);
 return API(0x421e0a,Find)(manager,owner,type);
}
