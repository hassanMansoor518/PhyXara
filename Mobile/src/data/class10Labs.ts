/** Class X practical journal, PDF pages 8–33 in docs/class-10. No measured readings are supplied by the book. */
export type Class10Lab = {
  number: number;
  title: string;
  description: string;
  pages: string;
  diagramPage: number;
  target: string;
  aim: string;
  objectives: string[];
  apparatus: string;
  theory: string;
  formula: string;
  steps: string[];
  observations: string[];
  result: string;
  precautions: string[];
  readings: [label: string, unit: string][];
  calculate?: (values: number[]) => [label: string, value: number, unit: string][];
};

const positive = (value: number) => {
  if (!Number.isFinite(value) || value <= 0) throw new Error('Enter a positive measured value.');
  return value;
};
const angle = (value: number) => {
  if (!Number.isFinite(value) || value <= 0 || value >= 90) throw new Error('Enter an angle between 0° and 90°.');
  return value * Math.PI / 180;
};

export const class10Labs: Class10Lab[] = [
  {
    number: 1, title: 'Refraction through a glass slab', description: 'Trace an incident and emergent ray and measure lateral displacement.',
    pages: '8–10', diagramPage: 9, target: 'glass_slab_refraction_no_watermark',
    aim: 'Trace the path of a light ray through a rectangular glass slab.',
    objectives: ['Measure angles of incidence and refraction.', 'Determine the refractive index from sin i / sin r.', 'Observe lateral displacement of the emergent ray.'],
    apparatus: 'Drawing board, paper, board pins, rectangular glass slab, protractor, scale and pencil.',
    theory: 'The ray bends toward the normal when entering glass and away from it when leaving. The emergent ray is parallel to the incident ray but laterally displaced.',
    formula: 'n = sin i / sin r; lateral displacement = CP',
    steps: ['Secure paper and outline the slab EFGH.', 'Draw an incident ray at 40° to the normal and place two pins at least 5 cm apart.', 'Look through the opposite face and align two more pins with the first pair.', 'Join the pin marks to trace the refracted and emergent rays.', 'Measure i, r and the perpendicular lateral displacement CP.', 'Repeat at 50° and 60°.'],
    observations: ['Angle of incidence i (40°, 50°, 60°)', 'Angle of refraction r', 'sin i', 'sin r', 'Refractive index n', 'Lateral displacement CP'],
    result: 'The ratio sin i / sin r is approximately constant; Snell’s law is verified.',
    precautions: ['Keep each pin pair at least 5 cm apart.', 'Keep pins vertical and mark their positions carefully.'],
    readings: [['Angle of incidence i', '°'], ['Angle of refraction r', '°']],
    calculate: ([i, r]) => [['Refractive index of glass', Math.sin(angle(i)) / Math.sin(angle(r)), '']],
  },
  {
    number: 2, title: 'Refractive index of water using a concave mirror', description: 'Compare real and apparent centres of curvature by removing parallax.',
    pages: '11–12', diagramPage: 11, target: 'referencematerial_14',
    aim: 'Find the refractive index of water using a concave mirror.',
    objectives: ['Find the needle position without water.', 'Find its apparent position with a thin film of water.', 'Compare distances OC and OA.'],
    apparatus: 'Large focal length concave mirror, metre rod, stand, knitting needle, sharp pointed needle and set square.',
    theory: 'A water film changes the apparent position of the mirror’s centre of curvature. At each position, adjust the needle until its image shows no parallax.',
    formula: 'n = OC / OA',
    steps: ['Measure the needle length for index correction and estimate the mirror focal length.', 'Mount the concave mirror horizontally with its main axis vertical.', 'Adjust the needle until its tip and image have no parallax; measure OC.', 'Add a thin film of water and remove parallax again; measure OA.', 'Repeat and compare the corrected distances.'],
    observations: ['Mirror pole position O', 'Needle position without water C', 'Needle position with water A', 'Distances OC and OA', 'Refractive index OC / OA'],
    result: 'The measured ratio OC / OA gives the refractive index of water.',
    precautions: ['Keep the mirror horizontal and its main axis vertical.', 'Use a thin water film and read distances carefully.', 'Keep the needle tip well lit.'],
    readings: [['Distance OC', 'cm'], ['Distance OA', 'cm']],
    calculate: ([oc, oa]) => [['Refractive index of water', positive(oc) / positive(oa), '']],
  },
  {
    number: 3, title: 'Critical angle of glass', description: 'Observe grazing refraction and total internal reflection.',
    pages: '13–14', diagramPage: 14, target: 'prism_total_reflection_no_watermark',
    aim: 'Determine the critical angle of glass using a semicircular slab and ray box or prism.',
    objectives: ['Observe the refracted ray as internal incidence increases.', 'Identify the angle where refraction reaches 90°.', 'Find a mean critical angle from repeated trials.'],
    apparatus: 'Semicircular glass slab, ray box or laser light, single-slit slide, 12 V power supply, ruler, pencil, protractor, paper, drawing board and thumb pins.',
    theory: 'Light passing from glass into air bends away from the normal. At the critical angle the refracted ray grazes the surface; above it total internal reflection occurs.',
    formula: 'Critical angle C = internal angle of incidence when refraction angle is 90°; mean C = sum of trials / trial count',
    steps: ['Secure paper and trace the boundary of the semicircular slab.', 'Draw a normal through the centre and adjust the ray box to a single ray.', 'Pass the ray into the slab and slowly rotate the slab to increase internal incidence.', 'Observe when the refracted ray just grazes the surface.', 'Remove the slab and measure the critical angle.', 'Repeat four more times and find the mean.'],
    observations: ['Critical angle C for five trials', 'Mean critical angle'],
    result: 'The mean of five measured angles is the critical angle of the glass slab.',
    precautions: ['Use a narrow ray and keep the slab aligned with its traced boundary.', 'Read each angle from the normal with the protractor.'],
    readings: [['Critical angle, trial 1', '°'], ['Critical angle, trial 2', '°'], ['Critical angle, trial 3', '°'], ['Critical angle, trial 4', '°'], ['Critical angle, trial 5', '°']],
    calculate: values => [['Mean critical angle', values.reduce((sum, value) => sum + angle(value) * 180 / Math.PI, 0) / values.length, '°']],
  },
  {
    number: 4, title: 'Ray path and angle of deviation through a prism', description: 'Trace a light ray through a glass prism and measure its deviation.',
    pages: '15–16', diagramPage: 15, target: 'prism_diagram_enhanced',
    aim: 'Trace the path of a light ray through a glass prism and measure its angle of deviation.',
    objectives: ['Trace incident and emergent rays with pins.', 'Draw normals at the two faces.', 'Measure and average the deviation angle.'],
    apparatus: 'Glass prism, pencil, drawing board, rubber, common pins, metre rod, drawing pins, protractor, white paper and monochromatic light source.',
    theory: 'Refraction at the two prism faces changes the direction of the ray. The angle between the forward incident ray and backward extended emergent ray is the deviation.',
    formula: 'Mean deviation = sum of measured deviations / number of trials',
    steps: ['Fix paper to the board and trace the prism with its base toward you.', 'Place two pins along an incident line; align two more pins with their images through the other prism face.', 'Remove the prism and join the pin marks to trace the ray path.', 'Draw normals at entry and exit and extend the incident and emergent rays.', 'Measure the angle of deviation with a protractor.', 'Repeat three times and average.'],
    observations: ['Angle of incidence', 'Angle of refraction', 'Angle of deviation for three trials'],
    result: 'The angle between the incident and emergent directions is the measured angle of deviation.',
    precautions: ['Clean the prism and do not move it while tracing.', 'Keep pins vertical and at least 5 cm apart.', 'Keep the prism base toward you.'],
    readings: [['Deviation, trial 1', '°'], ['Deviation, trial 2', '°'], ['Deviation, trial 3', '°']],
    calculate: values => [['Mean deviation', values.reduce((sum, value) => sum + angle(value) * 180 / Math.PI, 0) / values.length, '°']],
  },
  {
    number: 5, title: 'Convex lens focal length by parallax', description: 'Locate the image needle and calculate focal length from object and image distances.',
    pages: '17–18', diagramPage: 17, target: 'referencematerial_16',
    aim: 'Find the focal length of a convex lens by the parallax method.',
    objectives: ['Align object needle, lens and image needle.', 'Remove parallax between the image and image needle.', 'Measure p and q and calculate f.'],
    apparatus: 'Convex lens, optical bench, metre rod, lens upright, two needle uprights, pencil and paper.',
    theory: 'A convex lens forms a real inverted image of an object beyond its focus. When the search pin and image do not shift relative to each other, they are in the same plane.',
    formula: 'f = pq / (p + q)',
    steps: ['Estimate focal length with a distant object and account for index corrections.', 'Set the object needle, convex lens and image needle upright on the optical bench.', 'Move the image needle until there is no parallax with the inverted image.', 'Measure object distance p and image distance q.', 'Repeat after repositioning the uprights.'],
    observations: ['Object needle position O', 'Lens position L', 'Image needle position I', 'Object distance p', 'Image distance q', 'Focal length f'],
    result: 'The focal length is obtained from the measured p and q for each trial.',
    precautions: ['Clean the lens and keep all uprights vertical.', 'Remove parallax from top to bottom.', 'Keep the object and image needles sufficiently far apart.'],
    readings: [['Object distance p', 'cm'], ['Image distance q', 'cm']],
    calculate: ([p, q]) => [['Focal length', positive(p) * positive(q) / (p + q), 'cm']],
  },
  {
    number: 6, title: 'Astronomical telescope', description: 'Set up an objective and eyepiece to view a distant object.',
    pages: '19–20', diagramPage: 19, target: 'referencematerial_17',
    aim: 'Set up an astronomical telescope.',
    objectives: ['Form a real inverted image with the objective.', 'Magnify it with the eyepiece.', 'Compare objective and eyepiece focal lengths.'],
    apparatus: 'Long focal length objective lens, short focal length eyepiece lens, screen with arrow, stands and needle.',
    theory: 'The long focus objective forms a real inverted image of a distant object. The short focus eyepiece magnifies this intermediate image into a virtual image.',
    formula: 'Magnifying power M = fₒ / fₑ',
    steps: ['Mount an arrow screen as the object and align the long focus objective with it.', 'Locate the real inverted image and remove parallax with a needle.', 'Place the short focus eyepiece near that image and adjust for a clear enlarged view.', 'Compare the focal lengths to find magnifying power.'],
    observations: ['Objective focal length fₒ', 'Eyepiece focal length fₑ', 'Image appears inverted and enlarged'],
    result: 'An inverted enlarged image is observed through the eyepiece.',
    precautions: ['Use an objective with a longer focal length than the eyepiece.', 'Keep the objective and eyepiece on the same axis.'],
    readings: [['Objective focal length', 'cm'], ['Eyepiece focal length', 'cm']],
    calculate: ([fo, fe]) => [['Magnifying power', positive(fo) / positive(fe), '×']],
  },
  {
    number: 7, title: 'Compound microscope', description: 'Set up objective and eyepiece to observe an enlarged image.',
    pages: '21–22', diagramPage: 21, target: 'referencematerial_18',
    aim: 'Set up a compound microscope.',
    objectives: ['Make a real enlarged intermediate image with the objective.', 'View it through an eyepiece.', 'Observe the final enlarged inverted image.'],
    apparatus: 'Short focal length objective lens, eyepiece lens, small arrow on paper, screen, stands and needle.',
    theory: 'The objective forms an enlarged real image of a nearby small object. The eyepiece further magnifies that intermediate image.',
    formula: 'The journal gives no numerical formula for this setup; observe the intermediate and final images.',
    steps: ['Fix a small arrow on a screen as the object.', 'Place the short focus objective just beyond its focal distance from the object.', 'Locate the enlarged intermediate image and remove parallax with a needle.', 'Place the eyepiece so the intermediate image is within its focal length.', 'Focus until the enlarged inverted final image is clear.'],
    observations: ['Position of object and objective', 'Real enlarged intermediate image', 'Enlarged inverted final image'],
    result: 'The microscope produces an enlarged inverted view of the small object.',
    precautions: ['Keep the objective and eyepiece on the same axis.', 'Place the intermediate image within the focal length of the eyepiece.'],
    readings: [],
  },
  {
    number: 8, title: "Ohm's law using a wire conductor", description: 'Measure voltage and current to verify constant resistance.',
    pages: '23–24', diagramPage: 23, target: 'referencematerial_19',
    aim: "Verify Ohm's law using a conducting wire.",
    objectives: ['Measure voltage across the wire.', 'Measure current through the wire.', 'Check whether V / I stays constant across trials.'],
    apparatus: 'Battery, ammeter, voltmeter, rheostat, conducting wire and key.',
    theory: 'At constant temperature, current through a conductor is proportional to the potential difference across it. The constant ratio V / I is resistance.',
    formula: 'V = IR; R = V / I',
    steps: ['Connect battery, ammeter, wire, rheostat and key in series.', 'Connect the voltmeter in parallel across the wire.', 'Close the key and adjust the rheostat.', 'Record the ammeter current I and voltmeter voltage V.', 'Repeat at several currents and compare V / I.'],
    observations: ['Ammeter reading I (A)', 'Voltmeter reading V (V)', 'Resistance R = V / I (Ω) for five trials'],
    result: 'If the ratio V / I stays constant, Ohm’s law is verified.',
    precautions: ['Keep connections tight and meters correctly connected.', 'Do not leave current flowing for long, to reduce heating.', 'Stay within the meters’ ratings.'],
    readings: [['Voltmeter reading V', 'V'], ['Ammeter reading I', 'A']],
    calculate: ([v, i]) => [['Resistance', positive(v) / positive(i), 'Ω']],
  },
  {
    number: 9, title: 'Resistors in series', description: 'Measure separate and combined resistances in a series circuit.',
    pages: '25–27', diagramPage: 26, target: 'referencematerial_20',
    aim: 'Study resistors connected in series.',
    objectives: ['Measure each resistance from V / I.', 'Measure the combined resistance.', 'Compare it with the sum of individual resistances.'],
    apparatus: 'Voltmeter, ammeter, rheostat, key, connecting wires, power supply and resistors.',
    theory: 'In series there is one current path. The current is the same through each resistor and the total voltage is shared between them.',
    formula: 'Rₛ = R₁ + R₂; R = V / I',
    steps: ['Connect the resistors, ammeter, rheostat, supply and key in one path.', 'Connect the voltmeter across each resistor in turn.', 'Close the key briefly and record V and I for each.', 'Measure voltage and current across the combined resistors.', 'Compare the measured combined resistance with R₁ + R₂.'],
    observations: ['R₁: voltage, current and V / I', 'R₂: voltage, current and V / I', 'Combination: voltage, current and V / I'],
    result: 'The combined series resistance should equal R₁ + R₂.',
    precautions: ['Connect meters with correct polarity.', 'Open the key between readings.'],
    readings: [['Resistance R₁', 'Ω'], ['Resistance R₂', 'Ω'], ['Measured combined resistance', 'Ω']],
    calculate: ([r1, r2, measured]) => [['Predicted series resistance', positive(r1) + positive(r2), 'Ω'], ['Difference from measured', measured - (r1 + r2), 'Ω']],
  },
  {
    number: 10, title: 'Resistors in parallel', description: 'Study current splitting and equivalent resistance in parallel branches.',
    pages: '28–29', diagramPage: 28, target: 'parallel_circuit_no_watermark',
    aim: 'Study resistors connected in a parallel circuit.',
    objectives: ['Observe common branch voltage.', 'Compare branch currents with total current.', 'Find equivalent resistance.'],
    apparatus: 'Voltmeter, ammeter, rheostat, key, connecting wires, power supply and resistors.',
    theory: 'Parallel branches share the same voltage. Total current is the sum of branch currents, and reciprocal resistances add.',
    formula: 'I = I₁ + I₂ + I₃; 1/Rₚ = 1/R₁ + 1/R₂ + 1/R₃',
    steps: ['Connect resistors across the same supply terminals and keep the key open.', 'Connect the voltmeter across a branch and set the rheostat.', 'Close the key briefly and record voltage and current.', 'Measure the other branches and total current.', 'Compare the measured equivalent resistance with the reciprocal formula.'],
    observations: ['Branch voltage and current', 'Total source current', 'Each R = V / I', 'Equivalent resistance Rₚ'],
    result: 'A parallel combination draws more total current than an individual branch at the same voltage.',
    precautions: ['Connect the voltmeter in parallel and ammeter in series for each reading.', 'Open the key between readings.'],
    readings: [['Resistance R₁', 'Ω'], ['Resistance R₂', 'Ω'], ['Resistance R₃', 'Ω']],
    calculate: ([r1, r2, r3]) => [['Equivalent parallel resistance', 1 / (1 / positive(r1) + 1 / positive(r2) + 1 / positive(r3)), 'Ω']],
  },
  {
    number: 11, title: 'Galvanometer resistance by half deflection', description: 'Use a shunt to halve galvanometer deflection and calculate its resistance.',
    pages: '30–31', diagramPage: 30, target: 'referencematerial_22',
    aim: 'Determine galvanometer resistance by the half deflection method.',
    objectives: ['Set an initial galvanometer deflection with series resistance R.', 'Choose shunt S to halve the deflection.', 'Calculate galvanometer resistance G.'],
    apparatus: 'Galvanometer, voltmeter, battery, resistance boxes, two one-way keys, rheostat, screw gauge, metre scale, ammeter, connecting wires and sand paper.',
    theory: 'A shunt provides a second path for current. When it reduces galvanometer deflection to half, the book calculates its resistance from the series and shunt resistances.',
    formula: 'G = RS / (R − S); figure of merit K = E / [(R + G)Q]',
    steps: ['Connect the resistance box R in series with the galvanometer.', 'Close the main key and adjust R for a clear initial deflection Q.', 'Close the shunt key and adjust S until deflection is Q / 2.', 'Record R and S and calculate G.', 'Repeat with different R values.'],
    observations: ['Series resistance R', 'Initial deflection Q', 'Shunt resistance S at half deflection', 'Galvanometer resistance G'],
    result: 'The measured series and shunt resistances give G = RS / (R − S).',
    precautions: ['Keep all connections neat and tight.', 'Keep the cell emf constant.'],
    readings: [['Series resistance R', 'Ω'], ['Shunt resistance S', 'Ω']],
    calculate: ([r, s]) => { positive(r); positive(s); if (r <= s) throw new Error('Series resistance R must exceed shunt S.'); return [['Galvanometer resistance', r * s / (r - s), 'Ω']]; },
  },
  {
    number: 12, title: 'Magnetic field of a bar magnet', description: 'Use a compass to trace the magnetic field around a bar magnet.',
    pages: '32–33', diagramPage: 33, target: 'referencematerial_24',
    aim: 'Trace the magnetic field using a bar magnet.',
    objectives: ['Mark successive compass directions.', 'Join the marks to draw field lines.', 'Identify the outside direction from north to south.'],
    apparatus: 'Bar magnet, white paper, pencil or pen and compass.',
    theory: 'The compass needle aligns with the local magnetic field. Repeated positions trace field lines around the magnet.',
    formula: 'Outside the bar magnet, field-line direction is N → S.',
    steps: ['Place the magnet on paper and trace its outline.', 'Place a compass near one pole and mark the needle direction.', 'Move its base to the previous mark and mark the new tip direction.', 'Continue to the other pole and join the dots.', 'Repeat from different starting positions around both poles.'],
    observations: ['Compass directions near each pole', 'Shape and direction of traced field lines'],
    result: 'Outside the magnet, the field lines run from the north pole toward the south pole.',
    precautions: ['Trace the magnet outline so it can be returned to the same position if bumped.', 'Mark each compass direction before moving the compass to the next point.'],
    readings: [],
  },
];

export const class10PracticalId = (number: number) => 100 + number;
export const class10LabFromId = (id: number) => class10Labs[id - 101];
