/* venue-map.js | The map of an activity. The organizer chooses the place, and everyone sees it on the activity's page. */
const VenueMap = (() => {
  'use strict';
  const AMMAN = [31.9539, 35.9106];
  const PIN = '<svg viewBox="0 0 36 46" aria-hidden="true"><path fill="#d8442f" stroke="#fff" stroke-width="2" d="M18 2C9 2 2 9 2 18c0 11 16 26 16 26s16-15 16-26C34 9 27 2 18 2Z"/><circle cx="18" cy="18" r="6" fill="#fff"/></svg>';
  const OFF = 'The map could not load. Check your connection and refresh the page.';
  const arabic = () => document.documentElement.lang === 'ar';

  function create(box, [latitude, longitude], zoom) {
    try {
      // Arabic letters need this small extra file. It is loaded once.
      if (maplibregl.getRTLTextPluginStatus() === 'unavailable') {
        maplibregl.setRTLTextPlugin('https://cdn.jsdelivr.net/npm/@mapbox/mapbox-gl-rtl-text@0.2.3/mapbox-gl-rtl-text.min.js', true);
      }
      const map = new maplibregl.Map({
        container: box, style: 'https://tiles.openfreemap.org/styles/liberty', center: [longitude, latitude], zoom,
        // The page keeps scrolling over the map. Ctrl and the wheel, or two fingers, move the map.
        cooperativeGestures: true, attributionControl: { compact: true },
        locale: arabic() ? {
          'CooperativeGesturesHandler.WindowsHelpText': 'اضغط Ctrl مع عجلة الفأرة لتكبير الخريطة',
          'CooperativeGesturesHandler.MacHelpText': 'اضغط ⌘ مع التمرير لتكبير الخريطة',
          'CooperativeGesturesHandler.MobileHelpText': 'حرّك الخريطة بإصبعين'
        } : {}
      });
      map.addControl(new maplibregl.NavigationControl({ showCompass: false }), 'top-left');
      // The credits start closed. The small i opens them.
      map.once('load', () => box.querySelector('.maplibregl-ctrl-attrib')?.classList.remove('maplibregl-compact-show'));
      // A few small pictures are missing in the map style. An empty one replaces them.
      map.on('styleimagemissing', (event) => { if (!map.hasImage(event.id)) map.addImage(event.id, { width: 1, height: 1, data: new Uint8Array(4) }); });
      return map;
    } catch {
      box.classList.add('isOff');
      box.removeAttribute('role');
      box.textContent = OFF;
      return null;
    }
  }
  function marker(map, latitude, longitude, draggable = false) {
    const element = document.createElement('div');
    element.className = 'venuePin';
    element.innerHTML = PIN;
    return new maplibregl.Marker({ element, anchor: 'bottom', draggable }).setLngLat([longitude, latitude]).addTo(map);
  }

  // On the activity's page.
  function show(box, latitude, longitude) {
    const map = create(box, [latitude, longitude], 15);
    if (map) marker(map, latitude, longitude);
  }

  // For the organizer. The form reads the two hidden inputs.
  function choose(root) {
    const find = (selector) => root.querySelector(selector);
    const latitude = find('[name=latitude]'), longitude = find('[name=longitude]');
    const search = find('input[type=search]'), said = find('.placeSaid'), results = find('.placeResults');
    const address = root.closest('form').elements.location;   // Only the new activity form has it.
    const saved = latitude.value ? [Number(latitude.value), Number(longitude.value)] : null;
    const map = create(find('.venueMap'), saved || AMMAN, saved ? 16 : 11);
    let pin = null, question = 0, typing = 0, filled = '';
    let unknown = '';   // A name that the search does not know. It goes in the address when the organizer clicks the map.

    const say = (text, isWrong = false) => { said.textContent = text; said.classList.toggle('isWrong', isWrong); };
    const close = () => { results.hidden = true; results.replaceChildren(); };

    // Every question has a number. An answer that comes after a newer question returns null and is ignored.
    async function ask(path, values) {
      const mine = ++question;
      const response = await fetch(`${path}?${new URLSearchParams({ ...values, language: arabic() ? 'ar' : 'en' })}`);
      if (!response.ok && mine === question) throw Error();
      return mine === question ? response.json() : null;
    }

    function putPin(lat, lng) {
      latitude.value = Number(lat).toFixed(6);
      longitude.value = Number(lng).toFixed(6);
      if (!map) return;
      if (pin) { pin.setLngLat([lng, lat]); return; }
      pin = marker(map, lat, lng, true);
      pin.on('dragend', () => { const point = pin.getLngLat(); at(point.lat, point.lng); });
    }

    // Writes the address for the organizer. Words that they typed themselves stay.
    function accept(place) {
      close();
      putPin(place.latitude, place.longitude);
      const words = [place.name, place.address].filter(Boolean).join(arabic() ? '، ' : ', ');
      if (address && words && (!address.value.trim() || address.value === filled)) address.value = filled = words.slice(0, 300);
      say('The pin is set. Drag it if the entrance is somewhere else.');
      latitude.dispatchEvent(new Event('input', { bubbles: true }));
    }
    function goTo(place) {
      accept(place);
      map?.flyTo({ center: [place.longitude, place.latitude], zoom: 17, pitch: 45, duration: 1600 });
    }

    function offer(places) {
      results.replaceChildren(...places.map((place) => {
        const button = document.createElement('button'), name = document.createElement('strong'), where = document.createElement('small');
        button.type = 'button';
        name.dir = where.dir = 'auto';
        name.textContent = place.name;
        where.textContent = place.address;
        button.append(name, where);
        button.addEventListener('click', () => { search.value = place.name; goTo(place); });
        return button;
      }));
      results.hidden = !places.length;
    }

    async function lookUp(pressedSearch) {
      clearTimeout(typing);
      const text = search.value.trim();
      if (text.length < 2) {
        question++;
        close();
        if (pressedSearch) say('Write a name or a street first.', true);
        return;
      }
      say('Searching…');
      try {
        const answer = await ask('/organizer/places', { text, pressedSearch });
        if (!answer) return;
        const { places, message } = answer;
        // A link or a pair of coordinates has one answer without a list.
        const isPoint = /https?:|goo\.gl|google\.|^\(?-?\d+\.\d+/i.test(text);
        if (places.length === 1 && isPoint && !message) { goTo(places[0]); return; }
        unknown = places.length || isPoint ? '' : text;
        offer(places);
        say(message || 'Choose the place from the list.', Boolean(message));
      } catch { say('The search is not answering now. Click the place on the map.', true); }
    }

    // The organizer clicked the map or moved the pin.
    async function at(lat, lng) {
      const before = latitude.value && [latitude.value, longitude.value];
      putPin(lat, lng);
      const name = unknown;
      search.value = unknown = '';
      say('Finding the address…');
      try {
        const answer = await ask('/organizer/places/at', { latitude: latitude.value, longitude: longitude.value });
        if (!answer) return false;
        const { places, message } = answer;
        if (places.length) { accept({ ...places[0], name }); return true; }
        if (before) putPin(...before);
        else { pin?.remove(); pin = null; latitude.value = longitude.value = ''; }
        say(message, true);
      } catch {
        // The point is known even when its address is not.
        accept({ name, latitude: Number(lat), longitude: Number(lng) });
      }
      return false;
    }

    find('[data-place-find]').addEventListener('click', () => lookUp(true));
    search.addEventListener('keydown', (event) => {
      if (event.key === 'Enter') { event.preventDefault(); lookUp(true); }   // Enter must not send the form.
      if (event.key === 'Escape') close();
      if (event.key === 'ArrowDown' && !results.hidden) { event.preventDefault(); results.firstElementChild.focus(); }
    });
    results.addEventListener('keydown', (event) => {
      const next = { ArrowDown: 'nextElementSibling', ArrowUp: 'previousElementSibling' }[event.key];
      if (next) { event.preventDefault(); (document.activeElement[next] || search).focus(); }
      if (event.key === 'Escape') { close(); search.focus(); }
    });
    search.addEventListener('input', (event) => {
      event.stopPropagation();   // Searching is not an answer of the form.
      clearTimeout(typing);
      typing = setTimeout(() => lookUp(false), /^https?:/i.test(search.value.trim()) ? 0 : 200);
    });
    document.addEventListener('click', (event) => { if (!root.contains(event.target)) close(); });

    find('[data-place-here]').addEventListener('click', () => {
      close();
      say('Finding you…');
      const refused = (error) => say(error?.code === 1
        ? 'Location is blocked. Allow it from the icon beside the website’s address, or search for the place.'
        : 'Your device couldn’t find your location. Turn on location in its settings, or search for the place.', true);
      if (!navigator.geolocation) { refused(); return; }
      navigator.geolocation.getCurrentPosition(async ({ coords }) => {
        if (await at(coords.latitude, coords.longitude)) map?.flyTo({ center: [coords.longitude, coords.latitude], zoom: 17, duration: 1600 });
      }, refused, { timeout: 8000, maximumAge: 60000 });
    });
    map?.on('click', (event) => { close(); at(event.lngLat.lat, event.lngLat.lng); });
    if (saved) { putPin(...saved); say('The pin is set. Drag it if the entrance is somewhere else.'); }
    // A map that was drawn inside a hidden step needs its real size.
    return { refresh: () => map?.resize() };
  }

  const link = (latitude, longitude, address) => latitude == null
    ? 'https://www.google.com/maps/search/?api=1&query=' + encodeURIComponent(address)
    : `https://www.google.com/maps/dir/?api=1&destination=${latitude},${longitude}`;
  return { show, choose, link };
})();
