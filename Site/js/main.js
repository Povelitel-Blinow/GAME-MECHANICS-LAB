import { createInput } from './input.js?v=2';
import { createMechanicsUI } from './mechanics-ui.js?v=2';
import { startNavigation } from './navigation.js';
import { createBridge } from './unity-bridge.js';

const lab = document.querySelector('#lab');
const gameControls = document.querySelector('#game-controls');
const parameterControls = document.querySelector('#parameter-controls');
const canvas = document.querySelector('#unity-canvas');
const message = document.querySelector('#game-message');
const status = document.querySelector('#game-status');
const progress = document.querySelector('#game-progress');
const retry = document.querySelector('#retry-button');
const experiment = document.querySelector('#experiment');
const metrics = document.querySelector('#metrics');

let mechanic;
let pageVersion = 0;
let ready = false;
let loadTimeout;

const bridge = createBridge(canvas, {
  parameters(data) {
    if (data.mechanic !== mechanic) return;

    clearTimeout(loadTimeout);
    ui.showParameters(data.parameters);
    ready = true;
    gameControls.disabled = false;
    parameterControls.disabled = false;
    metrics.hidden = false;
    message.hidden = true;
    updateActivity();
  },
  parameterChanged(data) {
    if (ready && data.mechanic === mechanic) ui.updateParameter(data.id, data.value);
  },
  metrics(data) {
    if (data.mechanic === mechanic) ui.showMetrics(data.metrics);
  },
  progress(value) {
    if (mechanic && !ready) progress.value = value;
  }
});

const input = createInput(gameControls, bridge.send, restartDemo);
const ui = createMechanicsUI({
  panel: document.querySelector('#parameters'),
  metrics
}, bridge.setParameter);

function showStatus(text, { loading = false, canRetry = false } = {}) {
  status.textContent = text;
  message.hidden = false;
  progress.hidden = !loading;
  retry.hidden = !canRetry;
}

function updateActivity() {
  const active = ready && !document.hidden;
  input.setEnabled(active);
  bridge.send('SetDemoActive', Number(active));
}

function restartDemo() {
  if (!ready || document.hidden) return;
  input.reset();
  bridge.send('RestartDemo');
}

async function activatePage(page) {
  const version = ++pageVersion;
  const nextMechanic = page.dataset.mechanic;
  clearTimeout(loadTimeout);
  ready = false;
  updateActivity();
  mechanic = nextMechanic;
  lab.hidden = !mechanic;
  if (!mechanic) return;

  for (const button of gameControls.querySelectorAll('[data-action]')) {
    const action = button.dataset.action;
    button.hidden = (action === 'jump' && mechanic === 'movement') ||
      (action === 'dash' && mechanic !== 'dash' && mechanic !== 'polish');
  }
  gameControls.disabled = true;
  parameterControls.disabled = true;
  metrics.hidden = true;
  experiment.replaceChildren(page.querySelector('#experiment-template').content.cloneNode(true));
  ui.enter(mechanic);
  progress.value = 0;
  showStatus('Загрузка Unity…', { loading: true });

  try {
    await bridge.connect();
    if (version !== pageVersion) return;

    showStatus('Подготовка площадки…');
    loadTimeout = setTimeout(() => {
      showStatus('Не удалось подготовить площадку.', { canRetry: true });
    }, 8000);
    bridge.send('LoadMechanic', mechanic);
  } catch (error) {
    if (version !== pageVersion) return;

    clearTimeout(loadTimeout);
    console.error(error);
    showStatus('Не удалось запустить Unity.', { canRetry: true });
  }
}

retry.addEventListener('click', () => activatePage(document.querySelector('#page')));
document.querySelector('#reset-button').addEventListener('click', () => {
  ui.clearSaved();
  bridge.send('ResetParameters');
});
document.querySelector('#restart-button').addEventListener('click', () => {
  restartDemo();
  canvas.focus({ preventScroll: true });
});
document.addEventListener('visibilitychange', updateActivity);
startNavigation(activatePage);
activatePage(document.querySelector('#page'));
