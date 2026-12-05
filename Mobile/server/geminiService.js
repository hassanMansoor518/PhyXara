/**
 * Google Gemini AI Vision Service for Physics Diagram Recognition & 3D Model Matching
 *
 * Requirements:
 * 1. Uses official Google Gemini Vision-capable model (gemini-3.8-flash / gemini-3.5-flash / gemini-2.5-flash).
 * 2. Stored securely on backend; never exposed to client.
 * 3. Identifies diagrams, components, labels, and structure.
 * 4. Strict 3D Model Matching against verified repository assets only.
 * 5. Rejects unrelated images ("Unable to recognize this diagram.").
 * 6. Explicit notification when recognized without 3D model ("No matching 3D model available.").
 *
 * Multi-Model Fallback System:
 * - Supports configurable ordered list of Gemini models via environment variables.
 * - Automatic retry with exponential backoff + jitter for transient errors (503, 500, 502, 504).
 * - Immediate model switch on 429 quota exhaustion.
 * - Circuit breaker per model to prevent retry storms.
 * - No retry on permanent errors (400, 401, 403).
 * - Total execution timeout to prevent unbounded waits.
 *
 * NOTE: All fallback models share the same API key and likely share project-level
 * or account-level quota. Switching models may not help if the quota is account-wide.
 * However, individual model quotas (RPM/TPM) are often per-model, so fallback
 * does help with per-model rate limits and per-model 503 overload.
 */

const fs = require('fs');
const path = require('path');
const { createHash } = require('crypto');
const tutorCache = require('./tutorCache');
const { CLASS10_DIAGRAMS } = require('./class10Recognition');

const analysisCache = new Map();
const pendingAnalyses = new Map();
const ANALYSIS_CACHE_LIMIT = 128;

function configuredInteger(name, fallback, minimum = 0) {
  const raw = process.env[name];
  if (raw === undefined || raw.trim() === '') return fallback;
  const value = Number(raw);
  return Number.isSafeInteger(value) && value >= minimum ? value : fallback;
}

// ─── Verified 3D Model Registry (Assets that physically exist in the project) ───

const VERIFIED_3D_MODELS = {
  'electric-motor': {
    modelKey: 'electric-motor',
    modelName: 'DC Electric Motor 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['electric-motor', 'dc-motor', 'dc_motor', 'motor'],
  },
  'micrometer': {
    modelKey: 'micrometer',
    modelName: 'Micrometer Screw Gauge 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['micrometer', 'micrometer-screw-gauge', 'screw_gauge', 'exp3_micrometer'],
  },
  'ac-motor': {
    modelKey: 'ac-motor',
    modelName: 'AC Induction Motor 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['ac-motor', 'ac_motor', 'induction-motor', 'induction_motor'],
  },
  'transformer': {
    modelKey: 'transformer',
    modelName: 'Step-up Transformer 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['transformer', 'step-up-transformer', 'step_up_transformer'],
  },
  'generator': {
    modelKey: 'generator',
    modelName: 'AC Generator 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['generator', 'ac-generator', 'dynamo'],
  },
  'vernier': {
    modelKey: 'vernier',
    modelName: 'Vernier Caliper 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['vernier', 'vernier-caliper', 'caliper'],
  },
  'circuit': {
    modelKey: 'circuit',
    modelName: 'Electrical Circuit 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['circuit', 'ohms-law', 'electric-circuit'],
  },
  'mechanical-gear': {
    modelKey: 'mechanical-gear',
    modelName: 'Mechanical Gear Transmission 3D Model',
    assetPath: 'AR_MODE/Assets/Model/electric_motor.glb',
    compatibleDiagrams: ['mechanical-gear', 'gear', 'spur-gear'],
  },
  'inclined-plane': {
    modelKey: 'inclined-plane',
    modelName: 'Inclined Track 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['inclined-plane', 'inclined_plane', 'ramp', 'referencematerial_3'],
  },
  'free-fall': {
    modelKey: 'free-fall',
    modelName: 'Free-Fall Pulley Board 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['free-fall', 'free_fall', 'drop', 'pulley_board', 'referencematerial_4'],
  },
  'limiting-friction': {
    modelKey: 'limiting-friction',
    modelName: 'Limiting Friction 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['limiting-friction', 'limiting_friction', 'block', 'friction_pulley', 'referencematerial_5'],
  },
  'rolling-friction': {
    modelKey: 'rolling-friction',
    modelName: 'Rolling Friction 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['rolling-friction', 'rolling_friction', 'roller', 'referencematerial_6'],
  },
  'principle-of-moments': {
    modelKey: 'principle-of-moments',
    modelName: 'Principle of Moments 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['principle-of-moments', 'principle_of_moments', 'lever', 'moments', 'meter_rule', 'referencematerial_7'],
  },
  'force-table': {
    modelKey: 'force-table',
    modelName: 'Horizontal Force Table 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['force-table', 'force_table', 'vector_addition'],
  },
  'simple-pendulum': {
    modelKey: 'simple-pendulum',
    modelName: 'Simple Pendulum 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['simple-pendulum', 'simple_pendulum', 'pendulum', 'referencematerial_8'],
  },
  'helical-spring': {
    modelKey: 'helical-spring',
    modelName: 'Helical Spring 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['helical-spring', 'helical_spring', 'spring', 'hookes_law', 'referencematerial_9'],
  },
  'archimedes-principle': {
    modelKey: 'archimedes-principle',
    modelName: 'Archimedes’ Principle 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['archimedes-principle', 'archimedes_principle', 'buoyancy', 'archimedes', 'referencematerial_10'],
  },
  'syringe-density': {
    modelKey: 'syringe-density',
    modelName: '5 mL Syringe 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['syringe-density', 'syringe_density', 'syringe', 'referencematerial_11'],
  },
  'calorimeter': {
    modelKey: 'calorimeter',
    modelName: 'Calorimeter 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['calorimeter', 'hypsometer', 'specific-heat', 'referencematerial_12'],
  },
  'heating-curve': {
    modelKey: 'heating-curve',
    modelName: 'Heating Curve 3D Model',
    assetPath: 'AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb',
    compatibleDiagrams: ['heating-curve', 'heating_curve', 'heating', 'referencematerial_13'],
  },
};

// ─── Physics Curriculum Catalog for Verified Educational Specs ───

