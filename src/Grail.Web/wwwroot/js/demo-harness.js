let activeCleanup = null;

export function unmountDemo() {
    if (typeof activeCleanup === 'function') {
        activeCleanup();
        activeCleanup = null;
    }
}

export function mountDemo(host) {
    const slug = host.dataset.demoSlug;
    const canvas = host.querySelector('canvas');
    if (!(canvas instanceof HTMLCanvasElement) || !slug) return;

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const stateBadge = document.getElementById('demo-state-readout');
    const telemetryBox = document.getElementById('demo-telemetry-readout');

    // Read slider parameters & sync with URL query
    const params = {};
    const urlParams = new URLSearchParams(window.location.search);
    host.querySelectorAll('[data-demo-param]').forEach((input) => {
        if (!(input instanceof HTMLInputElement)) return;
        const key = input.dataset.demoParam;
        if (!key) return;

        if (urlParams.has(key)) {
            input.value = urlParams.get(key) || input.value;
        }
        params[key] = parseFloat(input.value);
        const valLabel = host.querySelector(`[data-param-val="${key}"]`);
        if (valLabel) valLabel.textContent = input.value;

        input.addEventListener('input', () => {
            params[key] = parseFloat(input.value);
            if (valLabel) valLabel.textContent = input.value;
            const nextUrl = new URL(window.location.href);
            nextUrl.searchParams.set(key, input.value);
            window.history.replaceState(null, '', nextUrl.toString());
        });
    });

    // Resize canvas with DPR
    const resize = () => {
        const rect = canvas.getBoundingClientRect();
        const dpr = Math.min(window.devicePixelRatio || 1, 2);
        canvas.width = Math.max(320, Math.floor(rect.width * dpr));
        canvas.height = Math.max(240, Math.floor(rect.height * dpr));
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    };
    resize();

    const keys = new Set();
    const justPressed = new Set();
    const justReleased = new Set();

    const onKeyDown = (e) => {
        const k = e.key.toLowerCase();
        if (['arrowup', 'arrowdown', 'arrowleft', 'arrowright', ' '].includes(k)) {
            if (document.activeElement?.tagName !== 'INPUT') e.preventDefault();
        }
        if (!keys.has(k)) justPressed.add(k);
        keys.add(k);
    };
    const onKeyUp = (e) => {
        const k = e.key.toLowerCase();
        keys.delete(k);
        justReleased.add(k);
    };

    window.addEventListener('keydown', onKeyDown);
    window.addEventListener('keyup', onKeyUp);
    window.addEventListener('resize', resize);

    // Touch / on-screen button bindings
    const virtualKeys = new Set();
    host.querySelectorAll('[data-vkey]').forEach((btn) => {
        if (!(btn instanceof HTMLElement)) return;
        const vk = btn.dataset.vkey;
        if (!vk) return;
        const down = (ev) => { ev.preventDefault(); if (!virtualKeys.has(vk)) justPressed.add(vk); virtualKeys.add(vk); };
        const up = (ev) => { ev.preventDefault(); virtualKeys.delete(vk); justReleased.add(vk); };
        btn.addEventListener('pointerdown', down);
        btn.addEventListener('pointerup', up);
        btn.addEventListener('pointerleave', up);
    });

    const isDown = (k) => keys.has(k) || virtualKeys.has(k);
    const sim = createSimulation(slug, canvas, params, reducedMotion);

    const restartBtn = document.getElementById('demo-restart-btn');
    const onRestart = () => sim.reset();
    restartBtn?.addEventListener('click', onRestart);

    let rafId = 0;
    let lastTime = performance.now();

    const loop = (now) => {
        const dt = Math.min((now - lastTime) / 1000, 0.05);
        lastTime = now;

        const w = canvas.getBoundingClientRect().width || 640;
        const h = canvas.getBoundingClientRect().height || 420;

        if (justPressed.has('r')) sim.reset();
        sim.update(dt, w, h, { isDown, justPressed, justReleased, params });
        sim.render(ctx, w, h);

        if (stateBadge) stateBadge.textContent = sim.stateLabel;
        if (telemetryBox) telemetryBox.textContent = sim.telemetry;

        justPressed.clear();
        justReleased.clear();
        rafId = requestAnimationFrame(loop);
    };

    rafId = requestAnimationFrame(loop);

    activeCleanup = () => {
        cancelAnimationFrame(rafId);
        window.removeEventListener('keydown', onKeyDown);
        window.removeEventListener('keyup', onKeyUp);
        window.removeEventListener('resize', resize);
        restartBtn?.removeEventListener('click', onRestart);
    };
}

function createSimulation(slug, canvas, params, reducedMotion) {
    if (slug === 'platformer-controller') return createPlatformerSim(params);
    if (slug === 'top-down-movement') return createTopDownSim(params);
    if (slug === 'finite-state-machine') return createFsmSim(params);
    if (slug === 'collision-detection') return createCollisionSim(canvas, params);
    return createCameraSim(params, reducedMotion);
}

function createPlatformerSim(params) {
    const platforms = [
        { x: 0, y: 365, w: 900, h: 60 },
        { x: 130, y: 275, w: 150, h: 16 },
        { x: 340, y: 210, w: 160, h: 16 },
        { x: 540, y: 270, w: 140, h: 16 }
    ];
    const p = { x: 80, y: 325, w: 28, h: 36, vx: 0, vy: 0, grounded: false, coyote: 0, buffer: 0 };

    return {
        stateLabel: 'IDLE',
        telemetry: '',
        reset() { p.x = 80; p.y = 325; p.vx = 0; p.vy = 0; p.grounded = false; p.coyote = 0; p.buffer = 0; },
        update(dt, w, _h, input) {
            const speed = params.moveSpeed ?? 260;
            const jumpForce = params.jumpForce ?? 440;
            const gravity = params.gravity ?? 1100;
            const coyoteMax = params.coyoteTime ?? 0.12;

            const dir = (input.isDown('d') || input.isDown('arrowright') ? 1 : 0) -
                        (input.isDown('a') || input.isDown('arrowleft') ? 1 : 0);
            p.vx = dir * speed;

            if (p.grounded) p.coyote = coyoteMax;
            else p.coyote = Math.max(0, p.coyote - dt);

            const jumpPressed = input.justPressed.has(' ') || input.justPressed.has('w') || input.justPressed.has('arrowup');
            const jumpReleased = input.justReleased.has(' ') || input.justReleased.has('w') || input.justReleased.has('arrowup');
            p.buffer = jumpPressed ? 0.12 : Math.max(0, p.buffer - dt);

            if (p.buffer > 0 && p.coyote > 0) {
                p.vy = -jumpForce;
                p.grounded = false;
                p.coyote = 0;
                p.buffer = 0;
            }
            if (jumpReleased && p.vy < 0) p.vy *= 0.5;

            p.vy += gravity * dt;
            p.x = Math.max(8, Math.min(w - p.w - 8, p.x + p.vx * dt));
            const prevBottom = p.y + p.h;
            p.y += p.vy * dt;
            p.grounded = false;

            for (const plat of platforms) {
                if (p.x + p.w > plat.x && p.x < plat.x + plat.w && p.vy >= 0) {
                    if (prevBottom <= plat.y + 6 && p.y + p.h >= plat.y) {
                        p.y = plat.y - p.h;
                        p.vy = 0;
                        p.grounded = true;
                    }
                }
            }

            if (p.grounded) this.stateLabel = Math.abs(p.vx) > 5 ? 'RUN' : 'IDLE';
            else if (p.coyote > 0) this.stateLabel = 'COYOTE';
            else this.stateLabel = p.vy < 0 ? 'JUMP' : 'FALL';

            this.telemetry = `Pos(${p.x.toFixed(0)}, ${p.y.toFixed(0)}) | Vel(${p.vx.toFixed(0)}, ${p.vy.toFixed(0)}) | Grounded: ${p.grounded}`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            drawGrid(ctx, w, h);

            ctx.fillStyle = '#282c36';
            ctx.strokeStyle = '#484f60';
            for (const plat of platforms) {
                ctx.fillRect(plat.x, plat.y, plat.w, plat.h);
                ctx.strokeRect(plat.x, plat.y, plat.w, plat.h);
            }

            ctx.fillStyle = p.grounded ? '#d4af37' : '#58a6ff';
            ctx.fillRect(p.x, p.y, p.w, p.h);
            ctx.fillStyle = '#0f1013';
            ctx.fillRect(p.x + 6, p.y + 8, 5, 5);
            ctx.fillRect(p.x + 17, p.y + 8, 5, 5);
        }
    };
}

function createTopDownSim(params) {
    const p = { x: 260, y: 200, vx: 0, vy: 0, dashTimer: 0, cooldown: 0 };
    return {
        stateLabel: 'IDLE',
        telemetry: '',
        reset() { p.x = 260; p.y = 200; p.vx = 0; p.vy = 0; p.dashTimer = 0; p.cooldown = 0; },
        update(dt, w, h, input) {
            const maxSpeed = params.maxSpeed ?? 240;
            const accel = params.accel ?? 1600;
            const doNorm = (params.normalize ?? 1) >= 0.5;

            let ix = (input.isDown('d') || input.isDown('arrowright') ? 1 : 0) - (input.isDown('a') || input.isDown('arrowleft') ? 1 : 0);
            let iy = (input.isDown('s') || input.isDown('arrowdown') ? 1 : 0) - (input.isDown('w') || input.isDown('arrowup') ? 1 : 0);
            if (doNorm && (ix !== 0 || iy !== 0)) {
                const len = Math.hypot(ix, iy);
                ix /= len; iy /= len;
            }

            p.cooldown = Math.max(0, p.cooldown - dt);
            if ((input.justPressed.has(' ') || input.justPressed.has('shift')) && p.cooldown <= 0 && (ix !== 0 || iy !== 0)) {
                p.dashTimer = 0.14;
                p.cooldown = 0.6;
                p.vx = ix * maxSpeed * 2.4;
                p.vy = iy * maxSpeed * 2.4;
            }

            if (p.dashTimer > 0) {
                p.dashTimer -= dt;
                this.stateLabel = 'DASH';
            } else {
                const tx = ix * maxSpeed, ty = iy * maxSpeed;
                p.vx += Math.sign(tx - p.vx) * Math.min(Math.abs(tx - p.vx), accel * dt);
                p.vy += Math.sign(ty - p.vy) * Math.min(Math.abs(ty - p.vy), accel * dt);
                this.stateLabel = Math.hypot(p.vx, p.vy) > 8 ? 'MOVE' : 'IDLE';
            }

            p.x = Math.max(24, Math.min(w - 24, p.x + p.vx * dt));
            p.y = Math.max(24, Math.min(h - 24, p.y + p.vy * dt));
            this.telemetry = `Speed: ${Math.hypot(p.vx, p.vy).toFixed(0)} px/s | Normalize: ${doNorm ? 'ON' : 'OFF (1.41x diag)'}`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            drawGrid(ctx, w, h);
            ctx.beginPath();
            ctx.arc(p.x, p.y, 16, 0, Math.PI * 2);
            ctx.fillStyle = p.dashTimer > 0 ? '#58a6ff' : '#d4af37';
            ctx.fill();
            ctx.strokeStyle = '#eceef2';
            ctx.beginPath();
            ctx.moveTo(p.x, p.y);
            ctx.lineTo(p.x + p.vx * 0.18, p.y + p.vy * 0.18);
            ctx.stroke();
        }
    };
}

