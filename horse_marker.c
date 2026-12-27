/* Screen-space mounted-peasant indicator, using the native unit overlay batch. */
typedef unsigned int u32;
typedef unsigned short u16;
#define THIS __attribute__((thiscall))
#define U(p,o) (*(u32*)((char*)(p)+(o)))
#define F(p,o) (*(float*)((char*)(p)+(o)))
#define P(p,o) (*(void**)((char*)(p)+(o)))
typedef void (THIS *Action)(void*);
typedef void (THIS *Bounds)(void*,float*);
typedef void (*Project)(float*,int*,int*);
volatile u32 marker_debug[8];
static const float ring[12][2]={{1,0},{.8660254f,.5f},{.5f,.8660254f},{0,1},{-.5f,.8660254f},{-.8660254f,.5f},{-1,0},{-.8660254f,-.5f},{-.5f,-.8660254f},{0,-1},{.5f,-.8660254f},{.8660254f,-.5f}};
struct Vertex{float x,y,z,rhw;u32 color;float u,v;};
static void circle(void *r,float x,float y,float radius,u32 color){
 u16 *nv=(u16*)((char*)r+0x60e0),*ni=(u16*)((char*)r+0x60e2);
 if(*nv+13>799||*ni+36>1199)((Action)0x4539e0)(r);
 struct Vertex *v=(struct Vertex*)r+*nv;
 float tu=(F(r,0x6198)+F(r,0x61b0))*.5f;
 float tv=(F(r,0x619c)+F(r,0x61b4))*.5f;
 for(int j=0;j<13;j++){
  v[j].x=x+(j?ring[j-1][0]*radius:0);v[j].y=y+(j?ring[j-1][1]*radius:0);
  v[j].z=*(float*)0x6b295c;v[j].rhw=*(float*)0x6b2960;
  v[j].color=color;v[j].u=tu;v[j].v=tv;
 }
 u16 *ix=(u16*)((char*)r+0x5780)+*ni;
 for(int j=0;j<12;j++){ix[j*3]=*nv;ix[j*3+2]=*nv+1+j;ix[j*3+1]=*nv+1+(j+1)%12;}
 *nv+=13;*ni+=36;
}
void THIS marker_flush(void *renderer){
 marker_debug[0]++;
 void *n=*(void**)0x719fac;u32 local=*(u32*)0x73e8c0;
 for(u32 i=0;n&&i<4096;i++,n=P(n,0)){
  void *p=P(n,8);if(!p)continue;
  u32 t=U(p,0x23c);
  if((t!=5&&t!=24&&t!=40&&t!=51)||U(p,0x240)!=local||U(p,0x668)||!U(p,0x400))continue;
  void *h=P(p,0x610);
  if(!h||(U(h,0x23c)!=79&&U(h,0x23c)!=81)||P(h,0x60c)!=p)continue;
  marker_debug[1]++;marker_debug[2]=(u32)p;
  float box[6]={0,0,0,0,0,0};
  ((Action)0x654d78)(box);((Bounds)0x4a4f8f)(p,box);
  float a[3]={box[3]-box[0],box[4]+box[1],box[5]+box[2]};
  float b[3]={box[3]+box[0],box[4]-box[1],box[5]-box[2]};
  int x1,y1,x2,y2;((Project)0x637dfc)(a,&x1,&y1);((Project)0x637dfc)(b,&x2,&y2);
  ((void(*)(void))0x52c994)();
  float scale=F(renderer,0x60e8)/768.0f;if(scale<1)scale=1;if(scale>2)scale=2;
  float x=(float)(x1>x2?x1:x2)+5*scale,y=(float)(y1<y2?y1:y2)-4*scale;
  marker_debug[3]=(u32)x;marker_debug[4]=(u32)y;
  if(x<0||y<0||x>F(renderer,0x60e4)||y>F(renderer,0x60e8))continue;
  marker_debug[5]++;
  circle(renderer,x,y,4.5f*scale,0xff302800);circle(renderer,x,y,3.3f*scale,0xffffdf00);
 }
 ((Action)0x4539e0)(renderer);
}
