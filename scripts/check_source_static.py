"""Parse source and validate packaged data without compiling or running the game.

Requires tree-sitter, tree-sitter-c-sharp, tree-sitter-java and PyYAML.
Run from the repository root. No downloads, asset conversion or build commands.
"""
import base64
import ast
import json
import gzip
import math
import xml.etree.ElementTree as ET
from pathlib import Path

import tree_sitter_c_sharp
import tree_sitter_java
import yaml
from tree_sitter import Language, Parser


def check_source():
    count = 0
    for suffix, grammar in (("cs", tree_sitter_c_sharp), ("java", tree_sitter_java)):
        parser = Parser(Language(grammar.language()))
        for path in Path("unity").rglob("*." + suffix):
            tree = parser.parse(path.read_bytes())
            assert not tree.root_node.has_error, f"Syntax error: {path}"
            count += 1
    print(f"PASS syntax parsing: {count} C#/Java files (not compilation)")
    ast.parse(Path("scripts/migrate_legacy_career.py").read_text(encoding="utf-8"))
    linker = ET.parse("unity/Assets/Gridforge/link.xml").getroot()
    assert linker.find("assembly").get("fullname") == "Assembly-CSharp"
    assert linker.find("assembly/type").get("preserve") == "all"
    print("PASS migration Python syntax and checkpoint linker XML (not execution)")


def check_data():
    count = 0
    for directory in (Path("assets/data"), Path("unity/Assets/Resources")):
        for path in directory.rglob("*.json"):
            json.loads(path.read_text(encoding="utf-8-sig"), parse_constant=lambda v: (_ for _ in ()).throw(ValueError(v)))
            count += 1
    mobile = json.loads(Path("assets/data/soundpack-mobile.json").read_text())
    original = {s["path"]: s for s in json.loads(Path("assets/data/soundpack-2026.json").read_text())["samples"]}
    samples = mobile["samples"]
    assert mobile["version"] == 2 and mobile["sampleRate"] == 24000 and len(samples) == 89
    assert len({s["path"] for s in samples}) == len(samples)
    assert len({(s["profile"], s["view"], s["category"]) for s in samples}) == len(samples)
    for s in samples:
        parts = s["path"].split("/")
        assert len(parts) == 2 and all(parts) and not any(x in s["path"] for x in ("..", "\\", ":"))
        assert 44 <= s["bytes"] <= 76844 and s["channels"] == 1 and 0 < s["seconds"] <= 1.6
        assert s["sourceSha256"] == original[s["sourcePath"]]["sha256"]
    tracks = 0
    for path in Path("assets/tracks").glob("*.venue.track"):
        raw = path.read_bytes()
        if raw.startswith(b"\x1f\x8b"):
            raw = gzip.decompress(raw)
        v = json.loads(raw)
        n = len(v["path"]) // 3
        assert n >= 5 and len(v["path"]) % 3 == 0 and len(v["banks"]) == n
        assert all(math.isfinite(x) for x in v["path"] + v["banks"] + v["pit"])
        assert v["length"] > 0 and v["width"] > 0
        if v.get("surfaceHeights"):
            assert v["surfaceLaneCount"] >= 2 and v["surfaceLaneStep"] > 0
            assert len(base64.b64decode(v["surfaceHeights"], validate=True)) == n * v["surfaceLaneCount"] * 2
        tracks += 1
    print(f"PASS {count} JSON files; 89 sample metadata/provenance entries; {tracks} venue geometries")
    print("Audio ZIP bytes, listening, simulation and rendering are not exercised.")


def check_workflows():
    count = 0
    for path in Path(".github/workflows").glob("*.y*ml"):
        data = yaml.load(path.read_text(encoding="utf-8-sig"), Loader=yaml.BaseLoader)
        events = data["on"]
        assert isinstance(events, dict) and set(events) <= {"push", "workflow_dispatch"}, f"Review non-skippable trigger: {path}"
        count += 1
    print(f"PASS {count} workflows: push/manual only; all pushed commits MUST include [skip ci]")


if __name__ == "__main__":
    check_source()
    check_data()
    check_workflows()
