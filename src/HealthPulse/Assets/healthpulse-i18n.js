(() => {
  const messages = {
    fr: {
      title: 'Statut des contrôles', refreshEvery: 'Actualiser toutes les', seconds: 'secondes',
      apply: 'Appliquer', checking: 'Contrôle en cours…', loadingTitle: 'Chargement des contrôles',
      loadingSubtitle: 'Vérification des services…', controls: 'Contrôles', search: 'Rechercher',
      searchPlaceholder: 'Nom du contrôle', jsonInventory: 'Inventaire JSON',
      checkSqlServer: 'Base de données SQL Server', checkPostgreSql: 'Base de données PostgreSQL',
      checkRedis: 'Cache Redis', checkMySql: 'Base de données MySQL',
      checkMongoDb: 'Base de données MongoDB', checkHttpEndpoint: 'Point de terminaison HTTP',
      checkCosmosDb: 'Base de données Azure Cosmos DB', checkAzureBlobStorage: 'Stockage Azure Blob',
      healthy: 'En santé', degraded: 'Non vérifié', unhealthy: 'En échec',
      unknown: 'Non configuré', unknownStatus: 'Inconnu',
      connectionVerified: 'Connexion vérifiée', connectionUnavailable: 'Connexion indisponible',
      connectionUnverified: 'Paramètres présents, connexion non vérifiée',
      settingsMissing: 'Paramètres requis absents', tenantConfiguration: 'Configuration du tenant à vérifier',
      checkSuccess: 'Contrôle réussi', checkUnavailable: 'Contrôle indisponible',
      checkDegraded: 'Contrôle dégradé', lastChecksObserved: 'Derniers contrôles observés dans ce navigateur',
      notMeasured: 'Non mesurée', check: 'Contrôle', responseTime: 'Temps de réponse',
      noMeasurement: 'Aucune mesure', externalServices: 'Services externes',
      healthyCount: '{healthy}/{total} en santé', responseTimeChart:
        'Temps de réponse des {count} derniers contrôles, en millisecondes',
      stateChanges: 'Changements d’état · 7 jours', noStateChange: 'Aucun changement d’état enregistré.',
      selectCheck: 'Sélectionner un contrôle.', externalService: 'Service externe',
      unverifiedFeminine: 'Non vérifiée',
      lastCheck: 'Dernier contrôle', configuration: 'Configuration', stateSince: 'État depuis',
      connection: 'Connexion', latestChecks: 'Derniers contrôles', observedHere:
        'Mesures observées dans ce navigateur.', authentication: 'Authentification',
      present: 'Présente', missing: 'Manquante', toVerify: 'À vérifier', available: 'Disponible',
      verified: 'Validée', settingPresent: 'présent', settingMissing: 'manquant',
      healthyChecks: 'Contrôles en santé',
      connectedServices: 'Services connectés', failures: 'Échecs', sinceOpen:
        'Depuis l’ouverture de la page', lastCheckAt: 'Dernier contrôle : {date}',
      loadError: 'Impossible de charger les contrôles ({error}). Nouvelle tentative dans {seconds} s.',
      connectionError: 'Connexion aux contrôles impossible', retryIn:
        'Nouvelle tentative dans {seconds} secondes.', invalidInterval: 'Choisir de 5 à 300 secondes.'
    },
    en: {
      title: 'Health check status', refreshEvery: 'Refresh every', seconds: 'seconds',
      apply: 'Apply', checking: 'Checking health…', loadingTitle: 'Loading health checks',
      loadingSubtitle: 'Checking services…', controls: 'Checks', search: 'Search',
      searchPlaceholder: 'Check name', jsonInventory: 'JSON inventory',
      checkSqlServer: 'SQL Server database', checkPostgreSql: 'PostgreSQL database',
      checkRedis: 'Redis cache', checkMySql: 'MySQL database',
      checkMongoDb: 'MongoDB database', checkHttpEndpoint: 'HTTP endpoint',
      checkCosmosDb: 'Azure Cosmos DB database', checkAzureBlobStorage: 'Azure Blob Storage',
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
    },
    ja: {
      title: 'ヘルスチェックの状態', refreshEvery: '更新間隔', seconds: '秒',
      apply: '適用', checking: '確認中…', loadingTitle: 'ヘルスチェックを読み込み中',
      loadingSubtitle: 'サービスを確認中…', controls: 'チェック項目', search: '検索',
      searchPlaceholder: 'チェック名', jsonInventory: 'JSON一覧',
      checkSqlServer: 'SQL Server データベース', checkPostgreSql: 'PostgreSQL データベース',
      checkRedis: 'Redis キャッシュ', checkMySql: 'MySQL データベース',
      checkMongoDb: 'MongoDB データベース', checkHttpEndpoint: 'HTTP エンドポイント',
      checkCosmosDb: 'Azure Cosmos DB データベース', checkAzureBlobStorage: 'Azure Blob Storage',
      healthy: '正常', degraded: '未検証', unhealthy: '異常',
      unknown: '未設定', unknownStatus: '不明',
      connectionVerified: '接続を確認済み', connectionUnavailable: '接続できません',
      connectionUnverified: '設定はありますが、接続は未検証です',
      settingsMissing: '必須設定がありません', tenantConfiguration: 'テナント設定の確認が必要です',
      checkSuccess: 'チェック成功', checkUnavailable: 'チェック失敗',
      checkDegraded: 'チェックが低下しています', lastChecksObserved: 'このブラウザーで観測した最近のチェック',
      notMeasured: '未測定', check: 'チェック', responseTime: '応答時間',
      noMeasurement: '測定なし', externalServices: '外部サービス',
      healthyCount: '{healthy}/{total} 正常', responseTimeChart:
        '最近の{count}回の応答時間（ミリ秒）',
      stateChanges: '状態の変化 · 7日間', noStateChange: '状態の変化は記録されていません。',
      selectCheck: 'チェック項目を選択してください。', externalService: '外部サービス',
      unverifiedFeminine: '未検証',
      lastCheck: '最終チェック', configuration: '設定', stateSince: '状態の開始',
      connection: '接続', latestChecks: '最近のチェック', observedHere:
        'このブラウザーで観測した測定値です。', authentication: '認証',
      present: '設定済み', missing: '不足', toVerify: '要確認', available: '利用可能',
      verified: '確認済み', settingPresent: '設定済み', settingMissing: '不足',
      healthyChecks: '正常なチェック',
      connectedServices: '接続済みサービス', failures: '異常', sinceOpen:
        'ページを開いてから', lastCheckAt: '最終チェック: {date}',
      loadError: 'ヘルスチェックを読み込めません（{error}）。{seconds}秒後に再試行します。',
      connectionError: 'ヘルスチェックに接続できません', retryIn: '{seconds}秒後に再試行します。',
      invalidInterval: '5～300秒を指定してください。'
    }
  };

  const preferences = navigator.languages?.length ? navigator.languages : [navigator.language];
  const language = preferences.map(value => value?.toLowerCase().split('-')[0])
    .map(value => value === 'jp' ? 'ja' : value)
    .find(value => Object.hasOwn(messages, value)) || 'en';
  const locale = { fr: 'fr-CA', en: 'en-US', ja: 'ja-JP' }[language];
  const t = (key, values = {}) => (messages[language][key] || messages.en[key] || key)
    .replace(/\{(\w+)\}/g, (_, name) => String(values[name] ?? ''));

  document.documentElement.lang = language;
  for (const node of document.querySelectorAll('[data-i18n]')) {
    node.textContent = t(node.dataset.i18n);
  }
  for (const node of document.querySelectorAll('[data-i18n-placeholder]')) {
    node.placeholder = t(node.dataset.i18nPlaceholder);
  }
  for (const node of document.querySelectorAll('[data-i18n-aria]')) {
    node.setAttribute('aria-label', t(node.dataset.i18nAria));
  }
  if (document.querySelector('main')?.dataset.defaultTitle === 'true') document.title = t('title');

  window.HealthPulseI18n = Object.freeze({ language, locale, t });
})();
