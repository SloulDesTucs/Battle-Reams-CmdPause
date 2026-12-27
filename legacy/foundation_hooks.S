/* x86 preview hooks. The installer must restrict activation to a local skirmish. */
.intel_syntax noprefix
.text
.globl _writer_hook, _reader_hook, _reject_hook
_writer_hook:
 cmp dword ptr [0x73f4ac], 0
 je ordinary
 mov ecx, dword ptr [0x73e740]
 test ecx,ecx
 jz ordinary
 mov ecx,[ecx+8]
 test ecx, ecx
 jz ordinary
 mov eax, dword ptr [0x73e8c0] /* local player index */
 cmp eax, [ecx+0x240]
 jne ordinary
 push ecx
 mov eax, 0x40f250
 call eax
 pop ecx
 test eax,eax
 jz ordinary
 mov byte ptr [_placing],1
 push 0x50b7ad
 push ecx
 lea eax,[ebp-0x2c]
 push eax
 call _make_paid_packet
 add esp,12
 mov byte ptr [_placing],0
 test eax,eax
 jz rejected
ordinary:
 lea eax,[ebp-0x2c]
 push eax
 mov eax,[esi+0xc]
 add eax,[esi+4]
 push 0x457a05
 ret
rejected:
 add esp,4
 push 0x457a16
 ret
_reader_hook:
 pushad
 lea eax,[ebp-0x58]
 push eax
 push esi
 call _transfer_paid_foundation
 add esp,8
 popad
 mov esi,[ebp-8]
 fstp dword ptr [ebp-0x10]
 push 0x458b6c
 ret
_reject_hook:
 cmp byte ptr [_placing],0
 jne keep_order
 push 0x4a5acf
 ret
keep_order:
 ret
.data
_placing: .byte 0
