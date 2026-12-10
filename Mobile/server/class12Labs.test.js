const assert = require('node:assert/strict');
const { test } = require('node:test');
const { class12Labs, class12LabFromId } = require('../src/data/class12Labs.ts');

const lab = number => class12Labs.find(item => item.number === number);
const first = (number, values) => lab(number).calculate(values)[0][1];
const near = (actual, expected, tolerance) => assert.ok(Math.abs(actual - expected) <= tolerance, `${actual} ≠ ${expected}`);

test('class 12 calculations reproduce the journal’s worked values', () => {
  near(first(1, [68, 67.5, 30]), 0.013, 0.001);
  near(first(5, [1.16, 1.0, 720, 27.5, 65.2, 32, 35]), 835.2 / 203.85, 0.001); // journal mis-adds this denominator as 197.85
  near(first(6, [1.16, 1.0, 720, 63.2, 27.5, 32, 35]), 1.0053, 0.001);
  near(first(7, [7, 43.3, 56.7]), 5.34, 0.01);
  near(first(9, [3500, 100]), 102.941, 0.001);
  near(first(10, [2.9, 2.8, 120]), 3360, 0.5);
  near(first(13, [5, 0.8]), 6.25, 0.001);
  near(lab(14).calculate([10, 36, 50])[1][1], 318.3, 0.5);
});

test('every class 12 lab with readings can calculate and rejects bad input', () => {
  for (const item of class12Labs) {
    assert.equal(item.readings.length > 0, typeof item.calculate === 'function', `lab ${item.number}`);
    assert.throws(() => item.calculate(item.readings.map(() => -1)), `lab ${item.number}`);
  }
  assert.equal(class12LabFromId(129).number, 9);
});
