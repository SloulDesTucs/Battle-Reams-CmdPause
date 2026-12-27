/* Prototype for the supported GOG x86 executable. Both hooks must be active
   together: the writer creates the foundation, the reader transfers its ID. */
typedef unsigned char byte;
typedef unsigned short u16;
typedef unsigned int u32;
typedef struct { u32 words[19]; } WorkerOrder;
#define PAID_FLAG 0x4000u
#define BUILD_COMMAND 6u
#define BUILD_ORDER 0x12u
#define NO_ID 0xffffu
static void copy_bytes(void *dst,const void *src,unsigned int count) {
 byte *d=dst;const byte *s=src;while(count--)*d++=*s++;
}
/* Caller supplies the local validated builder and guards skirmish, pause,
   cancel/rejection side effects, and multiplayer before calling here. */
int make_paid_packet(byte packet[42], void *worker,
 int (__attribute__((stdcall)) *place)(void *,float,WorkerOrder *)) {
 WorkerOrder order={{0}};u16 flags,type,command;
 copy_bytes(&command,packet,2);copy_bytes(&type,packet+2,2);
 copy_bytes(&flags,packet+40,2);
 if (!worker || !place || (command&0x7fff)!=BUILD_COMMAND || flags&PAID_FLAG) return 0;
 order.words[0]=BUILD_ORDER;order.words[2]=flags&3;order.words[3]=flags&0x30;
 order.words[5]=type;order.words[8]=NO_ID;order.words[9]=NO_ID;
 copy_bytes(&order.words[10],packet+4,36);
 place(worker,0,&order);
 if (!order.words[6] || order.words[8]==NO_ID) return 0;
 /* A paid worker order enters the construction branch directly. The
    rotation field is unused on this branch, so it carries the ID in transit. */
 flags|=PAID_FLAG;copy_bytes(packet+40,&flags,2);
 copy_bytes(packet+36,&order.words[8],4);return 1;
}
void transfer_paid_foundation(const byte packet[42], WorkerOrder *order) {
 u16 flags;copy_bytes(&flags,packet+40,2);
 if (flags&PAID_FLAG) {copy_bytes(&order->words[8],packet+36,4); order->words[6]=1;}
}
