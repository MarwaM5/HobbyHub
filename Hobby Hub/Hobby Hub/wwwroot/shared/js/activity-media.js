/* Image presentation contract shared by mock records and future MVC responses. */
(() => {
  'use strict';
  const fallbackPath = 'animation/assets/artist-room.webp';
  const fallback = () => getRoot() + fallbackPath;
  function resolve(activity) {
    const path = typeof activity?.imageUrl === 'string' ? activity.imageUrl.trim() : '';
    if (!path || /[\u0000-\u001f\\]/.test(path) || path.startsWith('//')) return fallback();
    if(path.length<2000000&&/^data:image\/(jpeg|png|webp);base64,[a-z0-9+/=]+$/i.test(path))return path;
    if (/^https?:\/\//i.test(path)) return path;
    if (/^[a-z][a-z\d+.-]*:/i.test(path)) return fallback();
    return path.startsWith('/') ? path : getRoot() + path;
  }
  function resolveCatalogCover(activity) {
    // An activity without its own picture shows the picture of its hobby. A hobby without one uses the fallback in bind().
    if (!activity?.imageUrl && /^[a-z0-9]+$/i.test(activity?.hobbyId || '')) {
      return getRoot() + 'animation/assets/hobbies/' + activity.hobbyId.toLowerCase() + '.webp';
    }
    return resolve(activity);
  }
  // The first session in Amman time: Sat 2 Jan, 5:00 pm. AmmanTime.cs writes the same form.
  function when(utc) {
    if (!utc) return 'Date to be confirmed';
    const date = new Date(utc.endsWith('Z') ? utc : utc + 'Z'), zone = { timeZone: 'Asia/Amman' };
    const part = (options) => new Intl.DateTimeFormat('en-GB', { ...options, ...zone }).format(date);
    const time = new Intl.DateTimeFormat('en-US', { hour: 'numeric', minute: '2-digit', ...zone }).format(date);
    return `${part({ weekday: 'short' })} ${part({ day: 'numeric' })} ${part({ month: 'short' }).slice(0, 3)}, ${time.replace(/\s/g, ' ').toLowerCase()}`;
  }
  function bind(scope) {
    scope.querySelectorAll('.featCardCover').forEach((image) => {
      if (image.dataset.coverBound) return;
      image.dataset.coverBound = 'true';
      image.addEventListener('error', () => {
        if (image.dataset.coverFallback) {
          image.hidden = true;
          return;
        }
        image.dataset.coverFallback = 'true';
        image.src = fallback();
      });
    });
  }
  window.ActivityMedia = { when, resolve, resolveCatalogCover, bind, fallback };
})();
