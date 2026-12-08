const { createApp, ref, reactive, computed, onMounted } = Vue;

const API = '/api/v1';

createApp({
  setup() {
    const token = ref(localStorage.getItem('xc_token') || '');
    const user = reactive(JSON.parse(localStorage.getItem('xc_user') || '{}'));
    const loginForm = reactive({ email: 'admin@xc.com', password: '123456' });
    const demoUsers = [
      { email: 'admin@xc.com', label: '管理员' },
      { email: 'sales@xc.com', label: '销售' },
      { email: 'pm@xc.com', label: '项目经理' },
      { email: 'finance@xc.com', label: '财务' },
      { email: 'field@xc.com', label: '现场执行' }
    ];

    const entities = ref([]);
    const meta = ref(null);
    const metaCache = reactive({});
    const current = ref('Project');
    const rows = ref([]);
    const dicts = reactive({});
    const search = ref('');
    const statusFilter = ref('');
    const searchTerm = ref('');
    const showForm = ref(false);
    const editingId = ref(null);
    const form = reactive({});
    const message = ref('');
    const view = ref('dashboard');
    const dashboard = ref({});
    const aging = ref([]);
    const platformTab = ref('audit-logs');
    const platformRows = ref([]);
    const present = ref(null);

    async function api(path, options = {}) {
      const headers = { 'Content-Type': 'application/json' };
      if (token.value) headers.Authorization = `Bearer ${token.value}`;
      if (options.headers) Object.assign(headers, options.headers);
      const res = await fetch(API + path, { ...options, headers });
      let json;
      try { json = await res.json(); } catch { throw new Error(`HTTP ${res.status}`); }
      if (!res.ok || (json.code !== undefined && json.code !== 0))
        throw new Error(json.message || `HTTP ${res.status}`);
      return json;
    }

    function notify(msg) {
      message.value = msg;
      if (window.layui && layui.layer) layui.layer.msg(msg);
    }

    async function login() {
      message.value = '';
      try {
        const r = await api('/auth/login', {
          method: 'POST',
          body: JSON.stringify(loginForm)
        });
        token.value = r.data.token;
        Object.assign(user, { email: r.data.email, name: r.data.name, role: r.data.role });
        localStorage.setItem('xc_token', token.value);
        localStorage.setItem('xc_user', JSON.stringify(r.data));
        await loadMeta();
        await loadDashboard();
      } catch (e) { notify(e.message); }
    }

    function logout() {
      token.value = '';
      Object.keys(user).forEach(k => delete user[k]);
      localStorage.removeItem('xc_token');
      localStorage.removeItem('xc_user');
      view.value = 'dashboard';
    }

    async function loadMeta() {
      const r = await api('/meta/entities');
      entities.value = r.data;
      await Promise.all(entities.value.map(async e => {
        const m = await api('/meta/entities/' + e.key);
        metaCache[e.key] = m.data;
      }));
    }

    async function loadDicts() {
      const codes = new Set(['doc_status']);
      (meta.value?.fields || []).forEach(f => { if (f.dict) codes.add(f.dict); });
      await Promise.all([...codes].map(async code => {
        if (dicts[code]) return;
        dicts[code] = (await api('/meta/dicts/' + code)).data;
      }));
    }

    async function selectEntity(key) {
      current.value = key;
      meta.value = metaCache[key] || (await api('/meta/entities/' + key)).data;
      await loadDicts();
      view.value = 'data';
      await loadRows();
    }

    async function loadRows() {
      const params = new URLSearchParams();
      if (search.value) params.set('search', search.value);
      if (statusFilter.value) params.set('status', statusFilter.value);
      rows.value = (await api('/data/' + current.value + '?' + params.toString())).data;
    }

    async function loadDashboard() {
      dashboard.value = (await api('/finance/dashboard')).data;
      aging.value = (await api('/finance/aging')).data;
      view.value = 'dashboard';
    }

    const tableFields = computed(() => {
      if (!meta.value) return [];
      return meta.value.fields
        .filter(f => !['created_at', 'updated_at', 'version', 'data_json', 'id'].includes(f.key))
        .slice(0, 8);
    });

    const formFields = computed(() => {
      if (!meta.value) return [];
      return meta.value.fields.filter(f =>
        !['id', 'created_by', 'created_at', 'updated_at', 'status_code', 'version', 'receivable_balance'].includes(f.key) &&
        !(editingId.value && f.readonly));
    });

    const visibleActions = computed(() => meta.value?.actions || []);

    const crumb = computed(() => {
      if (view.value === 'dashboard') return '经营看板';
      if (view.value === 'present') return '投屏演示';
      if (view.value === 'platform') return '平台能力 / ' + platformTab.value;
      return meta.value?.label || current.value;
    });

    function dictName(dictCode, code) {
      const list = dicts[dictCode] || [];
      const item = list.find(d => d.item_code === code);
      return item ? item.item_name : code;
    }

    function fmtDate(v) {
      if (!v) return '-';
      return String(v).replace('T', ' ').slice(0, 16);
    }

    function money(v) {
      return Number(v || 0).toLocaleString('zh-CN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function display(row, f) {
      const v = row[f.key];
      if (v === null || v === undefined || v === '') return '-';
      if (f.dict) return dictName(f.dict, v);
      if (f.control === 'checkbox') return v ? '是' : '否';
      if (/amount|balance|rate|cost|profit/i.test(f.key) && f.control === 'number') return money(v);
      if (/date|at$/i.test(f.key)) return fmtDate(v);
      return String(v);
    }

    function pretty(v) { return JSON.stringify(v, null, 2); }

    function metaCount(key) { return metaCache[key]?.fields?.length || '-'; }

    function openForm(row) {
      message.value = '';
      Object.keys(form).forEach(k => delete form[k]);
      editingId.value = row?.id || null;
      formFields.value.forEach(f => {
        form[f.key] = row ? (row[f.key] ?? '') : (f.key === 'sign_entity_code' ? 'XC_EXPO' : '');
      });
      showForm.value = true;
    }

    async function save() {
      message.value = '';
      try {
        const body = {};
        formFields.value.forEach(f => {
          const v = form[f.key];
          if (v === '' || v === null || v === undefined) return;
          body[f.key] = f.control === 'number' ? Number(v) : v;
        });
        if (!editingId.value && body.sign_entity_code === undefined &&
            ['Contract', 'Invoice', 'Receipt', 'Payment', 'Subcontract', 'PurchaseOrder', 'Expense'].includes(current.value))
          body.sign_entity_code = 'XC_EXPO';
        if (editingId.value)
          await api(`/data/${current.value}/${editingId.value}`, { method: 'PUT', body: JSON.stringify(body) });
        else
          await api(`/data/${current.value}`, { method: 'POST', body: JSON.stringify(body) });
        showForm.value = false;
        await loadRows();
        notify('保存成功');
      } catch (e) { notify(e.message); }
    }

    async function doAction(row, action) {
      message.value = '';
      const needConfirm = action.confirm_required || action.risk_level === 'high';
      if (needConfirm && !window.confirm(`确认执行「${action.label}」？此操作会改变业务状态。`)) return;
      try {
        await api(`/data/${current.value}/${row.id}/actions/${action.action_code}${needConfirm ? '?confirm=true' : ''}`,
          { method: 'POST' });
        await loadRows();
        notify(action.label + ' 已执行');
      } catch (e) { notify(e.message); }
    }

    async function remove(row) {
      if (!window.confirm('确认删除该记录？')) return;
      try {
        await api(`/data/${current.value}/${row.id}?confirm=true`, { method: 'DELETE' });
        await loadRows();
        notify('已删除');
      } catch (e) { notify(e.message); }
    }

    async function grant(row) {
      const email = window.prompt('输入要授权的用户邮箱');
      if (!email) return;
      try {
        await api(`/data/${current.value}/${row.id}/grant`, { method: 'POST', body: JSON.stringify({ email }) });
        notify('授权成功');
      } catch (e) { notify(e.message); }
    }

    async function loadPresent(projectId, presentToken) {
      present.value = (await api(`/present/${projectId}?token=${encodeURIComponent(presentToken)}`)).data;
      view.value = 'present';
    }

    async function openPresent(row) {
      try {
        const r = await api('/present/tokens', { method: 'POST', body: JSON.stringify({ projectId: row.id }) });
        location.hash = `#/present/${row.id}?token=${r.data.token}`;
        await loadPresent(row.id, r.data.token);
      } catch (e) { notify(e.message); }
    }

    async function loadPlatform(tab) {
      platformTab.value = tab;
      view.value = 'platform';
      platformRows.value = [];
      if (tab === 'search') return;
      try {
        const r = await api('/platform/' + tab);
        platformRows.value = r.data;
      } catch (e) { notify(e.message); }
    }

    async function doSearch() {
      try {
        platformRows.value = (await api('/platform/search?q=' + encodeURIComponent(searchTerm.value))).data;
      } catch (e) { notify(e.message); }
    }

    function parseHash() {
      const h = location.hash;
      if (!h.startsWith('#/present/')) return;
      const rest = h.slice('#/present/'.length);
      const [id, query] = rest.split('?');
      const t = new URLSearchParams(query || '').get('token');
      if (id && t && token.value) loadPresent(id, t).catch(e => notify(e.message));
    }

    onMounted(async () => {
      parseHash();
      if (!token.value) return;
      try {
        Object.assign(user, JSON.parse(localStorage.getItem('xc_user') || '{}'));
        await loadMeta();
        await selectEntity('Project');
        await loadDashboard();
      } catch (e) { notify(e.message); }
    });

    return {
      token, user, loginForm, demoUsers, entities, meta, current, rows, dicts, search, statusFilter,
      searchTerm, showForm, editingId, form, message, view, dashboard, aging, platformTab,
      platformRows, present, tableFields, formFields, visibleActions, crumb,
      api, login, logout, loadMeta, selectEntity, loadRows, loadDashboard, dictName, fmtDate,
      money, display, pretty, metaCount, openForm, save, doAction, remove, grant,
      loadPresent, openPresent, loadPlatform, doSearch
    };
  }
}).mount('#app');
