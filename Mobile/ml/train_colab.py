"""Train and evaluate a PhyXara MobileNetV3Small on Google Colab.

Run prepare_dataset.py first. Requires tensorflow, opencv-python, Pillow, scikit-learn.
The script refuses an incomplete dataset and does not publish a model that fails its test gate.
"""

import argparse
import json
import random
from pathlib import Path

import cv2
import numpy as np
import tensorflow as tf
from sklearn.metrics import classification_report, confusion_matrix


SIZE = 224
SEED = 20261205


def image_pixels(path, augment=False):
    image = cv2.imread(str(path), cv2.IMREAD_COLOR)
    if image is None:
        raise ValueError(f"Unreadable image: {path}")
    image = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)
    height, width = image.shape[:2]
    scale = SIZE / max(height, width)
    resized = cv2.resize(image, (round(width * scale), round(height * scale)))
    background = random.randint(205, 255) if augment else 245
    canvas = np.full((SIZE, SIZE, 3), background, dtype=np.uint8)
    top, left = (SIZE - resized.shape[0]) // 2, (SIZE - resized.shape[1]) // 2
    canvas[top:top + resized.shape[0], left:left + resized.shape[1]] = resized
    if augment:
        angle = random.uniform(-18, 18)
        zoom = random.uniform(0.75, 1.15)
        matrix = cv2.getRotationMatrix2D((SIZE / 2, SIZE / 2), angle, zoom)
        canvas = cv2.warpAffine(canvas, matrix, (SIZE, SIZE), borderValue=(245, 245, 245))
        if random.random() < 0.65:
            source = np.float32([[0, 0], [SIZE, 0], [SIZE, SIZE], [0, SIZE]])
            destination = source + np.random.uniform(-14, 14, source.shape).astype(np.float32)
            canvas = cv2.warpPerspective(canvas, cv2.getPerspectiveTransform(source, destination),
                                         (SIZE, SIZE), borderValue=(245, 245, 245))
        if random.random() < 0.35:
            side = random.randint(8, 24)
            edge = random.choice([0, 1, 2, 3])
            if edge == 0:
                canvas[:side] = background
            elif edge == 1:
                canvas[-side:] = background
            elif edge == 2:
                canvas[:, :side] = background
            else:
                canvas[:, -side:] = background
        if random.random() < 0.4:
            canvas = cv2.GaussianBlur(canvas, (3, 3), random.uniform(0.3, 1.2))
        canvas = np.clip(canvas.astype(np.float32) * random.uniform(0.7, 1.3)
                         + random.uniform(-25, 25), 0, 255).astype(np.uint8)
        if random.random() < 0.5:
            shade = np.linspace(random.uniform(0.55, 1), 1, SIZE, dtype=np.float32)[:, None, None]
            canvas = np.clip(canvas * shade, 0, 255).astype(np.uint8)
        if random.random() < 0.4:
            quality = random.randint(35, 85)
            _, encoded = cv2.imencode(".jpg", cv2.cvtColor(canvas, cv2.COLOR_RGB2BGR),
                                      [cv2.IMWRITE_JPEG_QUALITY, quality])
            canvas = cv2.cvtColor(cv2.imdecode(encoded, cv2.IMREAD_COLOR), cv2.COLOR_BGR2RGB)
    # MobileNetV3Small(include_preprocessing=True) expects float RGB in 0..255.
    return canvas.astype(np.float32)


def dataset(rows, index, split, batch_size=24):
    subset = [row for row in rows if row["split"] == split]
    if not subset:
        raise ValueError(f"Empty {split} split")
    def generator():
        order = subset.copy()
        if split == "train":
            random.shuffle(order)
        for row in order:
            yield image_pixels(row["path"], split == "train"), index[row["id"]]
    return tf.data.Dataset.from_generator(generator, output_signature=(
        tf.TensorSpec((SIZE, SIZE, 3), tf.float32), tf.TensorSpec((), tf.int32)
    )).batch(batch_size).prefetch(tf.data.AUTOTUNE)


def predictions(model, rows, index, split):
    subset = [row for row in rows if row["split"] == split]
    scores = model.predict(dataset(rows, index, split), verbose=0)
    return np.array([index[row["id"]] for row in subset]), scores


def accepted(scores, unknown, threshold, margin):
    sorted_scores = np.sort(scores, axis=1)
    top = np.argmax(scores, axis=1)
    allow = (sorted_scores[:, -1] >= threshold) & (
        sorted_scores[:, -1] - sorted_scores[:, -2] >= margin) & (top != unknown)
    return np.where(allow, top, unknown)


def calibrate(y, scores, unknown):
    best = None
    for threshold in np.linspace(0.3, 0.99, 70):
        for margin in np.linspace(0, 0.6, 31):
            output = accepted(scores, unknown, threshold, margin)
            negative = y == unknown
            false_accept = float(np.mean(output[negative] != unknown)) if negative.any() else 1.0
            wrong_known = (y != unknown) & (output != unknown) & (output != y)
            wrong_rate = float(np.mean(wrong_known[y != unknown])) if (y != unknown).any() else 1.0
            recall = float(np.mean(output[y != unknown] == y[y != unknown])) if (y != unknown).any() else 0
            if false_accept <= 0.05 and wrong_rate <= 0.02:
                candidate = (recall, threshold, margin)
                if best is None or candidate > best:
                    best = candidate
    if best is None:
        raise ValueError("No validation threshold meets the unknown/wrong-diagram safety limits")
    return float(best[1]), float(best[2])


