import { registerTransition } from './_content/ModRouter/mod-router-transitions.js';

// An app's own preset: transform and opacity only, as a function of p (0 the top page shown, 1 gone).
registerTransition('swing', (p, { sign }) => ({
  over: { transform: `perspective(900px) translateX(${sign * p * 100}%) rotateY(${sign * p * -35}deg)`, opacity: 1 - p * 0.4 },
  under: { transform: `scale(${0.94 + 0.06 * p})`, opacity: 1 },
  dim: 0.2 * (1 - p),
}), { shadow: true });

// Blazor numbers the entries it adds, so 0 is the screen the app was opened on: there is nothing of this app behind it.
export function goBack() {
  if (history.state?._index > 0) {
    history.back();
    return true;
  }

  return false;
}

let listening;

export function debug(on) {
  listening?.abort();
  if (!on) {
    return;
  }

  listening = new AbortController();
  const values = {};
  document.addEventListener('mr:transition', event => {
    Object.assign(values, event.detail);
    const output = document.getElementById('debug');
    if (output) {
      output.textContent = Object.entries(values)
        .map(([name, value]) => `${name}: ${typeof value === 'number' ? Math.round(value * 1000) / 1000 : value}`)
        .join('\n');
    }
  }, { signal: listening.signal });
}