const PHYSICS_CATALOG = {
  'electric-motor': {
    diagramId: 'electric-motor',
    name: 'DC Electric Motor',
    title: 'DC Electric Motor',
    chapter: 'Chapter 15: Electromagnetism',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'electric-motor',
    modelName: 'DC Motor 3D Model',
    principle:
      'A current-carrying loop inside a magnetic field experiences a deflecting magnetic torque, converting electrical energy into rotational kinetic energy.',
    formula: 'Torque τ = N * I * A * B * sin(θ)',
    defaultComponents: [
      'Armature Coil (Rotor)',
      'Permanent Magnets (Stator)',
      'Split-Ring Commutator',
      'Carbon Brushes',
      'Shaft / Axle',
      'DC Power Source',
    ],
  },
  'micrometer': {
    diagramId: 'micrometer',
    name: 'Micrometer Screw Gauge',
    title: 'Micrometer Screw Gauge',
    chapter: 'Chapter 1: Measurement',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'micrometer',
    modelName: 'Micrometer Screw Gauge 3D Model',
    principle:
      'Translates the rotary motion of a precision screw into linear motion to measure dimensions up to 0.01 mm precision.',
    formula: 'Least Count = Pitch / Total Divisions on Thimble = 0.5 mm / 50 = 0.01 mm',
    defaultComponents: [
      'Anvil & Spindle',
      'Sleeve (Main Scale)',
      'Thimble (Circular Scale)',
      'Ratchet Knob',
      'Lock Nut',
      'U-shaped Metal Frame',
    ],
  },
  'circuit': {
    diagramId: 'circuit',
    name: 'Electrical Circuit (Ohm\u2019s Law)',
    title: 'Electrical Circuit (Ohm\u2019s Law)',
    chapter: 'Chapter 14: Current Electricity',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'circuit',
    modelName: 'Electrical Circuit 3D Model',
    principle:
      'Ohm\u2019s Law: The current flowing through a metallic conductor between two points is directly proportional to the potential difference across it at constant temperature.',
    formula: 'V = I * R  =>  R = V / I',
    defaultComponents: [
      'Standard Resistor (R)',
      'Ammeter in Series (A)',
      'Voltmeter in Parallel (V)',
      'Rheostat / Variable Resistor',
      'DC Power Battery',
      'Plug Key / Switch',
    ],
  },
  'ac-motor': {
    diagramId: 'ac-motor',
    name: 'AC Induction Motor',
    title: 'AC Induction Motor',
    chapter: 'Chapter 15: Electromagnetism',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'ac-motor',
    modelName: 'AC Induction Motor 3D Model',
    principle:
      'A rotating magnetic field produced by alternating currents in the stator induces currents and torque in the rotor conductors via electromagnetic induction.',
    formula: 'Synchronous Speed Ns = 120 * f / P, Slip s = (Ns - Nr) / Ns',
    defaultComponents: [
      'Stator with 3-Phase Windings',
      'Squirrel Cage Rotor',
      'Laminated Stator Core',
      'Bearings & End Shields',
      'Cooling Fan',
    ],
  },
  'transformer': {
    diagramId: 'transformer',
    name: 'Step-up Transformer',
    title: 'Step-up Transformer',
    chapter: 'Chapter 15: Electromagnetism',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'transformer',
    modelName: 'Step-up Transformer 3D Model',
    principle:
      'Operates on electromagnetic mutual induction: alternating current in the primary coil induces an alternating voltage in the secondary coil.',
    formula: 'Vs / Vp = Ns / Np = Ip / Is',
    defaultComponents: [
      'Primary Coil (AC Input)',
      'Secondary Coil (AC Output)',
      'Laminated Soft Iron Core',
      'Magnetic Flux Path',
    ],
  },
  'vernier': {
    diagramId: 'vernier',
    name: 'Vernier Caliper',
    title: 'Vernier Caliper',
    chapter: 'Chapter 1: Measurement',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'vernier',
    modelName: 'Vernier Caliper 3D Model',
    principle:
      'Utilizes the alignment difference between two scales to measure internal, external dimensions, and depths.',
    formula: 'Least Count = 1 Main Scale Division - 1 Vernier Division = 0.1 mm (0.01 cm)',
    defaultComponents: [
      'Fixed Inside & Outside Jaws',
      'Sliding Jaws',
      'Main Scale (mm/cm)',
      'Vernier Scale (divisions)',
      'Depth Probe / Blade',
      'Thumb Screw',
    ],
  },
  'generator': {
    diagramId: 'generator',
    name: 'AC Generator',
    title: 'AC Generator',
    chapter: 'Chapter 15: Electromagnetism',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'generator',
    modelName: 'AC Generator 3D Model',
    principle:
      'Electromagnetic induction (Faraday Law): mechanical rotation of a coil cutting magnetic flux generates an alternating EMF.',
    formula: 'EMF ε = N * A * B * ω * sin(ωt)',
    defaultComponents: [
      'Rotating Armature Coil',
      'Uniform Magnetic Field',
      'Continuous Slip Rings',
      'Carbon Brushes',
      'Galvanometer / Load',
    ],
  },
  'mechanical-gear': {
    diagramId: 'mechanical-gear',
    name: 'Mechanical Gear Transmission',
    title: 'Mechanical Gear Transmission',
    chapter: 'Chapter 4: Turning Effect of Forces',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'mechanical-gear',
    modelName: 'Mechanical Gear Transmission 3D Model',
    principle:
      'Transmits rotational motion and torque between parallel shafts without slipping, changing angular velocity and mechanical advantage.',
    formula: 'Gear Ratio = N2 / N1 = ω1 / ω2 = T2 / T1',
    defaultComponents: [
      'Driving Pinion Gear',
      'Driven Spur Gear',
      'Involute Teeth Profile',
      'Transmission Shafts',
      'Keyways & Bearings',
    ],
  },
  'inclined-plane': {
    diagramId: 'inclined-plane',
    name: 'Inclined Track & Rolling Ball',
    title: 'Motion Down an Inclined Track',
    chapter: 'Chapter 2: Kinematics',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'inclined-plane',
    modelName: 'Inclined Track 3D Model',
    principle: 'With constant acceleration from rest, distance increases in proportion to elapsed time squared.',
    formula: 's = ½at²; a = 2s/t²',
    defaultComponents: ['Angle Iron Track', 'Metallic Ball', 'Wooden Support Block', 'Meter Scale'],
  },
  'free-fall': {
    diagramId: 'free-fall',
    name: 'Free-Fall Pulley Board',
    title: 'Gravitational Acceleration by Free Fall',
    chapter: 'Chapter 5: Gravitation',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'free-fall',
    modelName: 'Free-Fall Pulley Board 3D Model',
    principle: 'A freely falling metallic bob accelerates downward at approximately 9.8 m/s² when air resistance is negligible.',
    formula: 'g = 2h/t²',
    defaultComponents: ['Vertical Board', 'Pulleys P1 & P2', 'Pendulum Bob', 'Pivoting Bar', 'Hanging Weight W'],
  },
  'limiting-friction': {
    diagramId: 'limiting-friction',
    name: 'Limiting Friction Apparatus',
    title: 'Limiting Friction & Coefficient of Friction',
    chapter: 'Chapter 3: Dynamics',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'limiting-friction',
    modelName: 'Limiting Friction 3D Model',
    principle: 'Static friction increases up to a limiting value proportional to the normal reaction between contact surfaces.',
    formula: 'μ = F / R',
    defaultComponents: ['Wooden Block', 'Horizontal Board', 'Pulley', 'Thread', 'Scale Pan & Weights'],
  },
  'rolling-friction': {
    diagramId: 'rolling-friction',
    name: 'Rolling Friction Apparatus',
    title: 'Limiting Force for Rolling a Roller',
    chapter: 'Chapter 3: Dynamics',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'rolling-friction',
    modelName: 'Rolling Friction 3D Model',
    principle: 'The hanging mass provides a horizontal pull through the thread; at rolling onset it estimates the limiting rolling force.',
    formula: 'F = m × g',
    defaultComponents: ['Cylindrical Roller', 'Horizontal Board', 'Pulley', 'Thread', 'Scale Pan & Weights'],
  },
  'principle-of-moments': {
    diagramId: 'principle-of-moments',
    name: 'Principle of Moments Balance',
    title: 'Principle of Moments (Meter Rule)',
    chapter: 'Chapter 4: Turning Effect of Forces',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'principle-of-moments',
    modelName: 'Principle of Moments 3D Model',
    principle: 'At rotational equilibrium, clockwise and anticlockwise moments about a pivot balance.',
    formula: 'W₁ × d₁ = W₂ × d₂',
    defaultComponents: ['Meter Rule', 'Fulcrum Wedge', 'Left Hanging Weight', 'Right Hanging Weight'],
  },
  'force-table': {
    diagramId: 'force-table',
    name: 'Horizontal Force Table',
    title: 'Vector Addition of Forces',
    chapter: 'Chapter 3: Dynamics',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'force-table',
    modelName: 'Horizontal Force Table 3D Model',
    principle: 'At equilibrium, the vector sum of forces is zero; the unknown weight acts opposite the resultant.',
    formula: 'R = √(F₁² + F₂² + 2F₁F₂ cos θ)',
    defaultComponents: ['Circular Force Table', 'Pulleys', 'Threads', 'Slotted Weights'],
  },
  'simple-pendulum': {
    diagramId: 'simple-pendulum',
    name: 'Simple Pendulum',
    title: 'Simple Pendulum & Gravitational Acceleration',
    chapter: 'Chapter 5: Gravitation',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'simple-pendulum',
    modelName: 'Simple Pendulum 3D Model',
    principle: 'For small swings, the pendulum period depends on effective length and gravitational acceleration.',
    formula: 'T = 2π√(L/g); g = 4π²L/T²',
    defaultComponents: ['Retort Stand', 'Clamp', 'Thread', 'Metallic Bob'],
  },
  'helical-spring': {
    diagramId: 'helical-spring',
    name: 'Helical Spring (Hooke’s Law)',
    title: 'Load & Extension of a Helical Spring',
    chapter: 'Chapter 7: Properties of Matter',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'helical-spring',
    modelName: 'Helical Spring 3D Model',
    principle: 'Within the elastic range, spring extension is proportional to applied load.',
    formula: 'F = kx; k = F / x',
    defaultComponents: ['Helical Spring', 'Retort Stand', 'Vertical Meter Scale', 'Slotted Masses'],
  },
  'archimedes-principle': {
    diagramId: 'archimedes-principle',
    name: 'Archimedes’ Principle Apparatus',
    title: 'Density of a Solid by Archimedes’ Principle',
    chapter: 'Chapter 7: Properties of Matter',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'archimedes-principle',
    modelName: 'Archimedes’ Principle 3D Model',
    principle: 'Buoyancy equals the weight of displaced water; a fully immersed solid displaces its own volume.',
    formula: 'ρ_solid = ρ_water × W_air / (W_air − W_water)',
    defaultComponents: ['Spring Balance', 'Overflow Beaker', 'Water', 'Catch Cup', 'Solid Block'],
  },
  'syringe-density': {
    diagramId: 'syringe-density',
    name: '5 mL Graduated Syringe',
    title: 'Density of a Liquid with a 5 mL Syringe',
    chapter: 'Chapter 7: Properties of Matter',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'syringe-density',
    modelName: '5 mL Syringe 3D Model',
    principle: 'Density is mass per unit volume; subtracting the empty syringe tare isolates the liquid mass.',
    formula: 'ρ = (m₂ − m₁) / V',
    defaultComponents: ['5 mL Barrel', 'Rubber Piston', 'Plunger Rod', 'Thumb Pad & Nozzle'],
  },
  'calorimeter': {
    diagramId: 'calorimeter',
    name: 'Calorimeter & Hypsometer',
    title: 'Specific Heat Capacity (Method of Mixtures)',
    chapter: 'Chapter 8: Thermal Properties of Matter',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'calorimeter',
    modelName: 'Calorimeter 3D Model',
    principle: 'At equilibrium, heat lost by the hotter solid equals heat gained by the cooler water.',
    formula: 'c_solid = m_w c_w (T_f − T_w) / [m_s (T_s − T_f)]',
    defaultComponents: ['Hypsometer Boiler', 'Wooden Screen', 'Calorimeter Cup', 'Thermometers', 'Stirrer'],
  },
  'heating-curve': {
    diagramId: 'heating-curve',
    name: 'Ice-to-Steam Heating Apparatus',
    title: 'Heating Curve from Ice to Steam',
    chapter: 'Chapter 8: Thermal Properties of Matter',
    board: 'Class 9 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: 'heating-curve',
    modelName: 'Heating Curve 3D Model',
    principle: 'During a phase change, added heat supplies latent heat while temperature stays nearly constant.',
    formula: 'Slope = (T₂ − T₁) / (t₂ − t₁)',
    defaultComponents: ['Glass Beaker', 'Ice & Water', 'Thermometer', 'Tripod Stand', 'Burner Flame'],
  },
};

