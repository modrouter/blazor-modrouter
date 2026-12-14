// One real-browser smoke check per sample: start it, drive it in headless Chrome, stop it.
//   node samples/tools/smoke.mjs                 every sample
//   node samples/tools/smoke.mjs webassembly     only those named
// Run from anywhere. Needs the .NET SDK, Node 22+ and Chrome (CHROME_PATH overrides where to find it).
import { spawn, spawnSync } from 'node:child_process';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { launch, sleep, waitFor } from '../../ModRouter.BrowserTests/tools/cdp.mjs';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const sel = id => `document.querySelector('[data-testid="${id}"]')`;

// Helpers over one page and one sample address. `ready` is the element that says the page has finished starting.
function drive(page, url, ready = '.sample[data-interactive]') {
  const evaluate = body => page.evaluate(body);
  return {
    evaluate,
    path: () => evaluate(`return location.pathname;`),
    text: id => evaluate(`return ${sel(id)}?.textContent.trim() ?? null;`),
    // A fresh page load, then wait for the heading of a ready page: a server prerender shows the heading before the page is interactive.
    async open(path) {
      await page.navigate(url + path);
      await waitFor(page, `document.querySelector('${ready} .sample-main h1') !== null`, 60000);
    },
    async click(id, then) {
      await evaluate(`${sel(id)}.click(); return true;`);
      await waitFor(page, then);
    },
  };
}

// A guarded page sends a visitor to sign in, and back.
async function signsIn(page, url, check, where = '', ready) {
  const { evaluate, path, text, open, click } = drive(page, url, ready);
  await open('/account');
  check('a signed-out visitor is sent to sign in' + where, [await path(), await evaluate(`return new URLSearchParams(location.search).get('returnUrl');`)], ['/sign-in', '/account']);
  await click('sign-in', `${sel('account-user')} !== null`);
  check('and back after signing in' + where, [await path(), await text('account-user')], ['/account', 'Ada']);
}

// Anyone can write a returnUrl into a link: signing in must not follow it out of the app.
async function staysInApp(page, url, check, ready) {
  const { evaluate, open, click } = drive(page, url, ready);
  for (const outside of ['https://example.com/', '//example.com/', '/\t/example.com/', '/\n/example.com/']) {
    await open('/sign-in?returnUrl=' + encodeURIComponent(outside));
    await click('sign-in', `location.pathname === '/' || location.host !== '${new URL(url).host}'`);
    await sleep(500);
    check(`a returnUrl of ${JSON.stringify(outside)} does not leave the app`, await evaluate(`return [location.host, location.pathname];`), [new URL(url).host, '/']);
  }
}

// The bookshop, whatever hosts it.
async function hosting(page, url, check, ready) {
  const { evaluate, path, text, open, click } = drive(page, url, ready);

  await open('/books/1');
  check('a deep link renders the book', await text('book-title'), 'Frankenstein');
  check('the readout names the route', (await text('route-readout')).startsWith('book · '), true);
  await open('/books/1');
  check('a reload comes back to the same book', await text('book-title'), 'Frankenstein');

  await click('nav-books', `${sel('book-link-2')} !== null`);
  await click('book-link-2', `location.pathname === '/books/2' && ${sel('book-title')} !== null`);
  check('links navigate', await path(), '/books/2');

  await open('/books/999');
  check('an unknown book says so', await text('no-book'), 'No such book');

  await signsIn(page, url, check, '', ready);

  await staysInApp(page, url, check, ready);

  await page.navigate(url + '/nowhere');
  await waitFor(page, `${sel('not-found')} !== null`, 60000);
  check('an unknown address shows not found', await text('not-found'), 'Not found');
}

// What only a host that renders on the server can answer: real status codes.
async function statusCodes(url, check) {
  const status = path => fetch(url + path, { redirect: 'manual' });

  const book = await status('/books/1');
  check('a book answers 200 with the book in the HTML', [book.status, (await book.text()).includes('Frankenstein')], [200, true]);
  check('an unknown address answers 404', (await status('/nowhere')).status, 404);
  const account = await status('/account');
  check('a guarded page answers 302 to sign in', [account.status, (account.headers.get('location') ?? '').includes('/sign-in')], [302, true]);
}

// One visit, one load: what the prerender loaded is carried to the interactive page.
async function loadsOnce(page, url, check) {
  // Every load id the page ever shows: a second run of the loader after the prerender would add one.
  await page.send('Page.addScriptToEvaluateOnNewDocument', { source: `
    window.__loads = new Set();
    new MutationObserver(() => {
      const id = ${sel('load-id')}?.textContent;
      if (id) window.__loads.add(id);
    }).observe(document, { childList: true, subtree: true, characterData: true });` });
  await drive(page, url).open('/books/1');
  await sleep(1500);
  check('the prerendered data is reused, not loaded again', await page.evaluate(`return window.__loads.size;`), 1);
}

async function server(page, url, check) {
  await hosting(page, url, check);
  await statusCodes(url, check);
  await loadsOnce(page, url, check);
}

// Auto renders over a circuit on the first visit and in WebAssembly once its files are cached. The same app has to work in both.
async function auto(page, url, check) {
  await server(page, url, check);

  const { text, open, click } = drive(page, url);
  const bookTwo = async () => {
    await click('nav-books', `${sel('book-link-2')} !== null`);
    await click('book-link-2', `location.pathname === '/books/2' && ${sel('loaded-in')} !== null`);
    return text('loaded-in');
  };

  let where;
  for (const end = Date.now() + 60000; where !== 'browser' && Date.now() < end; await sleep(where === 'browser' ? 0 : 3000)) {
    await open('/books');
    where = await bookTwo();
  }
  check('a later visit runs in WebAssembly', where, 'browser');

  await signsIn(page, url, check, ' in WebAssembly');
  check('and that page was running in the browser', await bookTwo(), 'browser');
}

// No circuit and no WebAssembly: every page is server HTML, and blazor.web.js swaps it in on a link click.
async function staticSsr(page, url, check) {
  const ready = '.sample';
  await hosting(page, url, check, ready);
  await statusCodes(url, check);

  const { evaluate, open, click } = drive(page, url, ready);
  await open('/books');
  await evaluate(`window.__samePage = true; return true;`);
  await click('book-link-2', `location.pathname === '/books/2' && ${sel('book-title')} !== null`);
  check('a link click is an enhanced navigation, not a reload', await evaluate(`return window.__samePage === true;`), true);

  const forged = await fetch(url + '/account', { redirect: 'manual', headers: { cookie: 'sample-user=Ada' } });
  check('a cookie typed by hand signs nobody in', forged.status, 302);

  // The browser is still signed in from above.
  await open('/');
  await click('sign-out', `${sel('sign-out')} === null && document.querySelector('${ready} .sample-main h1') !== null`);
  await open('/account');
  check('signing out ends the session', await evaluate(`return location.pathname;`), '/sign-in');

  for (const outside of ['https://example.com/', '//example.com/', '/\\example.com', '/\t/example.com']) {
    const answer = await fetch(url + '/sign-in-as?returnUrl=' + encodeURIComponent(outside), { redirect: 'manual' });
    check(`the sign-in endpoint does not redirect to ${JSON.stringify(outside)}`, [answer.status, answer.headers.get('location')], [302, '/']);
  }
}

