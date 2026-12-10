/**
 * Class XII practical journal (Sindh Board), scan supplied as 39 PDF pages; images in assets/class12/pages.
 * The scan skips printed pages, so only the experiments below appear. `number` is the printed experiment
 * number; `pages` is the printed range; `diagramPage` is the PDF page. `sampleReadings` are the values
 * handwritten in the journal, kept as written (including the journal's own slips, noted inline).
 */
export type Class12Lab = {
  number: number;
  title: string;
  description: string;
  pages: string;
  diagramPage: number;
  aim: string;
  objectives: string[];
  apparatus: string;
  theory: string;
  formula: string;
  steps: string[];
  observations: string[];
  result: string;
  precautions: string[];
  sourcesOfError: string[];
  sampleReadings: string;
  readings: [label: string, unit: string][];
  calculate?: (values: number[]) => [label: string, value: number, unit: string][];
};

const positive = (value: number) => {
  if (!Number.isFinite(value) || value <= 0) throw new Error('Enter a positive measured value.');
  return value;
};

export const class12Labs: Class12Lab[] = [
  {
    number: 1, title: 'Newton’s law of cooling', description: 'Record the cooling of hot water every minute, plot the cooling curve and show that the cooling constant stays the same.',
    pages: '1–4', diagramPage: 1,
    aim: 'Verify Newton’s law of cooling.',
    objectives: ['Note down the least count of thermometer.', 'Note down the room temperature.', 'Starting from 70°C, tabulate the fall of temperature Tₕ of a hot body (water) for every minute up to 20 minutes.', 'Plot a graph (cooling curve) between time t (along x-axis) and temperature Tₕ (along y-axis).', 'Mark one minute intervals at the 5th, 10th, 15th and 20th minutes; read the initial and final temperature of each and calculate the fall of temperature in one minute.', 'Calculate the cooling constant for these intervals.', 'Write down the results in standard form.'],
    apparatus: 'Calorimeter, half-degree centigrade thermometer, stop-watch, vertical stand, beaker and hot water (up to 80°C).',
    theory: 'The rate of loss of heat of a hot body is proportional to the difference between its temperature and that of its surroundings. So the fall of temperature per minute divided by (mean temperature − room temperature) is a constant, the cooling constant. The law holds for a temperature difference of about 40°C in still air; the smaller the difference, the better it holds.',
    formula: 'Cooling constant k = fall of temperature in the interval / (mean temperature − room temperature)',
    steps: ['Note the least count of the thermometer and the room temperature Tᵣ.', 'Fill the calorimeter with hot water (up to 80°C), fit the lid, and set the thermometer and stirrer through it, held by the stand.', 'Stir gently; when the temperature reaches 70°C, start the stop-watch.', 'Record Tₕ every minute up to 20 minutes, stirring gently throughout.', 'Tabulate the fall in each minute (Tₙ − Tₙ₋₁), the difference (Tₕ − Tᵣ) and 100 × log(Tₕ − Tᵣ).', 'Plot Tₕ against t (cooling curve) and log(Tₕ − Tᵣ) against t.', 'For the 5th, 10th, 15th and 20th minutes, find the fall in one minute and calculate the cooling constant.'],
    observations: ['Least count of thermometer', 'Room temperature Tᵣ', 'Time t (minutes)', 'Temperature Tₕ (°C)', 'Fall of temperature in the minute Tₙ − Tₙ₋₁', 'Difference of temperature Tₕ − Tᵣ (°C)', '100 × log(Tₕ − Tᵣ)'],
    result: 'Temperature falls rapidly when the temperature difference is large and slowly when it is small, and the cooling constant is the same within experimental error (0.013, 0.014, 0.015 and 0.016 min⁻¹); Newton’s law of cooling is verified.',
    precautions: ['Stir the water gently for uniform cooling.', 'Do not place the calorimeter on a good conductor of heat.', 'The temperature of the surroundings must not change suddenly.', 'Use a thermometer with a least count of 0.5°C or better.', 'Read the thermometer normally (eye level).'],
    sourcesOfError: ['Change in temperature of the surroundings.', 'The blow of air is not constant.', 'The least count of the thermometer is large.', 'Error in reading the thermometer.', 'Human error.'],
    sampleReadings: 'Least count 0.5°C; room temperature 30°C. Tₕ from t = 0 to 20 min: 70, 69.5, 69 … 60.5, 60 (0.5°C each minute). Cooling constants: 5th min 0.5 / ((68 + 67.5)/2 − 30) = 0.013; 10th 0.5 / ((64.5 + 64)/2 − 30) = 0.014; 15th 0.5 / ((62 + 61.5)/2 − 30) = 0.015; 20th 0.5 / ((59.5 + 59)/2 − 30) = 0.016 min⁻¹. Graph scale x: 1 div = 0.5 min, y: 1 div = 0.5°C.',
    readings: [['Initial temperature of interval', '°C'], ['Final temperature of interval', '°C'], ['Room temperature', '°C']],
    calculate: ([t1, t2, tr]) => [['Cooling constant', positive(t1 - t2) / positive((t1 + t2) / 2 - tr), 'min⁻¹']],
  },
  {
    number: 4, title: 'Specific heat of a solid by method of mixture', description: 'Drop a heated solid bob into a calorimeter of water and find its specific heat from the temperature change.',
    pages: '19–21', diagramPage: 21,
    aim: 'Determine the specific heat capacity of a given solid by the method of mixture (the journal’s printed aim says “liquid … Regnault’s apparatus”).',
    objectives: ['Note down the least count of thermometer.', 'Measure the masses of solid bob, calorimeter and calorimeter + water.', 'Note down the initial temperature of water.', 'Note down the temperature of the heated solid bob.', 'Note down the final temperature of the mixture.', 'Calculate the specific heat capacity.', 'Write down the result with proper unit.'],
    apparatus: 'Calorimeter with stirrer, solid bob, vertical stand, two half-degree thermometers, beaker with water, tripod stand, Bunsen burner, physical balance and weight box.',
    theory: 'The hot bob gives up heat to the cooler calorimeter and water until all reach a common temperature. Heat lost by the bob equals heat gained by the calorimeter and water: m_b C_b (T₁ − T₃) = (m_c C_c + m_w C_w)(T₃ − T₂).',
    formula: 'C_b = (m_c C_c + m_w C_w)(T₃ − T₂) / [m_b (T₁ − T₃)]; C_c = 0.1 cal/g °C, C_w = 1 cal/g °C',
    steps: ['Weigh the solid bob (m_b) and the empty calorimeter with stirrer (m_c).', 'Pour water into the calorimeter, weigh again (M) and find m_w = M − m_c.', 'Note the initial water temperature T₂.', 'Hang the bob in boiling water until it reaches a steady temperature T₁.', 'Quickly transfer the bob into the calorimeter, stir, and note the final steady temperature T₃.', 'Calculate C_b.'],
    observations: ['Mass of solid bob m_b', 'Mass of calorimeter + stirrer m_c', 'Mass of calorimeter + stirrer + water M', 'Mass of water m_w = M − m_c', 'Temperature of heated bob T₁', 'Initial temperature of water T₂', 'Final temperature of mixture T₃'],
    result: 'The specific heat of the given solid bob is found to be 0.056 cal/g °C.',
    precautions: ['Polish the outer surface of the calorimeter.', 'Keep the calorimeter away from the burner.', 'Transfer the heated bob into the calorimeter quickly.', 'Read the thermometer normally (eye level).', 'Use at least a half-degree centigrade thermometer.'],
    sourcesOfError: ['Heat is lost while transferring the bob from the beaker to the calorimeter.', 'The least count of the thermometer is large.', 'Error in reading the thermometer.', 'Human error.'],
    sampleReadings: 'Two overwritten sets. First: m_b = 10 g, m_c = 39.2 g, M = 70.5 g, m_w = 31.3 g, T₁ = 100°C, T₂ = 30°C, T₃ = 33°C; C_b = (39.2×0.1 + 31.3×1)(33 − 30) / [10(100 − 33)]. Second: m_b = 36 g, m_c = 138 g, M = 245 g, m_w = 107 g, T₁ = 100°C, T₃ = 95°C. Result line: 0.056 cal/g °C; percentage error written as 5 %.',
    readings: [['Mass of calorimeter + stirrer m_c', 'g'], ['Mass of water m_w', 'g'], ['Mass of solid bob m_b', 'g'], ['Temperature of heated bob T₁', '°C'], ['Initial temperature of water T₂', '°C'], ['Final temperature T₃', '°C']],
    calculate: ([mc, mw, mb, t1, t2, t3]) => [['Specific heat of bob', (positive(mc) * 0.1 + positive(mw)) * positive(t3 - t2) / (positive(mb) * positive(t1 - t3)), 'cal/g °C']],
  },
  {
    number: 5, title: 'Mechanical equivalent of heat (J)', description: 'Heat water electrically and compare the electrical energy supplied with the heat gained to find J.',
    pages: '22–25', diagramPage: 24,
    aim: 'Determine the mechanical equivalent of heat J by electrical method.',
    objectives: ['Note down the least count of thermometer.', 'Measure the masses of calorimeter and calorimeter + water.', 'Note down the initial temperature of water.', 'Draw the circuit diagram indicating the direction of conventional current.', 'Pass a constant current at the applied voltage for 16 minutes.', 'Note down the final temperature of water.', 'Calculate the value of J.', 'Write down the result with proper unit.'],
    apparatus: 'Electrical calorimeter, thermometers, voltmeter, ammeter, rheostat, one-way key, stop watch, physical balance, connecting wire and power supply (variable 0–9 V with ammeter and voltmeter).',
    theory: 'Electrical energy VIt (joules) in the heating coil becomes heat (m_c C_c + m_w C_w)(T₂ − T₁) (calories) in the calorimeter and water. Their ratio is the mechanical equivalent of heat, J ≈ 4.2 J/cal.',
    formula: 'J = VIt / [(m_c C_c + m_w C_w)(T₂ − T₁)]',
    steps: ['Weigh the empty calorimeter with stirrer (m₁), then with water (M); find m_w = M − m₁.', 'Place the calorimeter in its insulation box, immerse the heating coil fully, and insert the thermometer and stirrer.', 'Connect power supply, key, rheostat, ammeter and coil in series with the voltmeter across the coil (Fig. 5.1).', 'Note T₁, switch on and keep the current constant with the rheostat.', 'Record time, temperature, voltage and current every 3 minutes while stirring gently.', 'Note T₂, take mean V and I, convert time to seconds and calculate J.'],
    observations: ['Least count of ammeter', 'Least count of voltmeter', 'Mass of calorimeter + stirrer m₁', 'Mass of calorimeter + stirrer + water M', 'Mass of water m_w', 'Time t (min)', 'Temperature (°C)', 'Voltage V', 'Current I (A)', 'Initial temperature T₁', 'Final temperature T₂'],
    result: 'The value of J is found to be 4.22 J/cal.',
    precautions: ['Keep the heating coil completely immersed in water.', 'Stir the water gently throughout.', 'Turns of the heating coil should not touch.', 'Pass current only when the coil is immersed.', 'Do not exceed 8–10 V, to avoid electrolysis.'],
    sourcesOfError: ['Ends of connecting wires not rubbed clean.', 'The least count of the thermometer is large.', 'Error in reading the thermometer.', 'The terminals of the heating element are thick.', 'Human error.'],
    sampleReadings: 'Least counts 0.1 A and 0.1 V; m₁ = 27.5 g, M = 90.7 g, m_w = 68.2 g. Table (t min / °C / V / A): 0/32/1.2/2.0; 3/32/1.1/2.0; 6/33/1.1/2.0; 9/34/1.2/2.0; 12/35/1.2/2.0. Working: t = 720 s, mean V = 1.16 V, mean I = 1.0 A, T₁ = 32°C, T₂ = 35°C; J = 835.2 / 197.85 = 4.22 J/cal (the journal uses 65.2 g and I = 1.0 A here; (2.75 + 65.2) × 3 is actually 203.85, giving 4.10). Standard value 4.2 J/cal.',
    readings: [['Mean voltage V', 'V'], ['Mean current I', 'A'], ['Time t', 's'], ['Mass of calorimeter + stirrer m_c', 'g'], ['Mass of water m_w', 'g'], ['Initial temperature T₁', '°C'], ['Final temperature T₂', '°C']],
    calculate: ([v, i, t, mc, mw, t1, t2]) => [['Mechanical equivalent J', positive(v) * positive(i) * positive(t) / ((positive(mc) * 0.1 + positive(mw)) * positive(t2 - t1)), 'J/cal']],
  },
  {
    number: 6, title: 'Specific heat of water', description: 'Heat water electrically in a Joule’s calorimeter and calculate its specific heat from V, I, t and the temperature rise.',
    pages: '26–29', diagramPage: 28,
    aim: 'Determine the specific heat capacity of water by electrical method.',
    objectives: ['Note down the least count of thermometer.', 'Measure the masses of calorimeter and calorimeter + water.', 'Note down the initial temperature of water.', 'Draw the circuit diagram indicating the direction of conventional current.', 'Pass a constant current at the applied voltage for 16 minutes.', 'Note down the final temperature of water.', 'Calculate the specific heat of the liquid.', 'Write down the result with proper unit.'],
    apparatus: 'Electrical calorimeter with stirrer, power supply (variable 0–9 V with ammeter and voltmeter), ammeter, voltmeter, rheostat, one-way key, half-degree thermometer, beaker, physical balance, weight box, connecting wire and stop watch.',
    theory: 'Current through the heating coil turns electrical energy VIt into heat. Divided by J, this heat raises the water and calorimeter from T₁ to T₂: VIt / J = (m_w C_w + m_c C_c)(T₂ − T₁).',
    formula: 'C_w = (1/m_w) × [VIt / (J(T₂ − T₁)) − m_c C_c]; C_c = 0.1 cal/g °C, J = 4.2 J/cal',
    steps: ['Note the least counts of ammeter, voltmeter and thermometer.', 'Weigh the empty calorimeter with stirrer (m₁), then with water (M); find m_w = M − m₁.', 'Place the calorimeter in its insulation box with the coil fully immersed; fit lid, thermometer and stirrer.', 'Connect coil, key, power supply, rheostat and ammeter, with the voltmeter across the coil (Fig. 6.1).', 'Note T₁, close the key and start the stop watch.', 'Keep the current constant, stir gently, and record time, temperature, voltage and current every 3 minutes.', 'Switch off and record T₂ and total time t.', 'Calculate mean V and I, then C_w.'],
    observations: ['Least count of ammeter', 'Least count of voltmeter', 'Mass of calorimeter + stirrer m₁', 'Mass of calorimeter + stirrer + water M', 'Mass of water m_w', 'Time t (min)', 'Temperature (°C)', 'Voltage V', 'Current I (A)', 'Initial temperature T₁', 'Final temperature T₂'],
    result: 'Specific heat of water ≈ 1.005 cal/g °C (the journal writes 2.0053, but its own working gives 1.0053).',
    precautions: ['Keep the heating coil completely immersed in water.', 'Stir the water gently throughout.', 'Turns of the heating coil should not touch.', 'Pass current only when the coil is immersed.', 'Do not exceed 8–10 V, to avoid electrolysis.'],
    sourcesOfError: ['Ends of connecting wires not rubbed clean.', 'The least count of the thermometer is large.', 'Error in reading the thermometer.', 'The terminals of the heating element are thick.', 'Human error.'],
    sampleReadings: 'Least counts 0.1 A and 0.1 V; m₁ = 27.5 g, M = 90.7 g, m_w = 63.2 g. Table (t min / °C / V / A): 0/32/1.2/1.0; 3/32/1.1/1.0; 6/33/1.1/1.0; 9/34/1.1/1.0; 12/35/1.2/1.0. t = 720 s, mean V = 1.16 V, mean I = 1.0 A, T₁ = 32°C, T₂ = 35°C. Working: (1/63.2)(66.285 − 27.5×0.1) = 1.0053 cal/g °C.',
    readings: [['Mean voltage V', 'V'], ['Mean current I', 'A'], ['Time t', 's'], ['Mass of water m_w', 'g'], ['Mass of calorimeter + stirrer m_c', 'g'], ['Initial temperature T₁', '°C'], ['Final temperature T₂', '°C']],
    calculate: ([v, i, t, mw, mc, t1, t2]) => [['Specific heat of water', (positive(v) * positive(i) * positive(t) / (4.2 * positive(t2 - t1)) - positive(mc) * 0.1) / positive(mw), 'cal/g °C']],
  },
  {
    number: 7, title: 'Unknown resistance by meter bridge', description: 'Balance a meter bridge with the unknown resistance in each gap in turn and average the result.',
    pages: '30–33', diagramPage: 6,
    aim: 'Determine the resistance of the given wire using a meter bridge.',
    objectives: ['Draw the circuit diagram indicating the direction of conventional current.', 'Tabulate three no-deflection readings with the unknown resistance in the right-hand gap.', 'Tabulate three no-deflection readings with the unknown resistance in the left-hand gap.', 'Calculate the unknown resistance for both gaps.', 'Calculate the mean unknown resistance.', 'Write down the result with proper units.'],
    apparatus: 'Meter bridge, unknown resistance, resistance box, galvanometer, jockey, dry cell, one-way key and wires.',
    theory: 'The meter bridge works on the Wheatstone bridge principle. With unknown X in one gap and known R in the other, the jockey finds the null point where the galvanometer shows no deflection; then X / R = Lₓ / L_R. Keep the null point between 30 cm and 70 cm, where the bridge is most sensitive.',
    formula: 'X = Lₓ R / L_R; mean X = (X_L + X_R) / 2',
    steps: ['Connect X in the left gap and the resistance box R in the right gap, the cell and key across the wire ends A and C, and the galvanometer between B and the jockey (Fig. 7.2).', 'Take a resistance R, close the key and touch the jockey along the wire to find the null point.', 'Record Lₓ and L_R; repeat for three values of R.', 'Swap X and R between the gaps and take three more readings.', 'Calculate X for each reading, the means X_L and X_R, and the overall mean.'],
    observations: ['Known resistance R (Ω)', 'Length Lₓ (cm)', 'Length L_R (cm)', 'X_L = Lₓ R / L_R (Ω)', 'Mean X_L (Ω)', 'X_R = Lₓ R / L_R (Ω)', 'Mean X_R (Ω)'],
    result: 'The unknown resistance X is found to be 5.79 Ω.',
    precautions: ['Clean the ends of connecting wires with sandpaper.', 'Keep all connections tight.', 'Do not pass current for a long time.', 'Bring the null point between 30 cm and 70 cm of the wire.', 'Touch the jockey on the wire; do not press or slide it along the wire.'],
    sourcesOfError: ['Wire ends or connection points not clean.', 'The bridge wire may not be uniform.', 'The wire may not be exactly one metre long.', 'Resistance box plugs are loose.', 'Human error.'],
    sampleReadings: 'Left gap (R, Lₓ, L_R → X_L): 5, 46.1, 53.9 → 4.27; 7, 43.3, 56.7 → 5.34; 9, 40.1, 59.3 → 6.13; mean X_L = 5.26 Ω. Right gap: 5, 52.7, 47.3 → 5.57; 7, 46.3, 53.7 → 6.03; 9, 45, 55 → 7.36; mean X_R = 6.32 Ω. Mean X = 5.79 Ω.',
    readings: [['Known resistance R', 'Ω'], ['Length Lₓ', 'cm'], ['Length L_R', 'cm']],
    calculate: ([r, lx, lr]) => [['Unknown resistance X', positive(lx) * positive(r) / positive(lr), 'Ω']],
  },
  {
    number: 9, title: 'Galvanometer resistance by half deflection', description: 'Find a galvanometer’s internal resistance by halving its deflection with a shunt.',
    pages: '38–41', diagramPage: 32,
    aim: 'Determine the resistance of the given galvanometer by half deflection method.',
    objectives: ['Draw the circuit diagram indicating the direction of conventional current.', 'Take at least five observations in tabular form.', 'Calculate the resistance of the galvanometer.', 'Calculate the mean resistance of the galvanometer.', 'Write down the result with proper unit.'],
    apparatus: 'Galvanometer, high resistance box, low resistance box, dry cell, two one-way keys and connecting wire.',
    theory: 'A high resistance R in series with the galvanometer gives a deflection θ. A low shunt S across the galvanometer is adjusted until the deflection falls to θ/2; then G = RS / (R − S).',
    formula: 'G = RS / (R − S)',
    steps: ['Connect the 1.5 V cell, key K₁, high resistance box R and galvanometer in series, with the low resistance box S and key K₂ across the galvanometer (Fig. 9.1).', 'With K₂ open, close K₁ and adjust R for a large, even-numbered deflection θ.', 'Close K₂ and adjust S until the deflection becomes θ/2.', 'Record R, S, θ and θ/2.', 'Repeat for at least five values of R.', 'Calculate G for each set and take the mean.'],
    observations: ['High resistance R (Ω)', 'Shunt resistance S (Ω)', 'Deflection θ', 'Half deflection θ/2', 'G = RS / (R − S) (Ω)'],
    result: 'Internal resistance of the galvanometer by half deflection method = 102.538 Ω.',
    precautions: ['Clean the ends of connecting wires with sandpaper.', 'Keep all connections tight.', 'Keep the galvanometer deflection large.', 'Use an even-numbered deflection.'],
    sourcesOfError: ['Wire ends or connection points not clean.', 'Resistance box plugs are loose.', 'Battery potential difference may not be constant.', 'Box resistances may differ from their marked values.', 'Human error.'],
    sampleReadings: 'S = 100 Ω throughout. (R Ω, θ, θ/2, G Ω): 3500, 30, 15, 102.941; 3700, 28, 14, 102.777; 4000, 26, 13, 102.564; 4400, 24, 12, 102.325; 4900, 22, 11, 102.083. Mean G = 102.538 Ω.',
    readings: [['High resistance R', 'Ω'], ['Shunt resistance S', 'Ω']],
    calculate: ([r, s]) => [['Galvanometer resistance G', positive(r) * positive(s) / positive(r - s), 'Ω']],
  },
  {
    number: 10, title: 'Resistance of a voltmeter', description: 'Measure voltmeter readings for different series resistances and find its resistance by calculation and from a 1/V against R graph.',
    pages: '42–48', diagramPage: 10,
    aim: 'Determine the resistance of the given voltmeter.',
    objectives: ['Draw the circuit diagram indicating the direction of conventional current.', 'Take at least six voltage readings by changing R in the resistance box.', 'Calculate the voltmeter resistance X and its mean.', 'Plot resistance R (x-axis) against 1/V (y-axis).', 'Find the voltmeter resistance from the graph.', 'Write down the result with proper unit.'],
    apparatus: 'Voltmeter, battery, resistance box, one-way key and connecting wire.',
    theory: 'The voltmeter (resistance X) is in series with resistance R across a cell of emf E, so V / X = (E − V) / R and X = VR / (E − V). Rearranged, 1/V = 1/E + R / (EX): the 1/V against R graph is a straight line that, extended back, cuts the R-axis at R = −X.',
    formula: 'X = VR / (E − V); from graph, X = magnitude of the R-intercept',
    steps: ['Connect the voltmeter, resistance box, battery and key in series (Fig. 10.1), voltmeter + to battery +.', 'Note the emf E and the voltmeter least count.', 'Take a resistance R, close the key and note V.', 'Repeat for at least six values of R; tabulate R, V and 1/V.', 'Calculate X for each reading and the mean.', 'Plot 1/V against R, extend the line to the R-axis and read X.'],
    observations: ['EMF of cell E (V)', 'Least count of voltmeter (V)', 'Resistance R (Ω)', 'Voltmeter reading V (V)', '1/V (V⁻¹)', 'X = VR / (E − V) (Ω)', 'Mean X (Ω)'],
    result: 'Calculated resistance of the voltmeter = 3107.9 Ω; from the graph = 3000 Ω.',
    precautions: ['Clean the ends of connecting wires with sandpaper.', 'Keep all connections tight.', 'Keep the resistance box plugs tight.', 'Use a voltmeter with a small least count.', 'Connect voltmeter + to battery +.'],
    sourcesOfError: ['Wire ends or connection points not clean.', 'Resistance box plugs are loose.', 'Box resistances may differ from their marked values.', 'Battery potential difference may not be constant.', 'Human error.'],
    sampleReadings: 'E = 2.9 V; least count 0.1 V. (R Ω, V, 1/V, X Ω): 120, 2.8, 0.35, 3360; 240, 2.7, 0.37, 3240; 360, 2.6, 0.38, 3120; 480, 2.5, 0.4, 3000; 620, 2.4, 0.41, 2976; 770, 2.3, 0.43, 2951.6. Mean X = 3107.9 Ω; graph intercept 3000 Ω.',
    readings: [['EMF of cell E', 'V'], ['Voltmeter reading V', 'V'], ['Resistance R', 'Ω']],
    calculate: ([e, v, r]) => [['Resistance of voltmeter X', positive(v) * positive(r) / positive(e - v), 'Ω']],
  },
  {
    number: 13, title: 'V–I relation of a tungsten filament', description: 'Measure V and I for a car bulb filament, plot I against V and see its resistance rise with voltage.',
    pages: '58–60', diagramPage: 36,
    aim: 'Study the relation between the current through a tungsten filament bulb and the potential difference across it.',
    objectives: ['Draw the circuit diagram indicating the direction of conventional current.', 'Tabulate at least six readings of voltage V and current I.', 'Plot potential difference V (x-axis) against current I (y-axis).', 'Write down the result in standard form.'],
    apparatus: '12 V car bulb, 12 V D.C. power supply, rheostat, voltmeter, ammeter, one-way key and connecting wires.',
    theory: 'R = V / I. The filament does not obey Ohm’s law because its temperature rises with current, while Ohm’s law needs constant temperature. R increases with V and the I–V graph curves towards the V-axis.',
    formula: 'R = V / I',
    steps: ['Connect the power supply, key, rheostat, bulb and ammeter in series, with the voltmeter across the bulb (Fig. 13.1).', 'Close the key, set a small voltage with the rheostat and record V and I.', 'Increase the voltage in steps and record at least six pairs.', 'Calculate R = V / I for each reading.', 'Plot I against V.'],
    observations: ['Voltage V (V)', 'Current I (A)', 'R = V / I (Ω)'],
    result: 'Resistance rises from 6.25 Ω to 7.69 Ω as voltage rises and the I–V graph is a curve, so the tungsten filament does not obey Ohm’s law (no result line is printed in the journal).',
    precautions: [],
    sourcesOfError: [],
    sampleReadings: '(V, I A, R Ω): 5, 0.8, 6.25; 6, 0.9, 6.66; 7, 1.0, 7.00; 8, 1.1, 7.27; 9, 1.2, 7.50; 10, 1.3, 7.69 (I in rows 4–6 is hard to read; values follow from R). Graph scale x: 1 div = 0.2 V, y: 1 div = 0.05 A.',
    readings: [['Voltage V', 'V'], ['Current I', 'A']],
    calculate: ([v, i]) => [['Resistance R', positive(v) / positive(i), 'Ω']],
  },
  {
    number: 14, title: 'Current and capacitance in an A.C. circuit', description: 'Vary the capacitance in an A.C. circuit and show that the current rises in proportion to it.',
    pages: '64–66, 71', diagramPage: 16,
    aim: 'Study the relation between current (I) and capacitance (C) in an A.C. circuit.',
    objectives: ['Draw the circuit diagram.', 'Tabulate at least six readings of capacitance C and current I.', 'Calculate I/C and the capacitive reactance.', 'Plot capacitance C (x-axis) against current I (y-axis).', 'Find I/C from at least two points on the graph.', 'Write down the conclusion in standard form.'],
    apparatus: 'Five capacitors of different capacitance, step-down transformer, A.C. voltmeter, A.C. milliammeter, five one-way keys and connecting wires.',
    theory: 'A capacitor passes alternating current with reactance Xc = 1 / (2πfC). At fixed voltage and frequency, I = V / Xc = 2πfCV, so I is proportional to C and I/C stays constant.',
    formula: 'I / C = constant ⇒ I ∝ C; Xc = 1 / (2πfC)',
    steps: ['Connect 220 V A.C. mains to a step-down transformer giving 12 V, with the voltmeter across its output and the milliammeter in series with capacitors C₁–C₅, each switched by its own key K₁–K₅ (Fig. 14.1).', 'Close one key at a time and record C and I.', 'Use each capacitor (or combination) for at least six readings.', 'Calculate I/C and Xc for each reading.', 'Plot I against C and find I/C from two points on the line.'],
    observations: ['A.C. voltage across capacitors (12 V)', 'Frequency of supply (50 Hz)', 'Least count of milliammeter', 'Capacitance C (µF)', 'Current I (mA)', 'I/C (mA/µF)', 'Capacitive reactance Xc (Ω)'],
    result: 'Current is directly proportional to capacitance in an A.C. circuit, and capacitive reactance is inversely proportional to the current through the capacitor.',
    precautions: ['Clean the ends of connections with sandpaper.', 'Keep all connections tight.', 'Use A.C. type milliammeter and voltmeter.', 'Switch off the A.C. mains while making connections.'],
    sourcesOfError: ['Wire ends or connection points not clean.', 'Resistance box plugs are loose.', 'Fluctuation in the electric supply.', 'Human error.'],
    sampleReadings: 'V = 12 V, f = 50 Hz. (C µF, I mA, I/C, Xc Ω): 10, 36, 3.6, 318.47; 22, 44, 2, 144.76; 33, 54, 1.63, 96.5; 47, 58, 1.23, 67.75; 100, 60, 0.6, 31.84 (π taken as 3.14; sixth row blank). Graph scale x: 1 div = 5 µF, y: 1 div = 2 mA.',
    readings: [['Capacitance C', 'µF'], ['Current I', 'mA'], ['Frequency f', 'Hz']],
    calculate: ([c, i, f]) => [['I / C', positive(i) / positive(c), 'mA/µF'], ['Capacitive reactance Xc', 1 / (2 * Math.PI * positive(f) * c * 1e-6), 'Ω']],
  },
];

/** Reference ids 121+ so Class XII never collides with Class 9 (1–13) or Class 10 (101–112). */
export const class12PracticalId = (number: number) => 120 + number;
export const class12LabFromId = (id: number) => class12Labs.find(lab => class12PracticalId(lab.number) === id);
