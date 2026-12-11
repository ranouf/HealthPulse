import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import vm from 'node:vm';

const source = readFileSync(new URL('../src/HealthPulse/Assets/healthpulse-i18n.js', import.meta.url), 'utf8');
const dashboardSource = readFileSync(new URL('../src/HealthPulse/Assets/healthpulse.js', import.meta.url), 'utf8');

function load(preferences) {
  const nodes = [
    { dataset: { i18n: 'title' }, textContent: '' },
    { dataset: { i18nPlaceholder: 'searchPlaceholder' }, placeholder: '' },
    { dataset: { i18nAria: 'controls' }, setAttribute(name, value) { this[name] = value; } }
  ];
  const document = {
    documentElement: { lang: '' }, title: '',
    querySelectorAll(selector) {
      return selector === '[data-i18n]' ? [nodes[0]] :
        selector === '[data-i18n-placeholder]' ? [nodes[1]] : [nodes[2]];
    },
    querySelector() { return { dataset: { defaultTitle: 'true' } }; }
  };
  const window = {};
  vm.runInNewContext(source, {
    navigator: { languages: preferences, language: preferences[0] }, document, window
  });
  return { ...window.HealthPulseI18n, document, nodes };
}

test('detects browser language and translates the interface', () => {
  for (const [browserLanguages, language, title] of [
    [['fr-CA', 'en-US'], 'fr', 'Statut des contrôles'],
    [['en-US', 'fr-CA'], 'en', 'Health check status'],
    [['ja-JP', 'en-US'], 'ja', 'ヘルスチェックの状態'],
    [['jp', 'en-US'], 'ja', 'ヘルスチェックの状態'],
    [['de-DE'], 'en', 'Health check status']
  ]) {
    const result = load(browserLanguages);
    assert.equal(result.language, language);
    assert.equal(result.document.documentElement.lang, language);
    assert.equal(result.document.title, title);
    assert.equal(result.nodes[0].textContent, title);
    assert.notEqual(result.nodes[1].placeholder, '');
    assert.notEqual(result.nodes[2]['aria-label'], '');
  }
});

test('all dashboard translation keys exist in each language', () => {
  const keys = [...dashboardSource.matchAll(/\bt\('([^']+)'/g)].map(match => match[1]);
  for (const language of ['fr-FR', 'en-US', 'ja-JP']) {
    const { t } = load([language]);
    for (const key of keys) assert.notEqual(t(key), key, `${language}: ${key}`);
  }
});

test('known health check labels follow the browser language', () => {
  const labelKeys = [
    'checkSqlServer', 'checkPostgreSql', 'checkRedis', 'checkMySql',
    'checkMongoDb', 'checkHttpEndpoint', 'checkCosmosDb', 'checkAzureBlobStorage'
  ];
  for (const [language, sqlServer, cosmos] of [
    ['en-US', 'SQL Server database', 'Azure Cosmos DB database'],
    ['fr-CA', 'Base de données SQL Server', 'Base de données Azure Cosmos DB'],
    ['ja-JP', 'SQL Server データベース', 'Azure Cosmos DB データベース']
  ]) {
    const { t } = load([language]);
    assert.equal(t('checkSqlServer'), sqlServer);
    assert.equal(t('checkCosmosDb'), cosmos);
    for (const key of labelKeys) assert.notEqual(t(key), key, `${language}: ${key}`);
  }
});
