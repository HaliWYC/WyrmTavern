(() => {
  const scene = document.getElementById('scene');
  const guest = document.getElementById('guest');
  const play = document.getElementById('enter');
  const status = document.getElementById('status');
  const setDoorOpen = drawEntryDoor(document.getElementById('architecture'), false);
  const goods = drawEntryTradeCounter(scene);
  const counterX = 342.4;
  // Time, ground position, and walking speed in the original 768-pixel room.
  // The guest slows for the turn behind the post, then takes the clear aisle.
  const walk = [
    [0.25, 650, 0], [0.38, 649, -19], [0.68, 609, -170], [0.92, 578, -105],
    [1.23, 544, -120], [1.56, 494, -185], [2.00, 401, -195],
    [2.36, 348, -67], [2.54, counterX, 0]
  ];
  const clamp = value => Math.min(1, Math.max(0, value));
  const ease = value => { const t = clamp(value); return t * t * (3 - 2 * t); };

  function position(t) {
    if (t < walk[0][0]) return walk[0][1];
    for (let i = 1; i < walk.length; i++) {
      const [t1, end, v1] = walk[i];
      if (t > t1) continue;
      const [t0, start, v0] = walk[i - 1];
      const dt = t1 - t0, u = (t - t0) / dt, u2 = u * u;
      return start + (end - start) * ease(u)
        + dt * (v0 * u * (u - 1) * (u - 1) + v1 * u2 * (u - 1));
    }
    return counterX;
  }

  function pose(t) {
    const x = position(t);
    const approach = ease((589 - x) / 177);
    const stride = (589 - x) * Math.PI / 31;
    const moving = ease((t - .35) / .27) * (1 - ease((t - 2.18) / .36));
    const rise = Math.cos(stride * 2) * .85 * moving;
    const sway = Math.sin(stride) * .62 * moving;
    const scale = .86 + .14 * approach;
    const y = 173.7 + 3.9 * approach + rise;
    guest.setAttribute('transform', 'translate(' + x + ' ' + y + ') rotate(' + sway + ') scale(' + scale + ')');
  }

  function render(t) {
    pose(t);
    setDoorOpen(t >= .25 && t < 1.76);
    guest.setAttribute('visibility', t >= .25 ? 'visible' : 'hidden');
    goods.setAttribute('visibility', t >= 2.83 ? 'visible' : 'hidden');
  }

  function ready(replay) {
    scene.dataset.state = replay ? 'counter' : 'outside';
    play.disabled = false;
    play.textContent = replay ? '再看一次' : '工匠进店';
    status.textContent = replay ? '工匠已到柜前。' : '门外有客人。';
  }

  play.addEventListener('click', () => {
    play.disabled = true;
    scene.dataset.state = 'incoming';
    status.textContent = '工匠正在进店。';
    // Reduced-motion mode uses the same endpoints without the walk.
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) {
      render(3); ready(true); return;
    }
    render(0);
    const start = performance.now();
    function tick(now) {
      const t = (now - start) / 1000;
      render(t);
      if (t < 2.90) requestAnimationFrame(tick);
      else ready(true);
    }
    requestAnimationFrame(tick);
  });

  render(0);
  Promise.all(Array.from(scene.querySelectorAll('image'), node => {
    const image = new Image();
    image.src = node.getAttribute('href');
    return image.decode();
  })).then(() => ready(false)).catch(() => {
    status.textContent = '未能读取柜台素材。请从项目目录打开预览。';
  });
})();