// The same app three times, its routes declared three ways: it has to behave the same.
async function routeSources(page, url, check, { bookTitle }) {
  const { evaluate, path, text, open, click } = drive(page, url);
  const present = id => evaluate(`return ${sel(id)} !== null;`);
  const value = id => evaluate(`return ${sel(id)}.value;`);
  const type = (id, typed) => evaluate(`const field = ${sel(id)}; field.focus(); field.value = '${typed}'; field.dispatchEvent(new Event('input', { bubbles: true })); return true;`);
  const asked = () => waitFor(page, `${sel('discard-prompt')} !== null`);
  const keepEditing = () => click('keep-editing', `${sel('discard-prompt')} === null`);

  await open('/books/1');
  check('a deep link renders the book', await text('book-title'), 'Frankenstein');
  await waitFor(page, `document.title === '${bookTitle}'`).catch(() => {});
  check('the browser tab has the route title', await evaluate(`return document.title;`), bookTitle);
  check('the breadcrumb follows the nesting', await evaluate(`return [...document.querySelectorAll('.mod-breadcrumb-link, .mod-breadcrumb-current')].map(e => e.textContent.trim());`), ['Home', 'Books', bookTitle]);

  await click('tab-author', `location.pathname === '/books/1/author' && ${sel('author-name')} !== null`);
  await waitFor(page, `document.title === 'Author'`).catch(() => {});
  check('a tab is a child route inside the book', [await text('book-title'), await evaluate(`return document.title;`)], ['Frankenstein', 'Author']);

  await open('/library');
  check('the alias shows the books and keeps its address', [await path(), await present('book-link-1')], ['/library', true]);

  await open('/books');
  await type('book-filter', 'frank');
  await waitFor(page, `location.search === '?q=frank' && ${sel('book-link-2')} === null`);
  await sleep(500);
  check('the filter is in the address and keeps the focus', [await present('book-link-1'), await evaluate(`return document.activeElement === ${sel('book-filter')};`)], [true, true]);
  await open('/books?q=frank');
  check('a reload keeps the filter', [await present('book-link-1'), await present('book-link-2')], [true, false]);

  // The leave guard. Back has to stay inside the app, so the form is reached by a click. No full load while a note is unsaved:
  // the browser's own prompt would stop the run.
  await open('/books/1');
  await click('tab-edit', `${sel('note-input')} !== null`);
  const warnsOnReload = () => evaluate(`const leaving = new Event('beforeunload', { cancelable: true }); window.dispatchEvent(leaving); return leaving.defaultPrevented;`);
  await type('note-input', 'draft');
  await sleep(500);
  check('a reload or a closed tab would warn too', await warnsOnReload(), true);
  await click('tab-overview', `${sel('discard-prompt')} !== null`);
  check('leaving an unsaved note asks first', await path(), '/books/1/edit');
  const focused = id => evaluate(`return document.activeElement === ${sel(id)};`);
  await sleep(300);
  check('the question takes the focus', await focused('keep-editing'), true);
  await keepEditing();
  await sleep(300);
  check('keep editing gives the focus back to the note', await focused('note-input'), true);
  check('keep editing keeps the text', await value('note-input'), 'draft');
  await click('tab-overview', `${sel('discard-prompt')} !== null`);
  check('the question does not look like the help panel', await evaluate(`const line = e => getComputedStyle(e).borderTopColor; return line(${sel('discard-prompt')}) !== line(document.querySelector('.sample-try'));`), true);
  await keepEditing();

  await evaluate(`history.back(); return true;`);
  await asked();
  await sleep(500);
  check('Back asks too, and the address stays', await path(), '/books/1/edit');
  await keepEditing();

  await click('tab-author', `${sel('discard-prompt')} !== null`);
  await evaluate(`${sel('nav-books')}.click(); return true;`);
  await sleep(500);
  check('a second link leaves one question', await evaluate(`return document.querySelectorAll('[data-testid="discard-prompt"]').length;`), 1);
  check('and that question has the focus', await focused('keep-editing'), true);
  await click('discard', `location.pathname === '/books' && ${sel('book-link-1')} !== null`);
  check('and discarding goes where the last link pointed', await path(), '/books');

  await click('book-link-1', `${sel('tab-edit')} !== null`);
  await click('tab-edit', `${sel('note-input')} !== null`);
  check('a discarded note is gone', await value('note-input'), '');
  await type('note-input', 'kept');
  await click('save-note', `location.pathname === '/books/1' && ${sel('note')} !== null`);
  check('saving leaves without asking', [await present('discard-prompt'), await text('note')], [false, 'kept']);
  check('and nothing warns on reload any more', await warnsOnReload(), false);

  await open('/books/1/edit');
  await click('nav-books', `${sel('book-link-2')} !== null`);
  await click('book-link-2', `location.pathname === '/books/2' && ${sel('tab-edit')} !== null`);
  await click('tab-edit', `location.pathname === '/books/2/edit' && ${sel('note-input')} !== null`);
  await type('note-input', 'x');
  await evaluate(`history.go(-3); return true;`);
  await asked();
  await click('discard', `location.pathname === '/books/1/edit' && ${sel('discard-prompt')} === null`);
  await sleep(500);
  check('jumping to another book asks, and its note does not come along', await value('note-input'), '');

  // Keeping the note after a jump through history: the address and the text both stay.
  await click('nav-books', `${sel('book-link-2')} !== null`);
  await click('book-link-2', `location.pathname === '/books/2' && ${sel('tab-edit')} !== null`);
  await click('tab-edit', `location.pathname === '/books/2/edit' && ${sel('note-input')} !== null`);
  await type('note-input', 'still here');
  await evaluate(`history.go(-3); return true;`);
  await asked();
  await keepEditing();
  await sleep(800);
  check('keep editing after a jump through history stays put', [await path(), await value('note-input')], ['/books/2/edit', 'still here']);
  await click('tab-overview', `${sel('discard-prompt')} !== null`);
  await click('discard', `location.pathname === '/books/2' && ${sel('discard-prompt')} === null`);

  await open('/library/1/edit');
  await type('note-input', 'aliased');
  await click('tab-overview', `${sel('discard-prompt')} !== null`);
  check('under the alias, leaving asks too', await path(), '/library/1/edit');
  await click('discard', `${sel('discard-prompt')} === null && ${sel('note')} !== null`);

  for (const missing of ['/books/999', '/books/999/edit']) {
    await open(missing);
    check(`${missing} says there is no such book`, await text('no-book'), 'No such book');
  }

  await signsIn(page, url, check);
  await click('nav-orders', `location.pathname === '/orders'`);
  check('the other member page is open once signed in', await path(), '/orders');
  await open('/orders');
  check('and guarded after a reload', await path(), '/sign-in');

  await staysInApp(page, url, check);

  await page.navigate(url + '/nowhere');
  await waitFor(page, `${sel('not-found')} !== null`, 60000);
  check('an unknown address shows not found', await text('not-found'), 'Not found');
}

