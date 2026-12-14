"""Run the fresh cumulative Windows player sequentially, hidden and with isolated saves."""
from pathlib import Path
import datetime
import json
import os
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / "Docs/Phase9/Evidence/CitySlice_20261122_01"
EXE = ROOT / "Builds/Windows/edrath-f9-cumulative-20261122-03/Edrath.exe"


def main():
    receipt = json.loads((E / "edrath-f9-cumulative-20261122-03.json").read_text(encoding="utf-8-sig"))
    assert receipt["result"] == "Succeeded" and receipt["errors"] == 0 and EXE.is_file()
    index = E / "NativeLaunches.json"
    assert not index.exists(), "Preserve prior native run index"
    runs = [
        ("Native-Slice-01", "-edrath-city-slice-verify", None),
        ("Native-Regional-01", "-edrath-regional-implementation-verify", None),
        ("Native-Regional-Resume-01", "-edrath-regional-implementation-resume", E / "Native-Regional-01/isolated-campaign"),
        ("Native-Canonical-01", "-edrath-canonical-verify", None),
        ("Native-Canonical-Resume-01", "-edrath-canonical-resume", E / "Native-Canonical-01/isolated-campaign"),
    ]
    launches = []
    for name, flag, save in runs:
        folder = E / name
        assert not folder.exists(), "Fresh evidence folder required: " + name
        folder.mkdir()
        args = [str(EXE), "-batchmode", "-force-d3d11", "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720", "-logFile", str(folder / "Player.log"), flag, str(folder)]
        if save is not None:
            assert save.is_dir(), "Actual completed isolated checkpoint required"
            args += ["-edrath-campaign-root", str(save)]
        startup = subprocess.STARTUPINFO()
        startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        startup.wShowWindow = subprocess.SW_HIDE
        launched = datetime.datetime.now(datetime.timezone.utc).isoformat()
        process = subprocess.Popen(args, cwd=ROOT, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, startupinfo=startup, creationflags=subprocess.CREATE_NO_WINDOW)
        row = {"name": name, "pid": process.pid, "startedUtc": launched, "command": args, "hidden": True, "batchGraphics": True, "exitCode": None}
        launches.append(row)
        index.write_text(json.dumps(launches, indent=2), encoding="utf-8")
        print(name, "pid", process.pid, flush=True)
        # No foreground activation and no platform/user-input polling. The player writes its own result.
        started = time.monotonic()
        while process.poll() is None:
            if time.monotonic() - started > 1200:
                row["timeout"] = True
                index.write_text(json.dumps(launches, indent=2), encoding="utf-8")
                raise TimeoutError("Player still running; inspect PID and evidence before any interruption")
            time.sleep(.5)
        row["exitCode"] = process.returncode
        row["finishedUtc"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
        index.write_text(json.dumps(launches, indent=2), encoding="utf-8")
        result_path = folder / "result.json"
        assert result_path.is_file(), "Player exited without a result: " + name
        result = json.loads(result_path.read_text(encoding="utf-8-sig"))
        print(name, "exit", process.returncode, "passed", result.get("passed"), "failed", result.get("failed"), flush=True)
        assert process.returncode == 0, name
        assert result.get("completed") and result.get("failed") == 0 and result.get("runtimeErrors", 0) == 0, name


if __name__ == "__main__":
    main()
