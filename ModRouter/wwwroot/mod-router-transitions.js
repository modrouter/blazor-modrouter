// The browser half of live page transitions (ModRouterOptions.Transitions). The router decides what is on screen; this
// module only moves it. Every movement is one number, p: 0 is the top page fully shown, 1 is the top page gone and the
// page underneath in its place. Going forward runs p from 1 to 0, going back from 0 to 1, a swipe drives it by hand.
// Nothing here calls .NET per frame: an outlet hears only that its transition ended.

const hosts = new Map(); // host id -> state of that outlet
const presets = new Map();
const warned = new Set();

// ---- arithmetic (exported so ModRouter.BrowserTests/tools/test-transitions.mjs can check it) -------------------------------------------------

export const clamp = (value, low, high) => Math.min(high, Math.max(low, value));

/** Resistance past the end of a range: the further the pull, the less it moves. */
export function rubberBand(distance, dimension, constant = 0.55) {
  const magnitude = Math.abs(distance);
  return Math.sign(distance) * (magnitude * dimension * constant / (dimension + constant * magnitude));
}

/**
 * Pixels per millisecond over the last `windowMs` before `now`, from samples of { x, t }. A pointer that stopped moving
 * before it was lifted has no recent samples, so it has no velocity.
 */
export function releaseVelocity(samples, now, windowMs = 100) {
  const recent = samples.filter(s => now - s.t <= windowMs);
  if (recent.length < 2) {
    return 0;
  }
  const first = recent[0];
  const last = recent[recent.length - 1];
  return last.t > first.t ? (last.x - first.x) / (last.t - first.t) : 0;
}

export const projectedDistance = (distance, velocity, projectionMs) => distance + velocity * projectionMs;

export function shouldCompleteSwipe(distance, velocity, width, options) {
  const { threshold = 0.5, projection = 180, minimumFlick = 12 } = options;
  // A finger that turned around before lifting means "no", however far it had come.
  if (distance < minimumFlick || velocity < -0.2) {
    return false;
  }
  return projectedDistance(distance, velocity, projection) > width * threshold;
}

/**
 * The damped spring solved exactly, so it does not depend on the frame rate. Position in progress units, time in
 * seconds. Returns t -> { position, velocity }.
 */
export function spring(from, to, velocity, { mass = 1, stiffness = 300, damping = 35 } = {}) {
  const natural = Math.sqrt(stiffness / mass);
  const ratio = damping / (2 * Math.sqrt(stiffness * mass));
  const start = from - to;

  if (Math.abs(ratio - 1) < 1e-4) {
    const b = velocity + natural * start;
    return t => {
      const decay = Math.exp(-natural * t);
      return { position: to + decay * (start + b * t), velocity: decay * (b - natural * (start + b * t)) };
    };
  }

  if (ratio < 1) {
    const damped = natural * Math.sqrt(1 - ratio * ratio);
    const b = (velocity + ratio * natural * start) / damped;
    return t => {
      const decay = Math.exp(-ratio * natural * t);
      const cos = Math.cos(damped * t);
      const sin = Math.sin(damped * t);
      return {
        position: to + decay * (start * cos + b * sin),
        velocity: decay * ((b * damped - ratio * natural * start) * cos - (start * damped + ratio * natural * b) * sin),
      };
    };
  }

  const root = Math.sqrt(ratio * ratio - 1);
  const r1 = -natural * (ratio - root);
  const r2 = -natural * (ratio + root);
  const a = (velocity - r2 * start) / (r1 - r2);
  const b = start - a;
  return t => ({
    position: to + a * Math.exp(r1 * t) + b * Math.exp(r2 * t),
    velocity: a * r1 * Math.exp(r1 * t) + b * r2 * Math.exp(r2 * t),
  });
}

/** How long, in milliseconds, until the spring is at rest (or the maximum). */
export function springDuration(solve, to, options = {}) {
  const { positionTolerance = 0.0005, velocityTolerance = 0.002, maximumDuration = 1200 } = options;
  for (let ms = 0; ms < maximumDuration; ms += 4) {
    const { position, velocity } = solve(ms / 1000);
    if (Math.abs(position - to) <= positionTolerance && Math.abs(velocity) <= velocityTolerance) {
      return ms;
    }
  }
  return maximumDuration;
}

// ---- presets ----------------------------------------------------------------------------------------------------------

