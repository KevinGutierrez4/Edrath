"""Derive provisional clue playback files from the approved local SAPI run.

No synthesis, downloads or dependencies. Raw recordings remain byte-identical.
"""
import array
import hashlib
import json
import math
from pathlib import Path
import sys
import wave

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "ArtDirection/audio/Phase9Arboleda_v001"
TARGET = ROOT / "ArtDirection/audio/Phase9ArboledaPlayback_v001"


def main():
    if TARGET.exists():
        raise RuntimeError("Playback candidate exists; inspect instead of overwriting")
    generation = json.loads((SOURCE / "generation.json").read_text(encoding="utf-8-sig"))
    TARGET.mkdir()
    rows = []
    for item in generation["files"]:
        path = ROOT / item["file"]
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if digest != item["sha256"]:
            raise RuntimeError("Raw source changed: " + item["id"])
        with wave.open(str(path), "rb") as reader:
            if (reader.getnchannels(), reader.getsampwidth(), reader.getframerate()) != (1, 2, 22050):
                raise RuntimeError("Unexpected source PCM format")
            data = array.array("h", reader.readframes(reader.getnframes()))
        if sys.byteorder != "little":
            data.byteswap()
        if not item["trueHint"]:
            first, second = round(22050 * .145), round(22050 * .290)
            # Deterministic finite echoes, not a new global mixer or runtime DSP graph.
            mixed = [0.0] * (len(data) + second)
            for i, value in enumerate(data):
                mixed[i] += value / 1.36
                mixed[i + first] += value * .24 / 1.36
                mixed[i + second] += value * .12 / 1.36
            data = array.array("h", (round(value) for value in mixed))
        peak = max(abs(value) for value in data)
        rms = math.sqrt(sum(value * value for value in data) / len(data))
        if not 0 < peak < 32767 or rms == 0:
            raise RuntimeError("Silent/clipped candidate: " + item["id"])
        outfile = TARGET / (item["id"] + ".wav")
        encoded = array.array("h", data)
        if sys.byteorder != "little":
            encoded.byteswap()
        with wave.open(str(outfile), "wb") as writer:
            writer.setparams((1, 2, 22050, 0, "NONE", "not compressed"))
            writer.writeframes(encoded.tobytes())
        rows.append({**item, "rawFile": item["file"], "rawSha256": digest,
                     "file": outfile.relative_to(ROOT).as_posix(),
                     "sha256": hashlib.sha256(outfile.read_bytes()).hexdigest(),
                     "bytes": outfile.stat().st_size, "seconds": len(data) / 22050,
                     "peak": peak, "rms": rms, "clippedSamples": sum(abs(v) >= 32767 for v in data),
                     "echo": None if item["trueHint"] else {"delaySeconds": [.145, .290], "gain": [.24, .12], "normalization": 1.36}})
    report = {"authority": "F9 D1-C", "source": "ArtDirection/audio/Phase9Arboleda_v001/generation.json",
              "format": "mono PCM16 22050 Hz", "files": rows, "automatedPcmChecksPassed": True,
              "humanListeningApproval": False, "runtimePlaybackTested": False}
    (TARGET / "preparation.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"files": len(rows), "seconds": [round(r["seconds"], 2) for r in rows], "clippedSamples": 0}))


if __name__ == "__main__":
    main()
