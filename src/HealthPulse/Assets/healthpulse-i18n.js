(() => {
  const messages = {
    en: {
      title: 'Health check status', language: 'Language', browserDefault: 'Browser default',
      refreshEvery: 'Refresh every', seconds: 'seconds',
      apply: 'Apply', checking: 'Checking health…', loadingTitle: 'Loading health checks',
      loadingSubtitle: 'Checking services…', controls: 'Checks', search: 'Search',
      searchPlaceholder: 'Check name', jsonInventory: 'JSON inventory',
      healthy: 'Healthy', degraded: 'Not verified', unhealthy: 'Failed',
      unknown: 'Not configured', unknownStatus: 'Unknown',
      connectionVerified: 'Connection verified', connectionUnavailable: 'Connection unavailable',
      connectionUnverified: 'Settings present, connection not verified',
      settingsMissing: 'Required settings missing', tenantConfiguration: 'Tenant configuration needs review',
      checkSuccess: 'Check passed', checkUnavailable: 'Check failed',
      checkDegraded: 'Check degraded', lastChecksObserved: 'Recent checks observed in this browser',
      notMeasured: 'Not measured', check: 'Check', responseTime: 'Response time',
      noMeasurement: 'No measurement', externalServices: 'External services',
      healthyCount: '{healthy}/{total} healthy', responseTimeChart:
        'Response time for the last {count} checks, in milliseconds',
      stateChanges: 'Status changes · 7 days', noStateChange: 'No status changes recorded.',
      eventDetails: 'Status change details', measurementDetails: 'Recent check details', previousStatus: 'Previous status', diagnostics: 'Diagnostics', exception: 'Exception', viewDiagnostics: 'View diagnostics',
      copy: 'Copy', copyException: 'Copy exception details', copied: 'Copied', copyFailed: 'Copy failed',
      observedAt: 'Observed at', close: 'Close',
      selectCheck: 'Select a check.', externalService: 'External service',
      unverifiedFeminine: 'Not verified',
      lastCheck: 'Last check', configuration: 'Configuration', stateSince: 'Status since',
      connection: 'Connection', latestChecks: 'Recent checks', observedHere:
        'Measurements observed in this browser.', authentication: 'Authentication',
      present: 'Present', missing: 'Missing', toVerify: 'Needs review', available: 'Available',
      verified: 'Verified', settingPresent: 'present', settingMissing: 'missing',
      healthyChecks: 'Healthy checks',
      connectedServices: 'Connected services', failures: 'Failures', sinceOpen:
        'Since this page was opened', lastCheckAt: 'Last check: {date}',
      loadError: 'Could not load health checks ({error}). Retrying in {seconds} s.',
      connectionError: 'Could not connect to health checks', retryIn: 'Retrying in {seconds} seconds.',
      invalidInterval: 'Choose 5 to 300 seconds.'
    }
  };

  const configuration = window.HealthPulseTranslationConfig || {};
  for (const [language, strings] of Object.entries(configuration.translations || {})) {
    messages[language] = { ...(messages[language] || {}), ...strings };
  }

  const languageStorageKey = `healthpulse-language-v1:${window.location.pathname}`;
  let savedLanguage = '';
  try { savedLanguage = window.localStorage.getItem(languageStorageKey) || ''; }
  catch { /* Private browsing can deny storage. */ }
  if (!Object.hasOwn(messages, savedLanguage)) savedLanguage = '';

  let language = 'en';
  let locale = 'en-US';
  if (savedLanguage) {
    language = savedLanguage;
    locale = savedLanguage;
  } else if (configuration.detectBrowserLanguage) {
    const preferences = navigator.languages?.length ? navigator.languages : [navigator.language];
    for (const preference of preferences) {
      if (!preference) continue;
      let candidate = preference.toLowerCase();
      while (candidate) {
        if (messages[candidate]) {
          language = candidate;
          locale = preference;
          break;
        }
        const separator = candidate.lastIndexOf('-');
        candidate = separator < 0 ? '' : candidate.slice(0, separator);
      }
      if (language !== 'en' || preference.toLowerCase().startsWith('en')) break;
    }
  }

  const lookup = key => {
    let candidate = language;
    while (candidate) {
      if (Object.hasOwn(messages[candidate] || {}, key)) return messages[candidate][key];
      const separator = candidate.lastIndexOf('-');
      candidate = separator < 0 ? '' : candidate.slice(0, separator);
    }
    return messages.en[key] ?? key;
  };
  const t = (key, values = {}) => lookup(key)
    .replace(/\{(\w+)\}/g, (_, name) => String(values[name] ?? ''));
  const label = (kind, value) => {
    const key = `${kind}.${value}`;
    const translated = lookup(key);
    return translated === key ? value : translated;
  };

  document.documentElement.lang = language;
  for (const node of document.querySelectorAll('[data-i18n]')) {
    if (node.dataset.i18n === 'title' &&
        document.querySelector('main')?.dataset.defaultTitle !== 'true') continue;
    node.textContent = t(node.dataset.i18n);
  }
  for (const node of document.querySelectorAll('[data-i18n-placeholder]')) {
    node.placeholder = t(node.dataset.i18nPlaceholder);
  }
  for (const node of document.querySelectorAll('[data-i18n-aria]')) {
    node.setAttribute('aria-label', t(node.dataset.i18nAria));
  }
  if (document.querySelector('main')?.dataset.defaultTitle === 'true') document.title = t('title');

  const languageSelect = document.getElementById('language-select');
  if (languageSelect) {
    const showLanguageChoice = Object.keys(messages).length > 1;
    languageSelect.hidden = !showLanguageChoice;
    const languageLabel = document.querySelector('label[for="language-select"]');
    if (languageLabel) languageLabel.hidden = !showLanguageChoice;
    const addOption = (value, name) => {
      const option = document.createElement('option');
      option.value = value;
      option.textContent = name;
      languageSelect.appendChild(option);
    };
    addOption('', t('browserDefault'));
    for (const tag of Object.keys(messages).sort((a, b) =>
      a === 'en' ? -1 : b === 'en' ? 1 : a.localeCompare(b))) {
      const name = new Intl.DisplayNames([tag], { type: 'language' }).of(tag) || tag;
      addOption(tag, name[0].toUpperCase() + name.slice(1));
    }
    languageSelect.value = savedLanguage;
    languageSelect.addEventListener('change', () => {
      try {
        if (languageSelect.value) window.localStorage.setItem(languageStorageKey, languageSelect.value);
        else window.localStorage.removeItem(languageStorageKey);
      } catch { /* The choice still applies to this page load. */ }
      window.location.reload();
    });
  }

  window.HealthPulseI18n = Object.freeze({ language, locale, t, label });
})();