/**
 * Adds or replaces a preset. `frame(p, { parallax, dimming, sign })` returns
 * { over: { transform, opacity }, under: { transform, opacity }, dim }; sign is -1 in a right-to-left outlet. Use only
 * transform and opacity, so the browser can animate off the main thread. `shadow: true` puts the leading-edge shadow on
 * the top page while it moves.
 */
export function registerTransition(name, frame, { shadow = false } = {}) {
  presets.set(name, { frame, shadow });
}

registerTransition('ios', (p, { parallax, dimming, sign }) => ({
  over: { transform: `translateX(${sign * p * 100}%)`, opacity: 1 },
  under: { transform: `translateX(${sign * (Math.min(p, 1) - 1) * parallax * 100}%)`, opacity: 1 },
  dim: dimming * (1 - clamp(p, 0, 1)),
}), { shadow: true });

registerTransition('slide', (p, { sign }) => ({
  over: { transform: `translateX(${sign * p * 100}%)`, opacity: 1 },
  under: { transform: `translateX(${sign * (p - 1) * 100}%)`, opacity: 1 },
  dim: 0,
}));

registerTransition('fade', p => ({
  over: { transform: 'none', opacity: clamp(1 - p, 0, 1) },
  under: { transform: 'none', opacity: clamp(p, 0, 1) },
  dim: 0,
}));

registerTransition('slide-up', (p, { dimming }) => ({
  over: { transform: `translateY(${p * 100}%)`, opacity: 1 },
  under: { transform: 'none', opacity: 1 },
  dim: dimming * (1 - clamp(p, 0, 1)),
}), { shadow: true });

registerTransition('scale-fade', p => ({
  over: { transform: `scale(${1 - 0.04 * p})`, opacity: clamp(1 - p, 0, 1) },
  under: { transform: `scale(${0.98 + 0.02 * p})`, opacity: clamp(p, 0, 1) },
  dim: 0,
}));

// The names of the view-transition stylesheet keep working.
presets.set('lift', presets.get('scale-fade'));

function presetOf(name) {
  const preset = presets.get(name);
  if (preset) {
    return preset;
  }
  if (!warned.has(name)) {
    warned.add(name);
    console.warn(`ModRouter: no transition named "${name}" is registered; using "fade".`);
  }
  return presets.get('fade');
}

// ---- reading settings -------------------------------------------------------------------------------------------------

function token(element, name, fallback) {
  return getComputedStyle(element).getPropertyValue(name).trim() || fallback;
}

function milliseconds(text) {
  const value = parseFloat(text);
  return Number.isFinite(value) ? (text.trim().endsWith('ms') ? value : value * 1000) : 450;
}

function fraction(text) {
  const value = parseFloat(text);
  return text.trim().endsWith('%') ? value / 100 : value;
}

const reducedMotion = config => config.respectReducedMotion && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

// ---- one movement -----------------------------------------------------------------------------------------------------

function child(host, id) {
  return host.querySelector(`:scope > [data-mr-id="${id}"]`);
}

// Everything one movement needs: the two pages, the preset and the numbers, read once so no frame reads the DOM.
function scene(state, over, under, name) {
  const { host, config } = state;
  const style = getComputedStyle(host);
  const reduced = reducedMotion(config);
  return {
    over,
    under,
    dim: host.querySelector(':scope > [data-mr-dim]'),
    preset: presetOf(reduced && config.reducedMotionFade ? 'fade' : name),
    frameOptions: {
      parallax: reduced ? 0 : config.parallax ?? fraction(token(host, '--mr-navigation-parallax', '30%')),
      dimming: config.dimming ?? fraction(token(host, '--mr-navigation-dimming', '0.15')),
      sign: style.direction === 'rtl' ? -1 : 1,
    },
    shift: new Map(), // element -> pixels it moved down by being taken out of flow, undone while it moves
  };
}

function frames(s, p) {
  const frame = s.preset.frame(p, s.frameOptions);
  for (const [layer, element] of [['over', s.over], ['under', s.under]]) {
    const offset = s.shift.get(element);
    if (offset) {
      const own = frame[layer].transform === 'none' ? '' : frame[layer].transform;
      frame[layer] = { ...frame[layer], transform: `translateY(${offset}px) ${own}`.trim() };
    }
  }
  return frame;
}

