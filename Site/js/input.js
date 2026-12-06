const keyboard = {
  KeyA: 'left', ArrowLeft: 'left',
  KeyD: 'right', ArrowRight: 'right',
  Space: 'jump', ShiftLeft: 'dash', ShiftRight: 'dash'
};

export function createInput(container, send, restart) {
  const buttons = [...container.querySelectorAll('[data-action]')];
  const sources = new Map();
  let enabled = false;
  let movement = 0;
  let jump = false;

  function isHeld(action) {
    return [...sources.values()].includes(action);
  }

  function sync() {
    const nextMovement = Number(isHeld('right')) - Number(isHeld('left'));
    const nextJump = isHeld('jump');
    if (nextMovement !== movement) send('SetMovement', nextMovement);
    if (nextJump !== jump) send('SetJumpHeld', Number(nextJump));
    movement = nextMovement;
    jump = nextJump;
    buttons.forEach(button => button.classList.toggle('is-held', isHeld(button.dataset.action)));
  }

  function press(source, action) {
    if (!enabled || sources.has(source) || !buttons.some(button => button.dataset.action === action && !button.hidden)) return false;

    const firstPress = !isHeld(action);
    sources.set(source, action);
    if (action === 'dash' && firstPress) send('Dash');
    sync();
    return true;
  }

  function release(source) {
    if (!sources.delete(source)) return false;
    sync();
    return true;
  }

  function reset() {
    sources.clear();
    sync();
    send('ResetInput');
  }

  for (const button of buttons) {
    button.addEventListener('pointerdown', event => {
      if (event.button !== 0) return;
      if (press(event.pointerId, button.dataset.action)) {
        event.preventDefault();
        button.setPointerCapture(event.pointerId);
      }
    });
    for (const name of ['pointerup', 'pointercancel', 'lostpointercapture']) {
      button.addEventListener(name, event => release(event.pointerId));
    }
    button.addEventListener('click', event => {
      // Assistive technology can activate a button without a pointer or a keydown.
      if (event.detail === 0 && press(button, button.dataset.action)) release(button);
    });
  }

  window.addEventListener('keydown', event => {
    if (!enabled || event.defaultPrevented || event.ctrlKey || event.altKey || event.metaKey) return;

    if (event.code === 'KeyR') {
      const editor = event.target.closest?.('textarea, [contenteditable], input:not([type="range"]):not([type="checkbox"])');
      if (!editor) {
        event.preventDefault();
        if (!event.repeat) restart();
      }
      return;
    }

    const focusedButton = event.target.closest?.('[data-action]');
    const isButtonKey = event.code === 'Space' || event.code === 'Enter';
    const interactive = event.target.closest?.('a, button, input, select, summary, textarea, [contenteditable]');
    if (interactive && !focusedButton) return;

    const action = focusedButton && isButtonKey ? focusedButton.dataset.action : keyboard[event.code];
    if (!action) return;
    if (sources.has(event.code) || (!event.repeat && press(event.code, action))) event.preventDefault();
  }, { capture: true });

  window.addEventListener('keyup', event => {
    if (release(event.code)) event.preventDefault();
  });
  window.addEventListener('blur', reset);
  window.addEventListener('pagehide', reset);

  return {
    setEnabled(value) {
      enabled = value;
      if (!value) reset();
    },
    reset
  };
}
