export function startNavigation(onPageChanged) {
  const links = [...document.querySelectorAll('nav a')];
  const pages = new Set(links.map(link => new URL(link.href).pathname));
  let currentPath = location.pathname;
  let pending;

  async function openPage(url, push) {
    pending?.abort();
    if (url.pathname === currentPath) return;

    const request = new AbortController();
    pending = request;
    try {
      const response = await fetch(url, { signal: request.signal });
      if (!response.ok) throw new Error('Не удалось открыть страницу');

      const html = await response.text();
      if (request.signal.aborted) return;
      const target = new DOMParser().parseFromString(html, 'text/html');
      const nextPage = target.querySelector('#page');
      if (!nextPage) throw new Error('Отсутствует содержимое страницы');

      if (push) history.pushState(null, '', url);
      currentPath = url.pathname;
      document.title = target.title;
      document.querySelector('meta[name="description"]').content =
        target.querySelector('meta[name="description"]').content;
      document.querySelector('#page').replaceWith(nextPage);
      const activeLink = target.querySelector('nav [aria-current]').getAttribute('href');
      links.forEach(link => {
        if (link.getAttribute('href') === activeLink) link.setAttribute('aria-current', 'page');
        else link.removeAttribute('aria-current');
      });

      onPageChanged(nextPage);
      const heading = nextPage.querySelector('h1');
      heading.tabIndex = -1;
      heading.focus({ preventScroll: true });
      window.scrollTo(0, 0);
    } catch {
      if (!request.signal.aborted) location.assign(url);
    } finally {
      if (pending === request) pending = null;
    }
  }

  document.addEventListener('click', event => {
    if (event.defaultPrevented || event.button !== 0 ||
        event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

    const link = event.target.closest('a[href]');
    if (!link || (link.target && link.target !== '_self') || link.hasAttribute('download')) return;

    const url = new URL(link.href);
    if (url.origin !== location.origin || !pages.has(url.pathname) || url.hash || url.search) return;

    event.preventDefault();
    openPage(url, true);
  });

  history.scrollRestoration = 'manual';
  window.addEventListener('popstate', () => {
    const url = new URL(location.href);
    // Back can return to the directory URL that served the landing page.
    openPage(url, false);
  });
}