// Styles for as long as the pages move. The names are kept so release() takes off exactly these.
function dress(state, s) {
  const { host } = state;
  host.style.overflow = 'clip';
  s.over.classList.add('mr-moving', 'mr-over');
  s.under.classList.add('mr-moving', 'mr-under');
  s.over.classList.toggle('mr-shadow', s.preset.shadow);
  // The top page covers the whole host: a short one would otherwise let the page under it show below.
  const height = host.offsetHeight - Math.min(0, s.shift.get(s.over) ?? 0);
  if (s.over.offsetHeight < height) {
    s.over.style.boxSizing = 'border-box';
    s.over.style.minHeight = `${height}px`;
  }
}

function undress(state, s) {
  state.host.style.removeProperty('overflow');
  state.host.style.removeProperty('min-height');
  s.over.style.removeProperty('box-sizing');
  s.over.style.removeProperty('min-height');
  for (const element of [s.over, s.under]) {
    element.classList.remove('mr-moving', 'mr-over', 'mr-under', 'mr-shadow');
  }
}

// By hand: what a dragging finger does. No animation may be running on the elements, or it would win.
function place(s, p) {
  const frame = frames(s, p);
  Object.assign(s.over.style, frame.over);
  Object.assign(s.under.style, frame.under);
  if (s.dim) {
    s.dim.style.opacity = frame.dim;
  }
}

/**
 * Animates p from `from` to `to`: a spring when it has a release velocity or the engine asks for one, else the curve.
 * The returned motion knows where it is at any moment, which is what makes it interruptible.
 */
function move(state, s, from, to, { velocity = 0, physics = false, duration, easing } = {}, done) {
  const { config } = state;
  const elements = [s.over, s.under, s.dim].filter(Boolean);
  const keyframes = positions => elements.map(element => positions.map(p => {
    const frame = frames(s, p);
    return element === s.over ? frame.over : element === s.under ? frame.under : { opacity: frame.dim };
  }));

  let solve = null;
  let time;
  let positions;
  if (physics && duration !== 0) {
    solve = spring(from, to, velocity, config.physics);
    time = springDuration(solve, to, config.physics);
    const count = Math.max(2, Math.ceil(time / 16) + 1);
    // Clamped: a bouncing spring must not pull the top page past its place and show what is behind it.
    positions = Array.from({ length: count }, (_, i) => i === count - 1 ? to : clamp(solve(time * i / (count - 1) / 1000).position, 0, 1));
  } else {
    time = duration ?? config.duration ?? milliseconds(token(state.host, '--mr-motion-navigation', '450ms'));
    positions = [from, to];
  }

  const curve = solve ? 'linear' : easing ?? config.easing ?? token(state.host, '--mr-ease-swipe', 'cubic-bezier(0.32, 0.72, 0, 1)');
  const animations = keyframes(positions).map((list, i) => {
    const options = { duration: time, fill: 'both', easing: curve };
    try {
      return elements[i].animate(list, options);
    } catch {
      return elements[i].animate(list, { ...options, easing: 'cubic-bezier(0.32, 0.72, 0, 1)' });
    }
  });

  let ended = false;
  const motion = {
    scene: s,
    to,
    ended: false,
    now() {
      if (ended) {
        return { position: to, velocity: 0 };
      }
      const animation = animations[0];
      if (solve) {
        const at = solve(Math.min(Number(animation.currentTime ?? 0), time) / 1000);
        return { position: clamp(at.position, 0, 1), velocity: at.velocity };
      }
      const progress = animation.effect.getComputedTiming().progress ?? 0;
      return { position: from + (to - from) * progress, velocity: 0 };
    },
    cancel() {
      ended = true;
      clearTimeout(timer);
      animations.forEach(a => a.cancel());
    },
  };

  const finish = () => {
    if (ended) {
      return;
    }
    ended = true;
    motion.ended = true;
    clearTimeout(timer);
    done();
  };

  // The events alone are not trusted: a removed element or a tab in the background may never send one.
  const timer = setTimeout(finish, time + 250);
  Promise.all(animations.map(a => a.finished)).then(finish, () => {});
  if (time === 0 || document.hidden) {
    queueMicrotask(finish);
  }

  return motion;
}

// ---- state ------------------------------------------------------------------------------------------------------------

// The lifecycle, for tools and tests: idle, animating, interactive, settling, completing, cancelling.
function report(state, phase, detail = {}) {
  state.phase = phase;
  state.host.dataset.mrState = phase;
  state.host.dispatchEvent(new CustomEvent('mr:transition', {
    bubbles: true,
    detail: { state: phase, outlet: Number(state.host.dataset.mrOutlet), id: state.run?.token ?? null, ...detail },
  }));
}