def tflite_scores(blob, rows, split):
    interpreter = tf.lite.Interpreter(model_content=blob, num_threads=2)
    interpreter.allocate_tensors()
    input_info = interpreter.get_input_details()[0]
    output_info = interpreter.get_output_details()[0]
    output = []
    for row in rows:
        if row["split"] != split:
            continue
        tensor = image_pixels(row["path"])[None, ...]
        interpreter.set_tensor(input_info["index"], tensor.astype(input_info["dtype"]))
        interpreter.invoke()
        output.append(interpreter.get_tensor(output_info["index"])[0])
    return np.asarray(output)


def evaluate(y, scores, labels, unknown, threshold, margin):
    output = accepted(scores, unknown, threshold, margin)
    report = classification_report(y, output, labels=list(range(len(labels))),
                                   target_names=[item["id"] for item in labels],
                                   output_dict=True, zero_division=0)
    matrix = confusion_matrix(y, output, labels=list(range(len(labels))))
    negatives = y == unknown
    return {
        "classification_report": report,
        "confusion_matrix": matrix.tolist(),
        "unknown_false_accept_rate": float(np.mean(output[negatives] != unknown)) if negatives.any() else None,
        "known_wrong_accept_rate": float(np.mean(((output != y) & (output != unknown))[~negatives])) if (~negatives).any() else None,
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dataset", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    tf.keras.utils.set_random_seed(SEED)
    random.seed(SEED)
    np.random.seed(SEED)
    audit = json.loads((args.dataset / "audit.json").read_text(encoding="utf-8"))
    if not audit["trainable"]:
        raise SystemExit("Dataset audit failed. Collect independent camera sessions first.")
    rows = json.loads((args.dataset / "manifest.json").read_text(encoding="utf-8"))
    labels = json.loads((args.dataset / "candidate-labels.json").read_text(encoding="utf-8"))
    index = {item["id"]: i for i, item in enumerate(labels)}
    unknown = index["__unknown__"]
    args.output.mkdir(parents=True, exist_ok=True)

    backbone = tf.keras.applications.MobileNetV3Small(
        input_shape=(SIZE, SIZE, 3), include_top=False, include_preprocessing=True,
        weights="imagenet", pooling="avg")
    backbone.trainable = False
    inputs = tf.keras.Input(shape=(SIZE, SIZE, 3))
    logits = tf.keras.layers.Dense(len(labels), activation="softmax")(backbone(inputs, training=False))
    model = tf.keras.Model(inputs, logits)
    checkpoint = args.output / "best.keras"
    callbacks = [tf.keras.callbacks.EarlyStopping(monitor="val_loss", patience=4, restore_best_weights=True),
                 tf.keras.callbacks.ModelCheckpoint(checkpoint, monitor="val_loss", save_best_only=True)]
    model.compile(optimizer=tf.keras.optimizers.Adam(1e-3), loss="sparse_categorical_crossentropy")
    model.fit(dataset(rows, index, "train"), validation_data=dataset(rows, index, "validation"),
              epochs=20, callbacks=callbacks)
    backbone.trainable = True
    for layer in backbone.layers[:-30]:
        layer.trainable = False
    model.compile(optimizer=tf.keras.optimizers.Adam(1e-5), loss="sparse_categorical_crossentropy")
    model.fit(dataset(rows, index, "train"), validation_data=dataset(rows, index, "validation"),
              epochs=15, callbacks=callbacks)
    model = tf.keras.models.load_model(checkpoint)

    val_y, val_scores = predictions(model, rows, index, "validation")
    threshold, margin = calibrate(val_y, val_scores, unknown)
    test_y, test_scores = predictions(model, rows, index, "test")
    float_report = evaluate(test_y, test_scores, labels, unknown, threshold, margin)
    converter = tf.lite.TFLiteConverter.from_keras_model(model)
    converter.optimizations = [tf.lite.Optimize.DEFAULT]  # dynamic-range quantization
    blob = converter.convert()
    quant_scores = tflite_scores(blob, rows, "test")
    quant_report = evaluate(test_y, quant_scores, labels, unknown, threshold, margin)
    results = {"float": float_report, "quantized": quant_report,
               "threshold": threshold, "margin": margin,
               "model_size_bytes": len(blob), "input": "RGB float32 224x224, 0..255, letterboxed to 245"}
    (args.output / "evaluation_report.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    quant_macro = quant_report["classification_report"]["macro avg"]["f1-score"]
    per_class = [quant_report["classification_report"][item["id"]]["recall"]
                 for item in labels if item["id"] != "__unknown__"]
    safe = (quant_macro >= 0.90 and min(per_class) >= 0.80 and
            quant_report["unknown_false_accept_rate"] <= 0.05 and
            quant_report["known_wrong_accept_rate"] <= 0.02)
    if not safe:
        raise SystemExit("Held-out test failed quality gate; model NOT published. See evaluation_report.json")
    (args.output / "physics_diagram_model.tflite").write_bytes(blob)
    (args.output / "labels.json").write_text(json.dumps(labels, indent=2), encoding="utf-8")
    (args.output / "model_metadata.json").write_text(json.dumps({
        "architecture": "MobileNetV3Small", "inputSize": [SIZE, SIZE, 3],
        "inputType": "float32", "inputRange": [0, 255], "colorOrder": "RGB",
        "resize": "aspect-fit letterbox RGB(245,245,245)",
        "threshold": threshold, "margin": margin, "unknownId": "__unknown__",
        "quantization": "dynamic-range", "testMacroF1": quant_macro,
        "modelSha256": __import__("hashlib").sha256(blob).hexdigest(),
    }, indent=2), encoding="utf-8")
    print(f"Published validated model: {len(blob)} bytes; test macro F1={quant_macro:.3f}")


if __name__ == "__main__":
    main()
