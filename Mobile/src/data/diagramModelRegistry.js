import { class10ModelSources } from './class10ModelSources';

// Only assets that depict the same apparatus as their diagram ID belong here.
// Keep IDs stable; a missing asset must resolve to null, never another model.
const class9ModelSources = {
  'micrometer': require('../../AR_MODE/Assets/Model/micrometer_screw_gauge_v2.glb'),
};

export const diagramModelSources = { ...class9ModelSources, ...class10ModelSources };

export function getDiagramModelSource(diagramId) {
  return Object.prototype.hasOwnProperty.call(diagramModelSources, diagramId)
    ? diagramModelSources[diagramId]
    : null;
}