for (const lab of CLASS10_DIAGRAMS) {
  const number = Number(lab.diagramId) - 100;
  const modelName = `${lab.name} 3D Model`;
  VERIFIED_3D_MODELS[lab.diagramId] = {
    modelKey: lab.diagramId,
    modelName,
    assetPath: `assets/class10/three/experiment-${String(number).padStart(2, '0')}.glb`,
    compatibleDiagrams: [lab.diagramId],
  };
  PHYSICS_CATALOG[lab.diagramId] = {
    diagramId: lab.diagramId,
    name: lab.name,
    title: lab.name,
    chapter: `Class 10 Practical ${number}`,
    board: 'Class 10 • Sindh Textbook Board',
    has3DModel: true,
    modelKey: lab.diagramId,
    modelName,
    principle: '',
    formula: '',
    defaultComponents: lab.defaultComponents,
  };
}

// The other Class 9 entries have educational illustrations, not matching GLBs.
// Never advertise a motor or micrometer asset as their 3D model.
for (const [id, entry] of Object.entries(PHYSICS_CATALOG)) {
  if (Number(id) >= 101 && Number(id) <= 112) continue;
  if (id === 'micrometer') continue;
  entry.has3DModel = false;
  delete VERIFIED_3D_MODELS[id];
}

// ═══════════════════════════════════════════════════════════════════════════════
// Multi-Model Fallback & Retry System
// ═══════════════════════════════════════════════════════════════════════════════