function createFsmSim(params) {
    let state = 'Idle';
    let attackTimer = 0;
    let vy = 0;
    let y = 300;
    const states = ['Idle', 'Run', 'Jump', 'Fall', 'Attack'];
    return {
        stateLabel: 'Idle',
        telemetry: '',
        reset() { state = 'Idle'; attackTimer = 0; vy = 0; y = 300; },
        update(dt, _w, _h, input) {
            if (attackTimer > 0) {
                attackTimer -= dt;
                state = 'Attack';
            } else if (input.justPressed.has('j')) {
                attackTimer = params.attackDuration ?? 0.3;
                state = 'Attack';
            } else {
                if (input.justPressed.has(' ') && y >= 300) vy = -400;
                vy += 1000 * dt;
                y = Math.min(300, y + vy * dt);
                if (y >= 300) {
                    vy = 0;
                    const moving = input.isDown('a') || input.isDown('d') || input.isDown('arrowleft') || input.isDown('arrowright');
                    state = moving ? 'Run' : 'Idle';
                } else {
                    state = vy < 0 ? 'Jump' : 'Fall';
                }
            }
            this.stateLabel = state.toUpperCase();
            this.telemetry = `Active State: ${state} | Airborne Y: ${(300 - y).toFixed(0)}px`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            drawGrid(ctx, w, h);
            const spacing = Math.min(120, (w - 80) / states.length);
            states.forEach((s, i) => {
                const bx = 50 + i * spacing;
                const by = 80;
                const active = s === state;
                ctx.fillStyle = active ? 'rgba(212,175,55,0.22)' : '#1d2027';
                ctx.strokeStyle = active ? '#d4af37' : '#373c4a';
                ctx.lineWidth = active ? 2 : 1;
                ctx.fillRect(bx, by, 96, 40);
                ctx.strokeRect(bx, by, 96, 40);
                ctx.fillStyle = active ? '#d4af37' : '#a4abb8';
                ctx.font = '600 13px Inter, sans-serif';
                ctx.fillText(s, bx + 22, by + 25);
            });
            ctx.fillStyle = state === 'Attack' ? '#f85149' : '#d4af37';
            ctx.fillRect(w * 0.48, y, 32, 38);
            ctx.fillStyle = '#282c36';
            ctx.fillRect(0, 338, w, 82);
        }
    };
}

function createCollisionSim(canvas, params) {
    const probe = { x: 140, y: 170, w: 60, h: 60 };
    const wall = { x: 360, y: 90, w: 26, h: 240 };
    let bullet = null;
    let dragging = false;
    let hit = false;

    canvas.addEventListener('pointerdown', (e) => {
        const r = canvas.getBoundingClientRect();
        const mx = e.clientX - r.left, my = e.clientY - r.top;
        if (mx >= probe.x && mx <= probe.x + probe.w && my >= probe.y && my <= probe.y + probe.h) dragging = true;
        else bullet = { x: probe.x + probe.w, y: probe.y + probe.h / 2, prevX: probe.x + probe.w };
    });
    window.addEventListener('pointerup', () => { dragging = false; });
    canvas.addEventListener('pointermove', (e) => {
        if (!dragging) return;
        const r = canvas.getBoundingClientRect();
        probe.x = Math.max(10, Math.min(r.width - probe.w - 10, e.clientX - r.left - probe.w / 2));
        probe.y = Math.max(10, Math.min(r.height - probe.h - 10, e.clientY - r.top - probe.h / 2));
    });

    return {
        stateLabel: 'READY',
        telemetry: '',
        reset() { probe.x = 140; probe.y = 170; bullet = null; hit = false; },
        update(dt, w, _h, input) {
            const overlap = probe.x < wall.x + wall.w && probe.x + probe.w > wall.x && probe.y < wall.y + wall.h && probe.y + probe.h > wall.y;
            if (input.justPressed.has(' ')) bullet = { x: probe.x + probe.w, y: probe.y + probe.h / 2, prevX: probe.x + probe.w };
            const speed = params.bulletSpeed ?? 1200;
            const swept = (params.swept ?? 1) >= 0.5;
            if (bullet) {
                bullet.prevX = bullet.x;
                bullet.x += speed * dt;
                const hitSwept = swept && bullet.prevX <= wall.x + wall.w && bullet.x >= wall.x && bullet.y >= wall.y && bullet.y <= wall.y + wall.h;
                const hitDiscrete = !swept && bullet.x >= wall.x && bullet.x <= wall.x + wall.w && bullet.y >= wall.y && bullet.y <= wall.y + wall.h;
                if (hitSwept || hitDiscrete) {
                    hit = true;
                    bullet = null;
                } else if (bullet.x > w) {
                    hit = false;
                    bullet = null;
                }
            }
            this.stateLabel = overlap ? 'AABB OVERLAP' : (hit ? 'WALL HIT' : 'CLEAR');
            this.telemetry = `Swept Raycast: ${swept ? 'ON' : 'OFF (Can Tunnel)'} | Click canvas or Space to fire`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            drawGrid(ctx, w, h);
            ctx.fillStyle = '#373c4a';
            ctx.fillRect(wall.x, wall.y, wall.w, wall.h);
            ctx.fillStyle = (probe.x < wall.x + wall.w && probe.x + probe.w > wall.x && probe.y < wall.y + wall.h && probe.y + probe.h > wall.y) ? '#f85149' : '#d4af37';
            ctx.fillRect(probe.x, probe.y, probe.w, probe.h);
            if (bullet) {
                ctx.fillStyle = '#58a6ff';
                ctx.fillRect(bullet.x - 6, bullet.y - 3, 12, 6);
            }
        }
    };
}

function createCameraSim(params, reducedMotion) {
    const player = { x: 260, y: 200 };
    const cam = { x: 260, y: 200 };
    let trauma = 0;
    return {
        stateLabel: 'FOLLOWING',
        telemetry: '',
        reset() { player.x = 260; player.y = 200; cam.x = 260; cam.y = 200; trauma = 0; },
        update(dt, _w, _h, input) {
            const ix = (input.isDown('d') || input.isDown('arrowright') ? 1 : 0) - (input.isDown('a') || input.isDown('arrowleft') ? 1 : 0);
            const iy = (input.isDown('s') || input.isDown('arrowdown') ? 1 : 0) - (input.isDown('w') || input.isDown('arrowup') ? 1 : 0);
            player.x += ix * 240 * dt;
            player.y += iy * 240 * dt;
            if (input.justPressed.has(' ')) trauma = Math.min(1, trauma + 0.65);

            const damping = params.damping ?? 8;
            const deadzone = params.deadzone ?? 35;
            const lookAhead = params.lookAhead ?? 40;
            const tx = player.x + ix * lookAhead;
            const ty = player.y + iy * lookAhead;

            if (Math.hypot(tx - cam.x, ty - cam.y) > deadzone) {
                const factor = 1 - Math.exp(-damping * dt);
                cam.x += (tx - cam.x) * factor;
                cam.y += (ty - cam.y) * factor;
            }
            trauma = Math.max(0, trauma - 1.6 * dt);
            this.stateLabel = trauma > 0.05 ? (reducedMotion ? 'SHAKE CLAMPED (a11y)' : 'TRAUMA SHAKE') : 'FOLLOWING';
            this.telemetry = `Trauma: ${trauma.toFixed(2)} | Reduced Motion: ${reducedMotion ? 'ON' : 'OFF'}`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            const shake = reducedMotion ? 0 : trauma * trauma * 16;
            const sx = (Math.random() * 2 - 1) * shake;
            const sy = (Math.random() * 2 - 1) * shake;
            ctx.save();
            ctx.translate(w / 2 - cam.x + sx, h / 2 - cam.y + sy);
            drawGrid(ctx, 1200, 900);
            ctx.strokeStyle = 'rgba(212,175,55,0.45)';
            ctx.beginPath();
            ctx.arc(cam.x, cam.y, params.deadzone ?? 35, 0, Math.PI * 2);
            ctx.stroke();
            ctx.fillStyle = '#d4af37';
            ctx.fillRect(player.x - 14, player.y - 14, 28, 28);
            ctx.restore();
        }
    };
}

function drawGrid(ctx, w, h) {
    ctx.strokeStyle = '#1b1e26';
    ctx.lineWidth = 1;
    for (let x = 0; x < w; x += 40) {
        ctx.beginPath(); ctx.moveTo(x, 0); ctx.lineTo(x, h); ctx.stroke();
    }
    for (let y = 0; y < h; y += 40) {
        ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(w, y); ctx.stroke();
    }
}

/* ==========================================================================
   User Code Sandbox (Top-Down / Platformer / 3D x 6 Languages, Zero-eval)
   ========================================================================== */

let activeSandboxCleanup = null;

export function unmountSandbox() {
    if (typeof activeSandboxCleanup === 'function') {
        activeSandboxCleanup();
        activeSandboxCleanup = null;
    }
}

const SANDBOX_LANG_META = {
    csharp: {
        label: 'C#',
        files: { topdown: 'TopDownController.cs', platformer: 'PlatformerController.cs', '3d': 'Arena3DController.cs' }
    },
    gdscript: {
        label: 'GDScript',
        files: { topdown: 'top_down_controller.gd', platformer: 'platformer_controller.gd', '3d': 'arena_3d_controller.gd' }
    },
    cpp: {
        label: 'C++',
        files: { topdown: 'TopDownController.cpp', platformer: 'PlatformerController.cpp', '3d': 'Arena3DController.cpp' }
    },
    lua: {
        label: 'Lua',
        files: { topdown: 'topdown.lua', platformer: 'platformer.lua', '3d': 'arena3d.lua' }
    },
    javascript: {
        label: 'JavaScript',
        files: { topdown: 'topdown.js', platformer: 'platformer.js', '3d': 'arena3d.js' }
    },
    python: {
        label: 'Python',
        files: { topdown: 'topdown.py', platformer: 'platformer.py', '3d': 'arena3d.py' }
    }
};

const SANDBOX_MODE_LABELS = {
    topdown: 'Top-Down',
    platformer: 'Platformer',
    '3d': '3D Arena'
};