async function fluentRoutes(page, url, check) {
  await routeSources(page, url, check, { bookTitle: 'Frankenstein' });

  const { path, open } = drive(page, url);
  await open('/shop/1');
  check('an old address redirects to the book', await path(), '/books/1');
}

async function pageRoutes(page, url, check) {
  // Page attributes cannot compute a title.
  await routeSources(page, url, check, { bookTitle: 'Book' });
}

async function markupRoutes(page, url, check) {
  await routeSources(page, url, check, { bookTitle: 'Frankenstein' });
}

// A page over a slow API, with the count of queries the server says it is running.
function slowQueries(page, url) {
  const app = drive(page, url);
  const running = () => app.evaluate(`return Number(${sel('running')}.textContent.trim());`);
  return {
    ...app,
    running,
    present: id => app.evaluate(`return ${sel(id)} !== null;`),
    shows: id => waitFor(page, `${sel(id)} !== null`, 30000),
    // The count is polled, so give it time to change; the check after it says what it became.
    settles: n => waitFor(page, `${sel('running')}?.textContent.trim() === '${n}'`, 8000).catch(() => {}),
    speed: ms => app.evaluate(`const s = ${sel('speed')}; s.value = '${ms}'; s.dispatchEvent(new Event('change', { bubbles: true })); return true;`),
  };
}

async function streamingBook(page, url, check) {
  const { evaluate, text, open, click, present, shows, settles, running, speed } = slowQueries(page, url);
  const home = () => click('nav-home', `location.pathname === '/'`);
  const book = () => click('nav-book', `${sel('book-title')} !== null`);

  await open('/');
  await speed(2000);
  await book();
  check('the page shows before anything slow', [await text('book-title'), await present('author'), await present('price'), await present('stock'), await present('reviews')], ['Frankenstein', false, false, false, false]);
  await settles(4);
  check('four slow queries are running', await running(), 4);
  await home();
  await settles(0);
  check('leaving the page stops them on the server', await running(), 0);

  await evaluate(`
    const real = window.fetch.bind(window);
    window.__nonsense = 0;
    window.fetch = (input, init) => {
      if (String(input?.url ?? input).includes('/api/queries/running') && window.__nonsense < 2) {
        window.__nonsense++;
        return Promise.resolve(new Response('not a number', { headers: { 'content-type': 'application/json' } }));
      }
      return real(input, init);
    };
    return true;`);
  await sleep(2000);
  await speed(2000);
  await book();
  await settles(4);
  check('a bad answer does not stop the running count', [await evaluate(`return window.__nonsense;`), await running()], [2, 4]);
  await home();
  await settles(0);

  await speed(500);
  await book();
  await shows('author');
  check('the deferred values arrive one by one', await present('reviews'), false);
  await shows('reviews');
  await shows('price-error');
  check('one failure leaves the others', [await present('author'), await present('stock'), await present('price')], [true, true, false]);

  await click('price-retry', `${sel('price')} !== null`);
  check('retry brings the price', await present('price-error'), false);

  await open('/books/999');
  await sleep(1500);
  const asked = await evaluate(`return performance.getEntriesByType('resource').filter(e => e.name.includes('/api/books/999/')).length;`);
  check('an unknown book starts no slow query', [await text('no-book'), asked], ['No such book', 0]);
  check('an unknown API address is not the app', (await fetch(url + '/api/nope')).status, 404);
}

async function streamingSearch(page, url, check) {
  const { evaluate, text, open, click, shows, settles, running, speed } = slowQueries(page, url);
  const hits = () => evaluate(`return document.querySelectorAll('[data-testid="hit"]').length;`);
  const done = () => waitFor(page, `${sel('found-count')} !== null && ${sel('search-more')} === null && ${sel('search-fallback')} === null`, 30000);
  const search = (words, breaks = false) => evaluate(`
    const field = ${sel('search-text')}; field.value = ${JSON.stringify(words)}; field.dispatchEvent(new Event('input', { bubbles: true }));
    const box = ${sel('search-break')}; if (box.checked !== ${breaks}) box.click();
    ${sel('search-go')}.click(); return true;`);

  await open('/');
  await speed(500);
  await click('nav-search', `${sel('search-text')} !== null`);
  await sleep(1000);
  check('no words, no query', await running(), 0);

  await search('');
  await shows('search-more');
  const partial = await evaluate(`return [document.querySelectorAll('[data-testid="hit"]').length, Number(${sel('found-count')}.textContent.match(/\\d+/)[0])];`);
  check('results show while the query still runs, with their count', [partial[0] < 20, partial[0] === partial[1]], [true, true]);
  await settles(1);

  await search('persuasion');
  await shows('search-fallback');
  await sleep(1500);
  check('a new search stops the old query', await running(), 1);
  await click('nav-home', `location.pathname === '/'`);
  await settles(0);
  check('leaving the search stops its query', await running(), 0);

  await speed(100);
  await click('nav-search', `${sel('search-text')} !== null`);
  await search('persuasion');
  await done();
  check('the finished search', await hits(), 4);
  await search('persuasion');
  await shows('search-more');
  await done();
  check('the same words search again', await hits(), 4);

  await search('zzz');
  await shows('search-empty');
  check('nothing found says so', await hits(), 0);

  await search('', true);
  await shows('search-error');
  check('a broken stream keeps what it had', await hits(), 3);

  await search('s & #t', false);
  await shows('search-empty');
  check('the words survive the address', await evaluate(`return [new URLSearchParams(location.search).get('q'), ${sel('search-text')}.value];`), ['s & #t', 's & #t']);

  await open('/search?q=harbour');
  await done();
  check('a deep link runs the search', [await hits(), await text('found-count')], [5, '5 found']);
}

async function streaming(page, url, check) {
  await streamingBook(page, url, check);
  await streamingSearch(page, url, check);
}

// Records every view transition the router starts: what ran on the screen, for how long, and whether it is clipped to it.
const screenRecorder = `
  window.__runs = [];
  const original = Document.prototype.startViewTransition;
  Document.prototype.startViewTransition = function (update) {
    let old;
    // The update runs once the browser has pictured the old page, so the heading on screen now is what it pictured.
    const transition = original.call(this, () => { old = document.querySelector('.sample-main h1')?.textContent; return update(); });
    transition.ready.then(() => {
      const animations = document.getAnimations().filter(a => a.effect?.pseudoElement?.includes('(screen)') && /^p(ush|op)-/.test(a.animationName));
      window.__runs.push({
        old,
        names: animations.map(a => a.animationName).sort(),
        ms: animations[0]?.effect.getTiming().duration,
        clip: getComputedStyle(document.documentElement, '::view-transition-group(screen)').overflow,
      });
    }, () => window.__runs.push({ names: 'skipped' }));
    return transition;
  };`;

