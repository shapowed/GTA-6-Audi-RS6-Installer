// carloader_vise: lets carloader.dll 0.3.0 and VISE work in the same game (GTA VI 1.0.2.1).
// Both hook the start of the game's routine that registers a streaming file. carloader comes first, VISE then finds changed
// code there and turns its mods\stream feature off. This add-on gives the start back as it was and calls carloader's routine
// from byte 16 of the same function, just behind the 16 bytes VISE looks at. Nothing on disk is changed; if any byte is not what is
// expected, it leaves everything alone and says so in logs\carloader_vise.log.
#include <windows.h>
#include <stdio.h>
#include <stdint.h>
#include <string.h>
typedef uint8_t u8;typedef uint32_t u32;typedef uint64_t u64;
#define STAMP 0x6af783d4u
#define ENTRY 0x258E220
static const u8 HEAD[16]={0x41,0x57,0x41,0x56,0x41,0x55,0x41,0x54,0x56,0x57,0x55,0x53,0x48,0x83,0xec,0x48};
static const u8 NEXT[10]={0x49,0x89,0xce,0x48,0x8b,0x0d,0xf6,0x68,0x34,0x07};   // mov r14,rcx; mov rcx,[rip+..]
static const u8 STUB[16]={0x9C,0x41,0x53,0x41,0x52,0x41,0x51,0x41,0x50,0x52,0x51,0x50,0x48,0x8D,0xA4,0x24}; // how carloader's own stub begins
typedef struct{u64 rax,rcx,rdx,r8,r9,r10,r11,flags,ret;}Regs;
static void(*theirs)(Regs*);static HMODULE me;static LONG done;
static void say(const char*f,...){
 char p[MAX_PATH],l[400];va_list a;va_start(a,f);vsnprintf(l,sizeof l,f,a);va_end(a);
 if(!GetModuleFileNameA(me,p,MAX_PATH))return;for(int i=0;i<2;i++){char*s=strrchr(p,'\\');if(!s)return;*s=0;}
 strcat_s(p,MAX_PATH,"\\logs\\carloader_vise.log");FILE*o;static int again;if(fopen_s(&o,p,again?"a":"w"))return;again=1;fprintf(o,"%s\n",l);fclose(o);}
static u64 between(u64 handle){Regs r;memset(&r,0,sizeof r);r.rdx=handle;theirs(&r);return r.rdx;}
static int readable(const void*p,size_t n){MEMORY_BASIC_INFORMATION m;return VirtualQuery(p,&m,sizeof m)&&m.State==MEM_COMMIT&&!(m.Protect&(PAGE_NOACCESS|PAGE_GUARD))&&(u8*)p+n<=(u8*)m.BaseAddress+m.RegionSize;}
static u8*nearby(u8*to){SYSTEM_INFO s;GetSystemInfo(&s);u64 g=s.dwAllocationGranularity,b=(u64)to&~(g-1);
 for(u64 d=g;d<0x70000000;d+=g){void*p;if(b>d&&(p=VirtualAlloc((void*)(b-d),4096,MEM_RESERVE|MEM_COMMIT,PAGE_READWRITE)))return p;if((p=VirtualAlloc((void*)(b+d),4096,MEM_RESERVE|MEM_COMMIT,PAGE_READWRITE)))return p;}
 return 0;}
