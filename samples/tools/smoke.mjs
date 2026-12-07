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

  for (const outside of ['https://example.com/', '//example.com/', '/\t/example.com/', '/\n/example.com/']) {
    await open('/sign-in?returnUrl=' + encodeURIComponent(outside));
    await click('sign-in', `location.pathname === '/' || location.host !== '${new URL(url).host}'`);
    await sleep(500);
    check(`a returnUrl of ${JSON.stringify(outside)} does not leave the app`, await evaluate(`return [location.host, location.pathname];`), [new URL(url).host, '/']);
  }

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

  for (const outside of ['https://example.com/', '//example.com/', '/\\example.com', '/\t/example.com']) {
    const answer = await fetch(url + '/sign-in-as?returnUrl=' + encodeURIComponent(outside), { redirect: 'manual' });
    check(`the sign-in endpoint does not redirect to ${JSON.stringify(outside)}`, [answer.status, answer.headers.get('location')], [302, '/']);
  }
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
  { name: 'webassembly', project: 'samples/Hosting/WebAssembly', port: 5300, checks: hosting },
  { name: 'server', project: 'samples/Hosting/Server', port: 5301, checks: server },
  { name: 'auto', project: 'samples/Hosting/Auto/Server', port: 5302, checks: auto },
  { name: 'staticssr', project: 'samples/Hosting/StaticSsr', port: 5303, checks: staticSsr },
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
  const child = { process: process_, output: '' };
  for (const stream of [process_.stdout, process_.stderr]) stream.on('data', data => { child.output = (child.output + data).slice(-4000); });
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