function phoneApp(page, url) {
  const app = drive(page, url);
  const settled = () => sleep(800);
  return {
    ...app,
    settled,
    present: id => app.evaluate(`return ${sel(id)} !== null;`),
    tap: async id => { await app.evaluate(`${sel(id)}.click(); return true;`); await settled(); },
    ran: () => app.evaluate(`return window.__runs.at(-1)?.names ?? null;`),
    history: async go => { await app.evaluate(`history.${go}(); return true;`); await settled(); },
    // The first screen of a page load is not animated, and the router needs a moment before the next one can be.
    start: async path => { await app.open(path); await settled(); },
  };
}

const push = ['push-in', 'push-under'];
const pop = ['pop-out', 'pop-reveal'];

// Live transitions: what is on screen is read from the wrappers, and the drag is real mouse and touch input.
async function fluid(page, url, check) {
  const { evaluate, path, open } = drive(page, url);
  const pages = (outlet = 0) => evaluate(`return [...document.querySelectorAll('[data-mr-outlet="${outlet}"] > [data-mr-page]')].map(e => e.dataset.mrPage + ':' + (e.querySelector('h1')?.textContent.trim() ?? ''));`);
  const idle = () => waitFor(page, `[...document.querySelectorAll('.mr-transition-host')].every(h => (h.dataset.mrState ?? 'idle') === 'idle') && !document.querySelector('[data-mr-page="leaving"]') && !document.getAnimations().some(a => a.effect?.target?.closest('.mr-transition-host') && a.constructor.name === 'Animation')`);
  const tap = async (id, then) => { await evaluate(`${sel(id)}.click(); return true;`); await waitFor(page, then); };
  const heading = name => `document.querySelector('[data-mr-page="active"] h1')?.textContent.trim() === '${name}'`;
  const box = () => evaluate(`const b = document.querySelector('[data-mr-outlet="0"]').getBoundingClientRect(); return { x: b.left, y: b.top, w: b.width, h: b.height };`);
  const mouse = (type, x, y) => page.send('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons: type === 'mouseReleased' ? 0 : 1, clickCount: 1 });
  const touch = (type, x, y) => page.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y }] });
  // From the edge to `to` of the width in `steps` moves `pause` ms apart, then lift.
  async function drag(send, names, to, steps, pause, hold = 0) {
    const b = await box();
    const y = b.y + b.h * 0.6;
    await send(names[0], b.x + 6, y);
    for (let i = 1; i <= steps; i++) {
      await send(names[1], b.x + 6 + b.w * to * i / steps, y);
      await sleep(pause);
    }
    await sleep(hold);
    await send(names[2], b.x + 6 + b.w * to, y);
  }
  const byMouse = (...args) => drag(mouse, ['mousePressed', 'mouseMoved', 'mouseReleased'], ...args);
  const byTouch = (...args) => drag(touch, ['touchStart', 'touchMove', 'touchEnd'], ...args);

  await page.send('Emulation.setDeviceMetricsOverride', { width: 1100, height: 900, deviceScaleFactor: 1, mobile: false });
  await open('/');
  await evaluate(`window.__states = []; document.addEventListener('mr:transition', e => window.__states.push(e.detail.state)); return true;`);
  await sleep(500);

  await evaluate(`${sel('person-1')}.click(); return true;`);
  await waitFor(page, `document.querySelector('[data-mr-page="leaving"]') !== null && document.getAnimations().length > 0`);
  await sleep(120);
  const mid = await evaluate(`const x = s => new DOMMatrix(getComputedStyle(document.querySelector(s)).transform).m41;
    return [x('[data-mr-outlet="0"] > [data-mr-page="active"]'), x('[data-mr-outlet="0"] > [data-mr-page="leaving"]'), Number(getComputedStyle(document.querySelector('[data-mr-outlet="0"] > .mr-dim')).opacity)];`);
  check('forward: the new page comes from the right, the old one gives way left and dims', [mid[0] > 0, mid[1] < 0, mid[2] > 0], [true, true, true]);
  await idle();
  check('then the list waits hidden for a swipe', await pages(), ['previous:People', 'active:Ada Lovelace']);
  check('and nothing of the animation is left on the page', await evaluate(`const e = document.querySelector('[data-mr-page="active"]'); return [getComputedStyle(e).transform, getComputedStyle(e).opacity];`), ['none', '1']);

  await byMouse(0.2, 8, 40, 200);
  await sleep(100);
  await idle();
  check('a short slow drag springs back', [await path(), await pages()], ['/people/1', ['previous:People', 'active:Ada Lovelace']]);
  check('and the hidden page is hidden again', await evaluate(`return getComputedStyle(document.querySelector('[data-mr-page="previous"]')).visibility;`), 'hidden');

  await byMouse(0.7, 10, 30, 150);
  await waitFor(page, `location.pathname === '/'`);
  await idle();
  check('a long drag goes back, once', [await pages(), await evaluate(`return history.state?._index ?? 0;`)], [['active:People'], 0]);

  await tap('person-2', heading('Grace Hopper'));
  await idle();
  await byMouse(0.25, 3, 8);
  await waitFor(page, `location.pathname === '/'`);
  await idle();
  check('a flick goes back from a short way', await pages(), ['active:People']);

  await page.send('Emulation.setTouchEmulationEnabled', { enabled: true });
  await tap('person-3', heading('Alan Turing'));
  await idle();
  await byTouch(0.7, 8, 20, 100);
  await waitFor(page, `location.pathname === '/'`);
  await idle();
  check('a finger goes back too', await pages(), ['active:People']);
  await page.send('Emulation.setTouchEmulationEnabled', { enabled: false });

  await tap('person-1', heading('Ada Lovelace'));
  await evaluate(`const n = ${sel('note')}; n.value = 'kept'; n.dispatchEvent(new Event('input', { bubbles: true })); return true;`);
  await idle();
  await tap('next', heading('Grace Hopper'));
  await idle();
  await evaluate(`history.back(); return true;`);
  await waitFor(page, `location.pathname === '/people/1'`);
  await idle();
  check('browser Back returns to the same instance', await evaluate(`return document.querySelector('[data-mr-page="active"] [data-testid="note"]').value;`), 'kept');
  await evaluate(`history.forward(); return true;`);
  await waitFor(page, heading('Grace Hopper'));
  await idle();
  check('and Forward goes forward', await path(), '/people/2');

  await evaluate(`${sel('back')}.click(); return true;`);
  await waitFor(page, `location.pathname === '/people/1'`);
  await idle();

  await evaluate(`document.querySelector('[data-mr-page="active"] [data-testid="tab-activity"]').click(); return true;`);
  await waitFor(page, `location.pathname === '/people/1/activity' && document.getAnimations().length > 0`);
  check('a tab moves only the tabs', await evaluate(`return [...new Set(document.getAnimations().map(a => a.effect.target.closest('.mr-transition-host')?.dataset.mrOutlet).filter(Boolean))].join();`), '1');
  await idle();

  // Back while still going forward.
  await open('/');
  await sleep(400);
  await tap('person-4', heading('Katherine Johnson'));
  await sleep(150);
  await evaluate(`history.back(); return true;`);
  await sleep(40);
  const turning = await evaluate(`const e = document.querySelector('[data-mr-outlet="0"] > [data-mr-id="2"]'); return e ? new DOMMatrix(getComputedStyle(e).transform).m41 : -1;`);
  check('Back during a push turns it around from where it is', turning > 0, true);
  await idle();
  check('and ends on the list', [await path(), (await pages()).filter(p => p.startsWith('active'))], ['/', ['active:People']]);

  await tap('person-1', heading('Ada Lovelace'));
  await idle();
  await tap('rapid', heading('Katherine Johnson'));
  await idle();
  check('navigations that overtake each other end on the last, with nothing left over',
    [await path(), (await pages()).filter(p => !p.startsWith('previous') && !p.startsWith('retained'))], ['/people/4', ['active:Katherine Johnson']]);
  check('no more than the retained pages stay mounted', (await pages()).length <= 4, true);

  await open('/');
  await sleep(400);
  await tap('compose', heading('New message'));
  await idle();
  await evaluate(`const m = ${sel('message')}; m.value = 'draft'; m.dispatchEvent(new Event('input', { bubbles: true })); return true;`);
  await byMouse(0.7, 10, 20, 100);
  await waitFor(page, `${sel('ask')} !== null`);
  await sleep(1500);
  await idle();
  check('a swipe the guard holds springs back and shows the question', [await path(), await evaluate(`return getComputedStyle(document.querySelector('[data-mr-page="active"]')).transform;`)], ['/compose', 'none']);
  await tap('keep', `${sel('ask')} === null`);
  await sleep(300);
  check('keeping the draft stays', [await path(), await evaluate(`return ${sel('message')}.value;`)], ['/compose', 'draft']);
  await evaluate(`const m = ${sel('message')}; m.value = ''; m.dispatchEvent(new Event('input', { bubbles: true })); return true;`);

  await open('/people/5');
  await sleep(500);
  await byMouse(0.7, 10, 20, 100);
  await sleep(500);
  check('opened straight on a screen there is nothing to swipe to', await path(), '/people/5');

  await evaluate(`${sel('rtl')}.click(); return true;`);
  await open('/');
  await sleep(300);
  await evaluate(`${sel('rtl')}.click(); return true;`);
  await tap('person-1', heading('Ada Lovelace'));
  await idle();
  {
    const b = await box();
    const y = b.y + b.h * 0.6;
    await mouse('mousePressed', b.x + b.w - 6, y);
    for (let i = 1; i <= 10; i++) { await mouse('mouseMoved', b.x + b.w - 6 - b.w * 0.07 * i, y); await sleep(20); }
    await mouse('mouseReleased', b.x + b.w - 6 - b.w * 0.7, y);
  }
  await waitFor(page, `location.pathname === '/'`);
  await idle();
  check('right to left, the swipe starts at the right edge', await pages(), ['active:People']);

  await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await evaluate(`window.__moved = 0; const animate = Element.prototype.animate; Element.prototype.animate = function (k, o) { window.__moved = Math.max(window.__moved, o.duration); return animate.call(this, k, o); }; return true;`);
  await tap('person-2', heading('Grace Hopper'));
  await idle();
  check('with reduced motion screens change at once', await evaluate(`return window.__moved;`), 0);
  await page.send('Emulation.setEmulatedMedia', { features: [] });

  for (let i = 0; i < 5; i++) {
    await evaluate(`history.back(); return true;`);
    await waitFor(page, `location.pathname === '/'`);
    await idle();
    await tap('person-1', heading('Ada Lovelace'));
    await idle();
  }
  check('outlets that went away took their listeners with them', await evaluate(`const m = await import(new URL('_content/ModRouter/mod-router-transitions.js', document.baseURI).href); return m.attachedCount() <= 2;`), true);
}

