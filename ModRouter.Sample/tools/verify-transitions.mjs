// Real-browser check of per-route page transitions. Run the sample first, then:
//   node tools/verify-transitions.mjs http://localhost:5199/
// ?transitions=1 turns view transitions on in the sample (the other checks run without them).
import { launch, sleep, waitFor } from './cdp.mjs';

const url = process.argv[2] ?? 'http://localhost:5199/';
const page = await launch();
const failures = [];
let checks = 0;

function check(name, actual, expected) {
  checks++;
  const ok = JSON.stringify(actual) === JSON.stringify(expected);
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `\n      expected ${JSON.stringify(expected)}\n      actual   ${JSON.stringify(actual)}`}`);
  if (!ok) failures.push(name);
}

// Records every view transition the router starts: what <html> said, and, once the browser is ready to animate, which
// keyframes run on which pseudo-element and how tall the two snapshots of the page area are.
const recorder = `
  window.__vt = [];
  const original = Document.prototype.startViewTransition;
  Document.prototype.startViewTransition = function (update) {
    const fault = window.__fault;
    window.__fault = null;
    if (fault === 'throw') {
      throw new DOMException('refused', 'InvalidStateError');
    }
    if (fault === 'stall') {
      // A browser that does not paint: the update step runs only when the transition is skipped.
      let done;
      return { ready: new Promise(() => {}), finished: new Promise(resolve => { done = resolve; }), skipTransition: () => { Promise.resolve(update()).then(done); } };
    }
    const root = document.documentElement;
    const entry = { name: root.getAttribute('data-mod-transition'), direction: root.getAttribute('data-mod-direction'), oldHeight: document.getElementById('body')?.offsetHeight ?? 0 };
    window.__vt.push(entry);
    const transition = original.call(this, () => { entry.pictured = document.getElementById("body")?.innerText.split(" ")[0] ?? null; if (window.__force) root.setAttribute("data-mod-transition", window.__force); return update(); });
    transition.ready.then(() => {
      entry.animations = document.getAnimations()
        .filter(a => a.effect?.pseudoElement?.includes('mod-page'))
        .map(a => a.effect.pseudoElement.replace('::view-transition-', '') + ' ' + a.animationName).sort();
      entry.newHeight = document.getElementById('body').offsetHeight;
      entry.snapshots = ['old', 'new'].map(side => Math.round(parseFloat(getComputedStyle(root, '::view-transition-' + side + '(mod-page)').height)));
      entry.ready = true;
    }, () => { entry.skipped = true; });
    return transition;
  };`;

const evaluate = body => page.evaluate(body);
const count = () => evaluate(`return window.__vt.length;`);
const last = () => evaluate(`return window.__vt.at(-1) ?? null;`);
const what = async () => { const t = await last(); return [t?.name ?? null, t?.direction ?? null]; };
const attributes = () => evaluate(`const r = document.documentElement; return [r.getAttribute('data-mod-transition'), r.getAttribute('data-mod-direction')];`);
const go = async script => { await evaluate(`${script}; return true;`); await sleep(900); };
const click = id => go(`document.getElementById(${JSON.stringify(id)}).click()`);

try {
  await page.send('Page.addScriptToEvaluateOnNewDocument', { source: recorder });
  await page.navigate(url + '?transitions=1');
  await waitFor(page, `document.getElementById('home') !== null`);
  await sleep(600);

  await click('link-customers');
  check('the picture of the old page is taken before the new one renders', (await last()).pictured, 'Home');
  check('forward uses the transition of the page opened', await what(), ['slide', 'forward']);
  check('slide forward: old leaves left, new enters from the right', (await last()).animations, ['new(mod-page) mod-slide-in-right', 'old(mod-page) mod-slide-out-left']);
  const first = await last();
  check('neither snapshot of the page area is stretched', first.snapshots, [first.oldHeight, first.newHeight]);
  check('the attributes are removed when the transition ends', await attributes(), [null, null]);

  await go(`history.back()`);
  check('back uses the transition of the page left', await what(), ['slide', 'back']);
  check('slide back is mirrored', (await last()).animations, ['new(mod-page) mod-slide-in-left', 'old(mod-page) mod-slide-out-right']);

  await go(`history.forward()`);
  check('forward through history is forward', await what(), ['slide', 'forward']);

  await page.send('Page.reload');
  await sleep(500);
  await waitFor(page, `document.getElementById('customers') !== null`);
  await sleep(600);
  await go(`history.back()`);
  check('back after a reload is still back', (await last())?.direction, 'back');

  await click('link-customers');
  await go(`Blazor.navigateTo('customers/42', { replaceHistoryEntry: true })`);
  check('a replace is forward', (await last())?.direction, 'forward');

  const before = await count();
  await go(`Blazor.navigateTo('long/1')`);
  check('none starts no transition', [await count(), await evaluate(`return location.pathname.endsWith('/long/1');`)], [before, true]);

  await evaluate(`const extra = document.createElement('div'); extra.className = 'mod-page-transition'; extra.textContent = 'x'; document.body.append(extra); return true;`);
  await click('link-customers');
  check('a second page-area element skips the animation and still switches the page', [(await last()).skipped === true, await evaluate(`return document.getElementById('customers') !== null;`)], [true, true]);
  check('and leaves no attributes behind', await attributes(), [null, null]);

  // The sample declares only slide: the other presets are checked by renaming the transition before the browser animates it.
  await evaluate(`document.querySelector('body > .mod-page-transition').remove(); return true;`);
  for (const [preset, forward, back] of [
    ['fade', ['mod-fade-in', 'mod-fade-out'], ['mod-fade-in', 'mod-fade-out']],
    ['lift', ['mod-lift-in', 'mod-fade-out'], ['mod-fade-in', 'mod-lift-out']],
  ]) {
    await evaluate(`window.__force = '${preset}'; return true;`);
    await click('link-home');
    check(preset + ' forward animates the page area', (await last()).animations, ['new(mod-page) ' + forward[0], 'old(mod-page) ' + forward[1]]);
    await go(`history.back()`);
    check(preset + ' back animates the page area', (await last()).animations, ['new(mod-page) ' + back[0], 'old(mod-page) ' + back[1]]);
  }

  await evaluate(`window.__force = null; return true;`);
  const shown = id => evaluate(`return document.getElementById(${JSON.stringify(id)}) !== null;`);
  for (const fault of ['stall', 'throw']) {
    await click('link-home');
    await evaluate(`window.__fault = '${fault}'; return true;`);
    await click('link-customers');
    check(`${fault}: the page still switches`, await shown('customers'), true);
    check(`${fault}: no attributes are left behind`, await attributes(), [null, null]);
    const earlier = await count();
    await click('link-home');
    check(`${fault}: the next navigation animates again`, await count(), earlier + 1);
  }

  // 'throw' is reported by the router as a failed effect, on purpose.
  check('no router warnings or exceptions in the browser console', page.messages.filter(m => (/without a prepared navigation|^fail:|^crit:|^warn: ModRouter|Unhandled exception/.test(m) && !/refused/.test(m)) || m.startsWith('EXCEPTION')), []);
} catch (error) {
  failures.push('script error: ' + error.message);
  console.log('ERROR ' + error.message);
} finally {
  await page.close();
}

console.log(`\n${checks - failures.length}/${checks} checks passed${failures.length ? '; failed: ' + failures.join('; ') : ''}`);
process.exit(failures.length ? 1 : 0);
