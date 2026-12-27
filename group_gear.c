/* Legacy group hotkey only. Individual portrait buttons retain native behavior. */
typedef unsigned int u32;
#define THIS __attribute__((thiscall))
#define U(p,o) (*(u32*)((char*)(p)+(o)))
#define P(p,o) (*(void**)((char*)(p)+(o)))
typedef void* (THIS *GetGear)(void*,int);
typedef int (THIS *Check)(void*);
typedef int (THIS *Available)(void*,float);
typedef void (THIS *Set)(void*,int);
typedef void (THIS *Emit)(void*,void*);
typedef void (THIS *Target)(void*,int,int);
typedef void* (THIS *Order)(void*);
typedef void (THIS *Action)(void*);
static void *gear(void *u){return ((GetGear)0x4a950c)(u,1);}
static int toggle(void *g){
 if(!g||!P(g,0x10)||!P(P(g,0x10),0x1f4))return 0;
 void *a=P(P(g,0x10),0x1f4);
 return U(a,0x2c)!=0&&U(a,0x1c)!=1&&U(a,0x20)==0xffffffff;
}
static int available(void *g){return ((Available)0x531a63)(P(g,0x10),0.0f);}
/* Consume the final requested toggle state, rather than inverting once per
   queued packet. This keeps repeated presses during pause idempotent. */
__attribute__((used)) void THIS group_apply(void *u,int user){
 void *g=gear(u);
 if(*(u32*)0x718734||!toggle(g)) {((Set)0x4a9183)(u,user);return;}
 int desired=U(u,0x1d4)!=0,active=U(u,0x1d0)!=0;
 void *order=((Order)0x4a5b40)(u);
 if(desired){
  if(!active&&(!order||U(order,0)!=0x1d))((Set)0x4a9183)(u,user);
 }else if(active)((Set)0x4a9183)(u,user);
 else if(order&&U(order,0)==0x1d){
  ((Action)0x4a5acf)(u);
  ((Set)0x4a9300)(u,0);
 }
}
/* Snapshot the whole selection before changing any requested settings. */
__attribute__((used,noinline)) int group_gear(void){
 if(*(u32*)0x718734)return 0;
 void *units[256]; unsigned char modes[256],eligible[256];
 u32 count=0,desired=0,local=*(u32*)0x73e8c0;
 void *node=*(void**)(0x73e718+0x28);
 for(;node&&count<256;node=P(node,0)){
  void *u=P(node,8); if(!u||U(u,0x240)!=local)continue;
  void *g=gear(u);
  units[count]=u; modes[count]=(unsigned char)toggle(g);
  eligible[count]=(unsigned char)(g&&available(g));
  if(modes[count]&&eligible[count]&&!U(u,0x1d4))desired=1;
  count++;
 }
 if(node)return 0; /* Never operate on a truncated group. */
 void *target=0;u32 targets=0;
 for(u32 i=0;i<count;i++){
  void *u=units[i];
  if(modes[i]){
   if((U(u,0x1d4)!=0)==desired || (desired&&!eligible[i]))continue;
   ((Set)0x4a9300)(u,desired);
   ((Emit)0x457ef8)((void*)0x73e2d0,u);
  }else if(gear(u)&&((Check)0x4aa56d)(u)){
   if(((Check)0x4aa54c)(u)&&!U(u,0x1d0)){target=u;targets++;}
   else{((Set)0x4a9300)(u,1);((Emit)0x457ef8)((void*)0x73e2d0,u);}
  }
 }
 if(targets==1){
  int cursor=((Check)0x4aa5cc)(target)&65535;
  ((Set)0x447b83)((void*)0x73cac8,cursor);
  int id=((Check)0x4172cf)(target);
  ((Target)0x448324)((void*)0x73cac8,1,id);
 }
 return 1;
}
__attribute__((naked)) void group_entry(void){
 __asm__ volatile("pushal\ncall _group_gear\ntest %eax,%eax\npopal\njz 1f\npush $0x43e4c9\nret\n1: andl $0,0x10(%esp)\npush $0x43e3fb\nret");
}