function stop(state) {
  cancelAnimationFrame(state.starting);
  if (state.motion) {
    state.motion.cancel();
  }
}

// Back to rest: no animation, no style of ours left on anything.
function release(state) {
  clearTimeout(state.waiting);
  stop(state);
  const s = state.motion?.scene ?? state.scene;
  if (s) {
    s.dim?.style.setProperty('opacity', '0');
    // Blazor owns the style attribute of a page. A page whose role changed has had it rewritten; one with the role it had
    // when a finger first moved it still carries what was added here.
    for (const [element, role, style] of s.restore ?? []) {
      if (element.dataset.mrPage === role) {
        element.setAttribute('style', style);
      }
    }
    undress(state, s);
  }
  state.motion = null;
  state.scene = null;
  state.run = null;
  if (state.phase !== 'idle') {
    report(state, 'idle');
  }
}

function finished(state, run) {
  report(state, 'completing', { direction: run.to === 1 ? 'backward' : 'forward' });
  // The animations stay (fill) until .NET has rendered the end state and syncs again.
  state.callback?.invokeMethodAsync('Finished', run.token).catch(() => {});
}

// A transition the router asked for.
function start(state, run) {
  const over = child(state.host, run.over);
  const under = child(state.host, run.under);
  clearTimeout(state.waiting);
  if (!over || !under) {
    finished(state, run);
    return;
  }

  const running = state.motion?.scene ?? state.scene;
  const same = running && running.over === over && running.under === under;

  // The page a swipe asked for has arrived: the settling already under way is the transition.
  if (same && state.gestureTarget === run.to && state.motion) {
    state.gestureTarget = null;
    state.run = run;
    if (state.motion.ended) {
      finished(state, run);
    }
    return;
  }

  const now = same && state.motion ? state.motion.now() : same ? { position: state.position, velocity: 0 } : null;
  state.gesture?.abandon();
  state.gestureTarget = null;
  if (same) {
    stop(state);
  } else {
    release(state);
  }

  state.run = run;
  const s = same ? running : scene(state, over, under, state.config.name);
  state.scene = s;

  const begin = () => {
    const leaving = child(state.host, run.leaving);
    if (!same && leaving && state.snapshot) {
      // Taking the old page out of flow (and the router scrolling to the top) moved it; hold it where it was.
      const offset = state.snapshot.top - state.host.getBoundingClientRect().top;
      if (Math.abs(offset) > 1) {
        s.shift.set(leaving, offset);
      }
      state.host.style.minHeight = `${state.snapshot.height}px`;
    }
    dress(state, s);

    const reduced = reducedMotion(state.config);
    const from = now ? now.position : run.from;
    const distance = Math.abs(run.to - from);
    const total = reduced ? (state.config.reducedMotionFade ? 150 : 0) : undefined;
    report(state, 'animating', { direction: run.to === 1 ? 'backward' : 'forward', progress: from, target: run.to, engine: state.config.spring ? 'spring' : 'curve' });
    state.motion = move(state, s, from, run.to, {
      physics: state.config.spring && !reduced,
      velocity: now?.velocity ?? 0,
      // A transition picked up part way takes the part of the time that is left.
      duration: total ?? (now && !state.config.spring ? (state.config.duration ?? milliseconds(token(state.host, '--mr-motion-navigation', '450ms'))) * Math.max(0.35, distance) : undefined),
    }, () => finished(state, state.run));
  };

  // One frame later: the router has by then scrolled the new page, and nothing has been painted yet.
  if (same || document.hidden) {
    begin();
  } else {
    state.starting = requestAnimationFrame(begin);
  }
}

// ---- the swipe --------------------------------------------------------------------------------------------------------

const exclusions = 'input, textarea, select, [contenteditable]:not([contenteditable="false"]), [role="slider"], [data-mr-no-swipe]';

function excluded(state, target) {
  const { host, config } = state;
  if (!(target instanceof Element)) {
    return false;
  }
  if (target.closest(exclusions) || (config.swipe.exclude && target.closest(config.swipe.exclude))) {
    return true;
  }
  // A strip that is already scrolled sideways keeps its own drag.
  for (let element = target; element && element !== host; element = element.parentElement) {
    if (element.scrollWidth > element.clientWidth + 1 && element.scrollLeft !== 0 && /(auto|scroll)/.test(getComputedStyle(element).overflowX)) {
      return true;
    }
  }
  return false;
}

