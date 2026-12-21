import { dotnet } from './_framework/dotnet.js';
const canvas = document.querySelector('canvas');
const start = document.querySelector('button');
const key = 'bunrun.save.v1';
try {
    const runtime = await dotnet.create();
    dotnet.instance.Module.canvas = canvas;
    runtime.setModuleImports('storage', {
        read() { try { return localStorage.getItem(key) || ''; } catch { return ''; } },
        write(data) { try { localStorage.setItem(key, data); return true; } catch { return false; } }
    });
    const { Game } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    start.textContent = 'Play Bun Run';
    start.disabled = false;
    start.onclick = async () => {
        start.hidden = true;
        canvas.focus();
        await runtime.runMain();
        const tick = () => { Game.Tick(); requestAnimationFrame(tick); };
        requestAnimationFrame(tick);
    };
    window.addEventListener('keydown', e => {
        if (start.hidden && ['Space','ArrowDown','ArrowUp','ArrowLeft','ArrowRight'].includes(e.code)) e.preventDefault();
    });
} catch (error) {
    start.textContent = 'Loading failed. Reload to try again.';
    console.error(error);
}
