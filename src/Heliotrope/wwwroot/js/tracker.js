// Browser side of Heliotrope: storage, location, notifications, the Leaflet map and the sky view.
window.tracker = (() => {
  const store = {
    load(key) { try { return localStorage.getItem(key); } catch { return null; } },
    save(key, json) { try { localStorage.setItem(key, json); return true; } catch { return false; } },
  };

  const locate = () => new Promise(done => {
    if (!navigator.geolocation) return done({ lat: 0, lon: 0, error: 'This browser cannot give your location.' });
    navigator.geolocation.getCurrentPosition(
      p => done({ lat: p.coords.latitude, lon: p.coords.longitude, error: null }),
      e => done({ lat: 0, lon: 0, error: e.code === 1 ? 'Location is blocked for this page. Allow it in the browser, or pick a place on the map.' : 'Your location could not be found. Pick a place on the map instead.' }),
      { enableHighAccuracy: true, timeout: 15000, maximumAge: 60000 });
  });

  const askNotify = async () => {
    if (!('Notification' in window)) return 'unsupported';
    try { return await Notification.requestPermission(); } catch { return 'unsupported'; }
  };
  const notify = (title, body) => {
    // Chrome on Android throws here (it wants a service worker); the app shows its own message as well.
    try { if (Notification.permission === 'granted') new Notification(title, { body, icon: 'icons/icon-192.png' }); } catch { }
  };

  const download = (name, type, text) => {
    const url = URL.createObjectURL(new Blob([text], { type }));
    const a = Object.assign(document.createElement('a'), { href: url, download: name });
    document.body.append(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
  };

  // On a phone the details of a day are below the month, so a tap on a day has to bring them into view.
  const reveal = id => {
    const e = document.getElementById(id);
    if (e && matchMedia('(max-width: 900px)').matches) {
      e.scrollIntoView({ block: 'start', behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
    }
  };

  // The time bar: a touch anywhere on it sets the time. Left to itself, a range input on iOS only follows
  // a finger that starts on its thumb, which is invisible here.
  {
    let finger = null, input = null;
    const scrub = e => {
      const box = input.getBoundingClientRect(), max = Number(input.max);
      const value = Math.round(Math.max(0, Math.min(1, (e.clientX - box.left) / box.width)) * max);
      if (Number(input.value) === value) return;
      input.value = value;
      input.dispatchEvent(new Event('input', { bubbles: true }));
    };
    document.addEventListener('pointerdown', e => {
      const track = e.pointerType !== 'mouse' && finger === null && e.target.closest('[data-scrub]');
      if (!track) return;
      e.preventDefault();
      finger = e.pointerId; input = track.querySelector('input');
      scrub(e);
    });
    document.addEventListener('pointermove', e => { if (e.pointerId === finger) scrub(e); });
    for (const end of ['pointerup', 'pointercancel']) document.addEventListener(end, e => { if (e.pointerId === finger) finger = null; });
    // Stops the range input's own touch handling from competing.
    document.addEventListener('touchstart', e => { if (e.target.closest('[data-scrub]')) e.preventDefault(); }, { passive: false });
  }

  // --- Map -------------------------------------------------------------------------------------------------
  const map = (() => {
    let view, dial, here, resize;
    const place = () => {
      if (!view) return;
      const p = view.latLngToContainerPoint(here);
      dial.style.transform = `translate(${p.x}px, ${p.y}px) translate(-50%, -50%)`;
    };
    return {
      start(element, dialId, app, lat, lon) {
        map.stop();
        here = L.latLng(lat, lon);
        dial = document.getElementById(dialId);
        view = L.map(element, { zoomControl: false }).setView(here, 14);
        L.control.zoom({ position: 'topright' }).addTo(view);
        L.control.scale({ position: 'bottomright', imperial: false }).addTo(view);
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
          maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
        }).addTo(view);
        view.on('move zoom viewreset resize', place);
        view.on('zoomanim', () => { dial.style.opacity = 0; });
        view.on('zoomend', () => { dial.style.opacity = 1; place(); });
        view.on('click', e => app.invokeMethodAsync('Picked', e.latlng.lat, e.latlng.lng));
        resize = new ResizeObserver(() => view && view.invalidateSize());
        resize.observe(element);
        place();
      },
      move(lat, lon) {
        if (!view) return;
        const next = L.latLng(lat, lon);
        here = next;
        // A click nearby only slides the map; a far jump goes straight there.
        if (view.getBounds().contains(next)) view.panTo(next); else view.setView(next, 14);
        place();
      },
      stop() {
        if (resize) resize.disconnect();
        if (view) view.remove();
        view = resize = null;
      },
    };
  })();

  // --- Sky view: a perspective view of the paths, over the camera picture or a drawn sky --------------------
  const sky = (() => {
    const rad = Math.PI / 180;
    let canvas, ctx, video, status, stream, frame, observer, abort;
    let paths = [], sun = { alt: 0, az: 180 }, moon = { alt: 0, az: 0, elongation: 0, south: false };
    let yaw = 180, pitch = 15, fov = 75;            // looking by hand
    let sensor = null, compass = 0, manual = 0;     // phone sensors: matrix, compass offset, the user's own correction
    let heading = false, dirty = true, looked = false, run = 0;

    const vector = (alt, az) => {
      const c = Math.cos(alt * rad);
      return [c * Math.sin(az * rad), c * Math.cos(az * rad), Math.sin(alt * rad)]; // east, north, up
    };
    const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    const wrap = d => ((d + 180) % 360 + 360) % 360 - 180;

    // Right, up and forward of the screen in east/north/up.
    const basis = () => {
      if (!(stream && sensor)) {
        return { right: vector(0, yaw + 90), up: vector(pitch + 90, yaw), forward: vector(pitch, yaw) };
      }
      const { a, b, g } = sensor;
      const [sa, ca, sb, cb, sg, cg] = [Math.sin(a), Math.cos(a), Math.sin(b), Math.cos(b), Math.sin(g), Math.cos(g)];
      const x = [ca * cg - sa * sb * sg, cg * sa + ca * sb * sg, -cb * sg];
      const y = [-cb * sa, ca * cb, sb];
      const z = [cg * sa * sb + ca * sg, sa * sg - ca * cg * sb, cb * cg];
      const turn = (screen.orientation ? screen.orientation.angle : window.orientation || 0) * rad;
      const [s, c] = [Math.sin(turn), Math.cos(turn)];
      const off = (compass + manual) * rad;         // positive turns clockwise, like an azimuth
      const spin = v => [v[0] * Math.cos(off) + v[1] * Math.sin(off), v[1] * Math.cos(off) - v[0] * Math.sin(off), v[2]];
      return {
        right: spin(x.map((v, i) => v * c - y[i] * s)),
        up: spin(x.map((v, i) => v * s + y[i] * c)),
        forward: spin(z.map(v => -v)),
      };
    };

    const drawMoon = (x, y, r) => {
      const e = moon.elongation * rad, waxing = moon.elongation < 180, c = Math.cos(e);
      ctx.save();
      ctx.translate(x, y);
      if (moon.south) ctx.rotate(Math.PI);
      ctx.beginPath(); ctx.arc(0, 0, r, 0, 7); ctx.fillStyle = '#2b3654'; ctx.fill();
      ctx.beginPath();
      ctx.arc(0, 0, r, -Math.PI / 2, Math.PI / 2, !waxing);
      ctx.ellipse(0, 0, Math.abs(c) * r, r, 0, Math.PI / 2, -Math.PI / 2, waxing ? c > 0 : c < 0);
      ctx.fillStyle = '#eef2fc'; ctx.fill();
      ctx.beginPath(); ctx.arc(0, 0, r, 0, 7); ctx.strokeStyle = '#a9c4ff'; ctx.lineWidth = 1.5; ctx.stroke();
      ctx.restore();
    };

    const skyColors = alt => alt > 6 ? ['#2f6fb5', '#a9cbe6'] : alt > -4 ? ['#33507f', '#e39a5c'] : alt > -6 ? ['#1b2a5e', '#5a62a8'] : alt > -18 ? ['#0c1430', '#27336b'] : ['#070b1a', '#121a35'];

    const draw = () => {
      frame = requestAnimationFrame(draw);
      if (!dirty) return;
      dirty = false;
      const w = canvas.clientWidth, h = canvas.clientHeight;
      if (!w || !h) return;
      const f = Math.max(w, h) / 2 / Math.tan(fov / 2 * rad);
      const { right, up, forward } = basis();
      const project = (alt, az) => {
        const v = vector(alt, az), d = dot(v, forward);
        return d < 0.08 ? null : [w / 2 + f * dot(v, right) / d, h / 2 - f * dot(v, up) / d];
      };

      ctx.clearRect(0, 0, w, h);
      if (!stream) {
        const horizon = h / 2 + f * Math.tan(pitch * rad);
        const [top, low] = skyColors(sun.alt);
        const g = ctx.createLinearGradient(0, Math.min(0, horizon - h), 0, horizon);
        g.addColorStop(0, top); g.addColorStop(1, low);
        ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
        ctx.fillStyle = '#1c2a2a'; ctx.fillRect(0, horizon, w, Math.max(0, h - horizon));
      }

      const line = (points, alphaBelow) => {
        for (let i = 1; i < points.length; i++) {
          const a = points[i - 1], b = points[i];
          const p = project(a.alt, a.az), q = project(b.alt, b.az);
          if (!p || !q) continue;
          ctx.globalAlpha = b.alt < 0 ? alphaBelow : 1;
          ctx.beginPath(); ctx.moveTo(...p); ctx.lineTo(...q); ctx.stroke();
        }
        ctx.globalAlpha = 1;
      };
      const label = (text, x, y, color) => {
        ctx.lineWidth = 3; ctx.strokeStyle = 'rgba(6,10,24,.8)'; ctx.strokeText(text, x, y);
        ctx.fillStyle = color; ctx.fillText(text, x, y);
      };

      ctx.textAlign = 'center'; ctx.font = '600 13px system-ui, sans-serif';
      ctx.strokeStyle = 'rgba(255,255,255,.65)'; ctx.lineWidth = 1.5;
      line(Array.from({ length: 121 }, (_, i) => ({ alt: 0, az: i * 3 })), 1);
      ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'].forEach((name, i) => {
        const p = project(0, i * 45);
        if (p) label(name, p[0], p[1] + 20, '#fff');
      });

      ctx.lineCap = 'round';
      for (const path of paths) {
        ctx.strokeStyle = path.color; ctx.lineWidth = path.main ? 3.5 : 2;
        line(path.points, 0.22);
      }
      ctx.font = '12px system-ui, sans-serif';
      for (const path of paths) {
        if (path.main) {
          for (const pt of path.points) {
            if (!pt.label || pt.alt < 0) continue;
            const p = project(pt.alt, pt.az);
            if (!p) continue;
            ctx.beginPath(); ctx.arc(p[0], p[1], 4, 0, 7); ctx.fillStyle = path.color; ctx.fill();
            label(pt.label, p[0], p[1] - 10, path.color);
          }
        } else {
          const top = path.points.reduce((m, p) => p.alt > m.alt ? p : m);
          const p = top.alt > 0 && project(top.alt, top.az);
          if (p) label(path.name, p[0], p[1] - 8, path.color);
        }
      }

      const m = project(moon.alt, moon.az);
      if (m) { ctx.globalAlpha = moon.alt < 0 ? .4 : 1; drawMoon(m[0], m[1], 15); ctx.globalAlpha = 1; }
      const s = project(sun.alt, sun.az);
      if (s) {
        ctx.globalAlpha = sun.alt < 0 ? .4 : 1;
        const glow = ctx.createRadialGradient(s[0], s[1], 8, s[0], s[1], 46);
        glow.addColorStop(0, 'rgba(255,205,96,.75)'); glow.addColorStop(1, 'rgba(255,205,96,0)');
        ctx.fillStyle = glow; ctx.beginPath(); ctx.arc(s[0], s[1], 46, 0, 7); ctx.fill();
        ctx.fillStyle = '#ffd05e'; ctx.beginPath(); ctx.arc(s[0], s[1], 15, 0, 7); ctx.fill();
        ctx.globalAlpha = 1;
      }

      const az = (Math.atan2(forward[0], forward[1]) / rad + 360) % 360;
      canvas.dataset.azimuth = az.toFixed(1);
    };

    const say = text => { status.textContent = text; status.hidden = !text; };

    const oriented = e => {
      if (e.alpha === null || e.beta === null) return;
      const isCompass = typeof e.webkitCompassHeading === 'number';
      if (e.type === 'deviceorientation' && !isCompass && heading) return; // a true compass event is better
      if (e.type === 'deviceorientationabsolute' || isCompass || e.absolute) heading = true;
      if (isCompass && e.webkitCompassHeading >= 0) {
        // iOS counts alpha from an arbitrary direction. Its heading is that of the phone's top edge, which is
        // only well defined when the phone is not upright, so keep the last good correction otherwise.
        const off = wrap(e.webkitCompassHeading + e.alpha);
        if (!sensor) compass = off;
        else if (Math.abs(e.beta) < 65) compass = wrap(compass + wrap(off - compass) * 0.1);
      }
      if (!sensor) say(heading ? 'Drag sideways to line the paths up if the compass is off.' : 'No compass found. Drag sideways to line the paths up.');
      sensor = { a: e.alpha * rad, b: e.beta * rad, g: e.gamma * rad };
      dirty = true;
    };

    const stopCamera = () => {
      if (stream) stream.getTracks().forEach(t => t.stop());
      stream = sensor = null;
      heading = false; compass = manual = 0;
      window.removeEventListener('deviceorientationabsolute', oriented);
      window.removeEventListener('deviceorientation', oriented);
      if (video) video.srcObject = null;
      dirty = true;
    };

    const toggleCamera = async button => {
      const align = document.getElementById('sky-align');
      if (stream) {
        stopCamera();
        button.textContent = 'Use camera'; align.hidden = true;
        say('Drag to look around.');
        return;
      }
      const mine = run;
      button.disabled = true;
      try {
        // iOS only asks for motion access straight from a tap, so this comes before the camera.
        if (window.DeviceOrientationEvent && DeviceOrientationEvent.requestPermission) await DeviceOrientationEvent.requestPermission();
      } catch { /* without it the user can still drag */ }
      try {
        if (!navigator.mediaDevices) throw new Error('no camera');
        const got = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: 'environment' } }, audio: false });
        if (mine !== run) { got.getTracks().forEach(t => t.stop()); return; } // left the page meanwhile
        stream = got;
        video.srcObject = stream;
        video.play().catch(() => { }); // not awaited: a slow start must not hold up the sensors
        window.addEventListener('deviceorientationabsolute', oriented);
        window.addEventListener('deviceorientation', oriented);
        button.textContent = 'Stop camera'; align.hidden = false;
        say('No motion sensors yet. Drag to look around.');
        dirty = true;
      } catch {
        say('The camera could not be used. Allow it for this page, or drag to look around.');
      } finally { button.disabled = false; }
    };

    const turn = (dx, dy) => {
      if (stream && sensor) manual = wrap(manual - dx);
      else { yaw = (yaw - dx + 360) % 360; pitch = Math.max(-60, Math.min(89, pitch + dy)); }
      dirty = true;
    };

    const look = body => {
      const b = body === 'moon' ? moon : sun;
      if (stream && sensor) {
        const az = Number(canvas.dataset.azimuth), d = Math.round(wrap(b.az - az));
        say(`The ${body} is ${Math.abs(d)}° to the ${d < 0 ? 'left' : 'right'}, ${Math.round(Math.abs(b.alt))}° ${b.alt < 0 ? 'below' : 'above'} the horizon.`);
        return;
      }
      yaw = b.az; pitch = Math.max(-60, Math.min(80, b.alt));
      dirty = true;
    };

    return {
      start() {
        run++;
        canvas = document.getElementById('sky-canvas'); ctx = canvas.getContext('2d');
        video = document.getElementById('sky-video'); status = document.getElementById('sky-status');
        abort = new AbortController();
        const on = (el, type, fn) => el.addEventListener(type, fn, { signal: abort.signal });
        looked = false;
        say('Drag to look around.');
        observer = new ResizeObserver(() => {
          const ratio = Math.min(window.devicePixelRatio || 1, 2);
          canvas.width = canvas.clientWidth * ratio; canvas.height = canvas.clientHeight * ratio;
          ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
          dirty = true;
        });
        observer.observe(canvas);
        const slider = document.getElementById('sky-fov');
        slider.value = fov;
        on(slider, 'input', () => { fov = Number(slider.value); dirty = true; });
        const button = document.getElementById('sky-camera');
        on(button, 'click', () => toggleCamera(button));
        on(document.getElementById('sky-align'), 'click', () => {
          if (!sensor) return say('This needs a phone with motion sensors.');
          manual = wrap(manual + sun.az - Number(canvas.dataset.azimuth));
          say('Lined up. The sun drawn here should now cover the real one.');
          dirty = true;
        });
        // One finger (or the mouse) looks around, two fingers zoom.
        const fingers = new Map();
        const spread = () => { const [a, b] = [...fingers.values()]; return Math.hypot(a[0] - b[0], a[1] - b[1]); };
        on(canvas, 'pointerdown', e => { fingers.set(e.pointerId, [e.clientX, e.clientY]); canvas.setPointerCapture(e.pointerId); });
        on(canvas, 'pointermove', e => {
          const last = fingers.get(e.pointerId);
          if (!last) return;
          const before = fingers.size === 2 ? spread() : 0;
          fingers.set(e.pointerId, [e.clientX, e.clientY]);
          if (fingers.size === 1) {
            const k = fov / Math.max(canvas.clientWidth, canvas.clientHeight);
            turn((e.clientX - last[0]) * k, (e.clientY - last[1]) * k);
          } else if (fingers.size === 2 && before > 0 && spread() > 0) {
            fov = Math.max(30, Math.min(110, fov * before / spread()));
            slider.value = fov; dirty = true;
          }
        });
        for (const end of ['pointerup', 'pointercancel']) on(canvas, end, e => fingers.delete(e.pointerId));
        on(canvas, 'wheel', e => {
          e.preventDefault();
          fov = Math.max(30, Math.min(110, fov + Math.sign(e.deltaY) * 4)); slider.value = fov; dirty = true;
        });
        on(canvas, 'keydown', e => {
          const step = { ArrowLeft: [5, 0], ArrowRight: [-5, 0], ArrowUp: [0, 5], ArrowDown: [0, -5] }[e.key];
          if (step) { e.preventDefault(); turn(...step); }
        });
        cancelAnimationFrame(frame);
        frame = requestAnimationFrame(draw);
      },
      paths(list) { paths = list; dirty = true; },
      bodies(sunAlt, sunAz, moonAlt, moonAz, elongation, south) {
        sun = { alt: sunAlt, az: sunAz };
        moon = { alt: moonAlt, az: moonAz, elongation, south };
        if (!looked) { looked = true; const m = sunAlt < -2 && moonAlt > 0; yaw = m ? moonAz : sunAz; pitch = Math.max(9, Math.min(75, (m ? moonAlt : sunAlt) - 12)); }
        dirty = true;
      },
      look,
      stop() {
        run++;
        cancelAnimationFrame(frame);
        if (abort) abort.abort();
        if (observer) observer.disconnect();
        stopCamera();
      },
    };
  })();

  return { ...store, locate, askNotify, notify, download, reveal, map, sky };
})();