function getSandboxTemplate(mode, lang, preset) {
    const isAbility = preset === 'ability';
    const isArcade = preset === 'arcade';

    if (mode === 'topdown') {
        const speed = isArcade ? 360 : 260;
        const mult = isAbility ? 2.8 : 2.4;
        if (lang === 'csharp') return `// C# Top-Down Controller (60Hz Update)
float speed = ${speed}.0f;
float moveX = 0.0f;
float moveY = 0.0f;

if (Input.IsDown("d") || Input.IsDown("arrowright")) moveX += 1.0f;
if (Input.IsDown("a") || Input.IsDown("arrowleft")) moveX -= 1.0f;
if (Input.IsDown("s") || Input.IsDown("arrowdown")) moveY += 1.0f;
if (Input.IsDown("w") || Input.IsDown("arrowup")) moveY -= 1.0f;

if (moveX != 0.0f && moveY != 0.0f) {
    moveX *= 0.7071f;
    moveY *= 0.7071f;
}

if (Input.IsDown("shift")) speed *= 1.45f;

player.vx = moveX * speed;
player.vy = moveY * speed;

if (Input.JustPressed("space")) {
    player.vx *= ${mult}f;
    player.vy *= ${mult}f;
    player.dashing = true;
    log("Dash impulse!");
}`;
        if (lang === 'gdscript') return `# GDScript Top-Down Controller (_physics_process)
var speed: float = ${speed}.0
var mx: float = 0.0
var my: float = 0.0

if input.is_action_pressed("d") or input.is_action_pressed("arrowright"):
    mx += 1.0
if input.is_action_pressed("a") or input.is_action_pressed("arrowleft"):
    mx -= 1.0
if input.is_action_pressed("s") or input.is_action_pressed("arrowdown"):
    my += 1.0
if input.is_action_pressed("w") or input.is_action_pressed("arrowup"):
    my -= 1.0

if mx != 0.0 and my != 0.0:
    mx *= 0.7071
    my *= 0.7071

if input.is_action_pressed("shift"):
    speed *= 1.45

player.vx = mx * speed
player.vy = my * speed

if input.is_action_just_pressed("space"):
    player.vx *= ${mult}
    player.vy *= ${mult}
    player.dashing = true
    print("Dash impulse!")`;
        if (lang === 'cpp') return `// C++ Top-Down Movement Loop
float speed = ${speed}.0f;
float moveX = 0.0f;
float moveY = 0.0f;

if (input.isDown("d") || input.isDown("arrowright")) moveX += 1.0f;
if (input.isDown("a") || input.isDown("arrowleft")) moveX -= 1.0f;
if (input.isDown("s") || input.isDown("arrowdown")) moveY += 1.0f;
if (input.isDown("w") || input.isDown("arrowup")) moveY -= 1.0f;

if (moveX != 0.0f && moveY != 0.0f) {
    moveX *= 0.7071f;
    moveY *= 0.7071f;
}

if (input.isDown("shift")) {
    speed *= 1.45f;
}

player.vx = moveX * speed;
player.vy = moveY * speed;

if (input.justPressed("space")) {
    player.vx *= ${mult}f;
    player.vy *= ${mult}f;
    player.dashing = true;
}`;
        if (lang === 'lua') return `-- Lua Top-Down Controller (love.update)
local speed = ${speed}
local mx = 0
local my = 0

if input.isDown("d") or input.isDown("arrowright") then mx = mx + 1 end
if input.isDown("a") or input.isDown("arrowleft") then mx = mx - 1 end
if input.isDown("s") or input.isDown("arrowdown") then my = my + 1 end
if input.isDown("w") or input.isDown("arrowup") then my = my - 1 end

if mx ~= 0 and my ~= 0 then
    mx = mx * 0.7071
    my = my * 0.7071
end

if input.isDown("shift") then
    speed = speed * 1.45
end

player.vx = mx * speed
player.vy = my * speed

if input.justPressed("space") then
    player.vx = player.vx * ${mult}
    player.vy = player.vy * ${mult}
    player.dashing = true
    print("Dash impulse!")
end`;
        if (lang === 'python') return `# Python Top-Down Controller (Pygame loop)
speed = ${speed}.0
mx = 0.0
my = 0.0

if input.isDown("d") or input.isDown("arrowright"):
    mx += 1.0
if input.isDown("a") or input.isDown("arrowleft"):
    mx -= 1.0
if input.isDown("s") or input.isDown("arrowdown"):
    my += 1.0
if input.isDown("w") or input.isDown("arrowup"):
    my -= 1.0

if mx != 0 and my != 0:
    mx *= 0.7071
    my *= 0.7071

if input.isDown("shift"):
    speed *= 1.45

player.vx = mx * speed
player.vy = my * speed

if input.justPressed("space"):
    player.vx *= ${mult}
    player.vy *= ${mult}
    player.dashing = True
    print("Dash impulse!")`;
        return `// JavaScript Top-Down Controller (60Hz Update)
let speed = ${speed};
let mx = 0;
let my = 0;

if (input.isDown("d") || input.isDown("arrowright")) mx += 1;
if (input.isDown("a") || input.isDown("arrowleft")) mx -= 1;
if (input.isDown("s") || input.isDown("arrowdown")) my += 1;
if (input.isDown("w") || input.isDown("arrowup")) my -= 1;

if (mx !== 0 && my !== 0) {
    mx *= 0.7071;
    my *= 0.7071;
}

if (input.isDown("shift")) speed *= 1.45;

player.vx = mx * speed;
player.vy = my * speed;

if (input.justPressed("space")) {
    player.vx *= ${mult};
    player.vy *= ${mult};
    player.dashing = true;
    log("Dash impulse!");
}`;
    }

    if (mode === 'platformer') {
        const speed = isArcade ? 340 : 260;
        const jumpForce = isArcade ? 500 : 450;
        const gravity = isArcade ? 960 : 1120;
        const maxJumps = isAbility ? 2 : 1;

        if (lang === 'csharp') return `// C# 2D Platformer Controller (Coyote Time${isAbility ? ' + Double Jump' : ''})
float moveSpeed = ${speed}.0f;
float jumpForce = ${jumpForce}.0f;
world.gravity = ${gravity}.0f;

float dir = 0.0f;
if (Input.IsDown("d") || Input.IsDown("arrowright")) dir += 1.0f;
if (Input.IsDown("a") || Input.IsDown("arrowleft")) dir -= 1.0f;

if (Input.IsDown("shift")) moveSpeed *= 1.35f;
player.vx = dir * moveSpeed;

if (player.grounded) {
    player.jumps = ${maxJumps};
}

if (Input.JustPressed("space") || Input.JustPressed("w") || Input.JustPressed("arrowup")) {
    if (player.grounded || player.coyote > 0.0f || player.jumps > 0) {
        player.vy = -jumpForce;
        player.grounded = false;
        player.coyote = 0.0f;
        player.jumps -= 1;
        log("Jump!");
    }
}

if (Input.JustReleased("space") && player.vy < 0.0f) {
    player.vy *= 0.5f;
}`;
        if (lang === 'gdscript') return `# GDScript 2D Platformer Controller
var move_speed: float = ${speed}.0
var jump_force: float = ${jumpForce}.0
world.gravity = ${gravity}.0

var dir: float = 0.0
if input.is_action_pressed("d") or input.is_action_pressed("arrowright"):
    dir += 1.0
if input.is_action_pressed("a") or input.is_action_pressed("arrowleft"):
    dir -= 1.0

if input.is_action_pressed("shift"):
    move_speed *= 1.35
player.vx = dir * move_speed

if player.grounded:
    player.jumps = ${maxJumps}

if input.is_action_just_pressed("space") or input.is_action_just_pressed("w"):
    if player.grounded or player.coyote > 0.0 or player.jumps > 0:
        player.vy = -jump_force
        player.grounded = false
        player.coyote = 0.0
        player.jumps -= 1
        print("Jump!")`;
        if (lang === 'cpp') return `// C++ 2D Platformer Controller
float moveSpeed = ${speed}.0f;
float jumpForce = ${jumpForce}.0f;
world.gravity = ${gravity}.0f;

float dir = 0.0f;
if (input.isDown("d") || input.isDown("arrowright")) dir += 1.0f;
if (input.isDown("a") || input.isDown("arrowleft")) dir -= 1.0f;

if (input.isDown("shift")) moveSpeed *= 1.35f;
player.vx = dir * moveSpeed;

if (player.grounded) {
    player.jumps = ${maxJumps};
}

if (input.justPressed("space") || input.justPressed("w")) {
    if (player.grounded || player.coyote > 0.0f || player.jumps > 0) {
        player.vy = -jumpForce;
        player.grounded = false;
        player.coyote = 0.0f;
        player.jumps -= 1;
    }
}`;
        if (lang === 'lua') return `-- Lua 2D Platformer Controller
local moveSpeed = ${speed}
local jumpForce = ${jumpForce}
world.gravity = ${gravity}

local dir = 0
if input.isDown("d") or input.isDown("arrowright") then dir = dir + 1 end
if input.isDown("a") or input.isDown("arrowleft") then dir = dir - 1 end

if input.isDown("shift") then moveSpeed = moveSpeed * 1.35 end
player.vx = dir * moveSpeed

if player.grounded then
    player.jumps = ${maxJumps}
end

if input.justPressed("space") or input.justPressed("w") then
    if player.grounded or player.coyote > 0 or player.jumps > 0 then
        player.vy = -jumpForce
        player.grounded = false
        player.coyote = 0
        player.jumps = player.jumps - 1
        print("Jump!")
    end
end`;
        if (lang === 'python') return `# Python 2D Platformer Controller
move_speed = ${speed}.0
jump_force = ${jumpForce}.0
world.gravity = ${gravity}.0

direction = 0.0
if input.isDown("d") or input.isDown("arrowright"):
    direction += 1.0
if input.isDown("a") or input.isDown("arrowleft"):
    direction -= 1.0

if input.isDown("shift"):
    move_speed *= 1.35
player.vx = direction * move_speed

if player.grounded:
    player.jumps = ${maxJumps}

if input.justPressed("space") or input.justPressed("w"):
    if player.grounded or player.coyote > 0.0 or player.jumps > 0:
        player.vy = -jump_force
        player.grounded = False
        player.coyote = 0.0
        player.jumps -= 1
        print("Jump!")`;
        return `// JavaScript 2D Platformer Controller
let moveSpeed = ${speed};
let jumpForce = ${jumpForce};
world.gravity = ${gravity};

let dir = 0;
if (input.isDown("d") || input.isDown("arrowright")) dir += 1;
if (input.isDown("a") || input.isDown("arrowleft")) dir -= 1;

if (input.isDown("shift")) moveSpeed *= 1.35;
player.vx = dir * moveSpeed;

if (player.grounded) {
    player.jumps = ${maxJumps};
}

if (input.justPressed("space") || input.justPressed("w")) {
    if (player.grounded || player.coyote > 0 || player.jumps > 0) {
        player.vy = -jumpForce;
        player.grounded = false;
        player.coyote = 0;
        player.jumps -= 1;
        log("Jump!");
    }
}`;
    }

    // 3D Arena Mode
    const speed3d = isArcade ? 320 : 240;
    const jump3d = isArcade ? 520 : 440;
    const grav3d = isArcade ? 980 : 1200;
    const jumps3d = isAbility ? 2 : 1;

    if (lang === 'csharp') return `// C# 3D Arena Controller (Camera-Relative X/Z + Y Jump)
float moveSpeed = ${speed3d}.0f;
float jumpForce = ${jump3d}.0f;
world.gravity = ${grav3d}.0f;

if (Input.IsDown("q")) player.yaw -= 2.1f * dt;
if (Input.IsDown("e")) player.yaw += 2.1f * dt;

float strafe = 0.0f;
float forward = 0.0f;
if (Input.IsDown("d") || Input.IsDown("arrowright")) strafe += 1.0f;
if (Input.IsDown("a") || Input.IsDown("arrowleft")) strafe -= 1.0f;
if (Input.IsDown("w") || Input.IsDown("arrowup")) forward += 1.0f;
if (Input.IsDown("s") || Input.IsDown("arrowdown")) forward -= 1.0f;

if (Input.IsDown("shift")) moveSpeed *= 1.4f;

float fwdX = Mathf.Sin(player.yaw);
float fwdZ = Mathf.Cos(player.yaw);
float rightX = Mathf.Cos(player.yaw);
float rightZ = -Mathf.Sin(player.yaw);

player.vx = (fwdX * forward + rightX * strafe) * moveSpeed;
player.vz = (fwdZ * forward + rightZ * strafe) * moveSpeed;

if (player.grounded) {
    player.jumps = ${jumps3d};
}

if (Input.JustPressed("space") && player.jumps > 0) {
    player.vy = jumpForce;
    player.grounded = false;
    player.jumps -= 1;
    log("3D Jump!");
}`;
    if (lang === 'gdscript') return `# GDScript 3D CharacterBody3D Controller (Y-Up)
var move_speed: float = ${speed3d}.0
var jump_force: float = ${jump3d}.0
world.gravity = ${grav3d}.0

if input.is_action_pressed("q"):
    player.yaw -= 2.1 * dt
if input.is_action_pressed("e"):
    player.yaw += 2.1 * dt

var strafe: float = 0.0
var forward: float = 0.0
if input.is_action_pressed("d") or input.is_action_pressed("arrowright"):
    strafe += 1.0
if input.is_action_pressed("a") or input.is_action_pressed("arrowleft"):
    strafe -= 1.0
if input.is_action_pressed("w") or input.is_action_pressed("arrowup"):
    forward += 1.0
if input.is_action_pressed("s") or input.is_action_pressed("arrowdown"):
    forward -= 1.0

if input.is_action_pressed("shift"):
    move_speed *= 1.4

var fx: float = sin(player.yaw)
var fz: float = cos(player.yaw)
var rx: float = cos(player.yaw)
var rz: float = -sin(player.yaw)

player.vx = (fx * forward + rx * strafe) * move_speed
player.vz = (fz * forward + rz * strafe) * move_speed

if player.grounded:
    player.jumps = ${jumps3d}

if input.is_action_just_pressed("space") and player.jumps > 0:
    player.vy = jump_force
    player.grounded = false
    player.jumps -= 1
    print("3D Jump!")`;
    if (lang === 'cpp') return `// C++ 3D Arena Character Controller
float moveSpeed = ${speed3d}.0f;
float jumpForce = ${jump3d}.0f;
world.gravity = ${grav3d}.0f;

if (input.isDown("q")) player.yaw -= 2.1f * dt;
if (input.isDown("e")) player.yaw += 2.1f * dt;

float strafe = 0.0f;
float forward = 0.0f;
if (input.isDown("d") || input.isDown("arrowright")) strafe += 1.0f;
if (input.isDown("a") || input.isDown("arrowleft")) strafe -= 1.0f;
if (input.isDown("w") || input.isDown("arrowup")) forward += 1.0f;
if (input.isDown("s") || input.isDown("arrowdown")) forward -= 1.0f;

if (input.isDown("shift")) moveSpeed *= 1.4f;

float fx = sin(player.yaw);
float fz = cos(player.yaw);
float rx = cos(player.yaw);
float rz = -sin(player.yaw);

player.vx = (fx * forward + rx * strafe) * moveSpeed;
player.vz = (fz * forward + rz * strafe) * moveSpeed;

if (player.grounded) player.jumps = ${jumps3d};

if (input.justPressed("space") && player.jumps > 0) {
    player.vy = jumpForce;
    player.grounded = false;
    player.jumps -= 1;
}`;
    if (lang === 'lua') return `-- Lua 3D Arena Controller (Camera-relative X/Z + Y Up)
local moveSpeed = ${speed3d}
local jumpForce = ${jump3d}
world.gravity = ${grav3d}

if input.isDown("q") then player.yaw = player.yaw - 2.1 * dt end
if input.isDown("e") then player.yaw = player.yaw + 2.1 * dt end

local strafe = 0
local forward = 0
if input.isDown("d") or input.isDown("arrowright") then strafe = strafe + 1 end
if input.isDown("a") or input.isDown("arrowleft") then strafe = strafe - 1 end
if input.isDown("w") or input.isDown("arrowup") then forward = forward + 1 end
if input.isDown("s") or input.isDown("arrowdown") then forward = forward - 1 end

if input.isDown("shift") then moveSpeed = moveSpeed * 1.4 end

local fx = sin(player.yaw)
local fz = cos(player.yaw)
local rx = cos(player.yaw)
local rz = -sin(player.yaw)

player.vx = (fx * forward + rx * strafe) * moveSpeed
player.vz = (fz * forward + rz * strafe) * moveSpeed

if player.grounded then
    player.jumps = ${jumps3d}
end

if input.justPressed("space") and player.jumps > 0 then
    player.vy = jumpForce
    player.grounded = false
    player.jumps = player.jumps - 1
    print("3D Jump!")
end`;
    if (lang === 'python') return `# Python 3D Arena Controller (X/Y/Z Coordinates)
move_speed = ${speed3d}.0
jump_force = ${jump3d}.0
world.gravity = ${grav3d}.0

if input.isDown("q"):
    player.yaw -= 2.1 * dt
if input.isDown("e"):
    player.yaw += 2.1 * dt

strafe = 0.0
forward = 0.0
if input.isDown("d") or input.isDown("arrowright"):
    strafe += 1.0
if input.isDown("a") or input.isDown("arrowleft"):
    strafe -= 1.0
if input.isDown("w") or input.isDown("arrowup"):
    forward += 1.0
if input.isDown("s") or input.isDown("arrowdown"):
    forward -= 1.0

if input.isDown("shift"):
    move_speed *= 1.4

fx = sin(player.yaw)
fz = cos(player.yaw)
rx = cos(player.yaw)
rz = -sin(player.yaw)

player.vx = (fx * forward + rx * strafe) * move_speed
player.vz = (fz * forward + rz * strafe) * move_speed

if player.grounded:
    player.jumps = ${jumps3d}

if input.justPressed("space") and player.jumps > 0:
    player.vy = jump_force
    player.grounded = False
    player.jumps -= 1
    print("3D Jump!")`;
    return `// JavaScript 3D Arena Controller (Perspective X/Y/Z)
let moveSpeed = ${speed3d};
let jumpForce = ${jump3d};
world.gravity = ${grav3d};

if (input.isDown("q")) player.yaw -= 2.1 * dt;
if (input.isDown("e")) player.yaw += 2.1 * dt;

let strafe = 0;
let forward = 0;
if (input.isDown("d") || input.isDown("arrowright")) strafe += 1;
if (input.isDown("a") || input.isDown("arrowleft")) strafe -= 1;
if (input.isDown("w") || input.isDown("arrowup")) forward += 1;
if (input.isDown("s") || input.isDown("arrowdown")) forward -= 1;

if (input.isDown("shift")) moveSpeed *= 1.4;

let fx = sin(player.yaw);
let fz = cos(player.yaw);
let rx = cos(player.yaw);
let rz = -sin(player.yaw);

player.vx = (fx * forward + rx * strafe) * moveSpeed;
player.vz = (fz * forward + rz * strafe) * moveSpeed;

if (player.grounded) {
    player.jumps = ${jumps3d};
}

if (input.justPressed("space") && player.jumps > 0) {
    player.vy = jumpForce;
    player.grounded = false;
    player.jumps -= 1;
    log("3D Jump!");
}`;
}

