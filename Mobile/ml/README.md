# PhyXara offline diagram recognition: dataset and training

## Current status

The scanner currently sends Base64 images to the Gemini-backed Railway endpoint. There is no trained `.tflite` model in this repository. **Do not switch the scanner to local inference or publish a model until the held-out evaluation passes.** A generic ImageNet MobileNetV3 cannot classify PhyXara diagram IDs.

The source inventory has 20 IDs in `scannerService.ts`, 12 Class 10 practical IDs (`101`–`112`), and an unknown/rejection class. Unity supplies 13 Class 9 target images (12 distinct catalog IDs; the inclined-plane image shares its class with reference 3) and 12 Class 10 targets. These are reference images, not independent camera photographs. Class 9 `referencematerial_6`/rolling-friction and other catalog entries have no matching reference in the inspected Unity target folders. Book pages, rendered 3D previews, labelled screenshots and augmented variants must **not** be counted as independent held-out photographs.

The Class 10 practical IDs do not currently exist in the scanner's `PHYSICS_DIAGRAM_CATALOG`; the Diagram Detail route therefore cannot safely open them yet. Its current Unity mapping also only verifies a subset of catalog entries. Resolve and test these routes before enabling Class 10 predictions in the app. Do not change Unity target IDs to make the classifier fit.

## Collect real data

Use `photos/<existing-id>/<session>/<image>.jpg`. The `session` name must identify the same capture shoot, textbook, lighting/background setup, or photographer across **all** labels. Use several devices and printed books. Include sharp, rotated, angled, distant, cropped, dim and blurred real photos. Put unrelated objects and lookalike diagrams under `__unknown__`. Do not label a photograph from another class as unknown if it is a supported diagram.

The preparation gate requires at least 3 independent training photo sessions, 2 validation sessions and 2 test sessions for every ID, including unknown. Unity reference targets are training only. This is a minimum for a useful pilot, not proof of production accuracy. Add more photos if the model fails the quality gate. Exact duplicates are removed; cross-label duplicate hashes are reported as conflicts. Review visually similar images and near duplicates manually.

## Google Colab steps

Commit and push these new `Mobile/ml` scripts before cloning from Colab. Run these in a **GPU** Colab notebook. The sparse clone avoids downloading the complete Unity project. If the repository is private, grant Colab Git access first. Upload real photos to Google Drive at `MyDrive/PhyXara-photos` in the layout above.

```bash
!git clone --filter=blob:none --sparse https://github.com/hassanMansoor518/PhyXara.git /content/PhyXara
%cd /content/PhyXara
!git sparse-checkout set Mobile/ml Mobile/src/services/scannerService.ts docs/class-10/book-mapping.json 'AR mode class 9/Assets/Editor/Vuforia/ImageTargetTextures/ARmode' 'AR mode class 9/Assets/Editor/Vuforia/ImageTargetTextures/AR_class_10'
!pip -q install Pillow opencv-python-headless scikit-learn
from google.colab import drive
drive.mount('/content/drive')
!python Mobile/ml/prepare_dataset.py --photos /content/drive/MyDrive/PhyXara-photos --output /content/phyxara-dataset
```

Open `/content/phyxara-dataset/audit.json` and resolve every missing label, invalid image and conflict. `trainable` must be `true` before training. Then:

```bash
!python Mobile/ml/train_colab.py --dataset /content/phyxara-dataset --output /content/phyxara-model
!cp /content/phyxara-model/evaluation_report.json /content/drive/MyDrive/
!cp /content/phyxara-model/physics_diagram_model.tflite /content/phyxara-model/labels.json /content/phyxara-model/model_metadata.json /content/drive/MyDrive/
```

The script fine-tunes ImageNet-pretrained MobileNetV3Small, augments training images only, uses early stopping, calibrates confidence and top-two margin on validation data, then evaluates unmodified held-out test photos. It writes a per-class precision/recall/F1 report and confusion matrix. It checks a dynamically quantized TFLite model again before publishing. Only if test macro F1 is at least 0.90, every supported class recall at least 0.80, unknown false acceptance at most 5%, and wrong-known acceptance at most 2% will it write `physics_diagram_model.tflite`, `labels.json`, and `model_metadata.json`. Review the full confusion matrix and real-device photographs before release; the numeric gate is a baseline, not a guarantee.

## Android integration after a validated model exists

The current project uses Expo 57, React Native 0.86 and a native Unity plugin. `react-native-fast-tflite` is a candidate native runtime, but compatibility with this exact Android/Unity build must be confirmed in a development build before adding it. Add its `.tflite` Metro asset extension, bundle the validated model and metadata, then implement a reusable native inference service. Reuse one interpreter. Preprocess camera and gallery images **exactly** as training does: respect EXIF orientation, RGB, aspect-fit to 224×224 on RGB(245,245,245), float32 values 0–255. Run inference off the JS thread; verify library behavior on the installed version. Apply the validation-derived threshold and margin and reject `__unknown__`. Only then make local recognition primary and retain the existing backend as an online fallback. Check all IDs against the existing catalog and route before navigation. Confirm zero network traffic on accepted local scans.

Expo Go cannot test a newly added native inference module. A new Android build is required **after** the model and integration pass. This repository's release command is `cd Mobile; .\android\gradlew.bat -p android assembleRelease` from PowerShell, subject to the existing Android signing configuration. Do not run it during dataset preparation.