/**
 * Error classification categories for Gemini API responses.
 * Determines whether to retry the same model, switch models, or abort entirely.
 */
const ERROR_CATEGORY = {
  TRANSIENT: 'TRANSIENT',           // 500, 502, 503, 504 — retry same model with backoff
  RATE_LIMITED: 'RATE_LIMITED',     // 429 — switch model immediately
  QUOTA_EXHAUSTED: 'QUOTA_EXHAUSTED', // 429 with quota language — switch model, cooldown
  MODEL_NOT_FOUND: 'MODEL_NOT_FOUND', // 404 — skip model, try next
  BAD_REQUEST: 'BAD_REQUEST',       // 400 — permanent, do not retry
  AUTH_ERROR: 'AUTH_ERROR',         // 401, 403 — permanent, abort all models
  NETWORK_ERROR: 'NETWORK_ERROR',  // fetch failures, timeouts — retry same model
  UNKNOWN: 'UNKNOWN',              // unclassified — treat as transient once, then switch
};

/**
 * Per-model circuit breaker state.
 * Tracks recent failures to avoid hammering a model that's clearly down.
 * This is an in-memory store — resets on server restart, which is fine for this use case.
 */
const modelCircuitBreaker = new Map();

const CIRCUIT_BREAKER_THRESHOLD = 5;        // failures before opening circuit
const CIRCUIT_BREAKER_COOLDOWN_MS = 60000;  // 60s cooldown when circuit is open

/**
 * Get the ordered list of models to attempt, reading from environment configuration.
 * Falls back to sensible defaults using currently available Gemini vision models.
 */
function getModelList() {
  const primary = process.env.GEMINI_PRIMARY_MODEL
    || process.env.GEMINI_VISION_MODEL
    || 'gemini-3.5-flash'; // Updated Oct 2026: gemini-3.5-flash confirmed working

  const fallbacksRaw = process.env.GEMINI_FALLBACK_MODELS || '';
  const fallbacks = fallbacksRaw
    .split(',')
    .map(m => m.trim())
    .filter(m => m.length > 0);

  // If no fallbacks configured, provide sensible defaults.
  // Verified via ListModels API Oct 2026. gemini-2.5-flash/lite are deprecated (404).
  // gemini-3.8-flash is available but frequently 503 under load — keep as last resort.
  if (fallbacks.length === 0) {
    const defaults = ['gemini-3.7-flash', 'gemini-3.6-flash', 'gemini-3.8-flash', 'gemini-3.1-flash-lite', 'gemini-3.5-flash-lite'];
    // Deduplicate: don't include default if it's already the primary
    return [primary, ...defaults.filter(m => m !== primary)];
  }

  return [...new Set([primary, ...fallbacks])];
}

/**
 * Get retry configuration from environment or use sensible defaults.
 */
function getRetryConfig() {
  return {
    maxRetries: configuredInteger('GEMINI_MAX_RETRIES', 1),
    baseDelayMs: parseInt(process.env.GEMINI_RETRY_BASE_DELAY_MS, 10) || 1000,
    maxDelayMs: parseInt(process.env.GEMINI_RETRY_MAX_DELAY_MS, 10) || 10000,
    requestTimeoutMs: parseInt(process.env.GEMINI_REQUEST_TIMEOUT_MS, 10) || 30000,
    totalTimeoutMs: parseInt(process.env.GEMINI_TOTAL_TIMEOUT_MS, 10) || 90000,
  };
}

/**
 * Classify an error to determine the retry/fallback strategy.
 * @param {Error} error - The caught error
 * @param {number|null} httpStatus - HTTP status code if available
 * @param {string} responseBody - Raw response body text
 * @returns {string} One of ERROR_CATEGORY values
 */
function classifyError(error, httpStatus, responseBody = '') {
  const msg = (error?.message || '').toLowerCase();
  const body = responseBody.toLowerCase();

  // Auth errors — abort everything, key is invalid
  if (httpStatus === 401 || httpStatus === 403) {
    return ERROR_CATEGORY.AUTH_ERROR;
  }

  // Bad request — prompt or payload is wrong, retrying won't help
  if (httpStatus === 400) {
    return ERROR_CATEGORY.BAD_REQUEST;
  }

  // Model not found
  if (httpStatus === 404 || body.includes('not found') || body.includes('is not supported')) {
    return ERROR_CATEGORY.MODEL_NOT_FOUND;
  }

  // Rate limit / quota
  if (httpStatus === 429) {
    if (body.includes('quota') || body.includes('resource has been exhausted') || body.includes('resource_exhausted')) {
      return ERROR_CATEGORY.QUOTA_EXHAUSTED;
    }
    return ERROR_CATEGORY.RATE_LIMITED;
  }

  // Transient server errors
  if ([500, 502, 503, 504].includes(httpStatus)) {
    return ERROR_CATEGORY.TRANSIENT;
  }

  // Network-level errors (no HTTP status)
  if (
    msg.includes('fetch failed') ||
    msg.includes('econnrefused') ||
    msg.includes('econnreset') ||
    msg.includes('etimedout') ||
    msg.includes('enetunreach') ||
    msg.includes('abort') ||
    msg.includes('timeout') ||
    msg.includes('network')
  ) {
    return ERROR_CATEGORY.NETWORK_ERROR;
  }

  return ERROR_CATEGORY.UNKNOWN;
}

/**
 * Calculate exponential backoff delay with jitter.
 * @param {number} attempt - Retry attempt number (0-indexed)
 * @param {number} baseMs - Base delay in milliseconds
 * @param {number} maxMs - Maximum delay cap
 * @param {string|null} retryAfterHeader - Value of Retry-After header if present
 * @returns {number} Delay in milliseconds
 */
function calculateBackoffDelay(attempt, baseMs, maxMs, retryAfterHeader = null) {
  // Respect Retry-After header if provided
  if (retryAfterHeader) {
    const retryAfterSec = parseInt(retryAfterHeader, 10);
    if (!isNaN(retryAfterSec) && retryAfterSec > 0) {
      return Math.min(retryAfterSec * 1000, maxMs);
    }
  }

  // Exponential backoff: baseMs * 2^attempt, with ±25% jitter
  const exponential = baseMs * Math.pow(2, attempt);
  const jitter = exponential * 0.25 * (Math.random() * 2 - 1); // ±25%
  return Math.min(Math.round(exponential + jitter), maxMs);
}

/**
 * Check if a model's circuit breaker is currently open (too many recent failures).
 * @param {string} modelName
 * @returns {boolean} true if the model should be skipped
 */