/* ---- CSP-Safe Multi-Language Compiler & Interpreter (No eval / Function) ---- */

function stripLineComment(line) {
    let quote = null;
    for (let i = 0; i < line.length; i++) {
        const ch = line[i];
        if (quote) {
            if (ch === '\\') { i++; continue; }
            if (ch === quote) quote = null;
            continue;
        }
        if (ch === '"' || ch === "'") {
            quote = ch;
            continue;
        }
        if (ch === '#') return line.slice(0, i);
        if (ch === '/' && line[i + 1] === '/') return line.slice(0, i);
        if (ch === '-' && line[i + 1] === '-') return line.slice(0, i);
    }
    return line;
}

function normalizeScriptOperators(expr) {
    let out = '';
    let i = 0;
    let quote = null;
    while (i < expr.length) {
        const ch = expr[i];
        if (quote) {
            out += ch;
            if (ch === '\\' && i + 1 < expr.length) { out += expr[i + 1]; i += 2; continue; }
            if (ch === quote) quote = null;
            i++;
            continue;
        }
        if (ch === '"' || ch === "'") {
            quote = ch;
            out += ch;
            i++;
            continue;
        }
        if (expr[i] === '~' && expr[i + 1] === '=') {
            out += '!=';
            i += 2;
            continue;
        }
        if (expr.slice(i, i + 3) === '===') { out += '=='; i += 3; continue; }
        if (expr.slice(i, i + 3) === '!==') { out += '!='; i += 3; continue; }

        if (/[A-Za-z_]/.test(ch)) {
            let j = i;
            while (j < expr.length && (/[A-Za-z0-9_.]/.test(expr[j]) || (expr[j] === ':' && expr[j + 1] === ':'))) {
                if (expr[j] === ':' && expr[j + 1] === ':') j += 2;
                else j++;
            }
            const word = expr.slice(i, j);
            if (word === 'and') out += ' && ';
            else if (word === 'or') out += ' || ';
            else if (word === 'not') out += ' ! ';
            else if (word === 'True') out += 'true';
            else if (word === 'False') out += 'false';
            else out += word.replace(/::/g, '.');
            i = j;
            continue;
        }

        if (/[0-9]/.test(ch)) {
            let j = i;
            while (j < expr.length && /[0-9.]/.test(expr[j])) j++;
            out += expr.slice(i, j);
            if (expr[j] === 'f' || expr[j] === 'F') j++;
            i = j;
            continue;
        }

        out += ch;
        i++;
    }
    return out;
}

function tokenizeExpression(expr, lineNum) {
    const tokens = [];
    let i = 0;
    while (i < expr.length) {
        const ch = expr[i];
        if (/\s/.test(ch)) { i++; continue; }

        if (ch === '"' || ch === "'") {
            const q = ch;
            let s = '';
            i++;
            while (i < expr.length && expr[i] !== q) {
                if (expr[i] === '\\' && i + 1 < expr.length) { s += expr[i + 1]; i += 2; continue; }
                s += expr[i++];
            }
            if (expr[i] !== q) throw new Error(`Line ${lineNum}: Unterminated string literal.`);
            i++;
            tokens.push({ type: 'str', value: s });
            continue;
        }

        if (/[0-9]/.test(ch) || (ch === '.' && /[0-9]/.test(expr[i + 1] || ''))) {
            let j = i;
            while (j < expr.length && /[0-9.]/.test(expr[j])) j++;
            if (expr[j] === 'f' || expr[j] === 'F') j++;
            const val = parseFloat(expr.slice(i, j));
            if (Number.isNaN(val)) throw new Error(`Line ${lineNum}: Invalid number.`);
            tokens.push({ type: 'num', value: val });
            i = j;
            continue;
        }

        const two = expr.slice(i, i + 2);
        if (['&&', '||', '==', '!=', '<=', '>='].includes(two)) {
            tokens.push({ type: 'op', value: two });
            i += 2;
            continue;
        }

        if ('+-*/%<>!'.includes(ch)) {
            tokens.push({ type: 'op', value: ch });
            i++;
            continue;
        }

        if ('(),'.includes(ch)) {
            tokens.push({ type: ch, value: ch });
            i++;
            continue;
        }

        if (/[A-Za-z_]/.test(ch)) {
            let j = i;
            while (j < expr.length && /[A-Za-z0-9_.]/.test(expr[j])) j++;
            const word = expr.slice(i, j);
            if (word === 'true' || word === 'false') {
                tokens.push({ type: 'bool', value: word === 'true' });
            } else {
                tokens.push({ type: 'id', value: word });
            }
            i = j;
            continue;
        }

        throw new Error(`Line ${lineNum}: Unexpected character '${ch}'.`);
    }
    return tokens;
}