async function mobileScreens(page, url, check) {
  const { evaluate, path, text, present, tap, ran, history, start } = phoneApp(page, url);

  await start('/');
  check('the first screen has no Back', await present('back'), false);
  await tap('shelf-gothic');
  check('forward slides the new screen in over the old', [await path(), await ran()], ['/shelves/gothic', push]);
  check('for 350 ms, inside the screen', await evaluate(`const r = window.__runs.at(-1); return [r.ms, r.clip];`), [350, 'clip']);
  check('Back is read as "Back"', await evaluate(`const b = ${sel('back')}.cloneNode(true); b.querySelectorAll('[aria-hidden="true"]').forEach(e => e.remove()); return b.textContent.trim();`), 'Back');
  await tap('book-1');
  await tap('author-link');
  check('down to the author', [await path(), await text('author-name'), await present('back')], ['/shelves/gothic/1/author', 'Mary Shelley', true]);

  const index = () => evaluate(`return window.history.state?._index ?? 0;`);
  const before = await index();
  await tap('back');
  check('Back goes back in history and slides the screen out', [await path(), await index(), await ran()], ['/shelves/gothic/1', before - 1, pop]);
  check('the picture that leaves is the screen you were on', await evaluate(`return window.__runs.at(-1).old;`), 'Mary Shelley');
  await history('back');
  check("the browser's own Back does the same", [await path(), await ran()], ['/shelves/gothic', pop]);
  await history('forward');
  check('and forward pushes again', [await path(), await ran()], ['/shelves/gothic/1', push]);

  await evaluate(`${sel('author-link')}.click(); return true;`);
  await waitFor(page, `location.pathname === '/shelves/gothic/1/author'`);
  await evaluate(`${sel('back')}.click(); return true;`);
  await sleep(1500);
  check('Back during the animation lands on the right screen', [await path(), await present('book-title'), await evaluate(`return document.documentElement.hasAttribute('data-mod-direction');`)], ['/shelves/gothic/1', true, false]);

  await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await start('/');
  await tap('shelf-gothic');
  check('reduced motion changes at once', [await path(), await evaluate(`return window.__runs.length;`)], ['/shelves/gothic', 0]);
  await page.send('Emulation.setEmulatedMedia', { features: [] });
}

