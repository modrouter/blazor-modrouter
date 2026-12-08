// Back, as a phone app means it: the screen you came from. Blazor numbers the history entries it adds
// (history.state._index), so 0, or no number, is the screen the app was opened on: there is nothing of this app behind it.
export function goBack() {
  if (history.state?._index > 0) {
    history.back();
    return true;
  }

  // The caller goes up instead, replacing this entry. The router reads that as forward, so mark it as a way back until the
  // router's transition is over (or, if none starts, for a moment).
  const root = document.documentElement;
  root.setAttribute('data-up', '');
  const running = () => root.hasAttribute('data-mod-direction');
  const unmark = () => {
    root.removeAttribute('data-up');
    observer.disconnect();
  };
  const observer = new MutationObserver(() => { if (!running()) unmark(); });
  observer.observe(root, { attributeFilter: ['data-mod-direction'] });
  setTimeout(() => { if (!running()) unmark(); }, 1000);
  return false;
}