function parseExpression(expr, lineNum) {
    const normalized = normalizeScriptOperators(expr);
    const tokens = tokenizeExpression(normalized, lineNum);
    let pos = 0;

    const peek = () => tokens[pos] || null;
    const next = () => tokens[pos++] || null;

    function parseOr() {
        let left = parseAnd();
        while (peek()?.type === 'op' && peek().value === '||') {
            next();
            left = { kind: 'bin', op: '||', left, right: parseAnd() };
        }
        return left;
    }

    function parseAnd() {
        let left = parseEq();
        while (peek()?.type === 'op' && peek().value === '&&') {
            next();
            left = { kind: 'bin', op: '&&', left, right: parseEq() };
        }
        return left;
    }

    function parseEq() {
        let left = parseCmp();
        while (peek()?.type === 'op' && (peek().value === '==' || peek().value === '!=')) {
            const op = next().value;
            left = { kind: 'bin', op, left, right: parseCmp() };
        }
        return left;
    }

    function parseCmp() {
        let left = parseAdd();
        while (peek()?.type === 'op' && ['<', '<=', '>', '>='].includes(peek().value)) {
            const op = next().value;
            left = { kind: 'bin', op, left, right: parseAdd() };
        }
        return left;
    }

    function parseAdd() {
        let left = parseMul();
        while (peek()?.type === 'op' && (peek().value === '+' || peek().value === '-')) {
            const op = next().value;
            left = { kind: 'bin', op, left, right: parseMul() };
        }
        return left;
    }

    function parseMul() {
        let left = parseUnary();
        while (peek()?.type === 'op' && ['*', '/', '%'].includes(peek().value)) {
            const op = next().value;
            left = { kind: 'bin', op, left, right: parseUnary() };
        }
        return left;
    }

    function parseUnary() {
        if (peek()?.type === 'op' && (peek().value === '-' || peek().value === '!')) {
            const op = next().value;
            return { kind: 'unary', op, arg: parseUnary() };
        }
        return parsePrimary();
    }

    function parsePrimary() {
        const tok = next();
        if (!tok) throw new Error(`Line ${lineNum}: Expected expression.`);
        if (tok.type === 'num' || tok.type === 'str' || tok.type === 'bool') {
            return { kind: 'lit', value: tok.value };
        }
        if (tok.type === '(') {
            const inner = parseOr();
            if (next()?.type !== ')') throw new Error(`Line ${lineNum}: Missing closing ')'.`);
            return inner;
        }
        if (tok.type === 'id') {
            if (peek()?.type === '(') {
                next();
                const args = [];
                if (peek()?.type !== ')') {
                    args.push(parseOr());
                    while (peek()?.type === ',') {
                        next();
                        args.push(parseOr());
                    }
                }
                if (next()?.type !== ')') throw new Error(`Line ${lineNum}: Missing ')' after arguments for ${tok.value}.`);
                return { kind: 'call', name: tok.value, args };
            }
            return { kind: 'var', name: tok.value };
        }
        throw new Error(`Line ${lineNum}: Unexpected token '${tok.value}'.`);
    }

    const ast = parseOr();
    if (pos < tokens.length) {
        throw new Error(`Line ${lineNum}: Unexpected token '${tokens[pos].value}'.`);
    }
    return ast;
}

function preprocessScriptToBlocks(source) {
    const rawLines = source.replace(/\r\n/g, '\n').split('\n');
    const tokens = [];
    const indentStack = [0];

    for (let idx = 0; idx < rawLines.length; idx++) {
        const lineNum = idx + 1;
        const raw = stripLineComment(rawLines[idx]);
        if (!raw.trim()) continue;

        const indent = raw.match(/^[ \t]*/)[0].replace(/\t/g, '    ').length;
        let text = raw.trim().replace(/;+$/, '').trim();
        if (!text) continue;

        // Close any indent blocks when indentation decreases on Python/GDScript lines
        while (indentStack.length > 1 && indent < indentStack[indentStack.length - 1]) {
            indentStack.pop();
            tokens.push({ type: 'end', lineNum });
        }

        // Convert brace tokens and Lua/Python/GDScript keywords cleanly
        if (text === '}' || text === 'end') {
            tokens.push({ type: 'end', lineNum });
            continue;
        }

        if (text.startsWith('}') && text.slice(1).trim()) {
            tokens.push({ type: 'end', lineNum });
            text = text.slice(1).trim();
        }

        const hasOpenBrace = text.endsWith('{');
        if (hasOpenBrace) text = text.slice(0, -1).trim();

        const hasColonBlock = text.endsWith(':') && /^(if|elif|else\s+if|else)\b/.test(text);
        if (hasColonBlock) text = text.slice(0, -1).trim();

        const luaInline = text.match(/^(if|elseif|else\s+if)\s+(.+?)\s+then\s+(.+?)\s+end$/);
        if (luaInline) {
            const kw = luaInline[1] === 'elseif' ? 'else if' : luaInline[1];
            tokens.push({ type: kw, cond: luaInline[2].trim(), lineNum });
            for (const part of luaInline[3].split(';').map(s => s.trim()).filter(Boolean)) {
                tokens.push({ type: 'stmt', text: part, lineNum });
            }
            tokens.push({ type: 'end', lineNum });
            continue;
        }

        const luaThenMatch = text.match(/^(if|elseif|else\s+if)\s+(.+)\s+then$/);
        if (luaThenMatch) {
            const kw = luaThenMatch[1] === 'elseif' ? 'else if' : luaThenMatch[1];
            tokens.push({ type: kw, cond: luaThenMatch[2].trim(), lineNum });
            continue;
        }

        const colonInline = text.match(/^(if|elif|else\s+if)\s+(.+?):\s+(.+)$/);
        if (colonInline && !hasOpenBrace) {
            const kw = colonInline[1] === 'elif' ? 'else if' : colonInline[1];
            tokens.push({ type: kw, cond: colonInline[2].trim(), lineNum });
            for (const part of colonInline[3].split(';').map(s => s.trim()).filter(Boolean)) {
                tokens.push({ type: 'stmt', text: part, lineNum });
            }
            tokens.push({ type: 'end', lineNum });
            continue;
        }

        const elseInline = text.match(/^else(?:\s*:\s*|\s*\{\s*)(.+?)(?:\s*\})?$/);
        if (elseInline && !text.startsWith('else if')) {
            tokens.push({ type: 'else', lineNum });
            for (const part of elseInline[1].split(';').map(s => s.trim()).filter(Boolean)) {
                tokens.push({ type: 'stmt', text: part, lineNum });
            }
            tokens.push({ type: 'end', lineNum });
            continue;
        }

        if (/^(if|elif|else\s+if)\b/.test(text)) {
            const isElseIf = text.startsWith('elif') || text.startsWith('else if');
            let rest = text.replace(/^(elif|else\s+if|if)\s*/, '').trim();
            if (hasOpenBrace || hasColonBlock || rest.endsWith(' then')) {
                rest = rest.replace(/\s+then$/, '').trim();
                tokens.push({ type: isElseIf ? 'else if' : 'if', cond: rest, lineNum });
                if (hasColonBlock) indentStack.push(indent + 1);
                continue;
            }
            // Single-line `if (cond) stmt` or `if (cond) { stmt; }`
            if (rest.startsWith('(')) {
                let depth = 0;
                let splitAt = -1;
                for (let k = 0; k < rest.length; k++) {
                    if (rest[k] === '(') depth++;
                    else if (rest[k] === ')') {
                        depth--;
                        if (depth === 0) { splitAt = k; break; }
                    }
                }
                if (splitAt > 0 && splitAt < rest.length - 1) {
                    const condPart = rest.slice(1, splitAt).trim();
                    let inlineStmt = rest.slice(splitAt + 1).trim();
                    if (inlineStmt.startsWith('{') && inlineStmt.endsWith('}')) {
                        inlineStmt = inlineStmt.slice(1, -1).trim();
                    }
                    tokens.push({ type: isElseIf ? 'else if' : 'if', cond: condPart, lineNum });
                    for (const part of inlineStmt.split(';').map(s => s.trim()).filter(Boolean)) {
                        tokens.push({ type: 'stmt', text: part, lineNum });
                    }
                    tokens.push({ type: 'end', lineNum });
                    continue;
                }
            }
            tokens.push({ type: isElseIf ? 'else if' : 'if', cond: rest, lineNum });
            if (indent > indentStack[indentStack.length - 1]) indentStack.push(indent);
            continue;
        }

        if (text === 'else') {
            tokens.push({ type: 'else', lineNum });
            if (hasColonBlock) indentStack.push(indent + 1);
            continue;
        }

        // Single-line statements (assignment / declaration / call)
        tokens.push({ type: 'stmt', text, lineNum });
        if (hasOpenBrace) {
            // Ignore unexpected inline brace close marker
        }
    }

    while (indentStack.length > 1) {
        indentStack.pop();
        tokens.push({ type: 'end', lineNum: rawLines.length });
    }
    return tokens;
}

function parseStatement(text, lineNum) {
    // Strip optional declaration prefixes cleanly: float/int/bool/var/let/const/local/auto + type annotations like `: float`
    let cleaned = text.trim()
        .replace(/^(?:local|let|const|var|float|double|int|bool|auto)\s+([A-Za-z_][A-Za-z0-9_]*)\s*:\s*[A-Za-z_][A-Za-z0-9_]*\s*(=)/, '$1 $2')
        .replace(/^(?:local|let|const|var|float|double|int|bool|auto)\s+/, '');

    if (/^[A-Za-z_][A-Za-z0-9_.]*\+\+$/.test(cleaned)) {
        const target = cleaned.slice(0, -2);
        return { kind: 'assign', op: '+=', target, expr: { kind: 'lit', value: 1 }, lineNum };
    }
    if (/^[A-Za-z_][A-Za-z0-9_.]*--$/.test(cleaned)) {
        const target = cleaned.slice(0, -2);
        return { kind: 'assign', op: '-=', target, expr: { kind: 'lit', value: 1 }, lineNum };
    }

    const assignMatch = cleaned.match(/^([A-Za-z_][A-Za-z0-9_.]*)\s*(\+=|-=|\*=|\/=|=)\s*(.+)$/);
    if (assignMatch && !assignMatch[3].startsWith('=')) {
        return {
            kind: 'assign',
            target: assignMatch[1],
            op: assignMatch[2],
            expr: parseExpression(assignMatch[3], lineNum),
            lineNum
        };
    }

    // Bare expression (e.g., log(...) or print(...))
    return {
        kind: 'expr',
        expr: parseExpression(cleaned, lineNum),
        lineNum
    };
}

