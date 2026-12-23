"""Convert an exported Java v2 career to Unity JSON. Never modifies the input.

Usage: python scripts/migrate_legacy_career.py exported.json output-directory
Android preferences XML is supported with --key career-v2-standard-TEAM_ID.
Use --remove-legacy-opening-round explicitly for a 25-round legacy calendar.
Copy the resulting files only after backing up the destination app's saves.
"""
import argparse
import json
import math
from pathlib import Path
import re
import xml.etree.ElementTree as ET


def integer(value, lo, hi, name):
    if type(value) is not int or not lo <= value <= hi:
        raise ValueError(f"Invalid {name}")
    return value


def convert(source, roster, remove_opening=False):
    if (source.get("schemaVersion"), source.get("rulesVersion"), source.get("tuningVersion")) != (2, 1, 1):
        raise ValueError("Unsupported Java save version")
    teams = list(roster["teams"])
    custom = source.get("customTeam")
    if source.get("mode") == "CUSTOM":
        if not isinstance(custom, dict) or len(teams) != 11 or len(custom.get("drivers", [])) != 2:
            raise ValueError("Missing custom identity")
        teams.append(custom)
    elif source.get("mode") != "STANDARD" or custom is not None:
        raise ValueError("Unsupported career mode")
    team_ids = [t["id"] for t in teams]
    driver_ids = [d["id"] for t in teams for d in t["drivers"]]
    for ids in (team_ids, driver_ids):
        if len(set(ids)) != len(ids) or any(not isinstance(i, str) or not re.fullmatch(r"[a-zA-Z0-9_-]+", i) for i in ids):
            raise ValueError("Invalid or duplicate identity")
    if source.get("selectedTeamId") not in team_ids:
        raise ValueError("Selected team is not in roster")
    if custom is not None and source["selectedTeamId"] != custom["id"]:
        raise ValueError("Custom career must select the custom team")
    numbers, codes = set(), set()
    for team in teams:
        if any(not isinstance(team.get(k), str) or not team[k].strip() for k in ("name", "code", "color")):
            raise ValueError("Invalid team identity")
        if not re.fullmatch(r"[a-fA-F0-9]{6}", team["color"]) or team["code"].lower() in codes:
            raise ValueError("Invalid team color or duplicate code")
        codes.add(team["code"].lower())
        strength = team.get("strength")
        if type(strength) not in (int, float) or not math.isfinite(strength) or strength <= 0:
            raise ValueError("Invalid team strength")
        for driver in team["drivers"]:
            number = integer(driver["number"], 1, 99, "driver number")
            if number in numbers or not isinstance(driver.get("name"), str) or not driver["name"].strip():
                raise ValueError("Invalid driver identity")
            numbers.add(number)
    if set(source["driverStats"]) != set(driver_ids) or set(source["teamStats"]) != set(team_ids):
        raise ValueError("Save roster does not match installed roster")
    rounds = integer(source["rounds"], 24, 25, "round count")
    if rounds == 25 and not remove_opening:
        raise ValueError("25-round migration requires --remove-legacy-opening-round")
    out = {"schemaVersion": 2, "selectedTeamId": source["selectedTeamId"], "rounds": 24,
           "driverIds": driver_ids, "teamIds": team_ids, "custom": custom}
    bounds = {"year": (2026, 100000), "round": (0, rounds), "job": (-1, 3),
              "due": (0, 100000), "staff": (1, 5), "sponsor": (0, 3)}
    for key, (lo, hi) in bounds.items():
        out[key] = integer(source[key], lo, hi, key)
    for key in ("balance", "spent", "lastIncome"):
        value = source[key]
        if type(value) not in (int, float) or not math.isfinite(value) or key != "lastIncome" and value < 0:
            raise ValueError(f"Invalid {key}")
        out[key] = value
    for key, length, lo, hi in (("parts", 4, 0, 5), ("facilities", 3, 1, 5),
                                ("morale", 2, 0, 100), ("training", 2, 0, 5)):
        if not isinstance(source[key], list) or len(source[key]) != length:
            raise ValueError(f"Invalid {key} length")
        out[key] = [integer(v, lo, hi, key) for v in source[key]]
    out["driverPoints"] = [integer(source["driverStats"][i]["points"], 0, 2147483647, "points") for i in driver_ids]
    out["lastFinish"] = [integer(source["driverStats"][i]["lastFinish"], 0, len(driver_ids), "finish") for i in driver_ids]
    out["rivalLevel"] = [integer(source["teamStats"][i]["rivalLevel"], 0, 12, "rival level") for i in team_ids]
    if not isinstance(source.get("news"), str):
        raise ValueError("Missing career news")
    out["news"] = source["news"]
    if rounds == 25:
        out["round"] = max(0, source["round"] - 1)
        out["due"] = out["round"] + max(0, source["due"] - source["round"]) if out["job"] != -1 else max(0, source["due"] - 1)
    return out


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--key")
    parser.add_argument("--remove-legacy-opening-round", action="store_true")
    args = parser.parse_args()
    if args.input.stat().st_size > 4 * 1024 * 1024:
        raise ValueError("Export exceeds 4 MiB")
    text = args.input.read_text(encoding="utf-8-sig")
    if args.key:
        if "<!DOCTYPE" in text or "<!ENTITY" in text:
            raise ValueError("XML declarations are not allowed")
        entries = [e.text for e in ET.fromstring(text).findall("string") if e.get("name") == args.key]
        if len(entries) != 1:
            raise ValueError("Preferences key absent or duplicated")
        text = entries[0]
    roster = json.loads((Path(__file__).resolve().parents[1] / "assets/data/season-2026.json").read_text())
    result = convert(json.loads(text), roster, args.remove_legacy_opening_round)
    files = {f"career-{result['selectedTeamId']}.json": result}
    if result["custom"] is not None:
        files["custom-team.json"] = result["custom"]
    if any((args.output / name).exists() for name in files):
        raise FileExistsError("Destination already contains a save; nothing overwritten")
    args.output.mkdir(parents=True, exist_ok=True)
    for name, data in files.items():
        with (args.output / name).open("x", encoding="utf-8") as stream:
            json.dump(data, stream, indent=2, allow_nan=False)
    print("Converted exported career. Original unchanged; device import remains manual.")


if __name__ == "__main__":
    main()
