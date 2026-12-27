import argparse
import os
from pathlib import Path
import subprocess
import struct

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "build"
TARGET = "i686-w64-windows-gnu"

def run(*args):
    subprocess.run(args, cwd=ROOT, check=True)

def guard_legacy_foundations(path):
    """Keep the original hook entry points and add the offline-only guard."""
    image = bytearray(path.read_bytes())
    pe = struct.unpack_from("<I", image, 60)[0]
    section = pe + 24 + struct.unpack_from("<H", image, pe + 20)[0]
    length, rva, raw_size, raw = struct.unpack_from("<4I", image, section + 8)
    guard_rva = 0x11e2
    displacement = lambda target, end: struct.pack("<i", target - end)
    guard = (
        bytes.fromhex("833d34877100000f85")
        + displacement(0x1058, guard_rva + 13)
        + bytes.fromhex("833dacf4730000e9")
        + displacement(0x1007, guard_rva + 25)
    )
    offset = guard_rva - rva
    if (rva != 0x1000 or length > offset or offset + len(guard) > raw_size
            or image[raw:raw + 7] != bytes.fromhex("833dacf4730000")
            or any(b not in (0, 0xcc) for b in image[raw + offset:raw + offset + len(guard)])):
        raise RuntimeError("Unexpected Legacy foundation code layout")
    image[raw:raw + 7] = b"\xe9" + displacement(guard_rva, 0x1005) + b"\x90\x90"
    image[raw + offset:raw + offset + len(guard)] = guard
    struct.pack_into("<I", image, section + 8, offset + len(guard))
    path.write_bytes(image)

def main():
    parser = argparse.ArgumentParser(description="Build the Windows x86 CmdPause launcher")
    parser.add_argument("--toolchain", type=Path, required=True, help="llvm-mingw bin directory")
    parser.add_argument("--csc", type=Path, default=Path(os.environ.get("WINDIR", r"C:\Windows")) / "Microsoft.NET/Framework/v4.0.30319/csc.exe")
    args = parser.parse_args()
    clang = args.toolchain.resolve() / "clang.exe"
    lld = args.toolchain.resolve() / "ld.lld.exe"
    OUT.mkdir(exist_ok=True)

    def payload(name, sources, base, entry, exports=(), gnu=False):
        objects = []
        for index, source in enumerate(sources):
            obj = OUT / f"{name}-{index}.obj"
            optimization = "-O2" if source == "legacy/foundation_handoff.c" else "-Os"
            run(clang, f"--target={TARGET}", optimization, "-ffreestanding", "-fno-builtin",
                "-fno-stack-protector", "-fno-asynchronous-unwind-tables", "-c", source, "-o", obj)
            objects.append(obj)
        result = OUT / f"{name}.bin"
        if gnu:
            run(lld, "-m", "i386pe", "--image-base", base, "--entry", "_" + entry,
                "--subsystem", "console", "--disable-dynamicbase",
                *(["--export-all-symbols"] if exports else []), "-o", result, *objects)
        else:
            run(lld, "-flavor", "link", "/machine:x86", "/subsystem:console", f"/entry:{entry}",
                "/nodefaultlib", "/safeseh:no", f"/base:{base}", "/fixed", f"/out:{result}",
                *(f"/export:{symbol}" for symbol in exports), *objects)
        return result

    resources = [ROOT / "launcher/patch.json",
        payload("foundation", ["legacy/foundation_hooks.S", "legacy/foundation_handoff.c"], "0x30000000", "writer_hook"),
        payload("campaign", ["legacy/campaign.c"], "0x31000000", "campaign_load", ("carry_get", "carry_control", "carry_move", "carry_position", "keep_load")),
        payload("horse", ["legacy/horse.c"], "0x34000000", "horse_search"),
        payload("hut", ["legacy/hut.c"], "0x36000000", "hut_select", ("hut_toggle",)),
        payload("dismount", ["legacy/dismount.c"], "0x38000000", "dismount_update"),
        payload("tooltip", ["tooltip.c"], "0x3a000000", "portrait_tooltip"),
        payload("hut-defaults", ["hut_defaults.c"], "0x3c000000", "hut_completed"),
        payload("group-gear", ["group_gear.c"], "0x3d000000", "group_entry", ("group_apply",)),
        payload("horse-marker", ["horse_marker.c"], "0x3e000000", "marker_flush", ("marker_debug",)),
        payload("zen-foundations", ["foundations.c", "foundations.S"], "0x3d000000", "writer", ("all",), True),
        payload("zen-campaign", ["campaign/campaign.c"], "0x3e000000", "carry_position", ("all",), True),
        payload("zen-horse", ["horse/horse.c", "horse/horse.S"], "0x3f000000", "horse_search", ("all",), True)]
    guard_legacy_foundations(OUT / "foundation.bin")
    run(args.csc.resolve(), "/nologo", "/codepage:65001", "/nowarn:0649", "/target:winexe",
        "/platform:x86", "/unsafe", "/optimize+", f"/out:{OUT / 'BattleRealms-CmdPause.exe'}",
        *(f"/reference:{dll}.dll" for dll in ("System", "System.Core", "System.Drawing", "System.Windows.Forms", "System.Web.Extensions")),
        *(f"/resource:{path},{path.name}" for path in resources),
        *sorted((ROOT / "launcher").glob("*.cs")))

if __name__ == "__main__":
    main()
