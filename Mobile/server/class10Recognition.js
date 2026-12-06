// The Class 10 IDs match class10PracticalId(number) in the mobile curriculum.
// Visual cues distinguish these experiments from the existing Class 9 categories.
const CLASS10_DIAGRAMS = [
  ['101', 'Refraction through a glass slab', 'Rectangular glass slab on a drawing board with four optical pins and incident, refracted, and emergent rays.', 'Glass slab, optical pins, drawing board, ruler'],
  ['102', 'Refractive index of water using a concave mirror', 'Horizontal concave mirror or water dish with a vertical needle and stand for the no-parallax measurement; no swinging pendulum bob.', 'Concave mirror, water, vertical needle, stand'],
  ['103', 'Critical angle of glass', 'Glass prism or slab with a ray box, one internal light path, a surface normal and a large angle arc or protractor. The rendered reference has NO four upright optical pins. Even with a triangular prism, classify the critical-angle setup as 103.', 'Glass slab, ray box, normal, protractor'],
  ['104', 'Ray path and angle of deviation through a prism', 'Triangular glass prism on a board with FOUR upright optical pins (two on each side), a red incident ray and a blue emergent ray. The four pins distinguish it from critical-angle setup 103.', 'Triangular prism, optical pins, drawing board'],
  ['105', 'Convex lens focal length by parallax', 'Single convex lens on an optical bench between an object needle and an image needle.', 'Convex lens, optical bench, object and image needles'],
  ['106', 'Astronomical telescope', 'Objective and eyepiece lenses on an optical rail with parallel distant-object rays and a common focal plane.', 'Objective lens, eyepiece lens, optical rail'],
  ['107', 'Compound microscope', 'Microscope objective, eyepiece, specimen stage, body tube and magnified-image ray path.', 'Objective, eyepiece, specimen stage, body tube'],
  ['108', "Ohm's law using a wire conductor", 'A rendered apparatus OR a printed textbook schematic labelled Verify Ohm’s Law: DC source, switch, rheostat and ammeter in series with ONE wire conductor or resistor; voltmeter across it. Do not classify two beige fixed resistors as this experiment.', 'DC source, switch, rheostat, ammeter, voltmeter, resistor'],
  ['109', 'Resistors in series', 'TWO distinct beige cylindrical fixed resistors with colored bands, wired end-to-end in one current path between electrical meters. The pair distinguishes it from single-conductor Ohm law setup 108.', 'Series resistors, battery, ammeter, voltmeter'],
  ['110', 'Resistors in parallel', 'Two or more resistors on distinct parallel branches between common junctions, with electrical meters.', 'Parallel resistors, battery, ammeter, voltmeter'],
  ['111', 'Galvanometer resistance by half deflection', 'Galvanometer with a shunt resistance and two keys or switches for half-deflection measurement.', 'Galvanometer, shunt, resistance box, battery, keys'],
  ['112', 'Magnetic field of a bar magnet', 'Red and blue north/south bar magnet, plotting compass, and curved magnetic field lines.', 'Bar magnet, plotting compass, field lines'],
].map(([diagramId, name, visualCue, components]) => ({
  diagramId, name, visualCue, defaultComponents: components.split(', '),
}));

module.exports = { CLASS10_DIAGRAMS };