function compileSandboxProgram(source) {
    try {
        const tokens = preprocessScriptToBlocks(source);
        let pos = 0;

        function parseBlock(stopOnBranch) {
            const stmts = [];
            while (pos < tokens.length) {
                const tok = tokens[pos];
                if (tok.type === 'end') {
                    if (!stopOnBranch) pos++;
                    break;
                }
                if (stopOnBranch && (tok.type === 'else if' || tok.type === 'else')) {
                    break;
                }
                if (tok.type === 'if') {
                    pos++;
                    const condAst = parseExpression(tok.cond, tok.lineNum);
                    const thenBody = parseBlock(true);
                    const branches = [{ cond: condAst, body: thenBody }];
                    let elseBody = null;
                    while (pos < tokens.length && (tokens[pos].type === 'else if' || (tokens[pos].type === 'end' && tokens[pos + 1]?.type === 'else if'))) {
                        if (tokens[pos].type === 'end') pos++;
                        const elifTok = tokens[pos++];
                        branches.push({ cond: parseExpression(elifTok.cond, elifTok.lineNum), body: parseBlock(true) });
                    }
                    if (pos < tokens.length && tokens[pos].type === 'end' && tokens[pos + 1]?.type === 'else') {
                        pos++;
                    }
                    if (pos < tokens.length && tokens[pos].type === 'else') {
                        pos++;
                        elseBody = parseBlock(false);
                    } else if (pos < tokens.length && tokens[pos].type === 'end') {
                        pos++;
                    }
                    stmts.push({ kind: 'if', branches, elseBody, lineNum: tok.lineNum });
                    continue;
                }
                if (tok.type === 'stmt') {
                    pos++;
                    stmts.push(parseStatement(tok.text, tok.lineNum));
                    continue;
                }
                throw new Error(`Line ${tok.lineNum}: Unexpected '${tok.type}'.`);
            }
            return stmts;
        }

        const body = parseBlock(false);
        return { ok: true, body };
    } catch (err) {
        return { ok: false, error: err instanceof Error ? err.message : String(err) };
    }
}

function executeSandboxAst(body, ctxEnv) {
    let ops = 0;

    function resolveVar(name) {
        if (name === 'dt' || name === 'delta') return ctxEnv.dt;
        if (Object.prototype.hasOwnProperty.call(ctxEnv.locals, name)) return ctxEnv.locals[name];
        if (name.startsWith('player.')) {
            const prop = name.slice(7);
            if (Object.prototype.hasOwnProperty.call(ctxEnv.player, prop)) return ctxEnv.player[prop];
        }
        if (name.startsWith('world.')) {
            const prop = name.slice(6);
            if (Object.prototype.hasOwnProperty.call(ctxEnv.world, prop)) return ctxEnv.world[prop];
        }
        return 0;
    }

    function assignVar(name, op, val) {
        let holder = ctxEnv.locals;
        let key = name;
        if (name.startsWith('player.')) {
            holder = ctxEnv.player;
            key = name.slice(7);
        } else if (name.startsWith('world.')) {
            holder = ctxEnv.world;
            key = name.slice(6);
        }
        const cur = Number(holder[key] ?? 0);
        if (op === '=') holder[key] = val;
        else if (op === '+=') holder[key] = cur + Number(val);
        else if (op === '-=') holder[key] = cur - Number(val);
        else if (op === '*=') holder[key] = cur * Number(val);
        else if (op === '/=') holder[key] = Number(val) !== 0 ? cur / Number(val) : cur;
    }

    function callBuiltin(name, args) {
        const lower = name.toLowerCase();
        if (lower === 'input.isdown' || lower === 'input.is_action_pressed' || lower === 'input.iskeydown') {
            return ctxEnv.input.isDown(String(args[0] ?? '').toLowerCase());
        }
        if (lower === 'input.justpressed' || lower === 'input.is_action_just_pressed') {
            const k = String(args[0] ?? '').toLowerCase();
            return ctxEnv.input.justPressed.has(k === 'space' ? ' ' : k);
        }
        if (lower === 'input.justreleased' || lower === 'input.is_action_just_released') {
            const k = String(args[0] ?? '').toLowerCase();
            return ctxEnv.input.justReleased.has(k === 'space' ? ' ' : k);
        }
        if (lower === 'log' || lower === 'debug.log' || lower === 'print') {
            const msg = args.map(a => String(a)).join(' ');
            ctxEnv.logs.push(msg);
            return msg;
        }
        const short = lower.split('.').pop();
        const a = Number(args[0] ?? 0);
        const b = Number(args[1] ?? 0);
        const c = Number(args[2] ?? 0);
        if (short === 'clamp') return Math.max(b, Math.min(c, a));
        if (short === 'abs') return Math.abs(a);
        if (short === 'min') return Math.min(a, b);
        if (short === 'max') return Math.max(a, b);
        if (short === 'sin') return Math.sin(a);
        if (short === 'cos') return Math.cos(a);
        if (short === 'sqrt') return Math.sqrt(Math.max(0, a));
        if (short === 'lerp') return a + (b - a) * c;
        if (short === 'sign') return Math.sign(a);
        return 0;
    }

    function evalExpr(node) {
        if (++ops > 800) throw new Error('Execution guard exceeded 800 operations/frame.');
        if (node.kind === 'lit') return node.value;
        if (node.kind === 'var') return resolveVar(node.name);
        if (node.kind === 'call') return callBuiltin(node.name, node.args.map(evalExpr));
        if (node.kind === 'unary') {
            const v = evalExpr(node.arg);
            return node.op === '!' ? !v : -Number(v);
        }
        if (node.kind === 'bin') {
            if (node.op === '&&') return Boolean(evalExpr(node.left) && evalExpr(node.right));
            if (node.op === '||') return Boolean(evalExpr(node.left) || evalExpr(node.right));
            const l = evalExpr(node.left);
            const r = evalExpr(node.right);
            switch (node.op) {
                case '+': return Number(l) + Number(r);
                case '-': return Number(l) - Number(r);
                case '*': return Number(l) * Number(r);
                case '/': return Number(r) !== 0 ? Number(l) / Number(r) : 0;
                case '%': return Number(r) !== 0 ? Number(l) % Number(r) : 0;
                case '==': return l == r; // eslint-disable-line eqeqeq
                case '!=': return l != r; // eslint-disable-line eqeqeq
                case '<': return Number(l) < Number(r);
                case '<=': return Number(l) <= Number(r);
                case '>': return Number(l) > Number(r);
                case '>=': return Number(l) >= Number(r);
            }
        }
        return 0;
    }

    function execBlock(list) {
        for (const stmt of list) {
            if (++ops > 800) throw new Error('Execution guard exceeded 800 operations/frame.');
            if (stmt.kind === 'assign') {
                const v = evalExpr(stmt.expr);
                assignVar(stmt.target, stmt.op, v);
            } else if (stmt.kind === 'expr') {
                evalExpr(stmt.expr);
            } else if (stmt.kind === 'if') {
                let ran = false;
                for (const br of stmt.branches) {
                    if (evalExpr(br.cond)) {
                        execBlock(br.body);
                        ran = true;
                        break;
                    }
                }
                if (!ran && stmt.elseBody) execBlock(stmt.elseBody);
            }
        }
    }

    execBlock(body);
}

/* ---- 3 Interactive Sandbox Stages (Top-Down / Platformer / 3D) ---- */

