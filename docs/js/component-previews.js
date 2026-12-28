// Replaces static preview bodies with the .NET 10 WASM + xterm.js TermBlade preview app.
document.addEventListener('DOMContentLoaded', async () => {
  let wasmAvailable = false;
  try {
    const response = await fetch('wasm/index.html', { method: 'HEAD' });
    wasmAvailable = response.ok;
  } catch {
    wasmAvailable = false;
  }

  if (!wasmAvailable) return;

  // Keep the static example for distant sections. Each iframe owns a WASM runtime.
  const observer = new IntersectionObserver(entries => {
    for (const { target: preview, isIntersecting } of entries) {
      const body = preview.querySelector('.terminal-body');
      const title = preview.querySelector('.terminal-title');
      if (!body || !title) continue;

      if (!isIntersecting) {
        body.querySelector('iframe')?.remove();
        preview.classList.remove('component-preview-live');
        continue;
      }

      const component = title.textContent.trim().replace(/-preview$/, '');
      if (!component || body.querySelector('iframe')) continue;
      const iframe = document.createElement('iframe');
      iframe.className = 'component-preview-frame';
      iframe.title = component + ' TermBlade preview';
      iframe.src = 'wasm/?preview=' + encodeURIComponent(component);
      body.appendChild(iframe);
      preview.classList.add('component-preview-live');
    }
  }, { rootMargin: '400px 0px' });
  document.querySelectorAll('.component-preview').forEach(preview => observer.observe(preview));
});