static void found(u8*base,size_t size){
 if(!base||size<ENTRY+64||!readable(base,0x1000))return;
 u32 pe=*(u32*)(base+0x3c);if(pe>0xF00||*(u32*)(base+pe)!=0x4550||*(u32*)(base+pe+8)!=STAMP)return;
 u8*e=base+ENTRY;if(!readable(e,32)||InterlockedExchange(&done,1))return;
 if(!memcmp(e,HEAD,16)){say("carloader's hook is not there (is carloader.dll loaded before this?): nothing done");return;}
 if(e[0]!=0xE9||e[5]!=0xCC||memcmp(e+6,HEAD+6,10)||memcmp(e+16,NEXT,10)){say("the code is not what is expected: nothing done");return;}
 u8*s=e+5+*(int*)(e+1);if(!readable(s,256)||memcmp(s,STUB,16)){say("carloader's stub is not the known one: nothing done");return;}
 u64 at=0;for(int i=16;i<160;i++)if(s[i]==0xFF&&s[i+1]==0x15){at=*(u64*)(s+i+6+*(int*)(s+i+2));break;}
 u64 back=0;for(int i=16;i<200;i++)if(s[i]==0xFF&&s[i+1]==0x25){back=*(u64*)(s+i+6+*(int*)(s+i+2));break;}
 HMODULE c=0;char n[MAX_PATH]="";if(at)GetModuleHandleExA(6,(char*)at,&c);if(c)GetModuleFileNameA(c,n,MAX_PATH);char*f=strrchr(n,'\\');
 if(!f||_stricmp(f+1,"carloader.dll")||back!=(u64)(e+6)){say("the hook there is not carloader's: nothing done");return;}
 theirs=(void(*)(Regs*))at;u8*t=nearby(e);if(!t){say("no room near the game: nothing done");return;}
 u8 b[128];int k=0;
#define P(...) do{const u8 x[]={__VA_ARGS__};memcpy(b+k,x,sizeof x);k+=sizeof x;}while(0)
#define Q(v) do{u64 y=(u64)(v);memcpy(b+k,&y,8);k+=8;}while(0)
 // here rsp is a multiple of 16; the caller's four argument registers are kept, rdx comes back from carloader
 P(0x51,0x52,0x41,0x50,0x41,0x51,0x48,0x83,0xEC,0x20);      // push rcx,rdx,r8,r9; sub rsp,0x20
 P(0x48,0x89,0xD1,0x48,0xB8);Q(between);P(0xFF,0xD0);         // mov rcx,rdx; mov rax,between; call rax
 P(0x48,0x83,0xC4,0x20,0x41,0x59,0x41,0x58,0x5A,0x59);      // add rsp,0x20; pop r9,r8,rdx,rcx
 P(0x48,0x89,0xC2);                                         // mov rdx,rax
 P(0x49,0x89,0xCE,0x48,0xB9);Q(e+26+*(int*)(NEXT+6));P(0x48,0x8B,0x09); // the two replaced instructions: mov r14,rcx; mov rcx,[that global]
 P(0x48,0xB8);Q(e+26);P(0xFF,0xE0);                         // go on (rax is free here: the game's next call sets it)
 memcpy(t,b,k);DWORD o;long long j=t-(e+21);if(j>0x7fffffffLL||j<-0x7fffffffLL||!VirtualProtect(t,4096,PAGE_EXECUTE_READ,&o)){say("the bridge could not be made: nothing done");return;}
 if(!VirtualProtect(e,32,PAGE_EXECUTE_READWRITE,&o)){say("the game's code could not be changed: nothing done");return;}
 u8 w[26];memcpy(w,HEAD,16);w[16]=0xE9;*(int*)(w+17)=(int)j;memset(w+21,0xCC,5);memcpy(e,w,26);
 DWORD z;VirtualProtect(e,32,o,&z);FlushInstructionCache(GetCurrentProcess(),e,32);FlushInstructionCache(GetCurrentProcess(),t,128);
 say("ready: carloader is called from byte 16, the start of the function is the game's own again (free for VISE)");
}
typedef struct{ULONG flags;void*full,*name;void*base;ULONG size;}Loaded;
static void CALLBACK told(ULONG why,const Loaded*d,void*x){(void)x;if(why==1&&d)found(d->base,d->size);}
BOOL WINAPI DllMain(HINSTANCE h,DWORD why,void*r){(void)r;
 if(why==DLL_PROCESS_ATTACH){me=h;DisableThreadLibraryCalls(h);void*c;
  long(NTAPI*reg)(ULONG,void*,void*,void**)=(void*)GetProcAddress(GetModuleHandleA("ntdll.dll"),"LdrRegisterDllNotification");
  say("loaded");if(reg)reg(0,(void*)told,0,&c);}
 return TRUE;}
