/* GOG Complete: guard the simulation's dismount update, not the input.
   A duplicate queued dismount can execute after its predecessor detached
   the horse. Keep phase 6 (the normal finishing animation) intact. */
typedef unsigned int u32;
#define THIS __attribute__((thiscall))
#ifdef DISMOUNT_TEST
extern void *test_api(u32);
#define API(a,t) ((t)test_api(a))
#else
#define API(a,t) ((t)(a))
#endif
typedef int (THIS *Query)(void*);
typedef void (THIS *Finish)(void*);
typedef void (THIS *Update)(void*,u32);
void THIS dismount_update(void *unit,u32 tick) {
 if(!API(0x40f250,Query)(unit) && !*(u32*)((char*)unit+0x608) &&
    API(0x4aaf07,Query)(unit)!=6) {
  API(0x4a5acf,Finish)(unit);
  return;
 }
 API(0x4ac59a,Update)(unit,tick);
}
