import { class10ModelSources } from './class10ModelSources';

// Only assets that depict the same apparatus as their diagram ID belong here.
// Keep IDs stable; a missing asset must resolve to null, never another model.
const class9ModelSources = {
  'micrometer': require('../../AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb'),
};

export const diagramModelSources = { ...class9ModelSources, ...class10ModelSources };

// These Class 9 apparatus are built from 3D geometry and projected by the
// existing interactive SVG renderer. They do not need GLB assets.
export const class9ProceduralModelIds = [
  'vernier',
  'inclined-plane',
  'free-fall',
  'limiting-friction',
  'rolling-friction',
  'principle-of-moments',
  'force-table',
  'simple-pendulum',
  'helical-spring',
  'archimedes-principle',
  'syringe-density',
  'calorimeter',
  'heating-curve',
];

export function isProceduralDiagramModel(diagramId) {
  return class9ProceduralModelIds.includes(String(diagramId));
}

export function getDiagramModelSource(diagramId) {
  return Object.prototype.hasOwnProperty.call(diagramModelSources, diagramId)
    ? diagramModelSources[diagramId]
    : null;
}

export function hasRenderableDiagramModel(diagramId) {
  return isProceduralDiagramModel(diagramId) || Boolean(getDiagramModelSource(diagramId));
}