function isCircuitOpen(modelName) {
  const state = modelCircuitBreaker.get(modelName);
  if (!state) return false;

  if (state.failures >= CIRCUIT_BREAKER_THRESHOLD) {
    const elapsed = Date.now() - state.lastFailure;
    if (elapsed < CIRCUIT_BREAKER_COOLDOWN_MS) {
      return true; // circuit is open, skip this model
    }
    // Cooldown elapsed — half-open: reset and allow one attempt
    state.failures = Math.floor(state.failures / 2);
    return false;
  }
  return false;
}

/**
 * Record a failure for a model's circuit breaker.
 * @param {string} modelName
 */
function recordModelFailure(modelName) {
  const state = modelCircuitBreaker.get(modelName) || { failures: 0, lastFailure: 0 };
  state.failures += 1;
  state.lastFailure = Date.now();
  modelCircuitBreaker.set(modelName, state);
}

/**
 * Record a success for a model, resetting its circuit breaker.
 * @param {string} modelName
 */
function recordModelSuccess(modelName) {
  modelCircuitBreaker.delete(modelName);
}

/**
 * Sleep helper.
 * @param {number} ms
 * @returns {Promise<void>}
 */
function sleep(ms) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

/**
 * Make a single Gemini API request with a timeout.
 * @param {string} model - Model name
 * @param {object} payload - Request body
 * @param {string} apiKey - API key
 * @param {number} timeoutMs - Per-request timeout
 * @returns {Promise<{response: Response, body: string}>}
 */
async function fetchGeminiWithTimeout(model, payload, apiKey, timeoutMs) {
  const endpoint = `https://generativelanguage.googleapis.com/v1beta/models/${encodeURIComponent(model)}:generateContent`;

  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'x-goog-api-key': apiKey },
      body: JSON.stringify(payload),
      signal: controller.signal,
    });
    const body = await response.text();
    return { response, body };
  } finally {
    clearTimeout(timeoutId);
  }
}

// ─── Structured Logger ───

function logInfo(context, message, data = {}) {
  const entry = {
    timestamp: new Date().toISOString(),
    level: 'INFO',
    context,
    message,
    ...data,
  };
  console.log(`[Gemini] ${JSON.stringify(entry)}`);
}

function logWarn(context, message, data = {}) {
  const entry = {
    timestamp: new Date().toISOString(),
    level: 'WARN',
    context,
    message,
    ...data,
  };
  console.warn(`[Gemini] ${JSON.stringify(entry)}`);
}

function logError(context, message, data = {}) {
  const entry = {
    timestamp: new Date().toISOString(),
    level: 'ERROR',
    context,
    message,
    ...data,
  };
  console.error(`[Gemini] ${JSON.stringify(entry)}`);
}

// ═══════════════════════════════════════════════════════════════════════════════
// Core API: analyzeImageWithGemini (with full fallback)
// ═══════════════════════════════════════════════════════════════════════════════

/**
 * Calls Google Gemini Vision API to analyze image and return structured diagram identification.
 * Implements multi-model fallback with intelligent error handling.
 *
 * @param {string} base64Data - Base64-encoded image data
 * @param {string} mimeType - Image MIME type (e.g. 'image/jpeg')
 * @param {string} apiKey - Gemini API key
 * @returns {Promise<object>} Parsed diagram recognition result
 * @throws {Error} If all models and retries are exhausted, or on permanent errors
 */
async function analyzeImageWithGemini(base64Data, mimeType = 'image/jpeg', apiKey) {
  if (!apiKey) {
    throw new Error('GEMINI_API_KEY environment variable is not configured on the backend.');
  }

  const key = createHash('sha256')
    .update(JSON.stringify([apiKey, mimeType, getModelList(), getRetryConfig()]))
    .update(base64Data)
    .digest('hex');
  const ttl = configuredInteger('GEMINI_CACHE_TTL_MS', 300000);
  const cached = analysisCache.get(key);
  if (cached && ttl > 0 && Date.now() - cached.savedAt < ttl) {
    return structuredClone(cached.result);
  }
  analysisCache.delete(key);

  let pending = pendingAnalyses.get(key);
  if (!pending) {
    pending = analyzeImageUncached(base64Data, mimeType, apiKey).then(result => {
      if (ttl > 0) {
        const now = Date.now();
        for (const [entryKey, entry] of analysisCache) {
          if (now - entry.savedAt >= ttl) analysisCache.delete(entryKey);
        }
        if (analysisCache.size >= ANALYSIS_CACHE_LIMIT) {
          analysisCache.delete(analysisCache.keys().next().value);
        }
        analysisCache.set(key, { savedAt: now, result: structuredClone(result) });
      }
      return result;
    }).finally(() => pendingAnalyses.delete(key));
    pendingAnalyses.set(key, pending);
  }
  return structuredClone(await pending);
}

