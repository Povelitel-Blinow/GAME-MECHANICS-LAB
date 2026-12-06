const metricsByMechanic = {
  movement: ['speed', 'accelerationTime'],
  jump: ['jumpHeight', 'airTime'],
  dash: ['dashDistance'],
  polish: ['speed', 'accelerationTime', 'jumpHeight', 'airTime', 'dashDistance']
};

const metricLabels = {
  speed: ['Текущая скорость', 'ед./с'],
  accelerationTime: ['Время разгона', 'с'],
  jumpHeight: ['Высота прыжка', 'ед.'],
  airTime: ['Время в воздухе', 'с'],
  dashDistance: ['Дистанция рывка', 'ед.']
};

const numberFormat = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 });

function format(value, unit) {
  return numberFormat.format(value) + (unit === '°' ? unit : ' ' + unit);
}

function readSaved(key) {
  try {
    const values = JSON.parse(localStorage.getItem(key));
    if (values && typeof values === 'object' && !Array.isArray(values)) return values;
  } catch {
    // The controls are still usable when storage is unavailable.
  }
  return {};
}

function writeSaved(key, values) {
  try {
    if (Object.keys(values).length) localStorage.setItem(key, JSON.stringify(values));
    else localStorage.removeItem(key);
  } catch {
    // The current Unity settings already contain the change.
  }
}

function isValid(parameter, value) {
  if (parameter.type === 'bool') return typeof value === 'boolean';
  return typeof value === 'number' && Number.isFinite(value) &&
    value >= parameter.min && value <= parameter.max;
}

function setControl({ parameter, input, output }, value) {
  if (parameter.type === 'bool') {
    input.checked = value;
  } else {
    input.value = value;
    output.value = format(value, parameter.unit);
  }
}

function createControl(parameter) {
  const row = document.createElement('div');
  row.className = 'parameter';
  const input = document.createElement('input');
  input.id = 'parameter-' + parameter.id;
  input.dataset.parameter = parameter.id;
  const label = document.createElement('label');
  label.htmlFor = input.id;
  label.textContent = parameter.name;

  let output;
  if (parameter.type === 'bool') {
    input.type = 'checkbox';
    label.className = 'parameter-toggle';
    label.prepend(input);
    row.append(label);
  } else {
    input.type = 'range';
    input.min = parameter.min;
    input.max = parameter.max;
    input.step = parameter.step;
    output = document.createElement('output');
    output.setAttribute('for', input.id);
    const heading = document.createElement('div');
    heading.className = 'parameter-heading';
    heading.append(label, output);
    row.append(heading, input);
  }

  const control = { parameter, row, input, output };
  setControl(control, parameter.value);
  return control;
}

export function createMechanicsUI({ panel, metrics }, sendParameter) {
  const controls = new Map();
  const metricValues = new Map();
  let mechanic;
  let storageKey;
  let saved;

  panel.addEventListener('input', ({ target }) => {
    const control = controls.get(target.dataset.parameter);
    if (!control) return;

    const { parameter, input, output } = control;
    const value = parameter.type === 'bool' ? input.checked : input.valueAsNumber;
    if (!isValid(parameter, value)) return;
    if (output) output.value = format(value, parameter.unit);
    sendParameter(mechanic, parameter.id, value);
  });

  return {
    enter(nextMechanic) {
      mechanic = nextMechanic;
      storageKey = 'game-mechanics-lab:' + mechanic;
      saved = readSaved(storageKey);
      controls.clear();
      metricValues.clear();
      panel.replaceChildren();
      metrics.replaceChildren();

      for (const id of metricsByMechanic[mechanic]) {
        const row = document.createElement('div');
        const title = document.createElement('dt');
        const value = document.createElement('dd');
        title.textContent = metricLabels[id][0];
        value.textContent = '—';
        row.append(title, value);
        metrics.append(row);
        metricValues.set(id, value);
      }
    },
    showParameters(parameters) {
      if (controls.size) {
        for (const parameter of parameters) {
          const control = controls.get(parameter.id);
          if (control) setControl(control, parameter.value);
        }
        return;
      }

      const groups = new Map();
      for (const parameter of parameters) {
        // Older WebGL builds can still advertise the removed comparison player.
        if (parameter.id === 'ghostEnabled') continue;

        if (parameter.type === 'number') {
          for (const field of ['min', 'max', 'step', 'value', 'defaultValue']) {
            parameter[field] = Number(parameter[field].toFixed(4));
          }
        }
        if (!groups.has(parameter.group)) {
          const group = document.createElement('details');
          group.className = 'parameter-group';
          group.open = mechanic !== 'polish';
          const title = document.createElement('summary');
          title.textContent = parameter.group;
          group.append(title);
          panel.append(group);
          groups.set(parameter.group, group);
        }
        const control = createControl(parameter);
        controls.set(parameter.id, control);
        groups.get(parameter.group).append(control.row);
      }

      for (const [id, value] of Object.entries(saved)) {
        const control = controls.get(id);
        if (control && isValid(control.parameter, value)) sendParameter(mechanic, id, value);
        else delete saved[id];
      }
      writeSaved(storageKey, saved);
    },
    updateParameter(id, value) {
      const control = controls.get(id);
      if (!control) return;
      if (typeof value === 'number') value = Number(value.toFixed(4));
      setControl(control, value);
      if (value === control.parameter.defaultValue) delete saved[id];
      else saved[id] = value;
      writeSaved(storageKey, saved);
    },
    clearSaved() {
      saved = {};
      writeSaved(storageKey, saved);
    },
    showMetrics(values) {
      metricValues.forEach((element, id) => {
        const value = values[id];
        const text = Number.isFinite(value) && value >= 0 ? format(value, metricLabels[id][1]) : '—';
        if (element.textContent !== text) element.textContent = text;
      });
    }
  };
}
