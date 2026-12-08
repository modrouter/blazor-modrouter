// Checks the arithmetic of mod-router-transitions.js: velocity, projection, the swipe verdict and the spring. Needs Node 22+
// only, no browser:
//   node tools/test-transitions.mjs
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const source = readFileSync(new URL('../../ModRouter/wwwroot/mod-router-transitions.js', import.meta.url), 'utf8');
const { clamp, rubberBand, releaseVelocity, projectedDistance, shouldCompleteSwipe, spring, springDuration } =
  await import('data:text/javascript,' + encodeURIComponent(source));

let failed = 0;

function check(name, test) {
  try {
    test();
    console.log(`PASS  ${name}`);
  } catch (error) {
    failed++;
    console.log(`FAIL  ${name}\n      ${error.message}`);
  }
}

const near = (actual, expected, tolerance = 1e-3) =>
  assert.ok(Math.abs(actual - expected) <= tolerance, `${actual} is not within ${tolerance} of ${expected}`);

check('clamp keeps a value in range', () => {
  assert.deepEqual([clamp(-1, 0, 1), clamp(0.5, 0, 1), clamp(2, 0, 1)], [0, 0.5, 1]);
});

check('rubber banding resists more the further it is pulled', () => {
  const short = rubberBand(50, 400);
  const long = rubberBand(500, 400);
  assert.ok(short > 0 && short < 50);
  assert.ok(long < 400 && long / 500 < short / 50);
  near(rubberBand(-50, 400), -short);
  assert.equal(rubberBand(0, 400), 0);
});

check('velocity is measured over the last 100 ms only', () => {
  const samples = [{ x: 0, t: 0 }, { x: 5, t: 500 }, { x: 55, t: 550 }, { x: 105, t: 600 }];
  near(releaseVelocity(samples, 600), 1);
});

check('a finger that rested before lifting has no velocity', () => {
  assert.equal(releaseVelocity([{ x: 0, t: 0 }, { x: 80, t: 50 }], 400), 0);
  assert.equal(releaseVelocity([], 0), 0);
  assert.equal(releaseVelocity([{ x: 1, t: 5 }, { x: 9, t: 5 }], 5), 0);
});

check('the projection looks ahead along the velocity', () => {
  assert.equal(projectedDistance(100, 0.5, 180), 190);
});

check('a slow drag completes only past the threshold', () => {
  assert.equal(shouldCompleteSwipe(190, 0, 400, {}), false);
  assert.equal(shouldCompleteSwipe(210, 0, 400, {}), true);
  assert.equal(shouldCompleteSwipe(210, 0, 400, { threshold: 0.8 }), false);
});

check('a short fast flick completes, a tiny one does not', () => {
  assert.equal(shouldCompleteSwipe(40, 1.5, 400, {}), true);
  assert.equal(shouldCompleteSwipe(8, 5, 400, {}), false);
});

check('a finger that turned back does not go back, however far it was', () => {
  assert.equal(shouldCompleteSwipe(300, -0.5, 400, {}), false);
});

// Damping below, at and above critical for mass 1 and stiffness 300 (critical is about 34.64).
for (const damping of [10, 2 * Math.sqrt(300), 35, 80]) {
  check(`the spring with damping ${damping.toFixed(1)} starts as given and comes to rest`, () => {
    const solve = spring(0.2, 1, 1.5, { damping });
    near(solve(0).position, 0.2);
    near(solve(0).velocity, 1.5);
    near(solve(3).position, 1);
    near(solve(3).velocity, 0);
  });

  check(`the velocity of the spring with damping ${damping.toFixed(1)} is the slope of its position`, () => {
    const solve = spring(0, 1, 0, { damping });
    for (const t of [0.02, 0.1, 0.3]) {
      near(solve(t).velocity, (solve(t + 1e-5).position - solve(t - 1e-5).position) / 2e-5);
    }
  });
}

check('an interrupted spring carries its position and velocity into the new one', () => {
  const first = spring(0, 1, 0);
  const at = first(0.08);
  const back = spring(at.position, 0, at.velocity)(0);
  near(back.position, at.position);
  near(back.velocity, at.velocity);
});

check('the duration is when the spring rests, and never more than the maximum', () => {
  const solve = spring(1, 0, 0);
  const time = springDuration(solve, 0);
  assert.ok(time > 200 && time < 1200, `took ${time} ms`);
  assert.ok(Math.abs(solve(time / 1000).position) <= 0.0005);
  assert.equal(springDuration(spring(1, 0, 0, { damping: 0.1 }), 0, { maximumDuration: 600 }), 600);
});

if (failed > 0) {
  console.error(`\n${failed} failed`);
  process.exit(1);
}
