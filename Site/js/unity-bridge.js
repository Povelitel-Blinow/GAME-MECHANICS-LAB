const build = new URL('../unity/Build/lab', import.meta.url).href;

function loadScript() {
  if (typeof window.createUnityInstance === 'function') return Promise.resolve();

  return new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = build + '.loader.js';
    script.onload = resolve;
    script.onerror = () => {
      script.remove();
      reject(new Error('Загрузчик Unity недоступен'));
    };
    document.head.append(script);
  });
}

export function createBridge(canvas, callbacks) {
  let instance;
  let pending;
  let onReady;

  window.onUnityReady = () => onReady?.();
  // A callback can arrive from inside SendMessage. Handle it once Unity returns.
  window.onUnityParameters = data => queueMicrotask(() => callbacks.parameters(data));
  window.onUnityParameterChanged = data => queueMicrotask(() => callbacks.parameterChanged(data));
  window.onUnityMetrics = data => queueMicrotask(() => callbacks.metrics(data));

  async function start() {
    const ready = new Promise(resolve => { onReady = resolve; });
    let unity;
    let timer;
    try {
      await loadScript();
      unity = await window.createUnityInstance(canvas, {
        dataUrl: build + '.data.unityweb',
        frameworkUrl: build + '.framework.js.unityweb',
        codeUrl: build + '.wasm.unityweb',
        companyName: 'Game Mechanics Lab',
        productName: 'Game Mechanics Lab',
        productVersion: '1.0',
        devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2),
        showBanner(message, type) {
          if (type === 'error') console.error(message);
          else console.warn(message);
        }
      }, callbacks.progress);

      await Promise.race([
        ready,
        new Promise((_, reject) => {
          timer = setTimeout(() => reject(new Error('Unity не подтвердил готовность')), 12000);
        })
      ]);
      instance = unity;
    } catch (error) {
      if (unity) await unity.Quit();
      throw error;
    } finally {
      clearTimeout(timer);
      onReady = null;
    }
  }

  return {
    connect() {
      if (instance) return Promise.resolve();
      pending ??= start().finally(() => { pending = null; });
      return pending;
    },
    send(method, value) {
      if (value === undefined) instance?.SendMessage('WebBridge', method);
      else instance?.SendMessage('WebBridge', method, value);
    },
    setParameter(mechanic, id, value) {
      instance?.SendMessage('WebBridge', 'SetParameter', JSON.stringify({ mechanic, id, value }));
    }
  };
}
