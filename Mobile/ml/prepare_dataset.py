"""Audit PhyXara diagram images and split independent capture sessions.

Run from the repository root: python Mobile/ml/prepare_dataset.py --photos PATH --output PATH
Requires Pillow. No augmented image is ever included in validation or test.
"""

import argparse
import hashlib
import json
import random
import re
from collections import Counter, defaultdict
from pathlib import Path

from PIL import Image, UnidentifiedImageError


ROOT = Path(__file__).resolve().parents[2]
CLASS9_TARGETS = {
    "referencematerial_1": "vernier",
    "referencematerial_2": "micrometer",
    "referencematerial_3": "inclined-plane",
    "referencematerial_4": "free-fall",
    "referencematerial_5": "limiting-friction",
    "referencematerial_6": "rolling-friction",
    "referencematerial_7": "principle-of-moments",
    "referencematerial_8": "simple-pendulum",
    "referencematerial_9": "helical-spring",
    "referencematerial_10": "archimedes-principle",
    "referencematerial_11": "syringe-density",
    "referencematerial_12": "calorimeter",
    "referencematerial_13": "heating-curve",
    "inclined-plane": "inclined-plane",
}
EXTENSIONS = {".jpg", ".jpeg", ".png", ".webp"}


def all_labels():
    scanner = (ROOT / "Mobile/src/services/scannerService.ts").read_text(encoding="utf-8")
    catalog = sorted(set(re.findall(r"diagramId: '([^']+)'", scanner)))
    class10 = json.loads((ROOT / "docs/class-10/book-mapping.json").read_text(encoding="utf-8"))["experiments"]
    labels = [{"id": item, "class": 9} for item in catalog]
    labels += [{"id": str(100 + item["number"]), "class": 10,
                "target": item["target"], "title": item["title"]} for item in class10]
    labels.append({"id": "__unknown__", "class": None})
    if len({item["id"] for item in labels}) != len(labels):
        raise ValueError("Duplicate diagram IDs in source catalogs")
    return labels, class10


def image_info(path):
    try:
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            if image.width < 96 or image.height < 96:
                return None
            return {"width": image.width, "height": image.height}
    except (OSError, ValueError, UnidentifiedImageError):
        return None


def sources(photos, labels, class10):
    known = {item["id"] for item in labels}
    class10_targets = {item["target"]: str(100 + item["number"]) for item in class10}
    root = ROOT / "AR mode class 9/Assets/Editor/Vuforia/ImageTargetTextures"
    for folder, targets in ((root / "ARmode", CLASS9_TARGETS),
                            (root / "AR_class_10", class10_targets)):
        for path in sorted(folder.glob("*_scaled.jpg")):
            target = path.stem.removesuffix("_scaled")
            if target in targets:
                yield path, targets[target], "reference:" + target, "reference", None

    # Crop the actual printed journal diagrams using the reviewed page bounds.
    # These are training references only; one page cannot be an independent test set.
    for item in class10:
        page = ROOT / "docs/class-10" / f"book-page-{item['pdf_diagram_page']:02d}.jpg"
        bounds = item.get("visible_diagram_bounds_render_px")
        if page.exists() and bounds:
            yield page, str(100 + item["number"]), (
                f"reference:book-{item['number']}"), "textbook", bounds

    # photos/<existing-diagram-id>/<capture-session>/<image>.*
    # A session is one independent camera shoot, textbook or photographer.
    if photos.exists():
        for path in sorted(photos.rglob("*")):
            if not path.is_file() or path.suffix.lower() not in EXTENSIONS:
                continue
            relative = path.relative_to(photos)
            if len(relative.parts) != 3 or relative.parts[0] not in known:
                raise ValueError(f"Expected photos/<id>/<session>/<image>: {path}")
            yield path, relative.parts[0], relative.parts[1], "photo", None


def split_rows(rows, seed):
    # A capture session keeps the same split even when it contains several labels.
    # This prevents shared pages/backgrounds leaking across classes.
    session_splits = {}
    for row in rows:
        session = row["session"]
        if session.startswith("reference:"):
            row["split"] = "train"
            continue
        if session not in session_splits:
            value = random.Random(f"{seed}:{session}").random()
            session_splits[session] = "test" if value < 0.15 else "validation" if value < 0.30 else "train"
        row["split"] = session_splits[session]
    return rows


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--photos", type=Path, default=ROOT / "Mobile/ml/photos")
    parser.add_argument("--output", type=Path, default=ROOT / "Mobile/ml/dataset")
    parser.add_argument("--seed", type=int, default=20261205)
    args = parser.parse_args()
    labels, class10 = all_labels()
    args.output.mkdir(parents=True, exist_ok=True)
    rows, invalid, duplicate, conflicts = [], [], [], []
    seen = {}
    for path, label, session, source, crop_bounds in sources(args.photos, labels, class10):
        if crop_bounds:
            with Image.open(path) as page:
                left, top, right, bottom = map(int, crop_bounds)
                if not (0 <= left < right <= page.width and 0 <= top < bottom <= page.height):
                    invalid.append(f"Invalid textbook crop bounds: {path}")
                    continue
                crop_dir = args.output / "textbook-crops"
                crop_dir.mkdir(parents=True, exist_ok=True)
                crop_path = crop_dir / f"{label}.png"
                page.crop((left, top, right, bottom)).convert("RGB").save(crop_path)
                path = crop_path
        info = image_info(path)
        if info is None:
            invalid.append(str(path))
            continue
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if digest in seen:
            (conflicts if seen[digest] != label else duplicate).append(str(path))
            continue
        seen[digest] = label
        rows.append({"path": str(path.resolve()), "id": label, "session": session,
                     "source": source, "sha256": digest, **info})
    split_rows(rows, args.seed)
    counts = defaultdict(Counter)
    sessions = defaultdict(lambda: defaultdict(set))
    for row in rows:
        counts[row["id"]][row["split"]] += 1
        sessions[row["id"]][row["split"]].add(row["session"])
    report = {
        "labels": len(labels), "class9": sum(x["class"] == 9 for x in labels),
        "class10": sum(x["class"] == 10 for x in labels),
        "images": len(rows), "by_split": dict(Counter(row["split"] for row in rows)),
        "invalid": invalid, "exact_duplicates": duplicate, "cross_label_conflicts": conflicts,
        "by_label": {item["id"]: {"images": dict(counts[item["id"]]),
                                 "independent_sessions": {key: len(value) for key, value in sessions[item["id"]].items()}}
                     for item in labels},
    }
    # A reference thumbnail is one source, not an independent textbook photograph.
    report["trainable"] = not conflicts and all(
        len(sessions[item["id"]]["train"] - {s for s in sessions[item["id"]]["train"] if s.startswith("reference:")}) >= 3
        and len(sessions[item["id"]]["validation"]) >= 2
        and len(sessions[item["id"]]["test"]) >= 2
        for item in labels
    )
    (args.output / "manifest.json").write_text(json.dumps(rows, indent=2), encoding="utf-8")
    (args.output / "candidate-labels.json").write_text(json.dumps(labels, indent=2), encoding="utf-8")
    (args.output / "audit.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({key: report[key] for key in ("labels", "class9", "class10", "images", "by_split", "trainable")}, indent=2))
    if not report["trainable"]:
        print("Dataset is insufficient: collect independent sessions for every label before training.")


if __name__ == "__main__":
    main()
