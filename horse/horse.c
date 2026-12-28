typedef unsigned int u32;
#define THIS __attribute__((thiscall))
#define STD __attribute__((stdcall))
#ifdef HORSE_TEST
extern u32 test_network,test_mode;
#define NETWORK test_network
#define MODE test_mode
extern void *horse_test_api(u32);
extern void *horse_test_map;
#define MAP horse_test_map
#define API(a,t) ((t)horse_test_api(a))
#else
#define NETWORK (*(volatile u32*)(gamebase+0x4116dc))
#define MODE (*(volatile u32*)(gamebase+0x3e28a0))
#define MAP (*(void **)(gamebase+0x41c59c))
__declspec(dllexport) volatile u32 gamebase=0,original_search=0;
#define API(a,t) ((t)(gamebase+(a)-0x400000))
#endif
typedef void *(THIS *Search)(void *,u32,float,float,float,u32);
typedef void (STD *Create)(u32,u32,u32 *,float,float);
typedef void *(__attribute__((fastcall)) *Resolve)(u32,int);
typedef void *(THIS *PathMap)(void *,u32);
typedef int (THIS *Reachable)(void *,float *,float *);
static void candidate(void *path,float *from,float x,float y,float *best,float *distance) {
 float p[3]={x,y,0},dx=x-from[0],dy=y-from[1],d=dx*dx+dy*dy;
 if(d<*distance && API(0x5d1f78,Reachable)(path,p,from)) {
  *distance=d;best[0]=x;best[1]=y;
 }
}
static int edge(float x,float y,float *best) {
 void *map=MAP;
 if(!map)return 0;
 u32 w=*(u32*)((char*)map+0x56c),h=*(u32*)((char*)map+0x570);
 if(w<8 || h<8 || w>4096 || h>4096)return 0;
 void *path=API(0x5d350f,PathMap)(API(0x814550,void*),3);
 if(!path)return 0;
 float from[3]={x,y,0};
 /* Boundary terrain can be water or impassable cliffs. Find the nearest
    connected point on the outermost usable ring, moving inward if needed. */
 for(float inset=2;inset<=32 && inset*2<w-1 && inset*2<h-1;inset+=2) {
  float maxx=w-1-inset,maxy=h-1-inset,distance=1e30f;
  float px=x<inset?inset:(x>maxx?maxx:x),py=y<inset?inset:(y>maxy?maxy:y);
  candidate(path,from,inset,py,best,&distance);
  candidate(path,from,maxx,py,best,&distance);
  candidate(path,from,px,inset,best,&distance);
  candidate(path,from,px,maxy,best,&distance);
  for(float p=inset;p<=maxx;p+=2) {
   candidate(path,from,p,inset,best,&distance);
   candidate(path,from,p,maxy,best,&distance);
  }
  for(float p=inset;p<=maxy;p+=2) {
   candidate(path,from,inset,p,best,&distance);
   candidate(path,from,maxx,p,best,&distance);
  }
  if(distance<1e30f)return 1;
 }
 return 0;
}
/* Called only after the original Call Horse search returns null. */
void *horse_fallback(void *ability) {
 if(NETWORK || (MODE!=0 && MODE!=2))return 0; /* Single-player campaign/skirmish only. */
 if(!ability || *(u32*)((char*)ability+0x58)!=0x2b)return 0;
 void *unit=*(void**)((char*)ability+0x17c);
 if(!unit)return 0;
 u32 owner=*(u32*)((char*)ability+0x188),type=*(u32*)((char*)unit+0x23c);
 if(type!=88 && type!=89)return 0;
 float x=*(float*)((char*)unit+0x28),y=*(float*)((char*)unit+0x2c);
 if(owner>=9 || !(x>=0 && x<100000 && y>=0 && y<100000))return 0;
 u32 id=0xffff;float spawn[2];
 if(!edge(x,y,spawn))return 0;
 API(0x4d0ca6,Create)(81,9,&id,spawn[0],spawn[1]);
 if(id==0xffff)return 0;
 return API(0x4b4d84,Resolve)(id,0);
}
