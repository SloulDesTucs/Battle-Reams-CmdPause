.intel_syntax noprefix
.text
.globl _horse_search
_horse_search:
 push ebp
 mov ebp,esp
 # Zen's search takes x/y in xmm2/xmm3 and pops three stack words.
 # Forward all original arguments; ESI is Call Horse's ability object.
 push dword ptr [ebp+16]
 push dword ptr [ebp+12]
 push dword ptr [ebp+8]
 call dword ptr [_original_search]
 test eax,eax
 jnz found
 push esi
 call _horse_fallback
 add esp,4
found:
 mov esp,ebp
 pop ebp
 ret 12
