import { dotnet } from './_framework/dotnet.js';
const canvas = document.querySelector('canvas');
const start = document.querySelector('button');
// save-v1 is the first release's key, still read once to bring its best score along.
const key = name => 'bunrun.' + name.replace('save-v', 'save.v');
try {
    const runtime = await dotnet.create();
    dotnet.instance.Module.canvas = canvas;
    runtime.setModuleImports('storage', {
        read(name) { try { return localStorage.getItem(key(name)) || ''; } catch { return ''; } },
        write(name, data) { try { localStorage.setItem(key(name), data); return true; } catch { return false; } }
    });
    const { Game } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    start.textContent = 'Play Bun Run';
    start.disabled = false;
    start.onclick = async () => {
        start.hidden = true;
        canvas.focus({ preventScroll: true });
        await runtime.runMain();
        const stage = document.querySelector('#stage');
        let dirty = true, density = 0, width = 0, height = 0;
        const invalidate = () => { dirty = true; };
        new ResizeObserver(invalidate).observe(stage);
        document.addEventListener('fullscreenchange', invalidate);
        window.addEventListener('resize', invalidate);
        const tick = () => {
            if (dirty || density !== window.devicePixelRatio) {
                dirty = false;
                density = window.devicePixelRatio || 1;
                // Match the iframe in device pixels, up to a 4K-wide framebuffer.
                const rect = stage.getBoundingClientRect();
                const scale = Math.min(density, 3840 / rect.width);
                width = Math.max(1, Math.round(rect.width * scale));
                height = Math.max(1, Math.round(rect.height * scale));
            }
            if (canvas.style.width || canvas.style.height) {
                canvas.style.removeProperty('width');
                canvas.style.removeProperty('height');
            }
            Game.Tick(width, height);
            requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
    };
    canvas.addEventListener('contextmenu', e => e.preventDefault());
    window.addEventListener('keydown', e => {
        if (start.hidden && ['Space','ArrowDown','ArrowUp','ArrowLeft','ArrowRight','Tab','Backspace'].includes(e.code)) e.preventDefault();
    });
} catch (error) {
    start.textContent = 'Loading failed. Reload to try again.';
    console.error(error);
}