function pointerDown(state, event) {
  const swipe = state.config?.swipe;
  if (!swipe || state.previous == null || event.modrouterClaimed || state.gesture || !event.isPrimary || event.button !== 0
    || (event.pointerType === 'mouse' && !swipe.mouse)) {
    return;
  }

  const box = state.host.getBoundingClientRect();
  const sign = getComputedStyle(state.host).direction === 'rtl' ? -1 : 1;
  const fromEdge = sign === 1 ? event.clientX - box.left : box.right - event.clientX;
  if (fromEdge < 0 || fromEdge > swipe.edge || excluded(state, event.target)) {
    return;
  }

  // The innermost outlet that can go back takes the gesture.
  event.modrouterClaimed = true;

  const gesture = {
    pointer: event.pointerId,
    x: event.clientX,
    y: event.clientY,
    sign,
    width: box.width,
    start: 0,
    active: false,
    samples: [],
    frame: 0,
  };

  const listeners = [
    ['pointermove', e => pointerMove(state, gesture, e)],
    ['pointerup', e => pointerUp(state, gesture, e, false)],
    ['pointercancel', e => pointerUp(state, gesture, e, true)],
    ['resize', () => gesture.cancel()],
  ];
  gesture.remove = () => {
    cancelAnimationFrame(gesture.frame);
    listeners.forEach(([name, listener]) => window.removeEventListener(name, listener, true));
    state.host.style.removeProperty('user-select');
    state.gesture = null;
  };
  // Dropped without a verdict: the router is about to show something else.
  gesture.abandon = () => gesture.remove();
  gesture.cancel = () => pointerUp(state, gesture, { pointerId: gesture.pointer, timeStamp: performance.now() }, true);
  listeners.forEach(([name, listener]) => window.addEventListener(name, listener, true));
  state.gesture = gesture;

  // A finger on a screen that is still settling catches it where it is.
  if (state.motion && state.gestureTarget != null) {
    activate(state, gesture, event);
  }
}

function activate(state, gesture, event) {
  const over = child(state.host, state.current);
  const under = child(state.host, state.previous);
  const running = state.motion?.scene ?? state.scene;
  let s = running;

  if (state.motion && running) {
    gesture.start = state.motion.now().position;
    clearTimeout(state.waiting);
    state.motion.cancel();
    state.motion = null;
  } else {
    if (!over || !under) {
      gesture.remove();
      return;
    }
    release(state);
    s = scene(state, over, under, state.config.name);
    s.restore = [over, under].map(element => [element, element.dataset.mrPage, element.getAttribute('style')]);
    under.style.visibility = 'visible';
    over.style.zIndex = '2';
    dress(state, s);
  }

  state.scene = s;
  state.gestureTarget = null;
  gesture.active = true;
  gesture.x = event.clientX;
  gesture.samples.push({ x: 0, t: event.timeStamp });
  state.host.style.userSelect = 'none';
  try {
    state.host.setPointerCapture(gesture.pointer);
  } catch { /* the pointer is gone already */ }
  state.position = gesture.start;
  place(s, gesture.start);
  report(state, 'interactive', { direction: 'backward', progress: gesture.start });
}

function pointerMove(state, gesture, event) {
  if (event.pointerId !== gesture.pointer) {
    return;
  }

  const dx = (event.clientX - gesture.x) * gesture.sign;
  const dy = event.clientY - gesture.y;
  const swipe = state.config.swipe;

  if (!gesture.active) {
    if (Math.max(Math.abs(dx), Math.abs(dy)) < swipe.slop) {
      return;
    }
    if (dx <= 0 || Math.abs(dx) < swipe.dominance * Math.abs(dy)) {
      gesture.remove(); // a scroll, or the wrong way
      return;
    }
    activate(state, gesture, event);
    return;
  }

  event.preventDefault();
  gesture.samples.push({ x: dx, t: event.timeStamp });
  while (gesture.samples.length > 2 && event.timeStamp - gesture.samples[0].t > 150) {
    gesture.samples.shift();
  }

  let p = gesture.start + dx / gesture.width;
  p = p < 0 ? (swipe.rubberBand ? rubberBand(p * gesture.width, gesture.width) / gesture.width : 0) : Math.min(1, p);
  state.position = p;

  if (!gesture.frame) {
    gesture.frame = requestAnimationFrame(() => {
      gesture.frame = 0;
      place(state.scene, state.position);
      if (state.config.debug) {
        const velocity = releaseVelocity(gesture.samples, performance.now());
        report(state, 'interactive', {
          direction: 'backward',
          progress: state.position,
          velocity,
          projected: projectedDistance(state.position * gesture.width, velocity, swipe.projection) / gesture.width,
        });
      }
    });
  }
}

