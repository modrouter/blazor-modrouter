import { registerTransition } from './_content/ModRouter/mod-router-transitions.js';

// A sheet comes up from below while the screen under it steps back and darkens.
registerTransition('sheet', p => {
  const q = Math.min(1, Math.max(0, p));
  return {
    over: { transform: `translateY(${p * 100}%)`, opacity: 1 },
    under: { transform: `translateY(${(1 - q) * 1.5}%) scale(${0.92 + 0.08 * q})`, opacity: 1 },
    dim: 0.3 * (1 - q),
  };
});

window.crmMobile = {
  // Blazor numbers the history entries it adds.
  historyIndex: () => history.state?._index ?? 0,
  scrollToTop: () => document.querySelector('.stage [data-mr-page="active"]')?.scrollTo({ top: 0, behavior: 'smooth' }),
};

// The large title shrinks into the bar once it has scrolled under it.
document.addEventListener('scroll', event => {
  const scroller = event.target;
  const screen = scroller.matches?.('.mr-page') ? scroller.querySelector(':scope > .screen')
    : scroller.matches?.('.stage > .screen') ? scroller : null;
  screen?.toggleAttribute('data-scrolled', scroller.scrollTop > 36);
}, true);
