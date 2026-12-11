import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import vm from 'node:vm';

const source = readFileSync(new URL('../src/HealthPulse/Assets/healthpulse-i18n.js', import.meta.url), 'utf8');
const dashboardSource = readFileSync(new URL('../src/HealthPulse/Assets/healthpulse.js', import.meta.url), 'utf8');

function load(preferences, configuration = {}, defaultTitle = 'true') {
  const nodes = [
    { dataset: { i18n: 'title' }, textContent: 'My dashboard' },
    { dataset: { i18nPlaceholder: 'searchPlaceholder' }, placeholder: '' },
    { dataset: { i18nAria: 'controls' }, setAttribute(name, value) { this[name] = value; } }
  ];
  const document = {
    documentElement: { lang: '' }, title: 'My dashboard',
    querySelectorAll(selector) {
      return selector === '[data-i18n]' ? [nodes[0]] :
        selector === '[data-i18n-placeholder]' ? [nodes[1]] : [nodes[2]];
    },
    querySelector() { return { dataset: { defaultTitle } }; }
  };
  const window = { HealthPulseTranslationConfig: configuration };
  vm.runInNewContext(source, {
    navigator: { languages: preferences, language: preferences[0] }, document, window
  });
  return { ...window.HealthPulseI18n, document, nodes };
}

test('defaults to English when detection is disabled', () => {
  const result = load(['fr-CA', 'en-US'], { translations: { fr: { title: 'État de santé' } } });
  assert.equal(result.language, 'en');
  assert.equal(result.document.title, 'Health check status');
});

test('detects browser language, merges regional and neutral files, and falls back to English', () => {
  const result = load(['fr-CA', 'en-US'], {
    detectBrowserLanguage: true,
    translations: {
      en: { healthy: 'Operational', 'checks.Main SQL': 'Main SQL Server' },
      fr: { title: 'État de santé', healthy: 'En service', 'categories.Database': 'Bases de données' },
      'fr-ca': { title: 'État des vérifications' }
    }
  });
  assert.equal(result.language, 'fr-ca');
  assert.equal(result.document.documentElement.lang, 'fr-ca');
  assert.equal(result.document.title, 'État des vérifications');
  assert.equal(result.t('healthy'), 'En service');
  assert.equal(result.t('refreshEvery'), 'Refresh every');
  assert.equal(result.label('categories', 'Database'), 'Bases de données');
  assert.equal(result.label('checks', 'Main SQL'), 'Main SQL Server');
  assert.equal(result.label('checks', 'Unknown'), 'Unknown');
});

test('falls back to English for unsupported browser languages', () => {
  const result = load(['de-DE'], { detectBrowserLanguage: true });
  assert.equal(result.language, 'en');
  assert.equal(result.t('title'), 'Health check status');
});

test('keeps an application-defined title when translations are enabled', () => {
  const result = load(['fr'], {
    detectBrowserLanguage: true,
    translations: { fr: { title: 'État de santé' } }
  }, 'false');
  assert.equal(result.nodes[0].textContent, 'My dashboard');
  assert.equal(result.document.title, 'My dashboard');
});

test('all dashboard text keys have English copy', () => {
  const keys = [...dashboardSource.matchAll(/\bt\('([^']+)'/g)].map(match => match[1]);
  const { t } = load(['en-US']);
  for (const key of keys) assert.notEqual(t(key), key, key);
});
