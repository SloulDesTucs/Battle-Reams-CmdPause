typedef unsigned int U;typedef unsigned short W;typedef unsigned char B;
#define STD __attribute__((stdcall))
#define THIS __attribute__((thiscall))
__declspec(dllexport) volatile U gamebase=0,placing=0,attempts=0,created=0;
__declspec(dllexport) U iterator=0,reject=0;
#define A(x) (gamebase+(x)-0x400000)
#define V(x) (*(volatile U*)A(x))
static void copy(void*d,const void*s,U n){B*a=d;const B*b=s;while(n--)*a++=*b++;}
__declspec(dllexport) void* writer(void*dst,B*packet,U n){
 if(n==42 && V(0x8116dc)==0 && V(0x7e37dc) && (V(0x7e28a0)==0||V(0x7e28a0)==2) && !(*(W*)(packet+40)&0x4000)){
  U head=V(0x7e4518);U worker=head?*(U*)(head+8):0;
  if(worker && *(U*)(worker+0x240)==V(0x7e44e0) && ((U(THIS*)(void*))A(0x4b4c4d))((void*)worker)){
   U order[19]={0};U flags=*(W*)(packet+40);order[0]=0x12;order[2]=flags&3;order[3]=flags&0x30;order[5]=*(W*)(packet+2);order[8]=order[9]=0xffff;copy(order+10,packet+4,36);
   attempts++;placing=1;((U(STD*)(U,float,U*))A(0x6340c8))(worker,0,order);placing=0;
   if(order[6] && order[8]!=0xffff){*(W*)(packet+40)|=0x4000;copy(packet+36,order+8,4);created++;}
  }
 }
 copy(dst,packet,n);return dst;
}
void transfer(B*packet,U*order){if(*(W*)(packet+40)&0x4000){copy(order+8,packet+36,4);order[6]=1;}}