function pointerUp(state, gesture, event, cancelled) {
  if (event.pointerId !== gesture.pointer) {
    return;
  }
  gesture.remove();
  if (!gesture.active) {
    return;
  }

  // The tap that ends a drag is not a click on whatever is under it.
  const swallow = e => { e.stopPropagation(); e.preventDefault(); };
  window.addEventListener('click', swallow, { capture: true, once: true });
  setTimeout(() => window.removeEventListener('click', swallow, { capture: true }), 50);

  const velocity = cancelled ? 0 : releaseVelocity(gesture.samples, event.timeStamp);
  const complete = !cancelled && shouldCompleteSwipe(state.position * gesture.width, velocity, gesture.width, state.config.swipe);
  settle(state, state.position, complete ? 1 : 0, velocity * 1000 / gesture.width);

  if (complete) {
    history.back();
  }
}

// After the finger lifts: the spring carries the velocity on to wherever the gesture was heading.
function settle(state, from, to, velocity) {
  const reduced = reducedMotion(state.config);
  state.gestureTarget = to;
  report(state, to === 1 ? 'settling' : 'cancelling', { direction: 'backward', progress: from, velocity, target: to, engine: 'spring' });

  state.motion = move(state, state.scene, from, to, { physics: !reduced, velocity, duration: reduced ? 0 : undefined }, () => {
    if (state.run) {
      finished(state, state.run);
    } else if (to === 0) {
      state.gestureTarget = null;
      release(state);
    } else {
      // The router has not shown the page yet: a guard that asks, or says no, or a slow load. Come back; a later
      // commit animates on its own.
      state.waiting = setTimeout(() => settle(state, 1, 0, 0), state.config.swipe.commitTimeout);
    }
  });
}

// Stops the browser scrolling under a swipe that started at the edge, without turning scrolling off anywhere else.
function touchMove(state, event) {
  const gesture = state.gesture;
  const touch = event.touches[0];
  if (gesture && touch && event.cancelable
    && (gesture.active || (touch.clientX - gesture.x) * gesture.sign > Math.abs(touch.clientY - gesture.y))) {
    event.preventDefault();
  }
}

// ---- what .NET calls --------------------------------------------------------------------------------------------------

// Blazor numbers the history entries it adds (history.state._index). Called before a new page renders.
export function prepare() {
  for (const [id, state] of hosts) {
    if (!state.host.isConnected) {
      forget(id, state);
      continue;
    }
    const box = state.host.getBoundingClientRect();
    state.snapshot = { top: box.top, height: box.height };
  }

  return history.state && typeof history.state._index === 'number' ? history.state._index : 0;
}

export function sync(host, spec, callback) {
  if (!host) {
    return;
  }

  let state = hosts.get(spec.id);
  if (!state || state.host !== host) {
    state = { host, phase: 'idle' };
    const down = event => pointerDown(state, event);
    const touch = event => touchMove(state, event);
    host.addEventListener('pointerdown', down);
    host.addEventListener('touchmove', touch, { passive: false });
    state.remove = () => {
      host.removeEventListener('pointerdown', down);
      host.removeEventListener('touchmove', touch);
    };
    hosts.set(spec.id, state);
    host.dataset.mrState = 'idle';
  }

  state.config = spec.config;
  state.current = spec.current;
  state.previous = spec.previous;
  state.callback = callback;

  if (spec.run) {
    if (spec.run.token !== state.run?.token) {
      start(state, spec.run);
    }
  } else if (state.run || (state.scene && state.gestureTarget == null && !state.gesture)) {
    release(state);
  }
}

function forget(id, state) {
  state.gesture?.abandon();
  release(state);
  state.remove();
  state.callback = null;
  hosts.delete(id);
}

export function detach(id) {
  const state = hosts.get(id);
  if (state) {
    forget(id, state);
  }
}

/** How many outlets hold listeners, for leak checks. */
export const attachedCount = () => hosts.size;
