/// English AR narration, keyed by the Unity reference number (Class 9: 1-13, Class 10: 101-112).
/// Cue Time = seconds from the start of the run (t = 0 is the Play after the reveal), read from the model's generator
/// or driver; a cue with an Event also waits for that driver state. WindowEnd = when the spoken line must be over.
/// Clips: Assets/Resources/Narration/ar_en_{id:00}_{step:00}.wav. Validate with PhyXara > Validate Narration.
public static class NarrationCatalog
{
    public const string ClipFolder = "Narration";
    public const string VernierClamped = "clamped", PlaneFinished = "finished";

    public sealed class Cue
    {
        public readonly float Time, WindowEnd;
        public readonly string Caption, Event;
        public string Clip { get; internal set; }

        public Cue(float time, float windowEnd, string caption, string evt = null)
        {
            Time = time; WindowEnd = windowEnd; Caption = caption; Event = evt;
        }

        /// Review a step: card title, one or two sentences, and the run time its still shows (default: mid-step).
        public string StepTitle { get; private set; }
        public string StepText { get; private set; }
        public float StillAt { get; private set; } = -1;
        /// Look here: a part path inside the model (see FocusPath) and the name shown on its tag. Null = no highlight.
        public string Focus { get; private set; }
        public string FocusLabel { get; private set; }

        public Cue Review(string title, string text, float stillAt = -1)
        {
            StepTitle = title; StepText = text; StillAt = stillAt;
            return this;
        }

        public Cue Look(string focus, string label)
        {
            Focus = focus; FocusLabel = label;
            return this;
        }
    }

    /// Quick check: one observation question, 2-3 options, one explanation, and the part to outline afterwards.
    public sealed class Quiz
    {
        public readonly string Question, Explanation, Focus, FocusLabel;
        public readonly string[] Options;
        public readonly int Correct;

        public Quiz(string question, int correct, string explanation, string focus, string focusLabel, params string[] options)
        {
            Question = question; Correct = correct; Explanation = explanation; Focus = focus; FocusLabel = focusLabel; Options = options;
        }
    }

    public sealed class Record
    {
        public readonly int Id;
        public readonly string Title, Watch, Why, Reading, Check, Answer;
        public readonly Cue[] Cues;
        public Quiz Quiz { get; set; }

        public Record(int id, string title, string watch, string why, string reading, string check, string answer, params Cue[] cues)
        {
            Id = id; Title = title; Watch = watch; Why = why; Reading = reading; Check = check; Answer = answer; Cues = cues;
            for (int i = 0; i < cues.Length; i++) cues[i].Clip = $"ar_en_{id:00}_{i + 1:00}";
        }
    }

    static Cue C(float time, float windowEnd, string caption, string evt = null) => new Cue(time, windowEnd, caption, evt);
    static Quiz Q(string question, int correct, string explanation, string focus, string focusLabel, params string[] options) =>
        new Quiz(question, correct, explanation, focus, focusLabel, options);

    public static Record Find(int id)
    {
        foreach (var record in All)
            if (record.Id == id) return record;
        return null;
    }