async function runGeminiWithFallback(payload, apiKey, logContext, parseOutput, options = {}) {
  const models = options.models || getModelList();
  const retryConfig = options.retryConfig || getRetryConfig();
  const totalStartTime = Date.now();

  /** @type {Array<{model: string, error: string, category: string, httpStatus: number|null}>} */
  const attemptLog = [];

  logInfo(logContext, 'Starting Gemini request with multi-model fallback', {
    modelOrder: models,
    maxRetriesPerModel: retryConfig.maxRetries,
  });

  for (const model of models) {
    if (Date.now() - totalStartTime > retryConfig.totalTimeoutMs) {
      logError(logContext, 'Total timeout exceeded, aborting', {
        elapsedMs: Date.now() - totalStartTime,
        totalTimeoutMs: retryConfig.totalTimeoutMs,
      });
      break;
    }

    if (isCircuitOpen(model)) {
      logWarn(logContext, 'Circuit breaker OPEN for model, skipping', { model });
      attemptLog.push({ model, error: 'Circuit breaker open', category: 'CIRCUIT_OPEN', httpStatus: null });
      continue;
    }

    for (let attempt = 0; attempt <= retryConfig.maxRetries; attempt++) {
      if (Date.now() - totalStartTime > retryConfig.totalTimeoutMs) {
        logError(logContext, 'Total timeout exceeded during retry loop', { model, attempt });
        break;
      }

      const attemptStartTime = Date.now();

      try {
        logInfo(logContext, 'Attempting model', { model, attempt, of: retryConfig.maxRetries });

        const { response, body } = await fetchGeminiWithTimeout(
          model,
          payload,
          apiKey,
          Math.max(1, Math.min(retryConfig.requestTimeoutMs,
            retryConfig.totalTimeoutMs - (Date.now() - totalStartTime)))
        );

        if (!response.ok) {
          const httpStatus = response.status;
          const category = classifyError(new Error(body), httpStatus, body);
          const retryAfter = response.headers?.get?.('retry-after') || null;

          logWarn(logContext, 'Model returned HTTP error', {
            model,
            attempt,
            httpStatus,
            category,
            durationMs: Date.now() - attemptStartTime,
          });

          attemptLog.push({ model, error: body.substring(0, 200), category, httpStatus });
          recordModelFailure(model);

          if (category === ERROR_CATEGORY.AUTH_ERROR) {
            const authErr = new Error(
              `Gemini API authentication failed (HTTP ${httpStatus}). Check your GEMINI_API_KEY.`
            );
            authErr.httpStatus = httpStatus;
            authErr.category = category;
            throw authErr;
          }

          if (category === ERROR_CATEGORY.BAD_REQUEST) {
            const badReqErr = new Error(
              'Gemini API rejected the request (HTTP 400). The request payload may be malformed.'
            );
            badReqErr.httpStatus = httpStatus;
            badReqErr.category = category;
            throw badReqErr;
          }

          if (category === ERROR_CATEGORY.MODEL_NOT_FOUND || category === ERROR_CATEGORY.QUOTA_EXHAUSTED) {
            break;
          }

          if (category === ERROR_CATEGORY.RATE_LIMITED) {
            if (attempt < retryConfig.maxRetries) {
              const delay = calculateBackoffDelay(attempt, retryConfig.baseDelayMs, retryConfig.maxDelayMs, retryAfter);
              logInfo(logContext, 'Rate limited, waiting before retry', { model, delayMs: delay });
              await sleep(delay);
              continue;
            }
            break;
          }

          if (category === ERROR_CATEGORY.TRANSIENT) {
            if (attempt === 0 && attempt < retryConfig.maxRetries) {
              const delay = calculateBackoffDelay(attempt, retryConfig.baseDelayMs, retryConfig.maxDelayMs, retryAfter);
              logInfo(logContext, `Transient error (${httpStatus}), retrying once then switching model`, {
                model,
                attempt,
                httpStatus,
                delayMs: delay,
              });
              await sleep(delay);
              continue;
            }
            break;
          }

          if (attempt < 1 && attempt < retryConfig.maxRetries) {
            const delay = calculateBackoffDelay(0, retryConfig.baseDelayMs, retryConfig.maxDelayMs);
            await sleep(delay);
            continue;
          }
          break;
        }

        const result = JSON.parse(body);
        const textOutput = result?.candidates?.[0]?.content?.parts?.[0]?.text;

        if (!textOutput) {
          logWarn(logContext, 'Model returned empty text in response', { model, attempt });
          attemptLog.push({ model, error: 'Empty response text', category: 'EMPTY_RESPONSE', httpStatus: 200 });

          if (attempt < retryConfig.maxRetries) {
            const delay = calculateBackoffDelay(attempt, retryConfig.baseDelayMs, retryConfig.maxDelayMs);
            await sleep(delay);
            continue;
          }
          break;
        }

        const output = parseOutput(textOutput, { model, attempt, attemptLog, retryConfig });
        if (output.retry) {
          attemptLog.push({ model, error: output.error, category: output.category, httpStatus: 200 });
          if (attempt < retryConfig.maxRetries) {
            const delay = calculateBackoffDelay(attempt, retryConfig.baseDelayMs, retryConfig.maxDelayMs);
            await sleep(delay);
            continue;
          }
          break;
        }

        const totalDuration = Date.now() - totalStartTime;
        recordModelSuccess(model);

        return {
          data: output.data,
          meta: {
            model,
            attempts: attemptLog.length + 1,
            totalDurationMs: totalDuration,
          },
        };
      } catch (err) {
        if (err.category === ERROR_CATEGORY.AUTH_ERROR || err.category === ERROR_CATEGORY.BAD_REQUEST) {
          throw err;
        }

        const category = classifyError(err, null, '');
        logWarn(logContext, 'Request failed with exception', {
          model,
          attempt,
          category,
          errorMessage: err.message,
        });

        attemptLog.push({ model, error: err.message, category, httpStatus: null });
        recordModelFailure(model);

        if (category === ERROR_CATEGORY.NETWORK_ERROR && attempt < retryConfig.maxRetries &&
            !(options.skipTimeoutRetry && err.name === 'AbortError')) {
          const delay = calculateBackoffDelay(attempt, retryConfig.baseDelayMs, retryConfig.maxDelayMs);
          logInfo(logContext, 'Network error, retrying after backoff', { model, delayMs: delay });
          await sleep(delay);
          continue;
        }

        break;
      }
    }
  }

  const totalDuration = Date.now() - totalStartTime;
  logError(logContext, 'All models and retries exhausted', {
    totalDurationMs: totalDuration,
    attempts: attemptLog,
  });

  const finalError = new Error(
    'All Gemini AI models are currently unavailable. Please try again in a few moments.'
  );
  finalError.attemptLog = attemptLog;
  finalError.totalDurationMs = totalDuration;
  finalError.category = attemptLog.some(item => item.category === ERROR_CATEGORY.QUOTA_EXHAUSTED)
    ? ERROR_CATEGORY.QUOTA_EXHAUSTED
    : attemptLog.some(item => item.category === ERROR_CATEGORY.RATE_LIMITED)
    ? ERROR_CATEGORY.RATE_LIMITED
    : attemptLog.some(item => item.category === ERROR_CATEGORY.NETWORK_ERROR)
    ? ERROR_CATEGORY.NETWORK_ERROR
    : ERROR_CATEGORY.TRANSIENT;
  throw finalError;
}

