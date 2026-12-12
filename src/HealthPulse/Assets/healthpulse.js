(() => {
  const root = document.querySelector('main');
  const statusUrl = root.dataset.statusUrl;
  const monitorList = document.getElementById('monitor-list');
  const detail = document.getElementById('monitor-detail');
  const summary = document.getElementById('summary');
  const lastCheck = document.getElementById('last-check');
  const loading = document.getElementById('initial-loading');
  const dashboard = document.getElementById('dashboard-content');
  const refreshInput = document.getElementById('refresh-seconds');
  const changeRefresh = document.getElementById('change-refresh');
  const search = document.getElementById('monitor-search');
  const { t, locale, label } = window.HealthPulseI18n;
  const historyKey = 'healthpulse-history-v2';
  const samplesKey = 'healthpulse-samples-v1';
  const historyCutoffMs = 7 * 24 * 60 * 60 * 1000;
  const labels = { healthy: t('healthy'), degraded: t('degraded'),
    unhealthy: t('unhealthy'), unknown: t('unknown') };
  let history = load(historyKey, []);
  let samples = load(samplesKey, {});
  let monitors = [];
  let categoryOrder = [];
  let selectedKey = null;
  let selectedHistoryAt = null;
  let historyTrigger = null;
  const historyDialog = document.createElement('dialog');
  historyDialog.id = 'status-change-dialog';
  historyDialog.className = 'status-change-dialog';
  historyDialog.setAttribute('aria-labelledby', 'status-change-dialog-title');
  document.body.appendChild(historyDialog);
  historyDialog.addEventListener('close', () => {
    const activeHistoryAt = selectedHistoryAt;
    selectedHistoryAt = null;
    document.querySelectorAll('.history-event-button.selected').forEach(button => {
      button.classList.remove('selected');
      button.setAttribute('aria-pressed', 'false');
    });
    const currentTrigger = Array.from(document.querySelectorAll('.history-event-button'))
      .find(button => button.dataset.historyAt === String(activeHistoryAt));
    if (historyTrigger?.isConnected) historyTrigger.focus();
    else if (currentTrigger) currentTrigger.focus();
    else document.querySelector('.monitor-item.selected')?.focus();
    historyTrigger = null;
  });
  historyDialog.addEventListener('click', event => {
    if (event.target !== historyDialog) return;
    const bounds = historyDialog.getBoundingClientRect();
    if (event.clientX < bounds.left || event.clientX > bounds.right ||
        event.clientY < bounds.top || event.clientY > bounds.bottom) historyDialog.close();
  });
  const expandedGroups = new Map();
  let refreshSeconds = 30;
  let refreshTimer;
  let checking = false;

  function load(key, fallback) {
    try {
      const value = JSON.parse(localStorage.getItem(key) || 'null');
      return value && typeof value === 'object' ? value : fallback;
    } catch (error) {
      return fallback;
    }
  }

  function save(key, value) {
    try {
      localStorage.setItem(key, JSON.stringify(value));
    } catch (error) {
      // Live results remain available when browser storage is full or disabled.
    }
  }

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }

  function statusBadge(state, label) {
    return element('span', `badge ${state}`, label || labels[state] || t('unknownStatus'));
  }

  function providerHealth(provider) {
    if (provider.connection === 'available') return ['healthy', 'connectionVerified'];
    if (provider.connection === 'unavailable') return ['unhealthy', 'connectionUnavailable'];
    if (provider.configuration === 'present') return ['degraded', 'connectionUnverified'];
    if (provider.configuration === 'not_configured') return ['unknown', 'settingsMissing'];
    return ['unknown', 'tenantConfiguration'];
  }

  function remember(monitor, now) {
    const previousSamples = Array.isArray(samples[monitor.key]) ? samples[monitor.key] : [];
    const previous = previousSamples[previousSamples.length - 1];
    if (previous && previous.state !== monitor.state) {
      history.unshift({ at: now, key: monitor.key, name: monitor.rawName,
        previousState: previous.state, state: monitor.state, duration: monitor.duration,
        description: monitor.description, exception: monitor.exception || null,
        data: monitor.data || {},
        descriptionKey: monitor.descriptionKey });
    }
    previousSamples.push({ at: now, state: monitor.state, duration: monitor.duration,
      description: monitor.description, exception: monitor.exception || null,
      data: monitor.data || {}, descriptionKey: monitor.descriptionKey });
    samples[monitor.key] = previousSamples.slice(-30);
  }

  function sampleBars(monitor, detailed = false) {
    const bars = element('div', 'sample-bars');
    bars.setAttribute('aria-label', t('lastChecksObserved'));
    const recent = Array.isArray(samples[monitor.key]) ? samples[monitor.key] : [];
    for (let index = 0; index < 30; index += 1) {
      const sample = recent[index - (30 - recent.length)];
      const bar = element(sample && detailed ? 'button' : 'span', `sample-bar ${sample ? sample.state : 'empty'}`);
      if (sample && detailed) {
        bar.type = 'button';
        bar.setAttribute('aria-haspopup', 'dialog');
        bar.setAttribute('aria-controls', 'status-change-dialog');
        bar.addEventListener('click', () => showMeasurement(sample, bar, monitor));
        const date = new Date(sample.at).toLocaleString(locale);
        const duration = Number.isFinite(sample.duration) ? `${sample.duration} ms` : t('notMeasured');
        bar.setAttribute('aria-label', `${labels[sample.state]} · ${date} · ${duration}`);
        const tooltip = element('span', 'sample-tooltip');
        const heading = element('span', 'tooltip-heading');
        heading.append(element('strong', '', t('check')), statusBadge(sample.state));
        tooltip.append(heading, element('span', '', date),
          element('span', '', `${t('responseTime')} : ${duration}`));
        if (sample.description) tooltip.appendChild(element('span', 'sample-tooltip-description', sample.description));
        bar.appendChild(tooltip);
      } else {
        bar.title = sample ? `${new Date(sample.at).toLocaleString(locale)} — ${labels[sample.state]}` :
          t('noMeasurement');
      }
      bars.appendChild(bar);
    }
    return bars;
  }

  function renderList() {
    const query = search.value.trim().toLocaleLowerCase(locale);
    monitorList.replaceChildren();
    const matches = monitor => monitor.name.toLocaleLowerCase(locale).includes(query);
    const appendItem = (container, monitor) => {
      const button = element('button', `monitor-item ${monitor.key === selectedKey ? 'selected' : ''}`);
      button.type = 'button';
      button.setAttribute('aria-current', monitor.key === selectedKey ? 'true' : 'false');
      const top = element('span', 'monitor-item-top');
      top.append(element('span', `status-dot ${monitor.state}`),
        element('span', 'monitor-name', monitor.name));
      button.appendChild(top);
      button.appendChild(sampleBars(monitor));
      button.addEventListener('click', () => {
        selectedKey = monitor.key;
        selectedHistoryAt = null;
        renderList();
        renderDetail();
        detail.scrollIntoView({ block: 'start', behavior: 'smooth' });
      });
      container.appendChild(button);
    };
    const appendGroup = (key, heading, items) => {
      if (!items.length) return;
      const group = element('details', 'monitor-group');
      group.open = expandedGroups.get(key) ?? true;
      group.addEventListener('toggle', () => expandedGroups.set(key, group.open));
      const healthy = items.filter(monitor => monitor.state === 'healthy').length;
      const title = element('summary', 'group-heading');
      title.append(element('strong', '', heading),
        element('span', '', t('healthyCount', { healthy, total: items.length })));
      group.appendChild(title);
      items.forEach(monitor => appendItem(group, monitor));
      monitorList.appendChild(group);
    };

    const checks = monitors.filter(monitor => monitor.kind === 'check');
    const seenCategories = new Set();
    const categories = categoryOrder.concat(checks.flatMap(monitor => monitor.categories))
      .filter(category => {
      const key = category.toLocaleLowerCase(locale);
      if (seenCategories.has(key)) return false;
      seenCategories.add(key);
      return true;
      });
    for (const category of categories) {
      appendGroup(`category:${category}`, label('categories', category),
        checks.filter(monitor => monitor.categories.some(tag =>
          tag.toLocaleLowerCase(locale) === category.toLocaleLowerCase(locale)) && matches(monitor)));
    }
    appendGroup('provider', t('externalServices'),
      monitors.filter(monitor => monitor.kind === 'provider' && matches(monitor)));
    const ungrouped = checks.filter(monitor => !monitor.categories.length && matches(monitor));
    if (ungrouped.length) {
      const lastGroup = monitorList.lastElementChild;
      if (lastGroup?.classList.contains('monitor-group')) {
        lastGroup.classList.add('before-uncategorized');
      }
      const list = element('div', monitorList.childElementCount
        ? 'uncategorized-checks with-separator' : 'uncategorized-checks');
      ungrouped.forEach(monitor => appendItem(list, monitor));
      monitorList.appendChild(list);
    }
  }

  function metric(label, value) {
    const card = element('div', 'metric');
    card.append(element('span', 'metric-label', label), element('strong', '', value));
    return card;
  }

  function renderChart(monitor) {
    if (monitor.kind !== 'check') return null;
    const points = (samples[monitor.key] || []).filter(item =>
      Number.isFinite(item.duration));
    if (points.length < 2) return null;
    const section = element('section', 'chart-panel');
    section.appendChild(element('h3', '', t('responseTime')));
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    svg.setAttribute('viewBox', '0 0 640 190');
    svg.setAttribute('role', 'group');
    svg.setAttribute('aria-label', t('responseTimeChart', { count: points.length }));
    const create = (tag, attributes) => {
      const node = document.createElementNS('http://www.w3.org/2000/svg', tag);
      for (const [name, value] of Object.entries(attributes)) node.setAttribute(name, String(value));
      svg.appendChild(node);
      return node;
    };
    const maximum = Math.ceil(Math.max(5, ...points.map(item => item.duration)) * 1.2);
    const x = index => 42 + index * 588 / (points.length - 1);
    const y = duration => 150 - duration * 128 / maximum;
    for (let index = 0; index <= 4; index += 1) {
      const value = maximum * index / 4;
      const height = y(value);
      create('line', { x1: 42, y1: height, x2: 630, y2: height, class: 'chart-grid' });
      const label = create('text', { x: 35, y: height + 4, 'text-anchor': 'end', class: 'chart-label' });
      label.textContent = String(Math.round(value));
    }
    const coordinates = points.map((item, index) => `${x(index)},${y(item.duration)}`);
    create('path', { d: `M42,150 L${coordinates.join(' L')} L630,150 Z`, class: 'chart-area' });
    create('polyline', { points: coordinates.join(' '), class: 'chart-line' });
    const start = create('text', { x: 42, y: 180, class: 'chart-label' });
    start.textContent = new Date(points[0].at).toLocaleTimeString(locale, { hour: '2-digit', minute: '2-digit' });
    const end = create('text', { x: 630, y: 180, 'text-anchor': 'end', class: 'chart-label' });
    end.textContent = new Date(points[points.length - 1].at).toLocaleTimeString(locale, { hour: '2-digit', minute: '2-digit' });
    const tooltip = element('div', 'chart-tooltip');
    tooltip.hidden = true;
    tooltip.setAttribute('role', 'status');
    let activePoint = -1;
    points.forEach((point, index) => {
      const coordinateX = x(index);
      const coordinateY = y(point.duration);
      create('circle', { cx: coordinateX, cy: coordinateY, r: 4,
        class: `chart-point ${point.state}` });
      const circle = create('circle', { cx: coordinateX, cy: coordinateY, r: 6,
        class: `chart-focus-point ${point.state}`, visibility: 'hidden' });
      const hitLeft = index ? (x(index - 1) + coordinateX) / 2 : 42;
      const hitRight = index < points.length - 1 ? (coordinateX + x(index + 1)) / 2 : 630;
      const hit = create('rect', { x: hitLeft, y: 16, width: hitRight - hitLeft, height: 138,
        class: 'chart-hit-area', tabindex: 0, role: 'button' });
      const details = `${labels[point.state] || t('unknownStatus')} · ${new Date(point.at).toLocaleString(locale)} · ${point.duration} ms`;
      hit.setAttribute('aria-label', details);
      const show = event => {
        circle.setAttribute('visibility', 'visible');
        if (activePoint !== index) {
          const heading = element('span', 'tooltip-heading');
          heading.append(element('strong', '', t('check')), statusBadge(point.state));
          tooltip.replaceChildren(heading,
            element('span', '', new Date(point.at).toLocaleString(locale)),
            element('span', '', `${t('responseTime')} : ${point.duration} ms`));
          activePoint = index;
        }
        const svgBounds = svg.getBoundingClientRect();
        const sectionBounds = section.getBoundingClientRect();
        const anchorX = Number.isFinite(event.clientX) ? event.clientX :
          svgBounds.left + coordinateX / 640 * svgBounds.width;
        const anchorY = Number.isFinite(event.clientY) ? event.clientY :
          svgBounds.top + coordinateY / 190 * svgBounds.height;
        const pointX = anchorX - sectionBounds.left;
        const pointY = anchorY - sectionBounds.top;
        tooltip.hidden = false;
        const width = tooltip.offsetWidth;
        const height = tooltip.offsetHeight;
        const desiredLeft = pointX + width + 16 <= sectionBounds.width
          ? pointX + 16 : pointX - width - 16;
        const desiredTop = pointY - height - 12 >= 0
          ? pointY - height - 12 : pointY + 12;
        tooltip.style.left = `${Math.max(0, Math.min(sectionBounds.width - width, desiredLeft))}px`;
        tooltip.style.top = `${Math.max(0, Math.min(sectionBounds.height - height, desiredTop))}px`;
      };
      const hide = () => {
        circle.setAttribute('visibility', 'hidden');
        tooltip.hidden = true;
        activePoint = -1;
      };
      hit.addEventListener('mouseenter', show);
      hit.addEventListener('mousemove', show);
      hit.addEventListener('mouseleave', hide);
      hit.addEventListener('focus', show);
      hit.addEventListener('blur', hide);
      hit.addEventListener('click', () => showMeasurement(point, hit, monitor));
      hit.addEventListener('keydown', event => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          showMeasurement(point, hit, monitor);
        }
      });
    });
    section.appendChild(svg);
    section.appendChild(tooltip);
    return section;
  }

  function showMeasurement(event, trigger, monitor, isChange = false) {
    selectedHistoryAt = isChange ? event.at : null;
    historyTrigger = trigger;
    document.querySelectorAll('.history-event-button').forEach(button => {
      const selected = button === trigger;
      button.classList.toggle('selected', selected);
      button.setAttribute('aria-pressed', String(selected));
    });
    const header = element('div', 'status-dialog-header');
    const title = element('h3', '', t(isChange ? 'eventDetails' : 'measurementDetails'));
    title.id = 'status-change-dialog-title';
    const close = element('button', 'status-dialog-close', t('close'));
    close.type = 'button';
    close.addEventListener('click', () => historyDialog.close());
    header.append(title, close);
    const content = element('div', 'status-dialog-content');
    content.append(
      element('p', 'event-detail-name', monitor.name),
      statusBadge(event.state));
    if (isChange) content.appendChild(metric(t('previousStatus'), labels[event.previousState] || t('unknownStatus')));
    content.appendChild(metric(t('observedAt'), new Date(event.at).toLocaleString(locale)));
    if (monitor.kind === 'check') {
      content.appendChild(metric(t('responseTime'),
        Number.isFinite(event.duration) ? `${event.duration} ms` : t('notMeasured')));
    }
    const description = event.description || (event.descriptionKey ? t(event.descriptionKey) : '');
    if (description && description !== event.exception?.message) {
      content.appendChild(element('p', 'event-detail-description', description));
    }
    if (event.exception) {
      const errorSummary = element('section', 'event-exception');
      const exceptionHeading = element('div', 'event-exception-heading');
      const copy = element('button', 'exception-copy', t('copy'));
      copy.type = 'button';
      copy.setAttribute('aria-label', t('copyException'));
      copy.addEventListener('click', async () => {
        const lines = [];
        for (let error = event.exception; error; error = error.innerException) {
          lines.push(`${error.type}: ${error.message}`);
          if (error.stackTrace) lines.push(error.stackTrace);
        }
        try {
          await navigator.clipboard.writeText(lines.join('\n\n'));
          copy.textContent = t('copied');
        } catch {
          copy.textContent = t('copyFailed');
        }
        setTimeout(() => { copy.textContent = t('copy'); }, 2000);
      });
      exceptionHeading.append(element('strong', '', t('exception')), copy);
      errorSummary.append(exceptionHeading,
        element('p', '', `${event.exception.type}: ${event.exception.message}`));
      if (event.exception.stackTrace) {
        const stack = element('details', 'diagnostic-stack-details');
        stack.append(element('summary', '', 'Stack trace'),
          element('pre', 'diagnostic-stack', event.exception.stackTrace));
        errorSummary.appendChild(stack);
      }
      content.appendChild(errorSummary);
    }
    if (event.exception?.innerException || Object.keys(event.data || {}).length) {
      const diagnostics = element('section', 'settings-panel');
      diagnostics.appendChild(element('h3', '', t('diagnostics')));
      let error = event.exception?.innerException;
      while (error) {
        diagnostics.appendChild(element('p', 'setting', `${error.type}: ${error.message}`));
        if (error.stackTrace) {
          const stack = element('details', 'diagnostic-stack-details');
          stack.append(element('summary', '', 'Stack trace'),
            element('pre', 'diagnostic-stack', error.stackTrace));
          diagnostics.appendChild(stack);
        }
        error = error.innerException;
      }
      for (const [key, value] of Object.entries(event.data || {})) {
        diagnostics.appendChild(element('p', 'setting', `${key}: ${value ?? ''}`));
      }
      content.appendChild(diagnostics);
    }
    historyDialog.replaceChildren(header, content);
    historyDialog.showModal();
    close.focus();
  }
  function renderHistory(monitor) {
    const section = element('section', 'history-panel');
    section.appendChild(element('h3', '', t('stateChanges')));
    const events = history.filter(item => item.key === monitor.key ||
      !item.key && item.name === monitor.rawName);
    if (!events.length) {
      section.appendChild(element('p', 'empty-message', t('noStateChange')));
      return section;
    }
    const scroll = element('div', 'history-scroll');
    const list = element('ol', 'event-list');
    for (const event of events) {
      const item = element('li', 'event');
      const button = element('button', 'history-event-button');
      button.type = 'button';
      button.dataset.historyAt = String(event.at);
      button.setAttribute('aria-haspopup', 'dialog');
      button.setAttribute('aria-controls', 'status-change-dialog');
      const selected = historyDialog.open && event.at === selectedHistoryAt;
      button.classList.toggle('selected', selected);
      button.setAttribute('aria-pressed', String(selected));
      const top = element('div', 'event-top');
      top.append(statusBadge(event.state), element('time', '', new Date(event.at).toLocaleString(locale)));
      button.append(top, element('p', '', event.description || (event.descriptionKey ? t(event.descriptionKey) : '')));
      button.addEventListener('click', () => showMeasurement(event, button, monitor, true));
      item.appendChild(button);
      list.appendChild(item);
    }
    scroll.appendChild(list);
    section.appendChild(scroll);
    return section;
  }

  function renderDetail() {
    const monitor = monitors.find(item => item.key === selectedKey);
    if (!monitor) {
      detail.replaceChildren(element('p', 'empty-message', t('selectCheck')));
      return;
    }
    const heading = element('div', 'detail-heading');
    const title = element('div');
    title.appendChild(element('p', 'eyebrow', monitor.kind === 'check' ? t('check') : t('externalService')));
    const titleLine = element('div', 'detail-title-line');
    titleLine.appendChild(element('h2', '', monitor.name));
    title.appendChild(titleLine);
    heading.append(title, statusBadge(monitor.state));
    if (monitor.kind === 'check' && (monitor.exception || Object.keys(monitor.data).length)) {
      const viewDiagnostics = element('button', 'status-dialog-close', t('viewDiagnostics'));
      viewDiagnostics.type = 'button';
      viewDiagnostics.addEventListener('click', () => {
        const header = element('div', 'status-dialog-header');
        const dialogTitle = element('h3', '', t('diagnostics'));
        dialogTitle.id = 'status-change-dialog-title';
        const close = element('button', 'status-dialog-close', t('close'));
        close.type = 'button';
        close.addEventListener('click', () => historyDialog.close());
        header.append(dialogTitle, close);
        const content = element('div', 'status-dialog-content');
        content.append(element('p', 'event-detail-name', monitor.name), statusBadge(monitor.state));
        if (monitor.healthDescription) content.appendChild(element('p', '', monitor.healthDescription));
        let error = monitor.exception;
        while (error) {
          content.appendChild(element('p', 'setting', `${error.type}: ${error.message}`));
          if (error.stackTrace) {
            const stack = element('details', 'diagnostic-stack-details');
            stack.append(element('summary', '', 'Stack trace'),
              element('pre', 'diagnostic-stack', error.stackTrace));
            content.appendChild(stack);
          }
          error = error.innerException;
        }
        for (const [key, value] of Object.entries(monitor.data)) {
          content.appendChild(element('p', 'setting', `${key}: ${value ?? ''}`));
        }
        historyTrigger = viewDiagnostics;
        selectedHistoryAt = null;
        historyDialog.replaceChildren(header, content);
        historyDialog.showModal();
        close.focus();
      });
      heading.appendChild(viewDiagnostics);
    }
    const description = element('p', 'detail-description', monitor.description);
    const metrics = element('div', 'metrics');
    metrics.append(metric(t('lastCheck'), new Date(monitor.checkedAt).toLocaleString(locale)),
      metric(monitor.kind === 'check' ? t('responseTime') : t('configuration'),
        monitor.kind === 'check' ? `${monitor.duration} ms` : monitor.configuration),
      metric(monitor.kind === 'check' ? t('stateSince') : t('connection'),
        monitor.kind === 'check' ? monitor.since : monitor.connection));
    const timeline = element('section', 'timeline-panel');
    timeline.append(element('h3', '', t('latestChecks')), sampleBars(monitor, true),
      element('p', 'muted', t('observedHere')));
    detail.replaceChildren(heading, description, metrics);
    if (monitor.kind === 'check' && (monitor.exception || Object.keys(monitor.data).length)) {
      const diagnostics = element('section', 'settings-panel');
      diagnostics.appendChild(element('h3', '', t('diagnostics')));
      if (monitor.exception) {
        let error = monitor.exception;
        while (error) {
          diagnostics.appendChild(element('p', 'setting', `${error.type}: ${error.message}`));
          if (error.stackTrace) {
            const stack = element('details', 'diagnostic-stack-details');
            stack.append(element('summary', '', 'Stack trace'),
              element('pre', 'diagnostic-stack', error.stackTrace));
            diagnostics.appendChild(stack);
          }
          error = error.innerException;
        }
      }
      for (const [key, value] of Object.entries(monitor.data)) {
        diagnostics.appendChild(element('p', 'setting', `${key}: ${value ?? ''}`));
      }
      detail.appendChild(diagnostics);
    }
    detail.appendChild(timeline);
    const chart = renderChart(monitor);
    if (chart) detail.appendChild(chart);
    detail.appendChild(renderHistory(monitor));
    if (monitor.kind === 'provider') {
      const settings = element('section', 'settings-panel');
      settings.appendChild(element('h3', '', t('configuration')));
      settings.appendChild(element('p', 'muted', `${t('authentication')} : ${monitor.authentication}`));
      for (const setting of monitor.settings) {
        settings.appendChild(element('p', 'setting',
          `${setting.name} : ${setting.present ? t('settingPresent') : t('settingMissing')}`));
      }
      detail.appendChild(settings);
    }
  }

  function renderSummary() {
    const checks = monitors.filter(item => item.kind === 'check');
    const providers = monitors.filter(item => item.kind === 'provider');
    const healthyChecks = checks.filter(item => item.state === 'healthy').length;
    const available = providers.filter(item => item.state === 'healthy').length;
    const failed = monitors.filter(item => item.state === 'unhealthy').length;
    const values = [[healthyChecks, t('healthyChecks'), checks.length]];
    if (providers.length) values.push([available, t('connectedServices'), providers.length]);
    values.push([failed, t('failures'), null]);
    summary.classList.toggle('two-cards', !providers.length);
    summary.replaceChildren();
    values.forEach(([count, label, total], index) => {
      const card = element('div', 'summary-card');
      const value = element('strong');
      const caption = element('span');
      value.textContent = total === null ? String(count) : `${count}/${total}`;
      caption.textContent = label;
      card.append(value, caption);
      card.className = `summary-card ${total === null && count ? 'has-failures' : ''}`;
      summary.appendChild(card);
    });
  }

  async function check() {
    if (checking) return;
    checking = true;
    clearTimeout(refreshTimer);
    try {
      const response = await fetch(statusUrl, { cache: 'no-store' });
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      const inventory = await response.json();
      const checks = inventory.checks;
      categoryOrder = inventory.categories || [];
      const now = Date.now();
      monitors = checks.map(check => ({
        kind: 'check', key: `check:${check.name}`,
        name: label('checks', check.name), rawName: check.name,
        categories: check.categories || [],
        state: check.state,
        healthDescription: check.description, exception: check.exception, data: check.data || {},
        descriptionKey: check.state === 'healthy' ? 'checkSuccess' :
          check.state === 'degraded' ? 'checkDegraded' : 'checkUnavailable',
        description: check.description || check.exception?.message || t(check.state === 'healthy' ? 'checkSuccess' :
          check.state === 'degraded' ? 'checkDegraded' : 'checkUnavailable'),
        duration: check.duration, checkedAt: now, since: '',
      })).concat(inventory.providers.map(provider => {
        const [state, descriptionKey] = providerHealth(provider);
        return {
          kind: 'provider', key: `provider:${provider.name}`,
          name: label('providers', provider.name), rawName: provider.name,
          state, descriptionKey, description: t(descriptionKey), checkedAt: now,
          configuration: provider.configuration === 'present' ? t('present') :
            provider.configuration === 'not_configured' ? t('missing') : t('toVerify'),
          connection: provider.connection === 'available' ? t('available') :
            provider.connection === 'unavailable' ? t('unhealthy') : t('unverifiedFeminine'),
          authentication: provider.authentication === 'available' ? t('verified') : t('unverifiedFeminine'),
          settings: provider.settings || [],
        };
      }));
      for (const monitor of monitors) {
        remember(monitor, now);
        if (monitor.kind === 'check') {
          const events = history.filter(item => item.key === monitor.key ||
            !item.key && item.name === monitor.rawName);
          monitor.since = events.length && events[0].state === monitor.state ?
            new Date(events[0].at).toLocaleString(locale) : t('sinceOpen');
        }
      }
      history = history.filter(item => item.at > now - historyCutoffMs);
      save(historyKey, history);
      save(samplesKey, samples);
      if (!monitors.some(item => item.key === selectedKey)) selectedKey = monitors[0]?.key || null;
      renderSummary();
      renderList();
      renderDetail();
      loading.hidden = true;
      dashboard.hidden = false;
      lastCheck.textContent = t('lastCheckAt', { date: new Date(now).toLocaleString(locale) });
    } catch (error) {
      lastCheck.textContent = t('loadError', { error: error.message, seconds: refreshSeconds });
      if (!monitors.length) {
        loading.querySelector('strong').textContent = t('connectionError');
        loading.querySelector('span').textContent = t('retryIn', { seconds: refreshSeconds });
        loading.classList.add('loading-error');
      }
    } finally {
      checking = false;
      refreshTimer = setTimeout(check, refreshSeconds * 1000);
    }
  }

  search.addEventListener('input', renderList);
  changeRefresh.addEventListener('click', () => {
    const seconds = Number(refreshInput.value);
    if (!Number.isInteger(seconds) || seconds < 5 || seconds > 300) {
      refreshInput.setCustomValidity(t('invalidInterval'));
      refreshInput.reportValidity();
      return;
    }
    refreshInput.setCustomValidity('');
    refreshSeconds = seconds;
    check();
  });
  refreshInput.addEventListener('input', () => refreshInput.setCustomValidity(''));
  refreshInput.addEventListener('keydown', event => {
    if (event.key === 'Enter') changeRefresh.click();
  });
  check();
})();
