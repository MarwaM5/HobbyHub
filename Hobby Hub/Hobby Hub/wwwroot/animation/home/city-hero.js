/* city-hero.js | The living city in the home hero.
   One painting is drawn on the graphics card. A mask image says where water is (red = falls, green = sea)
   and how near each part is (blue), so only the water flows and near things move more than far ones.
   Scrolling moves a camera over the painting: city -> six hobby terraces -> back -> through the portal.
   The portal is a real opening: the canvas is transparent there, and the quiz section waits behind it.
   Without WebGL, or with reduced motion, the normal <img> stays and the page still works. */
(() => {
  'use strict';

  // Positions are pixels in the 1671 x 941 painting.
  const ART = { width: 1671, height: 941 };
  const TERRACES = {
    creative: [1345, 700],
    musicDance: [1525, 500],
    outdoorAdventure: [1530, 305],
    sportsFitness: [1285, 195],
    foodHome: [765, 285],
    gamesMind: [660, 510],
  };
  const TERRACE_IDS = Object.keys(TERRACES);

  // Cross-stitch pictures for the tour cards. Every letter is one stitch: a = main thread, b = second thread.
  const STITCHES = {
    creative: ['...aaaaaaa...', '..aaaaaaaaa..', '.aabbaaabbaa.', '.aabbaaabbaaa', 'aaaaaaaaaaaaa', 'abbaaaaaaabba', 'abbaaaaaaabba', 'aaaaaaa..aaa.', 'aaaaaaa..aa..', '.aaaaaaaaaa..', '..aaaaaaaa...', '...aaaaa.....'],
    musicDance: ['....aaaaaaaaa', '....aaaaaaaaa', '....a.......a', '....a.......a', '....a.......a', '....a.......a', '....a.......a', '..bba.....bba', '.bbbb....bbbb', '.bbbb....bbbb', '..bb......bb.'],
    outdoorAdventure: ['......a......', '......a......', '.....aaa.....', '.....aba.....', '....aabaa....', '....abbba....', '...aabbbaa...', '...abbbbba...', '..aabbbbbaa..', '..abbbbbbba..', '.aaabbbbbaaa.', '.aaaaaaaaaaa.'],
    sportsFitness: ['....aaaaa....', '..aabaaabaa..', '.aaabaaabaaa.', '.aabaaaaabaa.', 'aaabaaaaabaaa', 'aaabaaaaabaaa', 'aaabaaaaabaaa', '.aabaaaaabaa.', '.aaabaaabaaa.', '..aabaaabaa..', '....aaaaa....'],
    foodHome: ['....b...b....', '...b...b.....', '....b...b....', '.............', '.aaaaaaaaa...', '.aaaaaaaaaaa.', '.aaaaaaaaa.a.', '.aaaaaaaaa.a.', '.aaaaaaaaaaa.', '..aaaaaaa....', '...aaaaa.....', '.bbbbbbbbb...'],
    gamesMind: ['..aa.aaa.aa..', '..aa.aaa.aa..', '..aaaaaaaaa..', '...aaaaaaa...', '....bbbbb....', '....aaaaa....', '....aaaaa....', '....aaaaa....', '...aaaaaaa...', '...bbbbbbb...', '..aaaaaaaaa..', '.aaaaaaaaaaa.'],
  };
  const PORTAL = [1078, 510];
  const toUv = ([x, y]) => [x / ART.width, y / ART.height];

  const clamp = (v, min = 0, max = 1) => Math.max(min, Math.min(max, v));
  const mix = (a, b, t) => a + (b - a) * t;
  const smooth = (a, b, v) => {
    const t = clamp((v - a) / (b - a));
    return t * t * (3 - 2 * t);
  };
  const isNight = () => document.documentElement.dataset.theme === 'dark';

  const NOISE = `
    float hash(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
    float noise(vec2 p){
      vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
      return mix(mix(hash(i), hash(i + vec2(1,0)), f.x), mix(hash(i + vec2(0,1)), hash(i + vec2(1,1)), f.x), f.y);
    }
    float cloud(vec2 p){ return noise(p) * .52 + noise(p * 2.1 + 7.0) * .28 + noise(p * 4.3 + 3.0) * .14 + noise(p * 8.7) * .06; }`;

  const paintingVertex = `
    varying vec2 vScreen;
    void main(){ vScreen = vec2(uv.x, 1.0 - uv.y); gl_Position = vec4(position.xy * 2.0, 0.0, 1.0); }`;

  const paintingFragment = `
    precision highp float;
    varying vec2 vScreen;
    uniform sampler2D uDay, uNightArt, uMask;
    uniform vec4 uView;            // left, top, width, height of the camera in the painting
    uniform vec2 uPointer, uTerraces[6];
    uniform float uTime, uNight, uReveal, uEnter, uAspect, uLit[6];
    uniform float uTravel, uDrift;            // flying between two terraces, and how far
    uniform float uSketch, uPainted, uBrush;  // the canvas on the easel
    uniform float uStretch;                   // extra sky on the left for wide screens
    ${NOISE}

    float nightAt(vec2 uv){ return smoothstep(0.0, 1.0, uNight * 1.9 - clamp(uv.y, 0.0, 1.0) * .9); }
    vec3 paint(vec2 uv){
      uv = clamp(uv, .0005, .9995);
      float n = nightAt(uv);
      return mix(texture2D(uDay, uv).rgb, texture2D(uNightArt, uv).rgb, n);
    }
    vec3 fallingWater(vec2 uv, float phase, vec3 still){
      vec2 above = uv - vec2(0.0, phase * .075);
      return mix(still, paint(above), smoothstep(.15, .6, texture2D(uMask, above).r));
    }
    float lamp(vec2 px, vec2 at, float radius, float seed){
      vec2 d = (px - at) / radius;
      return exp(-dot(d, d)) * (.62 + .38 * noise(vec2(uTime * 5.0, seed)));
    }

    // The canvas starts as a pencil sketch. A brush crosses it five times and leaves the finished picture behind.
    const vec2 EASEL = vec2(1283.5, 627.3), EASEL_X = vec2(66.0, 1.3), EASEL_Y = vec2(-15.5, 76.5);
    float light(vec2 uv){ return dot(paint(uv), vec3(.3, .59, .11)); }
    vec3 easel(vec2 uv, vec2 px, vec3 color, float night){
      vec2 d = px - EASEL;
      if (uSketch < .001 || abs(d.x - 40.0) > 75.0 || abs(d.y - 20.0) > 90.0) return color;
      float area = EASEL_X.x * EASEL_Y.y - EASEL_X.y * EASEL_Y.x;
      vec2 on = vec2(d.x * EASEL_Y.y - d.y * EASEL_Y.x, EASEL_X.x * d.y - EASEL_X.y * d.x) / area;
      vec2 edge = smoothstep(vec2(0.0), vec2(.015), on) * (1.0 - smoothstep(vec2(.985), vec2(1.0), on));
      vec2 stepX = vec2(.7 / ${ART.width}.0, 0.0), stepY = vec2(0.0, .7 / ${ART.height}.0);
      float line = abs(light(uv + stepX) - light(uv - stepX)) + abs(light(uv + stepY) - light(uv - stepY));
      vec3 paper = mix(vec3(.965, .935, .875), vec3(.74, .69, .76), night);
      vec3 sketch = paper * (1.0 - min(.5, line * 1.9)) - (noise(px * 2.4) - .5) * .025;
      float row = clamp(floor(on.y * 5.0 + sin(on.x * 5.0) * .12), 0.0, 4.0);
      float across = mod(row, 2.0) < .5 ? on.x : 1.0 - on.x;
      float reached = (row + across) / 5.0 + (noise(vec2(on.x * 7.0, on.y * 75.0)) - .5) * .06;
      float dry = smoothstep(reached, reached + .025, uPainted * 1.08);
      color = mix(color, mix(sketch, color, dry), edge.x * edge.y * uSketch);

      float turn = min(uPainted * 1.08, .999) * 5.0, turnRow = floor(turn), f = fract(turn);
      vec2 tipOn = vec2(mod(turnRow, 2.0) < .5 ? f : 1.0 - f, (turnRow + .5 + smoothstep(.86, 1.0, f)) / 5.0);
      vec2 tip = EASEL + tipOn.x * EASEL_X + tipOn.y * EASEL_Y, axis = normalize(vec2(.62, -.78));
      vec2 q = px - tip;
      float a = dot(q, axis), b = dot(q, vec2(-axis.y, axis.x));
      float halfWidth = a < 8.0 ? mix(.3, 2.3, smoothstep(0.0, 6.0, a)) : a < 13.0 ? 2.0 : mix(2.1, .8, (a - 13.0) / 34.0);
      float body = (1.0 - smoothstep(halfWidth - .35, halfWidth + .35, abs(b))) * smoothstep(-.3, .3, a) * (1.0 - smoothstep(46.0, 47.0, a));
      vec3 brush = a < 8.0 ? mix(paint(tip / vec2(${ART.width}.0, ${ART.height}.0)) * .85, vec3(.42, .27, .16), smoothstep(3.0, 7.0, a)) : a < 13.0 ? vec3(.83, .68, .38) : vec3(.55, .16, .2);
      brush *= mix(1.0, .72, night) * (1.12 - .42 * smoothstep(-halfWidth, halfWidth, b));
      float shade = (1.0 - smoothstep(0.0, 4.5, abs(b - 3.5))) * smoothstep(0.0, 9.0, a) * (1.0 - smoothstep(20.0, 44.0, a));
      color *= 1.0 - shade * .22 * uBrush;
      return mix(color, brush, body * uBrush);
    }

    // The football keeps bouncing beside the racket. Black patches sit on the 12 corners of an icosahedron.
    vec3 football(vec2 px, vec3 color, float night){
      vec2 ground = vec2(1243.0 + 22.0 * sin(uTime * .55), 217.0);
      if (abs(px.x - ground.x) > 44.0 || px.y < 125.0 || px.y > 246.0) return color;
      float hop = fract(uTime / 1.2), height = 4.0 * hop * (1.0 - hop);
      vec2 shade = (px - ground - vec2(4.0, 14.0)) / vec2(15.0 + height * 8.0, 4.0 + height * 2.0);
      color *= 1.0 - (.5 - height * .34) * (1.0 - smoothstep(.3, 1.0, length(shade)));
      float squash = 1.0 - .15 * (1.0 - smoothstep(0.0, .1, min(hop, 1.0 - hop)));
      vec2 d = (px - ground + vec2(0.0, height * 56.0 - (1.0 - squash) * 15.0)) / (15.5 * vec2(2.0 - squash, squash));
      float far = length(d);
      if (far > 1.0) return color;
      vec3 normal = vec3(d, sqrt(1.0 - far * far)), p = normal;
      float turn = uTime * 2.6, tilt = .5 + uTime * .7;
      p.yz = mat2(cos(turn), -sin(turn), sin(turn), cos(turn)) * p.yz;
      p.xy = mat2(cos(tilt), -sin(tilt), sin(tilt), cos(tilt)) * p.xy;
      p = abs(p);
      float corner = max(dot(p, vec3(0.0, .526, .851)), max(dot(p, vec3(.526, .851, 0.0)), dot(p, vec3(.851, 0.0, .526))));
      vec3 ball = mix(vec3(.97, .95, .91), vec3(.13, .13, .15), smoothstep(.915, .94, corner));
      ball *= .52 + .58 * max(0.0, dot(normal, normalize(vec3(-.45, -.7, .6))));
      ball *= mix(vec3(1.0), vec3(.8, .76, 1.0), night);
      return mix(color, ball, 1.0 - smoothstep(.93, 1.0, far));
    }

    void main(){
      vec2 uv = uView.xy + vScreen * uView.zw;
      // A wide screen is wider than the painting, so the sky and sea on the left stretch gently to fill it.
      float fromMiddle = max(0.0, .5 - uv.x) / (.5 + uStretch);
      uv.x += uStretch * fromMiddle * fromMiddle;
      float depth = texture2D(uMask, clamp(uv, 0.0, 1.0)).b;
      uv += (depth - .4) * uPointer * .009;
      // While flying, near things slide past faster than far ones.
      uv -= (depth - .4) * (vScreen - .5) * uView.zw * uTravel * .07;
      vec2 px = uv * vec2(${ART.width}.0, ${ART.height}.0);
      float night = nightAt(uv);

      // The view inside the portal shimmers slightly.
      vec2 portalCentre = mix(vec2(1080.0, 511.0), vec2(1063.0, 508.0), night);
      vec2 toPortal = (px - portalCentre) / mix(vec2(126.0, 141.0), vec2(146.0, 148.0), night);
      float portalDistance = length(toPortal);
      uv += toPortal * sin(portalDistance * 16.0 - uTime * 1.6) * .0011 * (1.0 - smoothstep(.75, .98, portalDistance));

      vec4 mask = texture2D(uMask, clamp(uv, 0.0, 1.0));
      uv += mask.g * vec2(sin(uv.y * 230.0 + uTime * 1.7) * .0013, sin(uv.x * 95.0 + uTime * 1.3) * .002);
      vec3 color = easel(uv, uv * vec2(${ART.width}.0, ${ART.height}.0), paint(uv), night);
      color = football(uv * vec2(${ART.width}.0, ${ART.height}.0), color, night);
      // Fine paper grain when the camera is close, so the paint keeps its texture.
      color += (noise(px * 2.7) - .5) * .045 * (1.0 - smoothstep(.45, .85, uView.w));

      // Two copies of the painted water slide down and take turns fading, so the flow never jumps.
      if (mask.r > .01) {
        float stream = uTime * 1.05 + noise(vec2(uv.x * 150.0, 0.0)) * .7;
        float a = fract(stream), b = fract(stream + .5);
        vec3 water = mix(fallingWater(uv, b, color), fallingWater(uv, a, color), 1.0 - abs(2.0 * a - 1.0));
        float streak = noise(vec2(uv.x * 520.0, uv.y * 26.0 - uTime * 4.6)) * noise(vec2(uv.x * 190.0, uv.y * 11.0 - uTime * 3.1));
        water += smoothstep(.36, .8, streak) * mix(vec3(.34), vec3(.16, .42, .46), night);
        color = mix(color, water, smoothstep(.05, .7, mask.r));
      }
      float glint = noise(vec2(uv.x * 150.0 + uTime * .5, uv.y * 420.0 - uTime * .7));
      color += mask.g * smoothstep(.78, .97, glint) * mix(vec3(.30, .28, .2), vec3(.1, .42, .46), night);

      // Oven, campfire and lanterns breathe with light.
      float fire = lamp(px, vec2(795., 302.), 46., 1.) + lamp(px, vec2(1465., 330.), 50., 9.)
        + .7 * (lamp(px, vec2(841., 608.), 44., 17.) + lamp(px, vec2(1180., 618.), 44., 25.) + lamp(px, vec2(1608., 448.), 40., 33.));
      color += fire * vec3(1., .52, .16) * mix(.16, .30, night);

      float angle = atan(toPortal.y, toPortal.x);
      float ring = exp(-pow((portalDistance - 1.0) / .085, 2.0));
      float swirl = pow(.5 + .5 * sin(angle * 2.0 - uTime * 1.3 + noise(vec2(angle * 2.0, uTime * .4)) * 2.0), 3.0);
      vec3 ringColor = mix(vec3(1., .74, .3), mix(vec3(.25, .95, .95), vec3(.72, .42, 1.), .5 + .5 * sin(angle + uTime * .5)), night);
      color += ring * swirl * ringColor * (.42 + uEnter * .5);

      // During the tour the visited terrace is lit and the rest steps back.
      float strongest = 0.0, glow = 0.0;
      for (int i = 0; i < 6; i++) {
        vec2 d = (uv - uTerraces[i]) * vec2(1.0, .563) / vec2(.105, .078);
        glow += exp(-dot(d, d)) * uLit[i];
        strongest = max(strongest, uLit[i]);
      }
      glow = min(glow, 1.0);
      color *= mix(1.0, mix(.66, 1.06, glow), strongest);
      color += glow * mix(vec3(.05, .035, .0), vec3(.085, .055, .02), night);

      // On a tall phone the camera shows sky above the painting.
      vec3 sky = mix(mix(vec3(.63, .79, .95), vec3(.93, .82, .86), vScreen.y * 2.6), mix(vec3(.055, .06, .17), vec3(.13, .1, .32), vScreen.y * 2.6), night);
      color = mix(sky, color, smoothstep(-.02, .2, uv.y + step(0.0, uView.y) * 1.0));

      vec3 cloudColor = mix(vec3(1., .965, .925), vec3(.2, .17, .4), night);
      float valley = smoothstep(.5, .68, uv.y) * (1.0 - smoothstep(.74, .86, uv.y)) * (1.0 - smoothstep(.1, .33, uv.x));
      if (valley > .01) color = mix(color, cloudColor, valley * smoothstep(.42, .78, cloud(vec2(uv.x * 7.0 - uTime * .035, uv.y * 13.0))) * .5);

      // Thin clouds pass the camera between two terraces.
      if (uTravel > .01) {
        float wisp = smoothstep(.42, .76, cloud(vec2(vScreen.x * uAspect * 1.5 + uDrift * .6, vScreen.y * 2.4 - uDrift)));
        color = mix(color, cloudColor, wisp * uTravel * smoothstep(.12, .75, length((vScreen - .5) * vec2(1.2, 1.5))) * .8);
      }

      // Arrival: clouds part from the portal outwards.
      if (uReveal < 1.0) {
        vec2 fromPortal = (vScreen - vec2(.62, .54)) * vec2(uAspect, 1.0);
        float side = fromPortal.x / (abs(fromPortal.x) + .22) * uReveal;
        float puff = cloud(vec2(vScreen.x * uAspect * 2.4 - side * 1.1, vScreen.y * 3.2));
        float edge = mix(-.75, 2.1, uReveal);
        float fog = smoothstep(edge - .3, edge + .3, length(fromPortal) + (puff - .5) * 1.1);
        color = mix(color, cloudColor + (puff - .5) * .12, fog);
      }

      // Departure: the portal opens and the world behind it (the quiz section) shows through.
      float open = (1.0 - smoothstep(.9, 1.0, portalDistance)) * smoothstep(0.0, .3, uEnter);
      float solid = 1.0 - max(open, smoothstep(.9, 1.0, uEnter));
      gl_FragColor = vec4(color * solid, solid);
    }`;

  // Small moving details. Kind: 0 ember, 1 steam, 2 music note, 3 waterfall mist, 4 firefly, 6 tennis ball, 7 sparkle.
  const detailVertex = `
    attribute vec3 aHome;         // painting x, y and random seed
    attribute vec2 aKind;         // kind and terrace index (-1 = always visible)
    uniform vec4 uView;
    uniform float uTime, uNight, uScale, uReveal, uEnter, uStretch, uLit[6];
    varying float vAlpha, vKind, vSeed;
    void main(){
      float kind = aKind.x, seed = aHome.z, life, size = 5.0, alpha = 1.0;
      vec2 at = aHome.xy;
      if (kind < .5) { life = fract(uTime * .34 + seed); at += vec2(sin(uTime * 2. + seed * 40.) * 7., -life * 62.); size = 4.2 * (1. - life * .6); }
      else if (kind < 1.5) { life = fract(uTime * .15 + seed); at += vec2(sin(uTime * .8 + seed * 20.) * 9. * life, -life * 58.); size = 14. + life * 30.; alpha = .22; }
      else if (kind < 2.5) { life = fract(uTime * .17 + seed); at += vec2(sin(uTime * 1.1 + seed * 30.) * 17., -life * 105.); size = 21.; }
      else if (kind < 3.5) { life = fract(uTime * .24 + seed); at += vec2((fract(seed * 7.3) - .5) * 55. * life, -sin(life * 3.14) * 26.); size = 20. + life * 28.; alpha = .24; }
      else if (kind < 4.5) { life = fract(uTime * .05 + seed); at += vec2(sin(uTime * .35 + seed * 50.) * 32., cos(uTime * .27 + seed * 31.) * 22.); size = 3.4 + 2.2 * sin(uTime * 1.7 + seed * 60.); alpha = mix(.55, .95, uNight); }
      else if (kind < 6.5) { life = .5; float swing = abs(fract(uTime * .36) * 2. - 1.); at = vec2(mix(1178., 1345., swing), 208. - abs(sin(swing * 6.28)) * 74.); size = 11.; }
      else { life = fract(uTime * .3 + seed); at += vec2(0., -life * 26.); size = 9. * sin(life * 3.14); }

      float lit = 1.0;
      for (int i = 0; i < 6; i++) if (abs(aKind.y - float(i)) < .1) lit = uLit[i];
      vAlpha = sin(clamp(life, 0., 1.) * 3.14159) * alpha * lit * smoothstep(.55, 1., uReveal) * (1. - smoothstep(.3, .7, uEnter));
      vKind = kind; vSeed = seed;
      vec2 spot = at / vec2(${ART.width}., ${ART.height}.);
      float fromMiddle = max(0., .5 - spot.x) / (.5 + uStretch);
      spot.x -= uStretch * fromMiddle * fromMiddle;
      vec2 screen = (spot - uView.xy) / uView.zw;
      gl_Position = vec4(screen.x * 2. - 1., 1. - screen.y * 2., 0., 1.);
      gl_PointSize = vAlpha < .004 ? 0. : max(1.5, size * uScale);
    }`;
  const detailFragment = `
    precision highp float;
    uniform float uNight;
    varying float vAlpha, vKind, vSeed;
    void main(){
      vec2 p = gl_PointCoord * 2. - 1.;
      float shape = 1. - smoothstep(.0, 1., length(p));
      vec3 color = vec3(1., .72, .28);
      if (vKind > .5 && vKind < 1.5) color = vec3(1., .97, .92);
      else if (vKind > 1.5 && vKind < 2.5) {
        float head = 1. - smoothstep(.8, 1., length((p - vec2(-.3, .58)) / vec2(.34, .25)));
        float stem = step(abs(p.x - .02), .06) * step(-.8, p.y) * step(p.y, .58);
        float flag = step(0., p.x) * step(p.x, .5) * step(abs(p.y + .72 - p.x * .75), .13);
        shape = max(head, max(stem, flag)); color = mix(vec3(.42, .13, .3), vec3(1., .88, .6), uNight);
      }
      else if (vKind > 2.5 && vKind < 3.5) color = mix(vec3(1.), vec3(.5, .95, 1.), uNight);
      else if (vKind > 3.5 && vKind < 4.5) color = mix(vec3(1., .93, .7), vec3(1., .84, .45), uNight);
      else if (vKind > 5.5 && vKind < 6.5) { shape = 1. - smoothstep(.82, .98, length(p)); color = vec3(.84, .93, .28) * (1. - .25 * length(p - vec2(-.3, -.3))); }
      else if (vKind > 6.5) { shape = max(0., 1. - (abs(p.x) * abs(p.y) * 22. + length(p) * .9)); color = vec3(1., .9, .6); }
      gl_FragColor = vec4(color, shape * vAlpha);
    }`;

  function buildDetails() {
    const home = [], kind = [];
    const add = (count, type, terrace, x, y, spreadX, spreadY) => {
      for (let i = 0; i < count; i++) {
        const spread = () => Math.random() - 0.5;
        home.push(x + spread() * spreadX, y + spread() * spreadY, Math.random());
        kind.push(type, terrace);
      }
    };
    add(16, 0, -1, 1465, 322, 24, 8);
    add(7, 0, -1, 795, 298, 34, 8);
    add(9, 1, -1, 795, 226, 14, 8);
    add(8, 1, 4, 715, 316, 60, 6);
    add(9, 2, 1, 1510, 475, 130, 40);
    add(16, 3, -1, 610, 836, 120, 18);
    add(14, 3, -1, 760, 902, 110, 12);
    add(34, 4, -1, 1080, 560, 1000, 560);
    add(1, 6, 3, 1262, 208, 0, 0);
    add(14, 7, 5, 655, 486, 85, 14);
    const geometry = new THREE.BufferGeometry();
    geometry.setAttribute('position', new THREE.Float32BufferAttribute(home, 3));
    geometry.setAttribute('aHome', new THREE.Float32BufferAttribute(home, 3));
    geometry.setAttribute('aKind', new THREE.Float32BufferAttribute(kind, 2));
    return geometry;
  }

  /* The camera route. "at" is scroll progress 0..1, "look" the painting point shown at the screen point "place". */
  function buildRoute(stopIds, tall) {
    const city = tall
      ? { look: [0.632, 1], place: [0.5, 1], zoom: 0.7, sky: 0.43 }
      : { look: [0.56, 0.5], place: [0.5, 0.5], zoom: 1.015, sky: 0 };
    const route = [{ at: 0, ...city }, { at: 0.05, ...city }];
    const first = 0.15, last = 0.7;
    const gap = stopIds.length > 1 ? (last - first) / (stopIds.length - 1) : 0;
    const stops = stopIds.map((id, index) => ({ id, at: first + gap * index }));
    for (const stop of stops) {
      const camera = {
        look: toUv(TERRACES[stop.id]), place: tall ? [0.5, 0.33] : [0.66, 0.5], zoom: tall ? 1.35 : 1.85, sky: 0,
      };
      // Fly towards the next terrace in a curve: step back, swing over the city, then come close again.
      const before = stops[stops.indexOf(stop) - 1];
      if (before) {
        const [x1, y1] = TERRACES[before.id], [x2, y2] = TERRACES[stop.id];
        const swing = toUv([(PORTAL[0] - (x1 + x2) / 2) * 0.62, (PORTAL[1] - (y1 + y2) / 2) * 0.62]);
        camera.flight = { swing, back: tall ? 0.3 : 0.36 };
      }
      route.push({ at: stop.at - 0.022, ...camera }, { at: stop.at + 0.022, ...camera, zoom: camera.zoom * 1.04, flight: null });
    }
    const portal = toUv(PORTAL);
    route.push(
      { at: 0.79, ...city }, { at: 0.83, ...city },
      { at: 0.91, look: portal, place: [0.5, 0.5], zoom: tall ? 1.5 : 2.6, sky: 0 },
      { at: 1, look: portal, place: [0.5, 0.5], zoom: tall ? 6 : 11, sky: 0 }
    );
    return { route, stops };
  }

  function cameraAt(route, progress) {
    let i = 0;
    while (i < route.length - 2 && progress > route[i + 1].at) i++;
    const a = route[i], b = route[i + 1];
    const t = smooth(a.at, b.at, progress);
    const travel = b.flight ? Math.sin(Math.PI * t) : 0;
    const swing = b.flight ? b.flight.swing : [0, 0];
    return {
      travel,
      look: [mix(a.look[0], b.look[0], t) + swing[0] * travel, mix(a.look[1], b.look[1], t) + swing[1] * travel],
      place: [mix(a.place[0], b.place[0], t), mix(a.place[1], b.place[1], t)],
      zoom: a.zoom * Math.pow(b.zoom / a.zoom, t) * (1 - travel * (b.flight?.back || 0)),
      sky: mix(a.sky, b.sky, t),
    };
  }

  // Turns a camera into the painting rectangle to draw, never leaving the painting (except the phone's extra sky).
  // On a wide screen the whole height stays visible (tennis court to sea) and the sky fills the extra width.
  const extraWidth = (aspect) => clamp(aspect / (ART.width / ART.height) - 1, 0, 0.42);

  function viewRectangle(camera, aspect) {
    const artAspect = ART.width / ART.height, extra = extraWidth(aspect);
    const width = Math.min(1 + extra, aspect / artAspect) / camera.zoom;
    const height = Math.min(1, (artAspect * (1 + extra)) / aspect) / camera.zoom;
    const left = clamp(camera.look[0] - camera.place[0] * width, -extra, Math.max(-extra, 1 - width));
    const top = clamp(camera.look[1] - camera.place[1] * height, -camera.sky, Math.max(-camera.sky, 1 - height));
    return [left, top, width, height];
  }

  function mount(hero) {
    const preference = matchMedia('(prefers-reduced-motion: reduce)');
    const image = hero.querySelector('.cityDay');
    // An administrator can replace the picture. The tour only fits the original painting, so show theirs as is.
    const customPicture = !image.src.includes('/animation/assets/city/');
    hero.closest('.cityJourney').classList.toggle('isCustomPicture', customPicture);
    const showCopyNow = () => document.documentElement.classList.remove('cityArriving');
    if (preference.matches || customPicture || !window.THREE) { showCopyNow(); return () => {}; }

    const journey = hero.closest('.cityJourney');
    const slot = hero.querySelector('.cityCanvas');
    let renderer;
    try {
      renderer = new THREE.WebGLRenderer({ antialias: false, alpha: true, powerPreference: 'high-performance' });
    } catch {
      showCopyNow();
      return () => {};
    }
    const phone = innerWidth < 768;
    const pixelRatio = Math.min(devicePixelRatio || 1, phone ? 1.6 : 1.5);
    renderer.setPixelRatio(pixelRatio);
    renderer.outputColorSpace = THREE.LinearSRGBColorSpace; // Textures already hold display colours.
    renderer.setClearColor(0x000000, 0);
    slot.append(renderer.domElement);

    const cards = [...hero.querySelectorAll('[data-tour-stop]')].filter((card) => TERRACES[card.dataset.tourStop]);
    const dots = [...hero.querySelectorAll('.cityTourDots i')];
    const copy = hero.querySelector('.heroContent');
    const scrollHint = hero.querySelector('.heroScroll');
    const skip = hero.querySelector('.cityTourSkip');
    const world = document.getElementById('quizBannerSection');
    cards.forEach((card) => { card.querySelector('.cityStopPicture').innerHTML = StitchPicture.draw(STITCHES[card.dataset.tourStop]); });
    const cleanups = [];
    const listen = (target, name, handler, options) => {
      target.addEventListener(name, handler, options);
      cleanups.push(() => target.removeEventListener(name, handler, options));
    };

    const blank = new THREE.DataTexture(new Uint8Array([0, 0, 0, 255]), 1, 1);
    blank.needsUpdate = true;
    const uniforms = {
      uDay: { value: blank }, uNightArt: { value: blank }, uMask: { value: blank },
      uView: { value: new THREE.Vector4(0, 0, 1, 1) }, uPointer: { value: new THREE.Vector2() },
      uTerraces: { value: TERRACE_IDS.map((id) => new THREE.Vector2(...toUv(TERRACES[id]))) },
      uLit: { value: [0, 0, 0, 0, 0, 0] }, uTime: { value: 0 }, uNight: { value: isNight() ? 1 : 0 },
      uReveal: { value: 0 }, uEnter: { value: 0 }, uTravel: { value: 0 }, uDrift: { value: 0 },
      uSketch: { value: 0 }, uPainted: { value: 0 }, uBrush: { value: 0 }, uAspect: { value: 1 }, uScale: { value: 1 },
      uStretch: { value: 0 },
    };
    const scene = new THREE.Scene(), lens = new THREE.Camera();
    const painting = new THREE.Mesh(
      new THREE.PlaneGeometry(1, 1),
      new THREE.ShaderMaterial({ uniforms, vertexShader: paintingVertex, fragmentShader: paintingFragment, depthTest: false, depthWrite: false })
    );
    const details = new THREE.Points(
      buildDetails(),
      new THREE.ShaderMaterial({ uniforms, vertexShader: detailVertex, fragmentShader: detailFragment, transparent: true, depthTest: false, depthWrite: false })
    );
    painting.frustumCulled = details.frustumCulled = false;
    details.renderOrder = 1;
    scene.add(painting, details);

    const folder = image.src.slice(0, image.src.lastIndexOf('/') + 1);
    const loader = new THREE.TextureLoader();
    const loadTexture = async (file) => {
      const texture = await loader.loadAsync(folder + file);
      texture.flipY = false;
      texture.generateMipmaps = false;
      texture.minFilter = THREE.LinearFilter;
      cleanups.push(() => texture.dispose());
      return texture;
    };
    // Day and night are large, so the second one is fetched only when needed or when the page is idle.
    // The largest picture is only for screens that have the pixels to show it.
    const smallScreen = window.innerWidth * window.devicePixelRatio <= 2560;
    const artSize = phone || smallScreen || renderer.capabilities.maxTextureSize < 4096 ? 2560 : 3840;
    const artwork = {};
    const loadArtwork = (night) => {
      const name = night ? 'night' : 'day';
      artwork[name] ||= loadTexture(`city-${name}-${artSize}.webp`).then((texture) => {
        uniforms[night ? 'uNightArt' : 'uDay'].value = texture;
      });
      return artwork[name];
    };

    let route, stops, frame = 0, last = 0, visible = true, ready = false, destroyed = false;
    let progress = 0, targetProgress = 0, nightTarget = uniforms.uNight.value;
    const pointer = { x: 0, y: 0 };

    function readScroll() {
      const box = journey.getBoundingClientRect();
      targetProgress = clamp(-box.top / Math.max(1, box.height - hero.offsetHeight));
    }
    function layout() {
      const width = hero.clientWidth, height = hero.clientHeight;
      renderer.setSize(width, height, false);
      const aspect = width / height;
      uniforms.uAspect.value = aspect;
      uniforms.uStretch.value = extraWidth(aspect);
      ({ route, stops } = buildRoute(cards.map((card) => card.dataset.tourStop), aspect < 0.95));
      readScroll();
      request();
    }
    // The words come out of the clouds with the city. If the picture is late, they do not wait for it.
    let textLate = false;
    const lateText = setTimeout(() => { if (!ready) { textLate = true; copy.style.setProperty('--arrive', 1); } }, 3500);
    cleanups.push(() => clearTimeout(lateText));
    copy.style.setProperty('--arrive', 0);
    showCopyNow();

    // The picture on the easel is painted while the visitor is there, and finishes even if they move on.
    function paintEasel(dt) {
      const stop = stops.find((item) => item.id === 'creative');
      if (!stop) return;
      const { uSketch, uPainted, uBrush } = uniforms;
      if (progress < 0.05) uPainted.value = 0;
      else if (progress > stop.at - 0.03) uPainted.value = Math.min(1, uPainted.value + dt / 4.2);
      uSketch.value = smooth(0.05, stop.at - 0.045, progress);
      uBrush.value = smooth(0, 0.04, uPainted.value) * (1 - smooth(0.9, 0.97, uPainted.value));
    }
    function showText() {
      const arrive = textLate ? 1 : smooth(0.3, 0.86, uniforms.uReveal.value);
      copy.style.setProperty('--arrive', arrive);
      scrollHint.style.setProperty('--arrive', arrive);
      const leaving = smooth(0.012, 0.055, progress);
      copy.style.opacity = scrollHint.style.opacity = 1 - leaving;
      copy.style.transform = `translate3d(0, ${-leaving * 34}px, 0)`;
      copy.style.visibility = scrollHint.style.visibility = leaving > 0.98 ? 'hidden' : 'visible';
      const allLit = smooth(0.75, 0.79, progress) * (1 - smooth(0.83, 0.88, progress));
      uniforms.uLit.value.fill(allLit * 0.8);
      stops.forEach((stop, index) => {
        const strength = 1 - smooth(0.026, 0.05, Math.abs(progress - stop.at));
        const card = cards[index];
        card.style.opacity = strength;
        card.classList.toggle('isOn', strength > 0.35);
        card.style.visibility = strength < 0.02 ? 'hidden' : 'visible';
        card.style.transform = `translate3d(0, ${(stop.at - progress) * 620}px, 0)`;
        dots[index]?.classList.toggle('isOn', progress > stop.at - 0.03);
        const terrace = TERRACE_IDS.indexOf(stop.id);
        uniforms.uLit.value[terrace] = Math.max(uniforms.uLit.value[terrace], strength);
      });
      hero.classList.toggle('isTouring', progress > 0.05 && progress < 0.88);
      // Behind the portal: hobbies fly past, the islands arrive, then the hero lets clicks through.
      const enter = uniforms.uEnter.value;
      hero.classList.toggle('isEntering', enter > 0);
      hero.classList.toggle('isThrough', enter > 0.8);
      world.style.setProperty('--through', enter.toFixed(4));
      // The quiz words wait until the stone ring has left the screen.
      world.style.setProperty('--words', smooth(0.988, 0.999, progress).toFixed(3));
      world.classList.toggle('isFlying', enter > 0.05 && enter < 0.99);
    }
    function draw(dt) {
      const follow = 1 - Math.exp(-dt * 6.5);
      progress = Math.abs(targetProgress - progress) < 0.0002 ? targetProgress : mix(progress, targetProgress, follow);
      uniforms.uTime.value += dt;
      const night = uniforms.uNight, step = dt / 1.7;
      if (artwork[nightTarget ? 'night' : 'day']?.loaded) night.value += clamp(nightTarget - night.value, -step, step);
      // A slow drift keeps the city alive when nobody moves the mouse.
      const swayX = Math.sin(uniforms.uTime.value * 0.22) * 0.35, swayY = Math.cos(uniforms.uTime.value * 0.17) * 0.25;
      uniforms.uPointer.value.x = mix(uniforms.uPointer.value.x, pointer.x + swayX, follow * 0.5);
      uniforms.uPointer.value.y = mix(uniforms.uPointer.value.y, pointer.y + swayY, follow * 0.5);
      const camera = cameraAt(route, progress);
      const view = viewRectangle(camera, uniforms.uAspect.value);
      uniforms.uView.value.set(...view);
      uniforms.uTravel.value = camera.travel;
      uniforms.uDrift.value = progress * 46;
      paintEasel(dt);
      uniforms.uScale.value = (renderer.domElement.height / ART.height) / view[3];
      uniforms.uEnter.value = clamp((progress - 0.87) / 0.13);
      showText();
      renderer.render(scene, lens);
    }
    // If the graphics card cannot keep up, draw fewer pixels instead of dropping frames.
    // Never below one drawn pixel per screen pixel: a soft picture is worse than a slightly slower one.
    const lowestRatio = Math.min(1, pixelRatio);
    let slowFrames = 0;
    function keepSmooth(passed) {
      slowFrames = passed > 0.03 ? slowFrames + 1 : Math.max(0, slowFrames - 2);
      if (slowFrames < 24 || renderer.getPixelRatio() <= lowestRatio) return;
      slowFrames = 0;
      renderer.setPixelRatio(Math.max(lowestRatio, renderer.getPixelRatio() * 0.8));
      layout();
    }
    function loop(now) {
      frame = 0;
      if (destroyed || !visible || document.hidden || !ready) return;
      const passed = last ? (now - last) / 1000 : 0.016;
      last = now;
      // The clouds follow the clock, so a slow device waits no longer than a fast one.
      uniforms.uReveal.value = Math.min(1, uniforms.uReveal.value + Math.min(passed, 0.3) / 2.8);
      draw(Math.min(passed, 0.05));
      keepSmooth(passed);
      request();
    }
    function request() {
      if (!frame && !destroyed && ready && visible && !document.hidden) frame = requestAnimationFrame(loop);
    }
    const wake = () => { last = 0; request(); };

    listen(window, 'scroll', readScroll, { passive: true });
    listen(window, 'resize', layout, { passive: true });
    listen(document, 'visibilitychange', wake);
    listen(hero, 'pointermove', (event) => {
      if (event.pointerType === 'touch') return;
      pointer.x = (event.clientX / innerWidth) * 2 - 1;
      pointer.y = (event.clientY / innerHeight) * 2 - 1;
    }, { passive: true });
    listen(hero, 'pointerleave', () => { pointer.x = pointer.y = 0; });
    const goTo = (top) => window.scrollTo({ top, behavior: 'smooth' });
    listen(skip, 'click', () => goTo(journey.offsetTop + journey.offsetHeight - hero.offsetHeight));
    // "Watch the Story" starts the tour here. Its normal link still works when the tour is unavailable.
    listen(document.getElementById('btnHeroHow'), 'click', (event) => {
      if (!stops.length) return;
      event.preventDefault();
      goTo(journey.offsetTop + (journey.offsetHeight - hero.offsetHeight) * stops[0].at);
    });
    listen(document, 'hh:theme', async () => {
      const wanted = isNight() ? 1 : 0;
      await useArtwork(wanted);
      nightTarget = isNight() ? 1 : 0;
      wake();
    });
    listen(renderer.domElement, 'webglcontextlost', () => destroy());
    const watcher = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; wake(); });
    watcher.observe(hero);
    cleanups.push(() => watcher.disconnect());

    async function useArtwork(night) {
      const request = loadArtwork(night);
      await request;
      request.loaded = true;
    }

    journey.classList.add('isLive');
    layout();
    Promise.all([useArtwork(nightTarget), loadTexture('city-mask.webp').then((mask) => { uniforms.uMask.value = mask; })])
      .then(() => {
        if (destroyed) return;
        ready = true;
        // Someone who returns to the middle of the page should not wait for the clouds.
        if (targetProgress > 0.03) uniforms.uReveal.value = 1;
        progress = targetProgress;
        draw(0.016);
        hero.classList.add('isPainted');
        wake();
        if (!phone && !navigator.connection?.saveData) setTimeout(() => !destroyed && useArtwork(!nightTarget).catch(() => {}), 3500);
      })
      .catch(() => destroy());

    function destroy() {
      if (destroyed) return;
      destroyed = true;
      cancelAnimationFrame(frame);
      cleanups.splice(0).forEach((clean) => clean());
      painting.geometry.dispose(); painting.material.dispose();
      details.geometry.dispose(); details.material.dispose();
      renderer.dispose(); renderer.domElement.remove();
      journey.classList.remove('isLive');
      showCopyNow();
      hero.classList.remove('isPainted', 'isTouring', 'isEntering', 'isThrough');
      world.classList.remove('isFlying');
      world.removeAttribute('style');
      [copy, scrollHint, ...cards].forEach((node) => node.removeAttribute('style'));
    }
    return destroy;
  }

  window.CityHero = Object.freeze({ mount });
})();