function createSandboxStage(mode) {
    if (mode === 'topdown') {
        const obstacles = [
            { x: 180, y: 110, w: 90, h: 90 },
            { x: 420, y: 210, w: 120, h: 70 },
            { x: 220, y: 310, w: 80, h: 60 },
            { x: 560, y: 95, w: 75, h: 110 }
        ];
        const orbs = [
            { x: 120, y: 90, alive: true },
            { x: 350, y: 120, alive: true },
            { x: 520, y: 330, alive: true },
            { x: 640, y: 260, alive: true }
        ];
        const player = { x: 80, y: 230, z: 0, vx: 0, vy: 0, vz: 0, yaw: 0, grounded: true, coyote: 0, jumps: 1, dashing: false };
        const world = { gravity: 0, moveSpeed: 260, jumpForce: 0, score: 0 };
        const trail = [];

        return {
            player, world, stateLabel: 'IDLE', telemetry: '',
            reset() {
                player.x = 80; player.y = 230; player.vx = 0; player.vy = 0; player.dashing = false;
                world.score = 0; trail.length = 0;
                orbs.forEach(o => { o.alive = true; });
            },
            stepPhysics(dt, w, h) {
                const r = 16;
                player.x = Math.max(r + 12, Math.min(w - r - 12, player.x + player.vx * dt));
                for (const ob of obstacles) {
                    if (player.x + r > ob.x && player.x - r < ob.x + ob.w && player.y + r > ob.y && player.y - r < ob.y + ob.h) {
                        player.x = player.vx > 0 ? ob.x - r : ob.x + ob.w + r;
                    }
                }
                player.y = Math.max(r + 12, Math.min(h - r - 12, player.y + player.vy * dt));
                for (const ob of obstacles) {
                    if (player.x + r > ob.x && player.x - r < ob.x + ob.w && player.y + r > ob.y && player.y - r < ob.y + ob.h) {
                        player.y = player.vy > 0 ? ob.y - r : ob.y + ob.h + r;
                    }
                }

                for (const o of orbs) {
                    if (o.alive && Math.hypot(player.x - o.x, player.y - o.y) < 26) {
                        o.alive = false;
                        world.score += 1;
                    }
                }
                if (orbs.every(o => !o.alive)) {
                    orbs.forEach(o => { o.alive = true; });
                }

                trail.push({ x: player.x, y: player.y, dash: player.dashing });
                if (trail.length > 14) trail.shift();

                const spd = Math.hypot(player.vx, player.vy);
                this.stateLabel = player.dashing ? 'DASH' : (spd > 15 ? 'MOVE' : 'IDLE');
                this.telemetry = `Pos(${player.x.toFixed(0)}, ${player.y.toFixed(0)}) | Speed: ${spd.toFixed(0)} px/s | Cores: ${world.score}`;
                player.dashing = false;
            },
            render(ctx, w, h) {
                ctx.clearRect(0, 0, w, h);
                drawGrid(ctx, w, h);
                ctx.strokeStyle = 'rgba(255,255,255,0.14)';
                ctx.strokeRect(10, 10, w - 20, h - 20);

                ctx.fillStyle = '#1f2430';
                ctx.strokeStyle = 'rgba(255,255,255,0.20)';
                for (const ob of obstacles) {
                    ctx.fillRect(ob.x, ob.y, ob.w, ob.h);
                    ctx.strokeRect(ob.x, ob.y, ob.w, ob.h);
                }

                for (const o of orbs) {
                    if (!o.alive) continue;
                    ctx.fillStyle = '#0099ff';
                    ctx.beginPath();
                    ctx.arc(o.x, o.y, 9, 0, Math.PI * 2);
                    ctx.fill();
                }

                for (let i = 0; i < trail.length; i++) {
                    const t = trail[i];
                    ctx.fillStyle = `rgba(255,255,255,${((i + 1) / trail.length) * (t.dash ? 0.45 : 0.14)})`;
                    ctx.beginPath();
                    ctx.arc(t.x, t.y, 10, 0, Math.PI * 2);
                    ctx.fill();
                }

                ctx.fillStyle = '#ffffff';
                ctx.beginPath();
                ctx.arc(player.x, player.y, 16, 0, Math.PI * 2);
                ctx.fill();

                if (Math.hypot(player.vx, player.vy) > 10) {
                    ctx.strokeStyle = '#0099ff';
                    ctx.lineWidth = 2;
                    ctx.beginPath();
                    ctx.moveTo(player.x, player.y);
                    ctx.lineTo(player.x + player.vx * 0.16, player.y + player.vy * 0.16);
                    ctx.stroke();
                    ctx.lineWidth = 1;
                }
            }
        };
    }

    if (mode === 'platformer') {
        const platforms = [
            { x: 0, y: 365, w: 1200, h: 80 },
            { x: 130, y: 280, w: 150, h: 16 },
            { x: 340, y: 215, w: 170, h: 16 },
            { x: 560, y: 270, w: 150, h: 16 },
            { x: 240, y: 145, w: 120, h: 14 }
        ];
        const coins = [
            { x: 205, y: 248, alive: true },
            { x: 425, y: 183, alive: true },
            { x: 635, y: 238, alive: true },
            { x: 300, y: 112, alive: true }
        ];
        const player = { x: 75, y: 325, z: 0, vx: 0, vy: 0, vz: 0, yaw: 0, grounded: false, coyote: 0, jumps: 1, dashing: false };
        const world = { gravity: 1120, moveSpeed: 260, jumpForce: 450, score: 0 };
        const pw = 26, ph = 36;

        return {
            player, world, stateLabel: 'IDLE', telemetry: '',
            reset() {
                player.x = 75; player.y = 325; player.vx = 0; player.vy = 0;
                player.grounded = false; player.coyote = 0; player.jumps = 1;
                world.score = 0;
                coins.forEach(c => { c.alive = true; });
            },
            stepPhysics(dt, w) {
                if (player.grounded) player.coyote = 0.12;
                else player.coyote = Math.max(0, player.coyote - dt);

                player.vy += (world.gravity ?? 1120) * dt;
                player.x = Math.max(10, Math.min(w - pw - 10, player.x + player.vx * dt));

                const prevBottom = player.y + ph;
                player.y += player.vy * dt;
                player.grounded = false;

                for (const plat of platforms) {
                    if (player.x + pw > plat.x && player.x < plat.x + plat.w && player.vy >= 0) {
                        if (prevBottom <= plat.y + 8 && player.y + ph >= plat.y) {
                            player.y = plat.y - ph;
                            player.vy = 0;
                            player.grounded = true;
                        }
                    }
                }
                if (player.y > 500) this.reset();

                for (const c of coins) {
                    if (c.alive && Math.hypot(player.x + pw / 2 - c.x, player.y + ph / 2 - c.y) < 26) {
                        c.alive = false;
                        world.score += 1;
                    }
                }
                if (coins.every(c => !c.alive)) {
                    coins.forEach(c => { c.alive = true; });
                }

                if (player.grounded) this.stateLabel = Math.abs(player.vx) > 5 ? 'RUN' : 'IDLE';
                else if (player.coyote > 0) this.stateLabel = 'COYOTE';
                else this.stateLabel = player.vy < 0 ? 'JUMP' : 'FALL';
                this.telemetry = `Pos(${player.x.toFixed(0)}, ${player.y.toFixed(0)}) | Vy: ${player.vy.toFixed(0)} | Coins: ${world.score}`;
            },
            render(ctx, w, h) {
                ctx.clearRect(0, 0, w, h);
                drawGrid(ctx, w, h);

                for (const p of platforms) {
                    ctx.fillStyle = p.h > 40 ? '#12141a' : '#262b36';
                    ctx.fillRect(p.x, p.y, p.w, p.h);
                    ctx.strokeStyle = 'rgba(255,255,255,0.18)';
                    ctx.strokeRect(p.x, p.y, p.w, p.h);
                }

                for (const c of coins) {
                    if (!c.alive) continue;
                    ctx.fillStyle = '#0099ff';
                    ctx.beginPath();
                    ctx.arc(c.x, c.y, 8, 0, Math.PI * 2);
                    ctx.fill();
                }

                ctx.fillStyle = player.coyote > 0 && !player.grounded ? '#0099ff' : '#ffffff';
                ctx.fillRect(player.x, player.y, pw, ph);
            }
        };
    }

    // 3D Perspective Stage (right-handed Y-up X/Y/Z)
    const pillars = [
        { x: -180, y: 0, z: 220, sx: 80, sy: 70, sz: 80, color: '#202633' },
        { x: 170, y: 0, z: 260, sx: 90, sy: 120, sz: 90, color: '#252c3b' },
        { x: -190, y: 0, z: -160, sx: 90, sy: 55, sz: 90, color: '#1b202b' },
        { x: 160, y: 0, z: -180, sx: 110, sy: 90, sz: 110, color: '#222836' }
    ];
    const crystals = [
        { x: 0, y: 24, z: 160, alive: true },
        { x: -180, y: 95, z: 220, alive: true },
        { x: 170, y: 145, z: 260, alive: true },
        { x: 160, y: 115, z: -180, alive: true }
    ];
    const player = { x: 0, y: 0, z: -40, vx: 0, vy: 0, vz: 0, yaw: 0, grounded: true, coyote: 0, jumps: 1, dashing: false };
    const world = { gravity: 1200, moveSpeed: 240, jumpForce: 440, score: 0, time: 0 };
    const ph = 36;

    function project3D(wx, wy, wz, cam, w, h) {
        const dx = wx - cam.x;
        const dy = wy - cam.y;
        const dz = wz - cam.z;
        const cy = Math.cos(-cam.yaw);
        const sy = Math.sin(-cam.yaw);
        const rx = dx * cy - dz * sy;
        const rz = dx * sy + dz * cy;
        const cp = Math.cos(cam.pitch);
        const sp = Math.sin(cam.pitch);
        const ry = dy * cp - rz * sp;
        const fz = dy * sp + rz * cp;
        if (fz <= 12) return null;
        const fov = 420;
        const scale = fov / fz;
        return { sx: w / 2 + rx * scale, sy: h / 2 - ry * scale, depth: fz, scale };
    }

    function drawBox3D(ctx, cx, bottomY, cz, sx, sy, sz, cam, w, h, fillTop, fillSide, stroke) {
        const hx = sx / 2, hz = sz / 2;
        const pts = [
            project3D(cx - hx, bottomY, cz - hz, cam, w, h),
            project3D(cx + hx, bottomY, cz - hz, cam, w, h),
            project3D(cx + hx, bottomY, cz + hz, cam, w, h),
            project3D(cx - hx, bottomY, cz + hz, cam, w, h),
            project3D(cx - hx, bottomY + sy, cz - hz, cam, w, h),
            project3D(cx + hx, bottomY + sy, cz - hz, cam, w, h),
            project3D(cx + hx, bottomY + sy, cz + hz, cam, w, h),
            project3D(cx - hx, bottomY + sy, cz + hz, cam, w, h)
        ];
        if (pts.some(p => !p)) return;
        const faces = [
            { idx: [0, 1, 5, 4], color: fillSide },
            { idx: [1, 2, 6, 5], color: fillSide },
            { idx: [2, 3, 7, 6], color: fillSide },
            { idx: [3, 0, 4, 7], color: fillSide },
            { idx: [4, 5, 6, 7], color: fillTop }
        ];
        faces.sort((a, b) => {
            const da = (pts[a.idx[0]].depth + pts[a.idx[1]].depth + pts[a.idx[2]].depth + pts[a.idx[3]].depth) / 4;
            const db = (pts[b.idx[0]].depth + pts[b.idx[1]].depth + pts[b.idx[2]].depth + pts[b.idx[3]].depth) / 4;
            return db - da;
        });
        for (const f of faces) {
            ctx.beginPath();
            ctx.moveTo(pts[f.idx[0]].sx, pts[f.idx[0]].sy);
            for (let k = 1; k < 4; k++) ctx.lineTo(pts[f.idx[k]].sx, pts[f.idx[k]].sy);
            ctx.closePath();
            ctx.fillStyle = f.color;
            ctx.fill();
            ctx.strokeStyle = stroke;
            ctx.stroke();
        }
    }

    return {
        player, world, stateLabel: 'GROUNDED', telemetry: '',
        reset() {
            player.x = 0; player.y = 0; player.z = -40;
            player.vx = 0; player.vy = 0; player.vz = 0;
            player.yaw = 0; player.grounded = true; player.jumps = 1;
            world.score = 0;
            crystals.forEach(c => { c.alive = true; });
        },
        stepPhysics(dt) {
            world.time += dt;
            player.vy -= (world.gravity ?? 1200) * dt;
            player.x = Math.max(-420, Math.min(420, player.x + player.vx * dt));
            player.z = Math.max(-420, Math.min(420, player.z + player.vz * dt));
            const prevY = player.y;
            player.y += player.vy * dt;
            player.grounded = false;

            if (player.y <= 0) {
                player.y = 0;
                player.vy = 0;
                player.grounded = true;
            }
            for (const p of pillars) {
                const insideXZ = Math.abs(player.x - p.x) < p.sx / 2 + 12 && Math.abs(player.z - p.z) < p.sz / 2 + 12;
                if (insideXZ && player.vy <= 0 && prevY >= p.sy - 6 && player.y <= p.sy) {
                    player.y = p.sy;
                    player.vy = 0;
                    player.grounded = true;
                }
            }

            for (const c of crystals) {
                if (c.alive && Math.hypot(player.x - c.x, player.y + 18 - c.y, player.z - c.z) < 42) {
                    c.alive = false;
                    world.score += 1;
                }
            }
            if (crystals.every(c => !c.alive)) {
                crystals.forEach(c => { c.alive = true; });
            }

            const hSpd = Math.hypot(player.vx, player.vz);
            this.stateLabel = !player.grounded ? (player.vy > 0 ? '3D JUMP' : '3D FALL') : (hSpd > 10 ? '3D MOVE' : 'GROUNDED');
            this.telemetry = `XYZ(${player.x.toFixed(0)}, ${player.y.toFixed(0)}, ${player.z.toFixed(0)}) | Yaw: ${(player.yaw * 57.3).toFixed(0)}° | Cores: ${world.score}`;
        },
        render(ctx, w, h) {
            ctx.clearRect(0, 0, w, h);
            const cam = {
                x: player.x - Math.sin(player.yaw) * 320,
                y: player.y + 170,
                z: player.z - Math.cos(player.yaw) * 320,
                yaw: player.yaw,
                pitch: -0.34
            };

            // Perspective ground grid lines (-400..400)
            ctx.strokeStyle = 'rgba(255,255,255,0.08)';
            ctx.lineWidth = 1;
            for (let g = -400; g <= 400; g += 80) {
                const a = project3D(g, 0, -400, cam, w, h);
                const b = project3D(g, 0, 400, cam, w, h);
                if (a && b) { ctx.beginPath(); ctx.moveTo(a.sx, a.sy); ctx.lineTo(b.sx, b.sy); ctx.stroke(); }
                const c = project3D(-400, 0, g, cam, w, h);
                const d = project3D(400, 0, g, cam, w, h);
                if (c && d) { ctx.beginPath(); ctx.moveTo(c.sx, c.sy); ctx.lineTo(d.sx, d.sy); ctx.stroke(); }
            }

            const renderables = [
                ...pillars.map(p => ({ kind: 'pillar', obj: p, depth: Math.hypot(p.x - cam.x, p.z - cam.z) })),
                ...crystals.filter(c => c.alive).map(c => ({ kind: 'crystal', obj: c, depth: Math.hypot(c.x - cam.x, c.z - cam.z) })),
                { kind: 'player', obj: player, depth: Math.hypot(player.x - cam.x, player.z - cam.z) }
            ].sort((a, b) => b.depth - a.depth);

            for (const item of renderables) {
                if (item.kind === 'pillar') {
                    const p = item.obj;
                    drawBox3D(ctx, p.x, p.y, p.z, p.sx, p.sy, p.sz, cam, w, h, '#2c3446', p.color, 'rgba(255,255,255,0.22)');
                } else if (item.kind === 'crystal') {
                    const c = item.obj;
                    const bob = Math.sin(world.time * 4 + c.x) * 6;
                    const p = project3D(c.x, c.y + bob, c.z, cam, w, h);
                    if (p) {
                        const r = Math.max(5, 13 * p.scale);
                        ctx.fillStyle = '#0099ff';
                        ctx.beginPath();
                        ctx.moveTo(p.sx, p.sy - r);
                        ctx.lineTo(p.sx + r * 0.85, p.sy);
                        ctx.lineTo(p.sx, p.sy + r);
                        ctx.lineTo(p.sx - r * 0.85, p.sy);
                        ctx.closePath();
                        ctx.fill();
                    }
                } else {
                    const sh = project3D(player.x, 1, player.z, cam, w, h);
                    if (sh) {
                        ctx.fillStyle = 'rgba(0,0,0,0.45)';
                        ctx.beginPath();
                        ctx.ellipse(sh.sx, sh.sy, Math.max(8, 20 * sh.scale), Math.max(4, 10 * sh.scale), 0, 0, Math.PI * 2);
                        ctx.fill();
                    }
                    drawBox3D(ctx, player.x, player.y, player.z, 30, ph, 30, cam, w, h, '#ffffff', '#c7d2e6', '#0099ff');
                }
            }
        }
    };
}