async function mobilePhone(page, url, check) {
  const { evaluate, path, text, present, tap, ran, start } = phoneApp(page, url);

  await start('/shelves/voyages/2/author');
  const entries = await evaluate(`return window.history.length;`);
  await tap('back');
  check('opened deep, Back goes up and looks like going back', [await path(), await ran(), await evaluate(`return window.history.length;`)], ['/shelves/voyages/2', pop, entries]);
  check('and the picture that leaves is the screen you were on', await evaluate(`return window.__runs.at(-1)?.old ?? null;`), 'Jules Verne');
  await tap('back');
  check('and up again, not back to where it was', await path(), '/shelves/voyages');
  check('the mark for going up is gone', await evaluate(`return document.documentElement.hasAttribute('data-up');`), false);
  await tap('back');
  check('up to the shelves', [await path(), await present('back')], ['/', false]);
  await tap('shelf-gothic');
  check('a link after going up slides forward', await ran(), push);

  // Going up marks the page; a parent that takes its time must still find the mark.
  const marked = () => evaluate(`return document.documentElement.hasAttribute('data-up');`);
  await start('/shelves/gothic/1');
  await evaluate(`const back = await import(new URL('back.js', document.baseURI).href); back.goBack(); return true;`);
  await sleep(1500);
  check('the mark for going up waits for a slow screen', await marked(), true);
  await tap('author-link');
  check('and a link takes it away', [await marked(), await ran()], [false, push]);

  await start('/shelves/nope');
  check('an unknown shelf says so', await text('no-shelf'), 'No such shelf');
  await start('/shelves/gothic/2');
  check('a book from another shelf says so', await text('no-book'), 'No such book on this shelf');
  check('and the browser tab does not name it', await evaluate(`return document.title;`), 'No such book');
  await tap('back');
  check('and Back still works there', await path(), '/shelves/gothic');

  await page.send('Emulation.setDeviceMetricsOverride', { width: 375, height: 260, deviceScaleFactor: 1, mobile: true });
  await start('/shelves/gothic/1');
  check('on a phone the app is the whole window', await evaluate(`const phone = document.querySelector('.phone').getBoundingClientRect(); return [Math.round(phone.width), Math.round(phone.height), document.documentElement.scrollWidth, getComputedStyle(document.querySelector('.sample-header')).display];`), [375, 260, 375, 'none']);

  check('the route inspector stays off the screen', await evaluate(`
    const button = document.querySelector('.mod-launcher')?.getBoundingClientRect();
    const screen = document.querySelector('.phone-screen').getBoundingClientRect();
    return button ? button.bottom <= screen.top : 'no inspector';`), true);

  const scrolled = () => evaluate(`return Math.round(document.querySelector('.phone-screen').scrollTop);`);
  await evaluate(`document.querySelector('.phone-screen').scrollTop = 60; return true;`);
  await sleep(300);
  const at = await scrolled();
  await tap('author-link');
  check('a new screen starts at the top', [at > 0, await scrolled()], [true, 0]);
  await tap('back');
  check('and Back returns to the same place', await scrolled(), at);
  await page.send('Emulation.clearDeviceMetricsOverride');
}

async function mobile(page, url, check) {
  await page.send('Page.addScriptToEvaluateOnNewDocument', { source: screenRecorder });
  await mobileScreens(page, url, check);
  await mobilePhone(page, url, check);
}

// One app before and after the switch of router, so one set of checks.
async function migrated(page, url, check) {
  const { evaluate, path, text, open, click } = drive(page, url);
  const title = () => evaluate(`return document.title;`);
  const headed = heading => `document.querySelector('.sample-main h1')?.textContent.trim() === '${heading}'`;
  const press = id => evaluate(`${sel(id)}.click(); return true;`);
  const voyage = 'Twenty Thousand Leagues Under the Seas';

  await open('/books/1');
  check('a deep link renders the book and its title', [await text('book-title'), await title()], ['Frankenstein', 'Frankenstein']);
  await click('nav-books', `${sel('book-link-2')} !== null`);
  await click('book-link-2', headed(voyage));
  await sleep(500);
  check('a link changes the page, the title and the focus', [await path(), await title(), await evaluate(`return document.activeElement.tagName;`)], ['/books/2', voyage, 'H1']);
  await open('/books/999');
  check('an unknown book says so', await text('no-book'), 'No such book');

  await open('/');
  await press('broken-link');
  await sleep(2000); // the built-in router loads the whole page again for this one
  await waitFor(page, headed('Nothing here'), 60000);
  check('a link to nowhere shows the not-found page', [await path(), await title()], ['/nowhere', 'Not found']);

  await open('/books');
  await evaluate(`
    window.__moves = [];
    for (const kind of ['pushState', 'replaceState']) {
      const original = history[kind].bind(history);
      history[kind] = (state, unused, to) => { window.__moves.push(new URL(to, location.href).pathname); return original(state, unused, to); };
    }
    return true;`);
  const entries = await evaluate(`return history.length;`);
  await press('nav-account');
  await waitFor(page, `location.pathname === '/sign-in' && ${sel('sign-in')} !== null`);
  await sleep(500);
  check('the redirect happens once, and adds one history entry', await evaluate(`return [window.__moves.filter(p => p === '/sign-in').length, history.length - ${entries}];`), [1, 1]);
  await evaluate(`history.back(); return true;`);
  await sleep(800);
  check('a signed-out click is redirected, and Back returns to where it was', await path(), '/books');

  await signsIn(page, url, check);
  await click('nav-staff', `${sel('no-entry')} !== null`);
  check('a reader without the role is told so', await path(), '/staff');
  await click('nav-account', `${sel('sign-out')} !== null`);
  await click('sign-out', `location.pathname === '/sign-in'`);
  check('signing out on a protected page leaves it', await evaluate(`return new URLSearchParams(location.search).get('returnUrl');`), '/account');
  await click('sign-in-librarian', `${sel('account-user')} !== null`);
  await click('nav-staff', `${sel('staff')} !== null`);
  check('the librarian gets the staff page', await path(), '/staff');
  await staysInApp(page, url, check);
}

async function migrationBefore(page, url, check) {
  await migrated(page, url, check);
  const { text, open } = drive(page, url);
  await open('/books/1');
  check('it runs on the built-in Router', await text('route-readout'), 'the built-in Blazor Router');
}

async function migrationAfter(page, url, check) {
  await migrated(page, url, check);
  const { text, open } = drive(page, url);
  await open('/books/1');
  check('it runs on ModRouter', (await text('route-readout')).includes('/books/{'), true);
}

