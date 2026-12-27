.intel_syntax noprefix
.text
.globl _reader,_reject_hook
_reader:
 pushad
 lea eax,[ebp-0x58]
 push eax
 push edi
 call _transfer
 add esp,8
 popad
 jmp dword ptr [_iterator]
_reject_hook:
 cmp dword ptr [_placing],0
 jne skip
 jmp dword ptr [_reject]
skip:
 ret