export function mountSandbox(host) {
    const canvas = document.getElementById('sandbox-canvas');
    const editor = document.getElementById('sandbox-code-editor');
    const gutter = document.getElementById('sandbox-line-gutter');
    const consoleBox = document.getElementById('sandbox-console');
    const fileLabel = document.getElementById('sandbox-file-label');
    const langBadge = document.getElementById('sandbox-lang-badge');
    const modeBadge = document.getElementById('sandbox-mode-badge');
    const stateBadge = document.getElementById('sandbox-state-readout');
    const telemetryBox = document.getElementById('sandbox-telemetry-readout');
    const runBtn = document.getElementById('sandbox-run-btn');
    const resetBtn = document.getElementById('sandbox-reset-btn');
    const restartBtn = document.getElementById('sandbox-restart-btn');

    if (!(canvas instanceof HTMLCanvasElement) || !(editor instanceof HTMLTextAreaElement)) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    let currentMode = host.dataset.mode || 'topdown';
    let currentLang = host.dataset.lang || 'csharp';
    let currentPreset = 'starter';
    let stage = createSandboxStage(currentMode);
    let compiledProgram = compileSandboxProgram(editor.value);
    let runtimeErrored = false;

    const syncLineNumbers = () => {
        if (!gutter) return;
        const lines = editor.value.split('\n').length;
        gutter.textContent = Array.from({ length: lines }, (_, i) => String(i + 1)).join('\n');
        gutter.scrollTop = editor.scrollTop;
    };

    const setConsole = (text, status) => {
        if (!consoleBox) return;
        consoleBox.textContent = text;
        consoleBox.classList.remove('ok', 'error');
        if (status === 'ok' || status === 'error') consoleBox.classList.add(status);
    };

    const applySelectionUi = () => {
        host.querySelectorAll('[data-sandbox-mode]').forEach(btn => {
            const active = btn.getAttribute('data-sandbox-mode') === currentMode;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-pressed', String(active));
        });
        host.querySelectorAll('[data-sandbox-lang]').forEach(btn => {
            const active = btn.getAttribute('data-sandbox-lang') === currentLang;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-pressed', String(active));
        });
        host.querySelectorAll('[data-sandbox-preset]').forEach(btn => {
            const active = btn.getAttribute('data-sandbox-preset') === currentPreset;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-pressed', String(active));
        });
        const meta = SANDBOX_LANG_META[currentLang] || SANDBOX_LANG_META.csharp;
        if (fileLabel) fileLabel.textContent = meta.files[currentMode] || meta.files.topdown;
        if (langBadge) langBadge.textContent = meta.label;
        if (modeBadge) modeBadge.textContent = SANDBOX_MODE_LABELS[currentMode] || currentMode;
    };

    const loadTemplate = () => {
        editor.value = getSandboxTemplate(currentMode, currentLang, currentPreset);
        syncLineNumbers();
        compileAndRun();
    };

    const compileAndRun = () => {
        runtimeErrored = false;
        compiledProgram = compileSandboxProgram(editor.value);
        const meta = SANDBOX_LANG_META[currentLang] || SANDBOX_LANG_META.csharp;
        if (compiledProgram.ok) {
            setConsole(`✓ Running ${meta.label} (${SANDBOX_MODE_LABELS[currentMode]}) script at 60Hz (${compiledProgram.body.length} statements).`, 'ok');
        } else {
            setConsole(`✗ Syntax error — ${compiledProgram.error}`, 'error');
        }
    };

    const onHostClick = (e) => {
        const t = e.target;
        if (!(t instanceof Element)) return;
        const mBtn = t.closest('[data-sandbox-mode]');
        if (mBtn) {
            currentMode = mBtn.getAttribute('data-sandbox-mode') || 'topdown';
            stage = createSandboxStage(currentMode);
            applySelectionUi();
            loadTemplate();
            return;
        }
        const lBtn = t.closest('[data-sandbox-lang]');
        if (lBtn) {
            currentLang = lBtn.getAttribute('data-sandbox-lang') || 'csharp';
            applySelectionUi();
            loadTemplate();
            return;
        }
        const pBtn = t.closest('[data-sandbox-preset]');
        if (pBtn) {
            currentPreset = pBtn.getAttribute('data-sandbox-preset') || 'starter';
            applySelectionUi();
            loadTemplate();
        }
    };

    host.addEventListener('click', onHostClick);
    editor.addEventListener('input', syncLineNumbers);
    const onScroll = () => { if (gutter) gutter.scrollTop = editor.scrollTop; };
    editor.addEventListener('scroll', onScroll);
    const onEditorKeyDown = (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
            e.preventDefault();
            compileAndRun();
        }
    };
    editor.addEventListener('keydown', onEditorKeyDown);
    runBtn?.addEventListener('click', compileAndRun);
    resetBtn?.addEventListener('click', loadTemplate);
    const onRestart = () => stage.reset();
    restartBtn?.addEventListener('click', onRestart);

    const resize = () => {
        const rect = canvas.getBoundingClientRect();
        const dpr = Math.min(window.devicePixelRatio || 1, 2);
        canvas.width = Math.max(320, Math.floor(rect.width * dpr));
        canvas.height = Math.max(240, Math.floor(rect.height * dpr));
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    };
    resize();

    const keys = new Set();
    const virtualKeys = new Set();
    const justPressed = new Set();
    const justReleased = new Set();

    const onKeyDown = (e) => {
        const tag = document.activeElement?.tagName;
        if (tag === 'TEXTAREA' || tag === 'INPUT') return;
        const k = e.key.toLowerCase();
        if (['arrowup', 'arrowdown', 'arrowleft', 'arrowright', ' '].includes(k)) e.preventDefault();
        if (!keys.has(k)) justPressed.add(k);
        keys.add(k);
    };
    const onKeyUp = (e) => {
        const k = e.key.toLowerCase();
        keys.delete(k);
        justReleased.add(k);
    };

    window.addEventListener('keydown', onKeyDown);
    window.addEventListener('keyup', onKeyUp);
    window.addEventListener('resize', resize);

    const vkeyCleanups = [];
    host.querySelectorAll('[data-sandbox-vkey]').forEach((btn) => {
        if (!(btn instanceof HTMLElement)) return;
        const vk = btn.dataset.sandboxVkey;
        if (!vk) return;
        const down = (ev) => { ev.preventDefault(); if (!virtualKeys.has(vk)) justPressed.add(vk); virtualKeys.add(vk); };
        const up = (ev) => { ev.preventDefault(); virtualKeys.delete(vk); justReleased.add(vk); };
        btn.addEventListener('pointerdown', down);
        btn.addEventListener('pointerup', up);
        btn.addEventListener('pointerleave', up);
        vkeyCleanups.push(() => {
            btn.removeEventListener('pointerdown', down);
            btn.removeEventListener('pointerup', up);
            btn.removeEventListener('pointerleave', up);
        });
    });

    const isDown = (k) => {
        const norm = k === 'space' ? ' ' : k;
        return keys.has(norm) || virtualKeys.has(norm);
    };

    applySelectionUi();
    loadTemplate();

    let rafId = 0;
    let lastTime = performance.now();

    const loop = (now) => {
        const dt = Math.min((now - lastTime) / 1000, 0.05);
        lastTime = now;
        const w = canvas.getBoundingClientRect().width || 640;
        const h = canvas.getBoundingClientRect().height || 400;

        if (compiledProgram.ok && !runtimeErrored) {
            const logs = [];
            try {
                executeSandboxAst(compiledProgram.body, {
                    dt,
                    player: stage.player,
                    world: stage.world,
                    locals: {},
                    input: { isDown, justPressed, justReleased },
                    logs
                });
                if (logs.length > 0 && consoleBox) {
                    const meta = SANDBOX_LANG_META[currentLang] || SANDBOX_LANG_META.csharp;
                    setConsole(`✓ ${meta.label} (${SANDBOX_MODE_LABELS[currentMode]}): ${logs[logs.length - 1]}`, 'ok');
                }
            } catch (err) {
                runtimeErrored = true;
                setConsole(`✗ Runtime error — ${err instanceof Error ? err.message : String(err)}`, 'error');
            }
        }

        stage.stepPhysics(dt, w, h);
        stage.render(ctx, w, h);

        if (stateBadge) stateBadge.textContent = stage.stateLabel;
        if (telemetryBox) telemetryBox.textContent = stage.telemetry;

        justPressed.clear();
        justReleased.clear();
        rafId = requestAnimationFrame(loop);
    };

    rafId = requestAnimationFrame(loop);

    activeSandboxCleanup = () => {
        cancelAnimationFrame(rafId);
        host.removeEventListener('click', onHostClick);
        editor.removeEventListener('input', syncLineNumbers);
        editor.removeEventListener('scroll', onScroll);
        editor.removeEventListener('keydown', onEditorKeyDown);
        runBtn?.removeEventListener('click', compileAndRun);
        resetBtn?.removeEventListener('click', loadTemplate);
        restartBtn?.removeEventListener('click', onRestart);
        window.removeEventListener('keydown', onKeyDown);
        window.removeEventListener('keyup', onKeyUp);
        window.removeEventListener('resize', resize);
        vkeyCleanups.forEach(fn => fn());
    };
}
