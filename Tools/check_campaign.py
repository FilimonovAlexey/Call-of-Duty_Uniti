"""Run the release checks on a Windows player. No user checkpoint is read or written."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import argparse
import subprocess
import re

root = Path(__file__).resolve().parent.parent
logs = root / "Logs"
logs.mkdir(exist_ok=True)
parser = argparse.ArgumentParser()
parser.add_argument("--exe", type=Path, default=root / "Build" / "Breakwater.exe")
parser.add_argument("--suite", choices=["routes", "saves", "bench", "smoke"], default="routes")
parser.add_argument("--seeds", type=int, default=1, choices=[1, 2, 3])
parser.add_argument("--prefix", default="release")
parser.add_argument("--runs", type=int, default=1)
args = parser.parse_args()
if not args.exe.is_file() or not args.prefix.isalnum():
    raise ValueError("Check player path and log prefix")


def run(test):
    name, flags, checks = test
    file = logs / (args.prefix + name + ".log")
    bench = args.suite == "bench"
    launch = [str(args.exe.resolve()), "-inspectStation", "-screen-fullscreen", "0",
              "-screen-width", "1920" if bench else "848", "-screen-height", "1080" if bench else "480",
              "-logFile", str(file), "-noShots", "-benchmark" if bench else "-simulate", *flags.split()]
    if not bench:
        launch += ["-batchmode", "-nographics"]
    info = subprocess.STARTUPINFO()
    info.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    info.wShowWindow = 0
    try:
        result = subprocess.run(launch, cwd=args.exe.resolve().parent, startupinfo=info, timeout=420 if bench else 145, check=False)
        data = file.read_text(encoding="utf-8", errors="replace")
        errors = re.findall(r"^.*(?:Exception:|FAILED|Shader error|NullReferenceException).*", data, re.M)
        missing = [s for s in checks if s not in data]
        if bench:
            for chapter in range(3):
                for preset in range(3):
                    for kind, expected in (("BENCH", 3), ("DRAWN", 1)):
                        pattern = rf"^{kind} {chapter} [^\n]*?\bpreset={preset}\b"
                        actual = len(re.findall(pattern, data, re.M))
                        if actual != expected:
                            missing.append(f"{kind} {chapter} preset={preset} {actual}/{expected}")
        ok = result.returncode == 0 and not errors and not missing
        print(name, "PASS" if ok else "FAIL", " ".join(missing + errors[:2]), flush=True)
        if bench:
            print("\n".join(x for x in data.splitlines() if x.startswith("BENCH ")), flush=True)
        return ok
    except subprocess.TimeoutExpired:
        print(name, "TIMEOUT", flush=True)
        return False


if __name__ == "__main__":
    jobs = []
    if args.suite == "saves":
        jobs = [("Save", "-tour -lost -saveTest -writeTest -skip", ["SAVE closed after server"]),
                ("Load", "-tour -saveTest -cold -skip", ["SAVE loaded chapter=1 stage=1 lane=0 crew=False codes=True",
                 "END chapter=2 mode=Clear", "directed=True"])]
    elif args.suite == "smoke":
        jobs = [("Checks", "-checks", ["RIG failures=0"]), ("Gear", "-gear", ["GEAR mask=255 bolt=True vault=True", "BLAST destroyed=True restored=True"])]
    elif args.suite == "bench":
        for i in range(args.runs):
            jobs.append((f"Bench{i}", "-sample", ["BENCH 0 ", "BENCH 1 ", "BENCH 2 ", "PROFILE COMPLETE"]))
    else:
        for seed in range(1, args.seeds+1):
            for i in range(8):
                crew = i & 2 != 0
                flags = ["-skip", "-fast", "-reverse" if i & 1 else "", "-rescue" if crew else "-skipPumps",
                         "-veteran" if i & 4 else "", "-close" if i & 1 else "-antenna", f"-seed{seed}"]
                if seed == 1:
                    flags.extend(["-campaign", "-east" if i & 1 else "", "-cut" if (i & 1) != (i >> 2) else ""])
                checks = ["RESULT Clear", "checkpoint=True", f"pumps={crew}", "phase=True",
                          "shutter=True" if i & 1 else "cutSignal=True"]
                if seed == 1:
                    checks.extend(["END chapter=1 mode=Clear", "END chapter=2 mode=Clear",
                                   f"crew={crew} codes={'-cut' not in flags} directed={'-cut' not in flags} lane={i & 1}"])
                jobs.append((f"Seed{seed}R{i}", " ".join(flags), checks))
    with ThreadPoolExecutor(max_workers=2 if args.suite == "routes" else 1) as pool:
        passed = sum(pool.map(run, jobs))
    print(f"{passed}/{len(jobs)} passed")
    raise SystemExit(int(passed != len(jobs)))
