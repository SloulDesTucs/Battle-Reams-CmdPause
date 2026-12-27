/* Hook only the construction-completed transition, not save restoration or
   initial map placement. Preserve the original last-active-hut death fallback. */
typedef unsigned int u32;
#define THIS __attribute__((thiscall))
typedef void (THIS *State)(void*,u32);
typedef int (THIS *Invalid)(void*);
#ifdef DEFAULT_HUT_TEST
extern u32 test_network,test_local;
extern void *test_manager;
extern void *default_api(u32);
#define NETWORK test_network
#define LOCAL test_local
#define MANAGER test_manager
#define API(a,t) ((t)default_api(a))
#else
#define NETWORK (*(u32*)0x718734)
#define LOCAL (*(u32*)0x73e8c0)
#define MANAGER ((void*)0x6f7e38)
#define API(a,t) ((t)(a))
#endif
static u32 *field(void *p,u32 o){return (u32*)((char*)p+o);}
void THIS hut_completed(void *building,u32 state) {
 API(0x417cec,State)(building,state);
 u32 type=*field(building,0x78),owner=*field(building,0x84);
 if(NETWORK||owner>=9||owner!=LOCAL||state!=1||
    (type!=6&&type!=32&&type!=46&&type!=59))return;
 void *p=*(void**)((char*)MANAGER+(owner*0x6f+type)*16+0x1538);
 u32 enabled=1;
 for(u32 i=0;p&&i<500;i++,p=*(void**)((char*)p+0x540)) {
  if(p!=building&&*field(p,0x78)==type&&*field(p,0x84)==owner&&
     *field(p,0x7c)==1&&!API(0x41a0a1,Invalid)(p)) {
   enabled=0;break;
  }
 }
 *field(building,0x654)=enabled;
 *field(building,0x658)=enabled;
}