// The iPhone CRM: a stack of screens per tab over one browser history, the edit sheet, and the swipe back.
async function crmPhone(page, url, check) {
  const { evaluate, path } = drive(page, url);
  const active = '[data-mr-outlet="0"] > [data-mr-page="active"]';
  const on = selector => `document.querySelector('${active} ${selector}')`;
  const idle = () => waitFor(page, `[...document.querySelectorAll('.mr-transition-host')].every(h => (h.dataset.mrState ?? 'idle') === 'idle') && !document.querySelector('[data-mr-page="leaving"]')`);
  const heading = () => evaluate(`return ${on('h1')}?.textContent.trim() ?? null;`);
  const arrive = async name => { await waitFor(page, `${on('h1')}?.textContent.trim() === '${name}'`); await idle(); };
  const open = async (to, name) => { await page.navigate(url + to); await waitFor(page, `${on('h1')} !== null`, 60000); await arrive(name); await sleep(300); };
  const tap = async (id, name) => { await evaluate(`(${on(`[data-testid="${id}"]`)} ?? ${sel(id)}).click(); return true;`); if (name) await arrive(name); };
  const back = () => evaluate(`return ${on('[data-testid="back"]')}?.textContent.trim() ?? null;`);
  const tab = () => evaluate(`return document.querySelector('.tab[aria-current]').textContent.trim();`);
  const index = () => evaluate(`return history.state?._index ?? 0;`);
  const type = (id, text) => evaluate(`const f = ${sel(id)}; f.value = ${JSON.stringify(text)}; f.dispatchEvent(new Event('input', { bubbles: true })); return true;`);
  const asking = () => evaluate(`return ${sel('action-sheet')} !== null;`);
  const mouse = (kind, x, y) => page.send('Input.dispatchMouseEvent', { type: kind, x, y, button: 'left', buttons: kind === 'mouseReleased' ? 0 : 1, clickCount: 1 });
  const swipe = async () => {
    await mouse('mousePressed', 6, 500);
    for (let i = 1; i <= 10; i++) { await mouse('mouseMoved', 6 + 28 * i, 500); await sleep(25); }
    await mouse('mouseReleased', 286, 500);
  };

  await page.send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: false });
  await open('/accounts', 'Accounts');
  check('the first screen of a tab has no Back', await back(), null);

  await tap('account-5');
  await waitFor(page, `document.querySelector('[data-mr-page="leaving"]') !== null && document.getAnimations().length > 0`);
  await sleep(120);
  const mid = await evaluate(`const x = s => new DOMMatrix(getComputedStyle(document.querySelector('[data-mr-outlet="0"] > [data-mr-page="' + s + '"]')).transform).m41; return [x('active') > 0, x('leaving') < 0];`);
  check('an account pushes in over the list, which gives way', mid, [true, true]);
  await arrive('Adventure Works');
  check('and Back names the screen below', await back(), 'Accounts');

  const depth = await index();
  await tap('account-contacts');
  await waitFor(page, `${on('[data-testid="person-7"]')} !== null`);
  check('a segment replaces the history entry', [await path(), await index()], ['/accounts/5/contacts', depth]);

  await tap('person-7', 'Isabel Moreau');
  await tap('tab-contacts', 'Contacts');
  check('another tab starts at its own first screen', [await tab(), await back()], ['Contacts', null]);
  await tap('tab-accounts', 'Isabel Moreau');
  check('and a tab comes back to the screen it left', [await path(), await tab()], ['/contacts/7', 'Accounts']);
  await tap('back', 'Adventure Works');
  check('Back stays in the tab, not in the one visited between', await path(), '/accounts/5/contacts');
  await tap('back', 'Accounts');

  await tap('account-1', 'Northwind Traders');
  await swipe();
  await arrive('Accounts');
  check('a swipe from the edge goes back', await path(), '/accounts');

  const before = await index();
  await evaluate(`${sel('search')}.focus(); return true;`);
  await page.send('Input.insertText', { text: 'coho' });
  await waitFor(page, `location.search === '?q=coho'`);
  await sleep(300);
  check('searching keeps the focus and adds no history', [await evaluate(`return [document.activeElement.dataset.testid, document.querySelectorAll('${active} .list .row').length];`), await index()], [['search', 1], before]);
  await type('search', '');
  await waitFor(page, `location.search === ''`);

  await tap('account-5', 'Adventure Works');
  await tap('edit', 'Edit Account');
  check('editing is a sheet over the tabs', await evaluate(`return getComputedStyle(document.querySelector('.tab-bar')).visibility;`), 'hidden');
  await type('name', 'Changed');
  await sleep(200);
  await swipe();
  await sleep(600);
  check('a sheet is not swiped away', [await path(), await asking()], ['/accounts/5/edit', false]);
  await tap('edit-cancel');
  await waitFor(page, `${sel('action-sheet')} !== null`);
  await tap('cancel');
  await sleep(400);
  check('Keep editing keeps the sheet and the text', [await path(), await asking(), await evaluate(`return ${sel('name')}.value;`)], ['/accounts/5/edit', false, 'Changed']);
  await tap('edit-cancel');
  await waitFor(page, `${sel('action-sheet')} !== null`);
  await tap('confirm');
  await arrive('Adventure Works');
  check('Discard closes it', await path(), '/accounts/5');

  await tap('edit', 'Edit Account');
  await type('name', 'Adventure Works Ltd');
  await sleep(200);
  await tap('save', 'Adventure Works Ltd');
  check('Save closes the sheet onto the new name', [await path(), await asking()], ['/accounts/5', false]);
  await tap('back', 'Accounts');
  check('and the list underneath has it', await evaluate(`return ${on('[data-testid="account-5"] .row-title')}.textContent;`), 'Adventure Works Ltd');

  await tap('tab-settings', 'Settings');
  await tap('sign-out', 'Home');
  await tap('tab-settings', 'Sign In');
  await tap('sign-in-cancel', 'Home');
  await sleep(500);
  check('cancelling the sign-in sheet goes home, with no redirect loop', [await path(), await tab()], ['/', 'Home']);
  await tap('tab-settings', 'Sign In');
  await tap('sign-in-rep', 'Settings');
  await tap('billing', 'Not Allowed');
  await tap('back', 'Settings');
  check('a sales rep is kept out of billing, and Back still works', await path(), '/settings');

  await open('/contacts/3', 'Mei Tanaka');
  check('opened from a link there is a Back but nothing to swipe to', [await back(), await evaluate(`return ${on('.screen')}.hasAttribute('data-mr-no-swipe');`)], ['Contacts', true]);
  await tap('back', 'Contacts');
  check('and Back goes up', await path(), '/contacts');
  await open('/accounts/2/edit', 'Edit Account');
  await tap('edit-cancel', 'Contoso Health');
  check('a sheet opened from a link closes onto its account', await path(), '/accounts/2');

  // The sample strips the app's base from a returnUrl, so what is left has to be checked too.
  const { host } = new URL(url);
  for (const outside of ['//example.invalid/', '/\\example.invalid/', '/https://example.invalid/', '/javascript:window.pwned=1', '/ javascript:window.pwned=1']) {
    await page.navigate(url + '/sign-in?returnUrl=' + encodeURIComponent(outside));
    await waitFor(page, `${sel('sign-in-rep')} !== null`, 60000);
    await evaluate(`${sel('sign-in-rep')}.click(); return true;`);
    await waitFor(page, `location.pathname !== '/sign-in' || location.host !== '${host}' || window.pwned === 1`);
    await sleep(500);
    check(`a returnUrl of ${JSON.stringify(outside)} does not leave the app`, await evaluate(`return [location.host, window.pwned ?? 0];`), [host, 0]);
  }
  await page.navigate(url + '/sign-in?returnUrl=' + encodeURIComponent('/accounts/5'));
  await waitFor(page, `${sel('sign-in-rep')} !== null`, 60000);
  await tap('sign-in-rep', 'Adventure Works');
  check('a returnUrl inside the app is followed', await path(), '/accounts/5');

  await page.navigate(url + '/nowhere');
  await waitFor(page, `document.querySelector('.stage h1')?.textContent.trim() === 'Not Found'`, 60000);
  check('an unknown address says so', await path(), '/nowhere');
}

