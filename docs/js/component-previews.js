// Only a requested demo allocates a WebAssembly runtime.
document.addEventListener('DOMContentLoaded', async () => {
  if (typeof WebAssembly === 'undefined' || location.protocol === 'file:') return;
  let wasmAvailable = false;
  try {
    const response = await fetch('wasm/index.html', { method: 'HEAD' });
    wasmAvailable = response.ok;
  } catch {
    wasmAvailable = false;
  }

  if (!wasmAvailable) return;

  let active;
  function stop() {
    if (!active) return;
    clearTimeout(active.timeout);
    active.frame.remove();
    active.preview.classList.remove('component-preview-live');
    active.button.textContent = 'Run in terminal';
    active.button.setAttribute('aria-expanded', 'false');
    active = undefined;
  }

  window.addEventListener('message', event => {
    if (!active || event.origin !== location.origin || event.source !== active.frame.contentWindow
        || event.data?.type !== 'termblade:ready') return;
    clearTimeout(active.timeout);
    active.button.textContent = 'Stop';
    active.preview.classList.add('component-preview-live');
    active.frame.style.visibility = 'visible';
  });

  for (const preview of document.querySelectorAll('.component-preview')) {
    const body = preview.querySelector('.terminal-body');
    const bar = preview.querySelector('.terminal-bar');
    const component = preview.closest('section').querySelector('h2').textContent.trim();
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'run-preview';
    button.textContent = 'Run in terminal';
    button.setAttribute('aria-expanded', 'false');
    bar.append(button);
    button.addEventListener('click', () => {
      const wasOpen = active?.preview === preview;
      stop();
      if (wasOpen) return;
      const frame = document.createElement('iframe');
      frame.className = 'component-preview-frame';
      frame.title = component + ' terminal';
      frame.src = 'wasm/?app=' + encodeURIComponent(component);
      frame.style.visibility = 'hidden';
      button.textContent = 'Cancel loading';
      button.setAttribute('aria-expanded', 'true');
      active = { preview, frame, button, timeout: setTimeout(() => {
        stop();
        button.textContent = 'Retry terminal';
      }, 30000) };
      body.append(frame);
    });
  }
});