    public static readonly Record[] All =
    {
        // VernierCaliperController: opens 25.46 -> 70 mm at 28 mm/s (0-1.59 s), closes to 23.46 mm (clamp ~3.25 s), then
        // ExperimentTapAnimation holds it. Two 1.6 s motion windows, so lines 1-2 are cut to four or five words.
        new Record(1, "Vernier caliper",
            "The sliding jaw opens, then closes until the outer jaws just touch the cylinder. Watch how the sliding jaw sets the gap before you look at either scale.",
            "The cylinder's outside diameter is the gap between the outer jaws when they just touch it.",
            "Take the main-scale reading immediately before the Vernier zero. Add the number of the Vernier division that lines up exactly with a main-scale mark, multiplied by the least count: the smallest length this caliper can show, 0.02 mm. A real reading also needs a zero-error correction: if the scales do not read zero with the jaws closed, subtract that closed-jaw reading, keeping its sign.",
            "Which jaws measure this cylinder's outside diameter?", "The larger outer measuring jaws.",
            C(0, 1.6f, "The jaw opens.").Review("Jaw opens", "The sliding jaw moves along the beam, opening the gap between the outer jaws wider than the cylinder.").Look("Body/Slider/SlidingLowerJaw", "Sliding jaw"),
            C(1.6f, 3.3f, "Now it closes.").Review("Jaw closes", "The sliding jaw moves back toward the cylinder. Close it gently so the jaws do not squeeze it."),
            C(3.3f, 6.5f, "Contact fixes the measured diameter.", VernierClamped).Review("Jaws touch", "The outer jaws now just touch the cylinder. The gap between them is its outside diameter.").Look("Body/Workpiece", "Cylinder"),
            C(6.5f, 12, "Combine the main and Vernier readings.").Review("Read the scales", "Read the main scale just before the Vernier zero, then add the aligned Vernier division x 0.02 mm (the least count).").Look("Body/Slider/VernierScale", "Vernier scale")) { Quiz = Q("Which jaws close on the cylinder to measure its outside diameter?", 2, "The outer jaws close on the outside of the cylinder, so the gap between them is its diameter.", "Body/Slider/SlidingLowerJaw", "Outer jaws", "The small inner jaws", "The depth rod", "The large outer jaws") },

        // MicrometerController: thimble turns at 90 deg/s and the spindle advances 0.5 mm per turn for the whole run.
        // One continuous motion, so the cues move the eye: wire, thimble, spindle, scales.
        new Record(2, "Micrometer screw gauge",
            "The thimble turns steadily and the spindle moves with it. Compare the sleeve scale with the thimble's circular scale as it turns.",
            "One complete turn moves the spindle by one screw pitch, so a fraction of a turn moves it by that fraction of the pitch.",
            "Add the sleeve reading to the aligned thimble division multiplied by the least count, then correct for zero error. The ratchet helps apply a repeatable measuring force when the faces meet the wire.",
            "Why can a small rotation measure a small distance?", "Each full turn moves the spindle one pitch, so a fraction of a turn moves it only that fraction of a pitch: a tiny distance you can still read on the thimble.",
            C(0, 3, "The wire sits between anvil and spindle.").Review("Wire in place", "The wire sits between the fixed anvil and the spindle, ready to be measured.").Look("Anvil", "Anvil"),
            C(3, 6, "The thimble turns the screw.").Review("Thimble turns", "Turning the thimble turns the screw inside the sleeve.").Look("SpindleAssembly/Rotor/ThimbleBarrel", "Thimble"),
            C(6, 9, "The screw moves the spindle.").Review("Spindle moves", "Each full turn moves the spindle one pitch, so a fraction of a turn moves it a tiny, readable distance.").Look("SpindleAssembly/Rotor/Spindle", "Spindle"),
            C(9, 12, "Read the sleeve and thimble scales.").Review("Read the scales", "Read the sleeve scale, then add the thimble division that lines up with the sleeve line, times the least count.").Look("Sleeve", "Sleeve scale")) { Quiz = Q("What moves the spindle toward the wire?", 1, "Turning the thimble turns the screw; each full turn moves the spindle forward by one pitch.", "SpindleAssembly/Rotor/ThimbleBarrel", "Thimble", "Pushing the anvil", "Turning the thimble", "Sliding the sleeve") },

        // InclinedPlaneController: 100 -> 300 mm at a = 1.13 m/s^2 takes 0.594 s of physics at 0.25x = 2.38 s, then Finished.
        new Record(3, "Ball on an inclined plane",
            "The ball starts from rest at the release mark and speeds up until it reaches the end stop. The roll is short and shown in slow motion.",
            "The ball gains speed as it rolls down a fixed incline. Starting from rest with constant acceleration, its distance from the release point is proportional to the time squared.",
            "Measure distance from the start marker to the end point. The roll is shown four times slower than real life, so do not time it with the playback seconds; use real timings or a labelled example for calculations.",
            "With the same constant acceleration from rest, what happens to distance when time doubles?", "It becomes four times as large.",
            C(0, 2.3f, "The ball speeds up.").Review("Ball speeds up", "Released from rest, the iron ball rolls down the angle iron and gains speed. The roll is shown four times slower than real life.").Look("Ramp/Iron_Ball", "Iron ball"),
            C(2.3f, 5.5f, "It reaches the end stop.", PlaneFinished).Review("End stop", "The ball reaches the end stop and stops there.").Look("Ramp/End_Stop", "End stop"),
            C(5.5f, 8.5f, "Measure from the release mark.").Review("Measure distance", "Measure the distance on the scale from the release mark to the end point.").Look("Ramp/Initial_Position_Marker", "Release mark"),
            C(8.5f, 12, "Compare distance with time squared.").Review("Distance and time", "From rest with steady acceleration, distance is proportional to time squared: double the time gives four times the distance.")) { Quiz = Q("How does the ball's speed change as it rolls down?", 0, "It covers more distance in each equal time, because gravity keeps accelerating it down the slope.", "Ramp/Iron_Ball", "Iron ball", "It speeds up", "It stays the same", "It slows down") },

        // Pulley board generator: still 0-3 s, bar swings +/-3 deg 3-6 s, thread cut at 6 s, bob lands at 7.5 s (baked clip checked).
        new Record(4, "Falling bob on the vertical pulley board",
            "The thread holds the bob at the upper mark. The bar swings, then the bob is released and falls to the lower mark.",
            "The bar's oscillations give a time reference in this practical. The journal relates that timing and the fall height to an estimate of the gravitational acceleration, g.",
            "The two marks identify the upper and lower positions used to read the vertical drop. The animation shows the order of events and the reference points; its playback seconds are illustrative.",
            "Which distance describes the fall?", "The vertical gap between the bob's start and end marks.",
            C(0, 3, "The thread holds the bob.").Review("Bob held", "A thread holds the bob at the upper mark while the bar rests.").Look("Falling bob", "Bob"),
            C(3, 6, "Watch the bar swing.").Review("Bar swings", "The pivoted bar swings back and forth; its swings give the timing reference.").Look("Pivoted bar", "Swinging bar"),
            C(6, 7.6f, "The bob falls.").Review("Bob falls", "The thread is released and the bob falls from the upper mark.").Look("Falling bob", "Bob"),
            C(7.6f, 12, "The marks show its drop.").Review("Read the drop", "The two marks show the vertical drop: the gap between the bob's start and end positions.").Look("Fall height", "Drop height")) { Quiz = Q("What does the bob do once the thread releases it?", 2, "Nothing holds it any more, so it falls straight down from the upper mark to the lower mark.", "Falling bob", "Bob", "It swings like a pendulum", "It stays at the upper mark", "It falls to the lower mark") },

        // Generic move 3-9 s (double ease): travel is under 1 mm before 4 s, fastest at 6 s, held from 9 s.
        new Record(5, "Sliding friction",
            "The cord links the hanging pan to the block. As the pan moves down, the block slides across the table.",
            "At first, static friction balances the pull on the block. Limiting friction is the largest static friction the two surfaces can provide; once the pull reaches it, the block starts to slide.",
            "The practical estimates that threshold from the total hanging load needed to start motion, adding small weights step by step. Adding load to the block can raise the threshold by pressing it more firmly against the table.",
            "Which reading estimates limiting static friction?", "The pull at the point where the block just starts moving.",
            C(0, 4, "The cord links pan and block.").Review("Cord links", "A cord over the pulley links the hanging pan to the wooden block on the table.").Look("Table cord", "Cord"),
            C(4, 6, "The pan pulls the cord.").Review("Pan pulls", "The weight of the pan and its load pulls on the cord.").Look("Hanging pan", "Pan"),
            C(6, 9, "Watch the block slide.").Review("Block slides", "Once the pull reaches limiting friction, the block starts to slide across the table.").Look("Friction block", "Block"),
            C(9, 12, "Use the pull at first slip.").Review("First slip", "The pull at the moment the block first slips estimates limiting friction.")) { Quiz = Q("When does the block start to slide?", 1, "Static friction balances small pulls. Once the pull equals limiting friction, the largest static friction, the block slips.", "Friction block", "Block", "Only when the pan is empty", "When the pull reaches limiting friction", "As soon as the cord is tied on") },

        // Same generic 3-9 s move as 05; the roller rim turns with its travel.
        new Record(6, "Rolling friction",
            "The hanging pan moves down and pulls the cord. The roller's rim turns while its centre moves along the table.",
            "The roller both turns and travels. The practical finds the smallest pull that sets it rolling on this surface.",
            "Compare this with the sliding block, which moves without rolling. The measured pull depends on the surfaces and the load.",
            "What tells you the roller is rolling?", "Its centre moves while the rim turns.",
            C(0, 4, "A cord links pan and roller.").Review("Cord links", "A cord over the pulley links the hanging pan to the roller.").Look("Table cord", "Cord"),
            C(4, 6, "The pan moves down.").Review("Pan moves down", "The pan moves down and pulls the cord.").Look("Hanging pan", "Pan"),
            C(6, 9, "The roller turns as it moves.").Review("Roller rolls", "The roller's rim turns while its centre moves along the table: it rolls rather than slides.").Look("Roller", "Roller"),
            C(9, 12, "Note the pull that starts rolling.").Review("Starting pull", "Note the smallest pull that starts the roller rolling, and compare it with the sliding block.")) { Quiz = Q("What shows that the roller is rolling, not sliding?", 0, "A rolling object turns about its centre while its centre moves forward.", "Roller", "Roller", "Its rim turns while it moves", "It moves without turning", "The cord gets longer") },

        // MomentsAnimation runs its 0-6 timeline at half speed, so real seconds are doubled: pivot 0-0.8, first weight tips
        // the rod 0.3-2.5, second weight appears and pulls back 4.0-5.2, it moves inward and the rod levels 6-9, hold 9-12.
        new Record(7, "Principle of moments",
            "Find the pivot first. One weight tips the rod, the other weight pulls it back, and moving the second weight levels the rod.",
            "A moment is the turning effect about a pivot: the force multiplied by the perpendicular distance from the pivot to the force's line of action.",
            "A balanced rod has equal total clockwise and anticlockwise moments. For two hanging weights, compare each weight multiplied by its horizontal distance from the pivot.",
            "Can a smaller weight balance a larger one?", "Yes, if its distance from the pivot is large enough to give the same turning effect.",
            C(0, 1.75f, "Find the central pivot.").Review("Find the pivot", "The metre rod rests on a central pivot, the point it turns about.").Look("Wedge", "Pivot"),
            C(1.75f, 4, "One weight tips it.").Review("Rod tips", "The first weight's moment turns the rod, so it tips toward that side.").Look("RodPivot/W1/W1_Mass", "Weight W1"),
            C(4, 6, "The other weight pulls back.").Review("Pull back", "The second weight on the other side gives an opposite moment and pulls the rod back.").Look("RodPivot/W2/W2_Mass", "Weight W2"),
            C(6, 12, "Changing distance restores balance.").Review("Balanced", "Moving the second weight changes its distance until the clockwise and anticlockwise moments are equal and the rod is level.").Look("RodPivot/W2/W2_Mass", "Weight W2")) { Quiz = Q("How is the rod brought back to level?", 2, "Changing its distance changes that weight's moment until the clockwise and anticlockwise moments are equal.", "RodPivot/W2/W2_Mass", "Weight W2", "Adding weights to both sides", "Moving the pivot to the end", "Moving the second weight") },

        // Pendulum generator (20 s): displaced to 10 deg over 0-3 s, ten 1.5 s oscillations 3-18 s, hold 18-20 s.
        // Line 2 starts before release so the release falls inside it; line 3 starts after the first swing.
        new Record(8, "Simple pendulum",
            "The bob is pulled to a small angle, released, and makes ten complete oscillations before the final hold.",
            "One full oscillation takes the bob away from a reference position and back through it in the same direction. With a small swing, a longer pendulum generally has a longer period.",
            "Measure the length from the pivot to the centre of the bob. Divide the time for ten complete oscillations by ten to get the period.",
            "If ten complete oscillations take 15 seconds on a timer, what is the period?", "1.5 seconds per oscillation.",
            C(0, 2.1f, "Measure to the bob's centre.").Review("Length", "Measure the length from the pivot to the centre of the bob.").Look("Pendulum pivot/Bob", "Bob"),
            C(2.1f, 4, "Release from a small angle.").Review("Release", "The bob is pulled to a small angle and released."),
            C(4, 18, "Count ten full oscillations.").Review("Count swings", "Count ten full oscillations: each goes out and back through the starting position in the same direction.").Look("Pendulum pivot/Bob", "Bob"),
            C(18, 20, "Divide the time by ten.").Review("Find the period", "Divide the time for ten oscillations by ten to get the period.")) { Quiz = Q("Ten full oscillations take 15 seconds. What is the period?", 1, "The period is the time for one oscillation: 15 s / 10 = 1.5 s.", "Pendulum pivot/Bob", "Bob", "150 s", "1.5 s", "15 s") },

        // Spring generator: loads 3-6 s (visible from ~3.6 s, first added weight ~4.05 s), peak 6 s, unloads 6-9 s
        // (80% stretched at 7.2 s), hold 9-12. Cues nudged to fit the measured ElevenLabs takes.
        new Record(9, "Hooke's law",
            "Note where the pointer starts on the scale. Weights are added, the spring stretches and the pointer moves down; then the load is removed and the spring returns.",
            "Within the spring's proportional range, the added force and the extension are proportional, written F = kx, where k is the spring constant and x is the extension.",
            "Extension is the increase in length from the original pointer reading. On a graph of force against extension, the slope is k.",
            "If the force doubles within the proportional range, what happens to the extension?", "It doubles.",
            C(0, 3.4f, "Note the starting pointer position.").Review("Start mark", "Before loading, note where the pointer sits on the scale. This is the start mark.").Look("Hanging masses/Pointer", "Pointer"),
            C(3.4f, 5.55f, "Load stretches the spring.").Review("Load added", "Weights are added one by one; the spring stretches and the pointer moves down the scale.").Look("Spring coil", "Spring"),
            C(5.55f, 7.4f, "Read the extension.").Review("Read extension", "The extension is how far the pointer has moved from the start mark. Within the proportional range, double the force gives double the extension.").Look("Hanging masses/Pointer", "Pointer"),
            C(7.4f, 10.5f, "The spring returns as load decreases.").Review("Spring returns", "As the weights come off, the spring shortens and the pointer returns to the start mark.")) { Quiz = Q("When more weight is added, what does the pointer do?", 0, "More load stretches the spring further, so the pointer hanging from it moves further down the scale.", "Hanging masses/Pointer", "Pointer", "Moves further down the scale", "Moves up the scale", "Stays where it was") },

        // Generic 3-9 s move: the sample enters the water at ~6.1 s and is submerged by ~7.1 s. The generator turns the
        // needle with the whole lowering, so it starts falling before immersion (noted in docs/narration-coverage.md).
        new Record(10, "Buoyancy and density of a solid",
            "One balance shows the solid's weight in air. The second solid is lowered into water, its scale reading falls, and the displaced water collects in the small cup.",
            "Water exerts an upward force on an immersed solid. For a fully submerged solid hanging freely, the displaced water occupies the solid's volume.",
            "The immersed reading is the apparent weight: the force the scale shows while the water pushes up on the solid. Subtract it from the weight in air to estimate the buoyant force; both readings are forces, not masses. Density follows: the solid's mass is its weight in air ÷ g, its volume is the buoyant force ÷ (water density × g), and density = mass ÷ volume.",
            "If a solid reads 50 newtons in air and 30 newtons when immersed, what is the buoyant force in that example?", "20 newtons.",
            C(0, 3.8f, "First, read weight in air.").Review("Weight in air", "The first spring balance shows the solid's weight in air.").Look("Weight in air", "Weight in air"),
            C(3.8f, 6.1f, "The solid lowers into water.").Review("Into the water", "The second solid is lowered into the water in the overflow can.").Look("Apparent weight/Suspended mass", "Solid"),
            C(6.1f, 9, "The scale reading drops.").Review("Reading drops", "Water pushes up on the solid, so its balance shows a smaller apparent weight, and displaced water flows into the small cup.").Look("Apparent weight/Dial face", "Scale reading"),
            C(9, 12, "The difference shows buoyancy.").Review("Buoyant force", "Buoyant force = weight in air - apparent weight. For example, 50 N - 30 N = 20 N.").Look("Displaced water", "Displaced water")) { Quiz = Q("What happens to the scale reading as the solid goes into the water?", 2, "The water pushes up on the solid (the buoyant force), so the balance holds less and shows a smaller apparent weight.", "Apparent weight/Dial face", "Scale reading", "It rises", "It stays the same", "It falls") },

        // Generic 3-9 s move: the plunger draws 54 units (5 mL); the barrel is 99% full at 8 s.
        new Record(11, "Density of water with a syringe",
            "The empty syringe fills as the plunger is drawn back. Read the final water level on the barrel scale.",
            "Density is mass divided by volume. The empty syringe's mass includes the barrel and plunger, so subtracting it leaves only the water's mass.",
            "Subtract the empty mass from the filled mass, then divide by the volume read on the barrel. With five millilitres of water, divide by five millilitres. The model shows the volume only; it does not supply a mass reading.",
            "Why subtract the empty syringe mass?", "It removes the mass of the apparatus and leaves only the mass of the water.",
            C(0, 4, "Start with the empty syringe.").Review("Empty syringe", "Start with the empty syringe; weigh it first to find the mass of the apparatus.").Look("Syringe/Syringe barrel", "Barrel"),
            C(4, 8, "Water fills the barrel.").Review("Water fills", "Drawing the plunger back pulls water into the barrel.").Look("Syringe/Plunger", "Plunger"),
            C(8, 10, "Read the water volume.").Review("Read volume", "Read the water level on the barrel scale: here 5 mL.").Look("Syringe/Syringe water", "Water level"),
            C(10, 12, "Use the gain in mass.").Review("Find density", "Density = (filled mass - empty mass) / volume. The model shows the volume only; weigh the syringe for the masses.")) { Quiz = Q("Where do you read the water's volume?", 1, "The millilitre marks on the barrel show the volume of water inside it.", "Syringe/Syringe barrel", "Barrel scale", "At the nozzle tip", "On the barrel scale, at the water level", "On the plunger handle") },

        // Calorimeter generator: thermometer B 25 -> 100 C over 0-3 s, tube lifted and carried 3-7.1 s, trap door 7.1 s,
        // pieces fall 7.3-7.8 s, thermometer A rises and stirring 8.3-11.6 s.
        new Record(12, "Specific heat capacity by calorimetry",
            "Thermometer B shows the solid heating to 100 °C. The solid is carried to the calorimeter, dropped into the water, and thermometer A rises as the water is stirred.",
            "The warmer solid transfers energy to the cooler water and cup until their temperatures approach a common value.",
            "The starting temperatures, final temperature and masses estimate the solid's specific heat capacity: the energy needed per kilogram for each degree of temperature rise. A realistic calculation includes the cup's heat capacity and energy lost to the surroundings.",
            "What direction does the energy transfer take?", "From the hotter solid to the cooler water and cup.",
            C(0, 3, "The solid heats up.").Review("Solid heats", "Steam heats the solid in the copper tube until thermometer B reads 100 °C.").Look("Copper tube/Thermometer B", "Thermometer B"),
            C(3, 7, "The sample moves to the cup.").Review("Carried over", "The tube with the hot solid is lifted and carried to the calorimeter.").Look("Copper tube", "Copper tube"),
            C(7, 8.5f, "It drops in.").Review("Drops in", "The trap door opens and the solid drops into the water in the cup.").Look("Calorimeter", "Calorimeter cup"),
            C(8.5f, 12, "Heat passes to the water.").Review("Water warms", "As the water is stirred, thermometer A rises: energy passes from the hot solid to the cooler water and cup.").Look("Thermometer A", "Thermometer A")) { Quiz = Q("What does thermometer A do after the hot solid drops in?", 0, "Energy flows from the hotter solid into the cooler water and cup, so the water warms.", "Thermometer A", "Thermometer A", "It rises", "It falls", "It stays the same") },

        // Heating generator: ice -8 -> 0 C 0-3 s, ice melts at 0 C 3-6 s, water 0 -> 100 C 6-10 s, steam grows 10-12 s.
        new Record(13, "Heating curve of ice and water",
            "Three beakers show the stages: ice warming to 0 °C, ice melting at 0 °C, and liquid water warming until it boils and steam appears.",
            "During a change of state, energy still goes into the material while its temperature stays nearly steady. Between those changes, added energy raises the temperature.",
            "Near standard atmospheric pressure, pure ice melts at 0 °C and pure water boils near 100 °C. The flat sections of the ideal heating curve are the changes of state.",
            "Why can ice keep melting without a rise in temperature?", "Energy goes into changing the ice to liquid water.",
            C(0, 3, "Ice warms toward zero degrees.").Review("Ice warms", "The thermometer in the ice rises from -8 °C toward 0 °C. The energy warms the solid ice.").Look("Thermometer", "Ice thermometer"),
            C(3, 6, "Melting ice stays at zero.").Review("Ice melts", "The thermometer stays at 0 °C while the ice melts. The energy changes ice into water instead of raising its temperature.").Look("Thermometer 3", "Thermometer: 0 °C"),
            C(6, 10, "Liquid water now warms.").Review("Water warms", "Once the ice has melted, the energy warms the liquid water from 0 °C toward 100 °C.").Look("Thermometer 5", "Water thermometer"),
            C(10.2f, 12, "The water boils.").Review("Water boils", "At about 100 °C the water boils and steam appears. The temperature stays near 100 °C while it boils.").Look("Steam", "Steam")) { Quiz = Q("While the ice is melting, what does its thermometer show?", 2, "The energy goes into changing ice into water, not into raising the temperature, so it stays at 0 °C until the ice has melted.", "Thermometer 3", "Thermometer: 0 °C", "It rises steadily", "It falls below 0 °C", "It stays at 0 °C") },

        // Glass slab: incident ray 3-5 s, ray in glass 5-7 s, emergent ray 7-9 s, lateral shift 9-11 s.
        new Record(101, "Refraction through a glass slab",
            "Two pins mark the incoming ray. Follow it into the glass, where it bends toward the normal, and out again, where it leaves parallel to its first direction but shifted sideways.",
            "The normal is the line perpendicular to the slab face. Light bends toward the normal entering glass from air and away from it returning to air. With parallel faces, the emerging ray runs parallel to the incoming one.",
            "Measure the angles i and r from the normal. The ratio sin i / sin r gives the glass's refractive index relative to air.",
            "Can the exiting ray be parallel to the incoming ray and still follow a different line?", "Yes. The sideways shift changes its position.",
            C(0, 3, "Two pins line up the ray.").Review("Pins P1 and P2", "Two pins, P1 and P2, mark the direction of the incoming ray.").Look("Incident alignment pins", "Pins P1 and P2"),
            C(3, 5.3f, "Follow the ray to the glass.").Review("Ray arrives", "Follow the incident ray to the first face of the glass slab.").Look("Incident ray", "Incident ray"),
            C(5.3f, 8.5f, "It bends toward the normal.").Review("Bends inward", "Entering the glass, the ray bends toward the normal.").Look("Refracted ray", "Ray in glass"),
            C(8.5f, 12, "It leaves parallel, shifted sideways.").Review("Leaves shifted", "Leaving the glass, it bends away from the normal and runs parallel to the incoming ray, shifted sideways.").Look("Emergent ray", "Emergent ray")) { Quiz = Q("Entering the glass, which way does the ray bend?", 1, "Light slows down in glass, so it bends toward the normal as it enters from air.", "Refracted ray", "Ray in glass", "It does not bend", "Toward the normal", "Away from the normal") },

        // Water index: water film 3-6 s, needle moves to the apparent centre 6-9 s, OA measurement 9-11 s.
        new Record(102, "Refractive index of water with a concave mirror",
            "The needle first marks the dry no-parallax position. A thin water layer appears on the mirror, and the needle moves down to the new apparent centre.",
            "With the dry mirror, the needle and its image stay aligned from slightly different viewpoints. After adding water, refraction at the water surface shifts the apparent matching point. The mirror's shape does not change.",
            "Compare the distance from the mirror to the dry point, OC, with the distance to the wet apparent point, OA. The practical estimates the refractive index of water as OC / OA.",
            "What changes when water is added?", "The apparent matching position changes because the light crosses the water surface.",
            C(0, 3, "The needle marks the dry position.").Review("Dry position", "With the dry mirror, the needle sits at the no-parallax point: the centre of curvature, C.").Look("Adjustable parallax needle", "Needle"),
            C(3, 6, "A thin water layer appears.").Review("Water added", "A thin layer of water is added to the concave mirror.").Look("Thin water film", "Water layer"),
            C(6, 9, "The needle position shifts down.").Review("Needle moves", "The needle moves down to the new no-parallax point, the apparent centre A.").Look("Adjustable parallax needle", "Needle"),
            C(9, 12, "Compare the two measured distances.").Review("Compare distances", "Measure OC (dry) and OA (with water). The refractive index of water is about OC / OA.")) { Quiz = Q("After water is added, where does the needle's matching position move?", 0, "Light bends at the water surface, so the centre appears closer to the mirror: OA is shorter than OC.", "Adjustable parallax needle", "Needle", "Down, closer to the mirror", "Up, away from the mirror", "It does not move") },

        // Critical angle: internal angle 35 -> 50 deg over 3-9 s; exit ray visible ~5.2 s until 41.8 deg at ~5.8 s;
        // reflected ray grows 6-9 s. Line 2 leads the incident ray slightly, line 3 cues the eye just before the exit ray,
        // line 4 waits until the reflection is visible.
        new Record(103, "Critical angle of glass",
            "Find the normal at the glass-to-air face. As the angle inside the glass grows, the exit ray swings toward the surface and disappears, and the light reflects inside the glass.",
            "At the critical angle, the refracted ray would run along the surface. At a larger angle, there is total internal reflection at that boundary.",
            "Measure the angle inside the glass from the normal. For the model's illustrative index of about 1.50, the critical angle is about 42 degrees; other glasses give different values.",
            "Is the critical angle measured from the surface or from the normal?", "From the normal.",
            C(0, 2.45f, "Find the glass surface normal.").Review("Find the normal", "The dashed line is the normal: perpendicular to the glass-to-air face.").Look("Glass-air surface normal", "Normal"),
            C(2.45f, 4.3f, "Light enters the glass.").Review("Light enters", "A single ray from the ray box enters the glass and travels to the far face.").Look("Ray entering glass", "Incoming ray"),
            C(4.3f, 5.8f, "Watch it exit.").Review("Exit ray", "Below the critical angle the ray leaves into air, bending away from the normal toward the surface.", 5.5f).Look("Refracted ray in air", "Exit ray"),
            C(7, 12, "Past the critical angle, it reflects inside.").Review("Reflects inside", "Past the critical angle (about 42° for this glass) no ray leaves: the light reflects inside the glass.").Look("Totally reflected ray", "Reflected ray")) { Quiz = Q("Past the critical angle, what happens to the exit ray?", 2, "Beyond the critical angle no light can leave into air, so it all reflects back inside the glass.", "Totally reflected ray", "Reflected ray", "It gets brighter", "It bends toward the normal", "It disappears; light reflects inside") },

        // Prism: incident ray 3-5 s, ray in glass 5-7 s, emergent ray 7-9 s, deviation arc 9-11 s.
        new Record(104, "Deviation of light through a prism",
            "A ray enters the first face of the triangular prism, bends inside, leaves through the second face, and the arc shows its total deviation.",
            "Refraction at the two faces changes the ray's overall direction. Deviation is the angle between the outgoing direction and the direction the incoming ray would have continued.",
            "The model shows one ray path. In the practical, compare several incident angles to find the smallest deviation; at minimum deviation, the incident and emergent angles match.",
            "Which two directions define the deviation angle?", "The original direction and the outgoing direction.",
            C(0, 3, "Find the triangular glass prism.").Review("The prism", "A triangular glass prism sits on the tracing paper.").Look("Equilateral glass prism", "Prism"),
            C(3, 5.2f, "This ray enters the prism.").Review("Ray enters", "The incident ray, marked by pins P and Q, reaches the first face.").Look("Prism incident ray", "Incident ray"),
            C(5.2f, 9.3f, "The first face bends the ray.").Review("Bends twice", "The ray bends at the first face, crosses the glass, and bends again as it leaves the second face.").Look("Prism refracted ray", "Ray in glass"),
            C(9.3f, 12, "The angle shows total deviation.").Review("Deviation", "The arc marks the deviation: the angle between the original direction and the outgoing direction.").Look("Deviation angle arc", "Deviation angle")) { Quiz = Q("Which two directions set the deviation angle?", 1, "Deviation is the angle between where the ray would have gone and where it actually goes.", "Deviation angle arc", "Deviation angle", "The normal and the base", "Original and outgoing directions", "The two faces of the prism") },

        // Convex lens: search pin slides 3-6 s, converging rays 5-8 s, image grows 6-9 s.
        new Record(105, "Focal length of a convex lens by parallax",
            "The object pin stands beside the lens. The search pin slides to where the rays meet, at the real, inverted image.",
            "The object is beyond the focal length, so the convex lens forms a real, inverted image. The search pin marks the image when pin and image stay aligned as your viewpoint shifts.",
            "Measure the object distance p and image distance q from the centre of the lens, then calculate f = pq / (p + q).",
            "From where do you measure both distances?", "The centre of the lens.",
            C(0, 3, "The object pin faces the lens.").Review("Object pin", "The object pin O stands in front of the convex lens, beyond its focal length.").Look("Object pin O", "Object pin"),
            C(3, 6.5f, "The search pin moves into place.").Review("Search pin", "The search pin slides along the bench, looking for the image.").Look("Search pin I", "Search pin"),
            C(6.5f, 9, "The rays meet at the image.").Review("Image found", "The rays meet at the real, inverted image; the search pin marks it when there is no parallax.").Look("Real inverted image", "Image"),
            C(9, 12, "Use both distances.").Review("Use p and q", "Measure p and q from the centre of the lens, then f = pq / (p + q).")) { Quiz = Q("Where does the search pin stop?", 0, "The rays from the object pin cross at the real image; the search pin marks it when there is no parallax.", "Search pin I", "Search pin", "Where the rays meet, at the image", "At the centre of the lens", "Next to the object pin") },

        // Telescope: eyepiece moves 3-6 s, objective rays 5-7 s, intermediate image 6-9 s, eyepiece rays 7-9 s.
        new Record(106, "Astronomical telescope",
            "The objective and eyepiece share one axis. The eyepiece moves into focus, the objective forms an image between the lenses, and the eyepiece sends out magnified rays.",
            "The long-focus objective forms a real, inverted image of a distant object. In normal adjustment that image lies at the eyepiece's focal plane, and the short-focus eyepiece increases its apparent angular size.",
            "The angular magnification is the objective focal length divided by the eyepiece focal length in this setup.",
            "Which lens has the longer focal length in the demonstration?", "The objective.",
            C(0, 3, "Two lenses share an axis.").Review("Two lenses", "The objective and the eyepiece are lined up on one axis.").Look("Telescope objective", "Objective"),
            C(3, 6.3f, "The eyepiece moves into focus.").Review("Focusing", "The eyepiece moves along the bench to bring the image into focus.").Look("Telescope eyepiece", "Eyepiece"),
            C(6.3f, 8.3f, "A real image forms.").Review("Real image", "The objective forms a real, inverted image between the lenses.").Look("Intermediate inverted image", "Real image"),
            C(8.3f, 12, "The eyepiece magnifies the view.").Review("Magnified view", "The eyepiece magnifies that image. Angular magnification = f objective / f eyepiece.")) { Quiz = Q("Which lens has the longer focal length?", 0, "The objective has the long focal length; the short-focus eyepiece magnifies its image.", "Telescope objective", "Objective", "The objective", "The eyepiece") },

        // Microscope: knob and objective 3-6 s, intermediate image 5-8 s; the virtual image only grows from 6 s (once the
        // image is inside the eyepiece focal length) and is readable ~7.5 s.
        new Record(107, "Compound microscope",
            "The specimen sits on the stage. The focus knob moves the objective, the objective forms a real image inside the tube, and the eyepiece shows an enlarged virtual image.",
            "The objective close to the specimen creates a real, enlarged, inverted image inside the microscope. The eyepiece acts like a magnifier for that intermediate image.",
            "The solid rays show where light travels; the dashed rays show where the final virtual image appears to be.",
            "What does the eyepiece magnify?", "The image formed by the objective.",
            C(0, 3, "The stage holds the specimen.").Review("Specimen", "The specimen on its glass slide sits on the stage.").Look("Specimen stage", "Stage"),
            C(3, 5.2f, "The objective adjusts.").Review("Objective", "Turning the focus knob moves the objective toward the specimen.").Look("Microscope objective", "Objective"),
            C(5.2f, 7.6f, "The objective forms an image.").Review("Real image", "The objective forms a real, enlarged, inverted image inside the tube.").Look("Real intermediate image", "Real image"),
            C(7.6f, 12, "The eyepiece magnifies that image.").Review("Eyepiece", "The eyepiece magnifies that image again; the dashed rays show where the final virtual image appears.").Look("Microscope eyepiece", "Eyepiece")) { Quiz = Q("What does the eyepiece magnify?", 1, "The objective forms a real image inside the tube; the eyepiece works like a magnifier on that image.", "Real intermediate image", "Real image", "The mirror", "The image formed by the objective", "The specimen directly") },

        // Ohm's law: key closes 1-3 s (65% at 2.2 s, 90% at 2.6 s), rheostat raises both readings 3-9 s, hold 9-12 s.
        new Record(108, "Ohm's law",
            "Find the ammeter and voltmeter. The key closes, the rheostat slider moves, and both readings rise together.",
            "The ammeter measures the current through the test wire (resistance 6 ohm) and the voltmeter measures the voltage across it. For the same test wire at a steady temperature, voltage and current change in proportion.",
            "Resistance is voltage divided by current, R = V / I, which stays constant in this demonstration.",
            "What happens to the voltage across the test wire if its current doubles and its resistance stays constant?", "The voltage doubles.",
            C(0, 2.2f, "Find the two meters.").Review("Two meters", "The ammeter is in series with the test wire (resistance 6 ohm); the voltmeter is connected across it."),
            C(2.2f, 4.8f, "The key closes.").Review("Key closes", "Closing the key completes the circuit, so current can flow.").Look("Main key", "Key"),
            C(4.8f, 9, "Watch both readings rise.").Review("Readings rise", "Moving the rheostat slider raises the current, and both meter readings rise together.").Look("Ammeter", "Ammeter"),
            C(9, 12, "Their ratio stays constant.").Review("Ratio constant", "V / I stays the same at every setting: the test wire's resistance, 6 ohm.")) { Quiz = Q("Which meter measures current through the resistor (the 6 ohm test wire)?", 0, "The ammeter is in the same circuit path as the resistor, so the same current flows through both. The voltmeter is connected across it to measure voltage.", "Ammeter", "Ammeter", "Ammeter", "Voltmeter") },

        // Series: key 1-3 s, rheostat 3-9 s, current marker travels 3-10 s.
        new Record(109, "Resistors in series",
            "Both resistors sit in one path. The key completes the circuit and the current marker travels through both resistors.",
            "A single path carries the same current through both resistors. The individual voltage drops add to the total voltage across them.",
            "Divide the total voltage by the measured current to get the equivalent resistance, R = R1 + R2. With 2 ohms and 4 ohms in this model, the equivalent resistance is 6 ohms.",
            "Which quantity has the same value through both components?", "Current.",
            C(0, 2.3f, "Both resistors share one path.").Review("One path", "R1 (2 ohm) and R2 (4 ohm) are connected one after the other in a single path."),
            C(2.3f, 4.5f, "The key completes the circuit.").Review("Key closes", "Closing the key completes the circuit.").Look("Main key", "Key"),
            C(4.5f, 9, "The same current flows through both.").Review("Same current", "The same current flows through both resistors, as the moving marker shows.").Look("Ammeter", "Ammeter"),
            C(9, 12, "The two resistances add.").Review("Resistances add", "The equivalent resistance is R1 + R2 = 2 + 4 = 6 ohm.")) { Quiz = Q("Which quantity is the same through R1 and R2?", 2, "There is only one path, so the same current flows through both resistors.", "Ammeter", "Ammeter", "Voltage", "Resistance", "Current") },

        // Parallel: key 1-3 s sets the common voltage (65% at 2.2 s), branch markers travel 3-9 s.
        new Record(110, "Resistors in parallel",
            "Three branches connect across the same two junctions. When the key closes, the voltmeter shows the shared voltage and current markers split into the branches.",
            "Every branch connects to the same two nodes, so each has the same voltage across it. Each branch's current depends on its resistance, and the branch currents add to the total.",
            "The equivalent resistance obeys 1 / R = 1 / R1 + 1 / R2 + 1 / R3. For positive branch resistances, the equivalent is smaller than the smallest branch resistance.",
            "At equal branch voltage, which carries more current: the branch with lower or higher resistance?", "The one with lower resistance.",
            C(0, 2.2f, "Find the two junctions.").Review("Two junctions", "All three resistors (2, 3 and 4 ohm) connect between the same two junctions."),
            C(2.2f, 4.7f, "Each branch has the same voltage.").Review("Same voltage", "Closing the key puts the same voltage, 2 V, across every branch; the voltmeter shows it.").Look("Common-voltage voltmeter", "Voltmeter"),
            C(4.7f, 9, "Current splits at the junction.").Review("Current splits", "At the junction the current splits. The 2 ohm branch carries the most (1 A); the 4 ohm branch the least (0.5 A)."),
            C(9, 12, "The branch currents add.").Review("Currents add", "The branch currents add up to the total on the ammeter: 1 + 0.67 + 0.5 = 2.17 A.").Look("Total-current ammeter", "Total current")) { Quiz = Q("At the same voltage, which branch carries more current?", 1, "I = V / R: with the same voltage across every branch, the smaller resistance lets more current through.", "R1", "R1: 2 ohm", "All carry the same current", "The branch with lower resistance", "The branch with higher resistance") },

        // Galvanometer: main key 1-3 s (needle to 0.8), shunt key 5-6 s, shunt slider and needle fall to 0.4 over 6-9 s.
        new Record(111, "Galvanometer resistance by half deflection",
            "Find the galvanometer needle and note its first deflection. When the shunt key closes, part of the current takes the shunt path and the needle falls to half its first deflection.",
            "The shunt gives some current a path parallel to the galvanometer, so less current goes through the instrument and its needle deflects less.",
            "Deflection is measured from the needle's zero. In the ideal half-deflection method G = RS / (R - S), where R is the series resistance and S the shunt resistance at half deflection. When R is much larger than S, G is approximately S.",
            "Why does the needle deflect less after the shunt is introduced?", "Some current takes the parallel path.",
            C(0, 2.2f, "Find the galvanometer needle.").Review("Find the needle", "The galvanometer needle shows the current through the instrument.").Look("Galvanometer G", "Galvanometer"),
            C(2.2f, 5, "Note the first deflection.").Review("First deflection", "With the main key closed, note how far the needle moves from zero."),
            C(5, 7.5f, "The shunt adds a path.").Review("Shunt path", "Closing the shunt key gives the current a second path through the shunt S.").Look("Shunt key K2", "Shunt key"),
            C(7.5f, 12, "The deflection is halved.").Review("Half deflection", "Less current passes through the galvanometer, so the needle falls to half its first deflection. Then G = RS / (R - S).").Look("Galvanometer G", "Galvanometer")) { Quiz = Q("Why does the needle drop after the shunt key closes?", 0, "The shunt gives the current a second path, so less flows through the galvanometer and its deflection falls.", "Galvanometer G", "Galvanometer", "Some current takes the shunt path", "The source runs down", "The galvanometer switches off") },

        // Magnet: compass travels from N to S along the field line 3-10 s; dots appear from ~3.6 s.
        new Record(112, "Magnetic field of a bar magnet",
            "Start at the north pole. The plotting compass moves along a curve, its needle turns to follow the field, and a dot marks each position on the way to the south pole.",
            "The north-seeking end of the compass points along the local magnetic field. Outside a bar magnet, field lines point from its north pole toward its south pole.",
            "Join the marked positions to trace a field line. The arrows represent the field; the compass does not create those lines.",
            "What does a compass show at one position?", "The local direction of the magnetic field.",
            C(0, 3, "Find the magnet's north pole.").Review("North pole", "Start at the magnet's north pole, N.").Look("Bar magnet/North pole", "North pole"),
            C(3, 5, "Watch the compass needle turn.").Review("Compass turns", "The compass needle's north-seeking end turns to point along the field.").Look("Tracing compass", "Compass"),
            C(5, 8, "Each dot marks a position.").Review("Mark positions", "A dot marks each position as the compass moves along the curve.").Look("Traced field points", "Marked points"),
            C(8, 12, "Follow the line toward south.").Review("Field line", "Join the dots to trace a field line running from north to south outside the magnet.").Look("Bar magnet/South pole", "South pole")) { Quiz = Q("Which way does the compass needle point?", 2, "Its north-seeking end lines up with the local field, which runs from the north pole round to the south pole outside the magnet.", "Tracing compass", "Compass", "Always at the north pole", "Across the field line", "Along the field line, N toward S") },
    };
}