const samples = [
  {
    name: 'crm', project: 'samples/Crm', port: 5401,
    async checks(page, url, check) {
      await page.navigate(url + '/accounts/1');
      await waitFor(page, `document.body.innerText.includes('Northwind Traders')`, 60000);
      check('a deep link opens the account', true, true);

      const { host } = new URL(url);
      for (const outside of ['//example.com/', '/\\example.com/', '/\t/example.com/']) {
        await page.navigate(url + '/sign-in?returnUrl=' + encodeURIComponent(outside));
        const button = `[...document.querySelectorAll('button')].find(b => b.textContent.includes('sales rep'))`;
        await waitFor(page, `${button} !== undefined`, 60000);
        await page.evaluate(`${button}.click(); return true;`);
        await waitFor(page, `location.pathname !== '/sign-in' || location.host !== '${host}'`);
        await sleep(500);
        check(`a returnUrl of ${JSON.stringify(outside)} does not leave the app`, await page.evaluate(`return location.host;`), host);
      }
    },
  },
  { name: 'crm-mobile', project: 'samples/CrmMobile', port: 5402, checks: crmPhone },
  { name: 'webassembly', project: 'samples/Hosting/WebAssembly', port: 5300, checks: hosting },
  { name: 'server', project: 'samples/Hosting/Server', port: 5301, checks: server },
  { name: 'auto', project: 'samples/Hosting/Auto/Server', port: 5302, checks: auto },
  { name: 'staticssr', project: 'samples/Hosting/StaticSsr', port: 5303, checks: staticSsr },
  { name: 'fluent', project: 'samples/Routes/Fluent', port: 5304, checks: fluentRoutes },
  { name: 'pages', project: 'samples/Routes/Pages', port: 5305, checks: pageRoutes },
  { name: 'markup', project: 'samples/Routes/Markup', port: 5306, checks: markupRoutes },
  { name: 'streaming', project: 'samples/Features/Streaming/Api', port: 5307, checks: streaming, expected: /on purpose/ },
  { name: 'mobile', project: 'samples/Features/MobileTransitions', port: 5308, checks: mobile },
  { name: 'migration-before', project: 'samples/Features/Migration/Before', port: 5309, checks: migrationBefore },
  { name: 'migration-after', project: 'samples/Features/Migration/After', port: 5310, checks: migrationAfter },
  { name: 'fluid', project: 'samples/Features/FluidTransitions', port: 5311, checks: fluid },
];

// Starts a sample and waits for it to answer. The caller stops it, also when this throws.
async function start(sample, url, child) {
  const end = Date.now() + 120000;
  while (Date.now() < end) {
    if (child.process.exitCode !== null) throw new Error(`${sample.name} exited:\n${child.output}`);
    try { if ((await fetch(url)).status < 500) return; } catch { /* not up yet */ }
    await sleep(500);
  }
  throw new Error(`${sample.name} did not answer on ${url}:\n${child.output}`);
}

function run(sample, url) {
  const process_ = spawn('dotnet', ['run', '-c', 'Release', '--project', sample.project, '--urls', url], {
    cwd: root, stdio: ['ignore', 'pipe', 'pipe'], detached: process.platform !== 'win32',
  });
  const child = { process: process_, output: '', log: '' };
  for (const stream of [process_.stdout, process_.stderr]) {
    stream.on('data', data => {
      child.output = (child.output + data).slice(-4000);
      child.log += data;
    });
  }
  child.stop = () => {
    // dotnet run starts the app as a child of its own, so the whole tree goes.
    if (process.platform === 'win32') spawnSync('taskkill', ['/PID', String(process_.pid), '/T', '/F'], { stdio: 'ignore' });
    else { try { process.kill(-process_.pid, 'SIGKILL'); } catch { /* already gone */ } }
  };
  return child;
}

const wanted = process.argv.slice(2);
const unknown = wanted.filter(name => !samples.some(s => s.name === name));
if (unknown.length) {
  console.error(`unknown sample: ${unknown.join(', ')} (known: ${samples.map(s => s.name).join(', ')})`);
  process.exit(1);
}

const failures = [];
let checks = 0;

for (const sample of samples.filter(s => wanted.length === 0 || wanted.includes(s.name))) {
  console.log(`\n=== ${sample.name} (${sample.project})`);
  const url = `http://localhost:${sample.port}`;
  const check = (name, actual, expected) => {
    checks++;
    const ok = JSON.stringify(actual) === JSON.stringify(expected);
    console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok ? '' : `\n      expected ${JSON.stringify(expected)}\n      actual   ${JSON.stringify(actual)}`}`);
    if (!ok) failures.push(`${sample.name}: ${name}`);
  };

  // Something already listening on the port would be checked instead of this sample.
  if (await fetch(url).then(() => true, () => false)) {
    check(`port ${sample.port} is free`, false, true);
    continue;
  }

  const child = run(sample, url);
  const stop = () => child.stop();
  process.once('exit', stop);
  let page;
  try {
    await start(sample, url, child);
    page = await launch();
    await sample.checks(page, url, check);
    // A log entry is its first line and the indented ones under it.
    const errors = child.log.replace(/\x1b\[[0-9;]*m/g, '').split(/\r?\n(?=\S)/)
      .filter(entry => /^(fail|crit):|Unhandled exception/.test(entry) && !sample.expected?.test(entry));
    check('no errors in the server log', errors.map(entry => entry.slice(0, 600)), []);
    check('no errors in the browser console', page.messages.filter(m => /^fail:|^crit:|Unhandled exception/.test(m) || m.startsWith('EXCEPTION')), []);
  } catch (error) {
    failures.push(`${sample.name}: ${error.message}`);
    console.log('ERROR ' + error.message);
  } finally {
    await page?.close();
    stop();
    process.off('exit', stop);
  }
}

console.log(`\n${failures.length ? 'FAILED: ' + failures.join('; ') : `All ${checks} smoke checks passed.`}`);
process.exit(failures.length ? 1 : 0);