async function analyzeImageUncached(base64Data, mimeType, apiKey) {

  const prompt = `You are a strict physics diagram identification system for an educational app.
Analyze the uploaded image thoroughly.
Examine its structure, labels, circuit symbols, magnetic field lines, coils, scales, and mechanical parts.

Task:
1. Determine if this image is a genuine technical/physics diagram from high school or college physics. A printed practical journal page with text and a schematic is valid; identify the apparatus and experiment on that page.
   If the image is a non-technical photo (e.g. human face, selfie, pet, cat, dog, food, scenery, automobile, or unrelated object) or unreadable/blurry, mark "recognized": false.
2. If it is a physics diagram, accurately classify which specific diagram it is. Supported diagram types include:
   - "electric-motor": DC Electric Motor (shows armature coil, magnetic poles N/S, split-ring commutator, carbon brushes, DC battery)
   - "micrometer": Micrometer Screw Gauge (U-shaped frame, anvil, spindle, sleeve with main scale, thimble with circular scale, ratchet)
   - "circuit": Electrical Circuit (Ohm's law diagram showing resistors, battery, voltmeter, ammeter, switch, circuit wiring)
   - "ac-motor": AC Induction Motor (shows stator windings, squirrel cage rotor, no split-ring commutator)
   - "transformer": Step-up or Step-down Transformer (laminated iron core, primary coil, secondary coil, AC input/output)
   - "vernier": Vernier Caliper (main scale, sliding vernier scale, jaws, depth probe)
   - "generator": AC Generator or Dynamo (armature coil, magnetic poles, full slip rings, brushes, load)
   - "mechanical-gear": Spur Gear Transmission (interlocking gear teeth, driver pinion, driven gear)
   - "inclined-plane": Motion down an inclined track / ramp (angled track, support stand, rolling ball, stopwatch/scale)
   - "free-fall": Free-fall / Pulley Board (vertical wooden board, pulleys P1 and P2, pivoting bar, pendulum bob, hanging weight W, thread)
   - "limiting-friction": Limiting Friction / Friction Pulley (block W on horizontal table/board, added weight, pulley at edge, hanging pan P)
   - "rolling-friction": Rolling Friction Apparatus (cylindrical roller on horizontal board/table, pulley at edge, thread, hanging pan)
   - "principle-of-moments": Principle of Moments (balanced meter rule/rod on central triangular fulcrum/wedge, hanging weights on left and right arms)
   - "force-table": Horizontal Force Table / Vector Addition of Forces (circular table, pulleys, threads, hanging weights, central ring)
   - "simple-pendulum": Simple Pendulum (retort stand, clamp, long thread, metallic bob oscillating between mean and extreme positions)
   - "helical-spring": Helical Spring / Hooke's Law (retort stand, vertical helical spring, pointer, hanging slotted masses, vertical meter scale)
   - "archimedes-principle": Archimedes' Principle / Buoyancy (spring balance/dial, solid mass suspended into overflow beaker/water, catch beaker)
   - "syringe-density": 5 mL Graduated Syringe (barrel with mL graduations, rubber piston, plunger rod, thumb pad, nozzle)
   - "calorimeter": Calorimeter & Hypsometer / Method of Mixtures (hypsometer boiler with burner & thermometer B, wooden screen, calorimeter cup with stirrer, lid, thermometer A, hot solid)
   - "heating-curve": Heating Curve from Ice to Steam (beaker with ice/melting ice/water, thermometer, tripod stand, burner flame, steam)
   Class 10 practical apparatus (use these IDs for the described experiments, even if some components also appear in a Class 9 diagram):
${CLASS10_DIAGRAMS.map(lab => `   - "${lab.diagramId}": ${lab.name} (${lab.visualCue})`).join('\n')}
   Distinguish the water mirror and vertical needle (102) from a swinging pendulum.
   Distinguish the glass slab (101) from prism experiments (103, 104). For prism images, count upright optical pins: 104 has four pins; 103 has a ray source and angle arc instead.
   Distinguish one conductor for Ohm's law (108), two fixed resistors in one path (109), parallel branches (110), and a shunted galvanometer (111). Count visible fixed resistors before choosing 108 or 109.
   A printed "Verify Ohm's Law" experiment with one wire conductor, ammeter, voltmeter and rheostat is 108 even when shown as a textbook schematic rather than rendered apparatus.
   If the image shows a Class 10 practical apparatus, select its specific Class 10 ID instead of a broad Class 9 category such as "circuit".
   If the defining parts are obscured or you cannot distinguish two visually similar experiments, return "unrecognized" instead of guessing.
   - "unrecognized": Any other diagram or non-physics photo

3. Output format: Return ONLY a valid JSON object without any Markdown formatting or code blocks:
{
  "recognized": true or false,
  "diagramType": one of the exact supported IDs listed above, including 101 through 112, or "unrecognized",
  "objectName": "Full name of detected object",
  "confidence": float between 0.0 and 1.0,
  "secondChoice": "next most plausible supported ID or unrecognized",
  "secondChoiceConfidence": float between 0.0 and 1.0,
  "detectedComponents": ["list", "of", "visible", "components"],
  "principle": "scientific working principle",
  "formula": "governing equation",
  "reason": "explanation of visual evidence observed"
}`;

  const payload = {
    contents: [
      {
        parts: [
          { text: prompt },
          {
            inlineData: {
              mimeType: mimeType || 'image/jpeg',
              data: base64Data,
            },
          },
        ],
      },
    ],
    generationConfig: {
      temperature: 0.1,
      responseMimeType: 'application/json',
    },
  };

  const { data: parsed, meta } = await runGeminiWithFallback(payload, apiKey, 'analyzeImage', (textOutput, ctx) => {
    const cleanedText = textOutput.replace(/```json\n?/g, '').replace(/```\n?/g, '').trim();
    let obj;
    try {
      obj = JSON.parse(cleanedText);
    } catch {
      logWarn('analyzeImage', 'Model returned malformed JSON', {
        model: ctx.model,
        attempt: ctx.attempt,
        preview: cleanedText.substring(0, 100),
      });
      return { retry: true, error: 'Malformed JSON in response', category: 'PARSE_ERROR' };
    }
    if (typeof obj.recognized !== 'boolean') {
      logWarn('analyzeImage', 'Model response missing "recognized" field', { model: ctx.model });
      return { retry: true, error: 'Invalid response structure', category: 'INVALID_STRUCTURE' };
    }
    return { retry: false, data: obj };
  });

  logInfo('analyzeImage', 'Diagram analysis succeeded', {
    model: meta.model,
    totalDurationMs: meta.totalDurationMs,
    recognized: parsed.recognized,
    diagramType: parsed.diagramType,
  });

  parsed._meta = meta;
  return parsed;
}

