#!/usr/bin/env python3
"""Validate all data-driven quest JSON files under Assets/Resources/Quests/."""
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
QUESTS_DIR = os.path.join(ROOT, "Assets", "Resources", "Quests")

VALID_CATEGORIES = {"main", "side", "discovery", "daily"}
VALID_OBJ_TYPES = {
    "collectitem", "talknpc", "buyitem", "exchangegold", "equipweapon",
    "visitzone", "killenemy", "recruitcompanion", "winduel", "harvestcrop",
    "addfriend", "reachaffection", "storyflag",
}
VALID_ITEM_CATS = {"consumable", "weapon", "armor", "shield", "helmet", "accessory", "keyitem"}


def main():
    if not os.path.isdir(QUESTS_DIR):
        print(f"ERROR: Missing directory {QUESTS_DIR}")
        return 1

    files = sorted(f for f in os.listdir(QUESTS_DIR) if f.endswith(".json"))
    if not files:
        print("ERROR: No quest .json files found!")
        return 1

    quests = {}
    errors = []

    for fn in files:
        path = os.path.join(QUESTS_DIR, fn)
        try:
            data = json.load(open(path, encoding="utf-8"))
        except Exception as exc:
            errors.append(f"[{fn}] Invalid JSON: {exc}")
            continue

        entries = data["quests"] if isinstance(data, dict) and isinstance(data.get("quests"), list) else [data]
        for q in entries:
            qid = q.get("id", "").strip()
            if not qid:
                errors.append(f"[{fn}] Quest missing 'id'")
                continue
            if qid in quests:
                errors.append(f"[{fn}] Duplicate quest id '{qid}'")
                continue
            quests[qid] = (fn, q)

            cat = str(q.get("category", "Side")).lower()
            if cat not in VALID_CATEGORIES:
                errors.append(f"[{fn}:{qid}] Invalid category '{q.get('category')}'")
            if not q.get("title"):
                errors.append(f"[{fn}:{qid}] Missing title")

            objs = q.get("objectives", [])
            if not isinstance(objs, list) or len(objs) == 0:
                errors.append(f"[{fn}:{qid}] Must have at least 1 objective")
                continue

            seen_obj = set()
            for o in objs:
                oid = str(o.get("id", "")).strip()
                if not oid:
                    errors.append(f"[{fn}:{qid}] Objective missing 'id'")
                elif oid in seen_obj:
                    errors.append(f"[{fn}:{qid}] Duplicate objective id '{oid}'")
                seen_obj.add(oid)

                otype = str(o.get("type", "")).lower()
                if otype not in VALID_OBJ_TYPES:
                    errors.append(f"[{fn}:{qid}.{oid}] Invalid objective type '{o.get('type')}'")
                if o.get("targetCount", 1) < 1:
                    errors.append(f"[{fn}:{qid}.{oid}] targetCount must be >= 1")
                if not o.get("label"):
                    errors.append(f"[{fn}:{qid}.{oid}] Missing label")

            rewards = q.get("rewards") or {}
            for it in rewards.get("items") or []:
                icat = str(it.get("category", "KeyItem")).lower()
                if icat not in VALID_ITEM_CATS:
                    errors.append(f"[{fn}:{qid}] Invalid reward item category '{it.get('category')}'")
                if not it.get("id") or not it.get("displayName"):
                    errors.append(f"[{fn}:{qid}] Reward item missing id/displayName")

    # Cross-check prereqQuestIds
    for qid, (fn, q) in quests.items():
        for pre in q.get("prereqQuestIds") or []:
            if pre not in quests:
                errors.append(f"[{fn}:{qid}] Unknown prereqQuestId '{pre}'")

    # Check ActiveZone names for VisitZone objectives
    zm_path = os.path.join(ROOT, "Assets", "Scripts", "ZoneTransitionManager25D.cs")
    zm_txt = open(zm_path, encoding="utf-8").read()
    for qid, (fn, q) in quests.items():
        for o in q.get("objectives", []):
            if str(o.get("type", "")).lower() == "visitzone":
                tgt = str(o.get("targetId", ""))
                for tok in tgt.split("|"):
                    tok = tok.strip()
                    if tok and tok != "*" and tok not in zm_txt:
                        errors.append(f"[{fn}:{qid}.{o.get('id')}] ActiveZone '{tok}' not found in ZoneTransitionManager25D.cs")

    print(f"Validated {len(files)} file(s), {len(quests)} quest(s): {list(quests.keys())}")
    if errors:
        for e in errors:
            print("  ERROR:", e)
        return 1
    print("OK — all quest JSON files are valid!")
    return 0


if __name__ == "__main__":
    sys.exit(main())