function cleanTutorReply(text) {
  return text
    .replace(/\\(?:text|mathrm)\{([^{}]*)\}/g, '$1')
    .replace(/\\frac\{([^{}]+)\}\{([^{}]+)\}/g, '($1) / ($2)')
    .replace(/\\(?:cdot|times)\b/g, '×')
    .replace(/\\(?:Delta|delta)\b/g, 'Δ')
    .replace(/\\(?:left|right)\b/g, '')
    .replace(/\$\$?|\\\(|\\\)|\\\[|\\\]/g, '')
    .replace(/^\s*#{1,6}\s*/gm, '')
    .replace(/^\s*(?:---+|___+|\*\*\*+)\s*$/gm, '')
    .replace(/^\s*[-*]\s+/gm, '• ')
    .replace(/\*\*|__/g, '')
    .replace(/\n{3,}/g, '\n\n')
    .trim();
}

function getTutorModelList() {
  const preferred = (process.env.GEMINI_TUTOR_MODEL || 'gemini-3.5-flash-lite').trim();
  const configured = (process.env.GEMINI_TUTOR_FALLBACK_MODELS || 'gemini-3.1-flash-lite')
    .split(',').map(model => model.trim()).filter(Boolean);
  return [...new Set([preferred, ...configured, getModelList()[0]])].slice(0, 3);
}

function buildTutorPayload(question, history = [], options = {}) {
  const trimmed = typeof question === 'string' ? question.trim() : '';
  if (!trimmed) {
    const err = new Error('Please enter a physics question.');
    err.category = ERROR_CATEGORY.BAD_REQUEST;
    throw err;
  }
  const topicNote = options.topicName ? ` Current topic: ${String(options.topicName).slice(0, 80)}.` : '';
  const systemPrompt =
    'You are PhyXara, a Physics Tutor for Sindh Board Classes 9–12. ' +
    'Answer directly in plain text. Keep simple answers under 100 words. ' +
    'For calculations, show up to five short numbered steps, ordinary-text formulas and SI units. ' +
    'Use one example only if helpful. No Markdown, LaTeX, emoji or repeated summaries.' + topicNote;
  const contents = [];
  if (Array.isArray(history)) {
    for (const msg of history.slice(-6)) {
      const text = typeof msg?.text === 'string' ? msg.text.trim() : '';
      if (!text) continue;
      contents.push({
        role: msg.sender === 'user' ? 'user' : 'model',
        parts: [{ text: text.slice(0, 600) }],
      });
    }
  }
  contents.push({ role: 'user', parts: [{ text: trimmed.slice(0, 1000) }] });
  return {
    systemInstruction: { parts: [{ text: systemPrompt }] },
    contents,
    generationConfig: {
      temperature: 0.3,
      maxOutputTokens: 768,
      thinkingConfig: { thinkingLevel: 'low' },
    },
  };
}

async function askPhysicsTutor(question, history = [], apiKey, options = {}) {
  if (!apiKey) {
    throw new Error('GEMINI_API_KEY environment variable is not configured on the backend.');
  }
  const payload = buildTutorPayload(question, history, options);
  const models = getTutorModelList();
  const key = tutorCache.cacheKey(question, history, options.topicName, apiKey, models);
  const cached = tutorCache.get(key);
  if (cached) return { success: true, ...cached, cacheHit: true, providerMs: 0 };

  const tutorRetries = getRetryConfig();
  const { data: reply, meta } = await runGeminiWithFallback(payload, apiKey, 'askPhysicsTutor', (textOutput) => {
    const cleaned = cleanTutorReply(textOutput);
    if (!cleaned) {
      return { retry: true, error: 'Empty tutor response', category: 'EMPTY_RESPONSE' };
    }
    return { retry: false, data: cleaned };
  }, {
    models,
    skipTimeoutRetry: true,
    retryConfig: { ...tutorRetries, maxRetries: 1, requestTimeoutMs: 10000, totalTimeoutMs: 30000 },
  });

  const hasModelPreview = /\b(dc\s+motor|electric\s+motor|armature|commutator)\b/i.test(
    `${question} ${reply}`
  );

  const result = {
    reply,
    model: meta.model,
    hasModelPreview,
  };
  tutorCache.set(key, result);
  return { success: true, ...result, providerMs: meta.totalDurationMs };
}

// ═══════════════════════════════════════════════════════════════════════════════
// processDiagramScan — Complete workflow with fallback
// ═══════════════════════════════════════════════════════════════════════════════

/**
 * Complete Workflow:
 * Upload Image -> Gemini AI Recognition -> Identify Object -> Search Available 3D Models -> Verify Match -> Display Correct 3D Model
 */
async function processDiagramScan(base64Data, mimeType, apiKey, options = {}) {
  const startTime = Date.now();

  // Step 1: Execute Gemini AI Recognition (with multi-model fallback)
  let geminiResult;
  try {
    geminiResult = await analyzeImageWithGemini(base64Data, mimeType, apiKey);
  } catch (err) {
    // If Gemini API is not reachable or apiKey is missing, fallback to deterministic semantic evaluation if mock/test
    if (options.testMockResult) {
      geminiResult = options.testMockResult;
    } else {
      throw err;
    }
  }

  // Step 2: Validate Recognition
  if (!geminiResult || !geminiResult.recognized || geminiResult.diagramType === 'unrecognized') {
    return {
      success: false,
      recognized: false,
      error: 'Unable to recognize this diagram.',
      message: geminiResult?.reason || 'Unable to recognize this diagram.',
    };
  }

  const confidence = Number(geminiResult.confidence);
  const secondConfidence = Number(geminiResult.secondChoiceConfidence);
  if (!Number.isFinite(confidence) || confidence < 0.8 || confidence > 1 ||
      (geminiResult.secondChoice && Number.isFinite(secondConfidence) && confidence - secondConfidence < 0.1)) {
    return {
      success: false,
      recognized: false,
      error: 'Recognition uncertain. Please capture a clearer view of the apparatus.',
      message: geminiResult.reason || 'The diagram could not be distinguished reliably.',
    };
  }

  const diagramType = String(geminiResult.diagramType);
  const catalogEntry = PHYSICS_CATALOG[diagramType];

  if (!catalogEntry) {
    return {
      success: false,
      recognized: false,
      error: 'Unable to recognize this diagram.',
    };
  }

  // Step 3 & 4: Search Available 3D Models and Verify Match
  // Compare detected object against verified 3D assets in repository
  const verifiedModel = VERIFIED_3D_MODELS[diagramType];
  const hasVerified3DModel = Boolean(verifiedModel && catalogEntry.has3DModel);

  const totalDurationMs = Date.now() - startTime;

  // Return structured, verified payload
  return {
    success: true,
    recognized: true,
    diagramId: catalogEntry.diagramId,
    name: catalogEntry.name,
    title: catalogEntry.title,
    chapter: catalogEntry.chapter,
    board: catalogEntry.board,
    confidence,
    recognitionSource: 'Gemini',
    recognitionMs: totalDurationMs,
    secondChoice: geminiResult.secondChoice || null,
    secondChoiceConfidence: Number.isFinite(secondConfidence) ? secondConfidence : null,
    components: geminiResult.detectedComponents?.length
      ? geminiResult.detectedComponents
      : catalogEntry.defaultComponents,
    principle: geminiResult.principle || catalogEntry.principle,
    formula: geminiResult.formula || catalogEntry.formula,
    has3DModel: hasVerified3DModel,
    modelKey: hasVerified3DModel ? verifiedModel.modelKey : null,
    modelName: hasVerified3DModel ? verifiedModel.modelName : null,
    statusNotice: hasVerified3DModel
      ? 'Verified matching 3D model found and loaded.'
      : 'No matching 3D model available.',
    geminiReason: geminiResult.reason,
  };
}

// ═══════════════════════════════════════════════════════════════════════════════
// Exports
// ═══════════════════════════════════════════════════════════════════════════════

module.exports = {
  analyzeImageWithGemini,
  askPhysicsTutor,
  buildTutorPayload,
  getTutorModelList,
  processDiagramScan,
  VERIFIED_3D_MODELS,
  PHYSICS_CATALOG,
  // Exported for testing
  _testing: {
    analysisCache,
    cleanTutorReply,
    tutorCache,
    classifyError,
    calculateBackoffDelay,
    getModelList,
    getRetryConfig,
    isCircuitOpen,
    recordModelFailure,
    recordModelSuccess,
    modelCircuitBreaker,
    ERROR_CATEGORY,
    CIRCUIT_BREAKER_THRESHOLD,
    CIRCUIT_BREAKER_COOLDOWN_MS,
  },
};
