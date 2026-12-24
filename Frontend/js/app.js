'use strict';

// Chạy qua Backend (cổng 5080) thì cùng origin; chạy server riêng cổng 5500 thì gọi sang 5080
const API = location.port === '5500' ? 'http://localhost:5080/api' : '/api';

const CATEGORIES = {
  Expense: { Food: 'Ăn uống', Transport: 'Di chuyển', Study: 'Học tập', Housing: 'Nhà ở',
             Entertainment: 'Giải trí', Shopping: 'Mua sắm', Health: 'Sức khỏe', OtherExpense: 'Khác' },
  Income:  { Salary: 'Lương', PartTime: 'Làm thêm', Allowance: 'Trợ cấp', OtherIncome: 'Khác' },
};
const STATUSES   = { Todo: 'Cần làm', InProgress: 'Đang làm', Done: 'Hoàn thành' };
const PRIORITIES = { Low: 'Thấp', Medium: 'Vừa', High: 'Cao' };

const state = {
  view: 'dashboard', authMode: 'login',
  status: '', month: new Date(new Date().getFullYear(), new Date().getMonth(), 1),
  page: 1, tx: [], editingId: null, chart: null,
};

const $  = (sel, root = document) => root.querySelector(sel);
const $$ = (sel, root = document) => [...root.querySelectorAll(sel)];

const icon = d => `<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg>`;
const EDIT_ICON = icon('<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M13.5 6.5l4 4"/>');
const DELETE_ICON = icon('<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/>');
const CATEGORY_ICONS = {
  Food: '🍜', Transport: '🛵', Study: '📚', Housing: '🏠', Entertainment: '🎬', Shopping: '🛍️',
  Health: '💊', OtherExpense: '📦', Salary: '💼', PartTime: '⏱️', Allowance: '🎁', OtherIncome: '💵',
};

/* ---------- Tiện ích ---------- */
const money = n => new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 }).format(n);
const pad = n => String(n).padStart(2, '0');
const isoDate = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const viDate = s => s.split('-').reverse().join('/');
const monthKey = () => `${state.month.getFullYear()}-${pad(state.month.getMonth() + 1)}`;

// Chống XSS: mọi dữ liệu người dùng nhập phải đi qua hàm này trước khi vào innerHTML
const esc = s => String(s ?? '').replace(/[&<>"']/g,
  c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

function toast(message, type = 'success') {
  const el = document.createElement('div');
  el.className = `toast ${type}`;
  el.textContent = message;
  const box = $('#toasts');
  box.append(el);
  // Mở lại popover để toast luôn nằm trên hộp thoại đang mở
  if (box.showPopover) {
    if (box.matches(':popover-open')) box.hidePopover();
    box.showPopover();
  }
  setTimeout(() => el.remove(), 3500);
}

let pending = 0;
function loading(delta) {
  pending += delta;
  $('#loader').hidden = pending === 0;
}

/* ---------- Gọi API ---------- */
class ApiError extends Error {
  constructor(status, message, fields = {}) {
    super(message);
    this.status = status;
    this.fields = fields;
  }
}

async function api(path, { method = 'GET', body } = {}) {
  loading(1);
  try {
    let res;
    try {
      res = await fetch(API + path, {
        method,
        credentials: 'include',
        headers: body ? { 'Content-Type': 'application/json' } : {},
        body: body ? JSON.stringify(body) : undefined,
      });
    } catch {
      throw new ApiError(0, 'Không kết nối được máy chủ. Backend đã chạy chưa?');
    }

    const data = res.status === 204 ? null : await res.json().catch(() => null);
    if (!res.ok) {
      // Hết phiên đăng nhập: quay về màn hình đăng nhập
      if (res.status === 401 && !path.startsWith('/auth/')) showAuth();
      throw new ApiError(res.status, data?.title ?? `Có lỗi xảy ra (${res.status}).`, data?.errors);
    }
    return data;
  } finally {
    loading(-1);
  }
}

const report = err => toast(err.message, 'error');

/* ---------- Lỗi trên form ---------- */
function showErrors(form, errors) {
  $$('[data-error]', form).forEach(el => {
    const value = errors[el.dataset.error];
    el.textContent = Array.isArray(value) ? value[0] : value ?? '';
  });
}

// Khóa nút khi đang gửi để tránh bấm hai lần
async function submit(form, action) {
  const button = $('button:not([type="button"])', form);
  button.disabled = true;
  showErrors(form, {});
  try {
    await action();
  } catch (err) {
    showErrors(form, err.fields ?? {});
    report(err);
  } finally {
    button.disabled = false;
  }
}

/* ---------- Xác thực ---------- */
function showAuth() {
  $$('dialog[open]').forEach(d => d.close());
  $('#app-screen').hidden = true;
  $('#auth-screen').hidden = false;
}

function showApp(user) {
  $('#user-name').textContent = user.fullName;
  $('#today').textContent = new Date().toLocaleDateString('vi-VN', { weekday: 'long', day: 'numeric', month: 'long' });
  $('#auth-screen').hidden = true;
  $('#app-screen').hidden = false;
  navigate('dashboard');
}

function setAuthMode(mode) {
  state.authMode = mode;
  $$('[data-auth]').forEach(b => b.classList.toggle('active', b.dataset.auth === mode));
  $('#fullname-field').hidden = mode !== 'register';
  $('#auth-submit').textContent = mode === 'login' ? 'Đăng nhập' : 'Đăng ký';
  $('#auth-form').password.autocomplete = mode === 'login' ? 'current-password' : 'new-password';
  showErrors($('#auth-form'), {});
}

function validateAuth({ fullName, email, password }) {
  const errors = {};
  const register = state.authMode === 'register';
  if (register && !fullName.trim()) errors.fullName = 'Vui lòng nhập họ tên.';
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) errors.email = 'Email không hợp lệ.';
  if (!password) errors.password = 'Vui lòng nhập mật khẩu.';
  else if (register && !(password.length >= 8 && /\p{L}/u.test(password) && /\d/.test(password)))
    errors.password = 'Tối thiểu 8 ký tự, gồm chữ và số.';
  return errors;
}

async function handleAuth(event) {
  event.preventDefault();
  const form = event.target;
  const data = Object.fromEntries(new FormData(form));
  const errors = validateAuth(data);
  if (Object.keys(errors).length) return showErrors(form, errors);

  await submit(form, async () => {
    if (state.authMode === 'register') {
      await api('/auth/register', { method: 'POST', body: data });
    }
    const user = await api('/auth/login', { method: 'POST', body: { email: data.email, password: data.password } });
    form.reset();
    setAuthMode('login');
    toast(`Xin chào, ${user.fullName}!`);
    showApp(user);
  });
}

async function logout() {
  try {
    await api('/auth/logout', { method: 'POST' });
    showAuth();
    toast('Đã đăng xuất.');
  } catch (err) { report(err); }
}

/* ---------- Điều hướng ---------- */
function navigate(view) {
  state.view = view;
  $$('[data-page]').forEach(s => s.hidden = s.dataset.page !== view);
  $$('[data-view]').forEach(b => b.classList.toggle('active', b.dataset.view === view));
  $('#fab').hidden = view === 'dashboard';
  window.scrollTo(0, 0);
  refresh();
}

const refresh = () => ({ dashboard: loadDashboard, tasks: loadTasks, money: loadMoney })[state.view]().catch(report);

/* ---------- Tổng quan ---------- */
async function loadDashboard() {
  const [dash, summary] = await Promise.all([api('/dashboard'), api('/transactions/summary')]);
  $('#stat-done').textContent = dash.completedTasks;
  $('#stat-overdue').textContent = dash.overdueTasks;
  $('#stat-expense').textContent = money(dash.monthExpense);
  $('#stat-balance').textContent = money(summary.totalBalance);
  drawChart(dash.expenseByCategory);
}

function drawChart(rows) {
  state.chart?.destroy();
  state.chart = null;
  $('#chart-empty').hidden = rows.length > 0;
  $('#chart').parentElement.hidden = rows.length === 0;
  if (!rows.length || !window.Chart) return;

  state.chart = new Chart($('#chart'), {
    type: 'doughnut',
    data: {
      labels: rows.map(r => CATEGORIES.Expense[r.category]),
      datasets: [{
        data: rows.map(r => r.amount),
        backgroundColor: ['#4f46e5', '#f59e0b', '#10b981', '#f43f5e', '#06b6d4', '#8b5cf6', '#84cc16', '#64748b'],
      }],
    },
    options: {
      maintainAspectRatio: false,
      plugins: {
        legend: { position: 'bottom' },
        tooltip: { callbacks: { label: c => ` ${c.label}: ${money(c.parsed)}` } },
      },
    },
  });
}

/* ---------- Công việc ---------- */
let taskRequest = 0;
let taskCache = new Map();

async function loadTasks() {
  const current = ++taskRequest;
  const statuses = state.status ? [state.status] : Object.keys(STATUSES);

  const results = await Promise.all(statuses.map(status => {
    const query = new URLSearchParams({ status, pageSize: 100 });
    const keyword = $('#task-search').value.trim();
    if (keyword) query.set('keyword', keyword);
    if ($('#task-priority').value) query.set('priority', $('#task-priority').value);
    return api(`/tasks?${query}`);
  }));
  if (current !== taskRequest) return; // bỏ kết quả cũ khi đang gõ tìm kiếm

  taskCache = new Map(results.flatMap(r => r.items).map(t => [t.id, t]));
  const board = $('#board');
  board.classList.toggle('lg:grid-cols-3', statuses.length === 3);
  board.innerHTML = results.map((r, i) => `
    <div class="space-y-2 min-w-0">
      <h3 class="column-title ${statuses[i]}">${STATUSES[statuses[i]]} <span class="text-slate-400">(${r.totalItems})</span></h3>
      ${r.items.map(taskCard).join('') || '<p class="card empty">Không có công việc.</p>'}
      ${r.totalItems > r.items.length ? '<p class="empty">Chỉ hiện 100 việc, hãy tìm theo từ khóa.</p>' : ''}
    </div>`).join('');
}

const taskCard = t => `
  <article class="card item ${t.status === 'Done' ? 'done' : ''}" data-id="${t.id}">
    <input type="checkbox" class="check" data-action="toggle" aria-label="Đánh dấu hoàn thành" ${t.status === 'Done' ? 'checked' : ''}>
    <div class="item-body">
      <p class="item-title font-medium">${esc(t.title)}</p>
      ${t.description ? `<p class="text-sm text-slate-500">${esc(t.description)}</p>` : ''}
      <div class="item-meta">
        <span class="badge ${t.priority}">${PRIORITIES[t.priority]}</span>
        ${t.dueDate ? `<span class="${t.isOverdue ? 'overdue' : ''}">${t.isOverdue ? 'Trễ hạn' : 'Hạn'} ${viDate(t.dueDate)}</span>` : ''}
      </div>
    </div>
    <div class="actions">
      <button data-action="edit" aria-label="Sửa">${EDIT_ICON}</button>
      <button data-action="delete" aria-label="Xóa">${DELETE_ICON}</button>
    </div>
  </article>`;

function openTask(task) {
  const form = $('#task-form');
  form.reset();
  showErrors(form, {});
  state.editingId = task?.id ?? null;
  $('[data-title]', form).textContent = task ? 'Sửa công việc' : 'Thêm công việc';
  form.elements.title.value = task?.title ?? '';
  form.elements.description.value = task?.description ?? '';
  form.elements.status.value = task?.status ?? (state.status || 'Todo');
  form.elements.priority.value = task?.priority ?? 'Medium';
  form.elements.dueDate.value = task?.dueDate ?? '';
  $('#task-dialog').showModal();
}

async function saveTask(event) {
  event.preventDefault();
  const form = event.target;
  const body = Object.fromEntries(new FormData(form));
  if (!body.title.trim()) return showErrors(form, { title: 'Vui lòng nhập tiêu đề.' });
  body.dueDate ||= null;

  const id = state.editingId;
  await submit(form, async () => {
    await api(id ? `/tasks/${id}` : '/tasks', { method: id ? 'PUT' : 'POST', body });
    $('#task-dialog').close();
    toast(id ? 'Đã cập nhật công việc.' : 'Đã thêm công việc.');
    await refresh();
  });
}

async function handleBoard(event) {
  const action = event.target.dataset.action;
  if (!action) return;
  const id = Number(event.target.closest('[data-id]').dataset.id);

  try {
    if (action === 'edit') return openTask(taskCache.get(id));
    if (action === 'delete') {
      if (!confirm(`Xóa công việc "${taskCache.get(id).title}"?`)) return;
      await api(`/tasks/${id}`, { method: 'DELETE' });
      toast('Đã xóa công việc.');
    } else {
      const status = event.target.checked ? 'Done' : 'Todo';
      await api(`/tasks/${id}/status`, { method: 'PATCH', body: { status } });
      toast(status === 'Done' ? 'Đã hoàn thành!' : 'Đã chuyển về Cần làm.');
    }
  } catch (err) { report(err); }
  await refresh();
}

/* ---------- Thu chi ---------- */
let moneyRequest = 0;

async function loadMoney(append = false) {
  const current = ++moneyRequest;
  const page = append ? state.page + 1 : 1;
  $('#month-label').textContent = `Tháng ${state.month.getMonth() + 1}/${state.month.getFullYear()}`;

  const query = new URLSearchParams({ month: monthKey(), page, pageSize: 20 });
  if ($('#money-type').value) query.set('type', $('#money-type').value);

  const [summary, list] = await Promise.all([
    api(`/transactions/summary?month=${monthKey()}`),
    api(`/transactions?${query}`),
  ]);
  if (current !== moneyRequest) return;

  $('#sum-balance').textContent = money(summary.totalBalance);
  $('#sum-income').textContent = money(summary.income);
  $('#sum-expense').textContent = money(summary.expense);

  state.page = page;
  state.tx = append ? [...state.tx, ...list.items] : list.items;
  $('#tx-list').innerHTML = state.tx.map(txCard).join('') || '<p class="card empty">Chưa có giao dịch.</p>';
  $('#tx-more').hidden = state.tx.length >= list.totalItems;
}

const txCard = t => `
  <article class="card item" data-id="${t.id}">
    <span class="cat ${t.type}" aria-hidden="true">${CATEGORY_ICONS[t.category]}</span>
    <div class="item-body">
      <p class="font-medium">${CATEGORIES[t.type][t.category]}</p>
      <div class="item-meta"><span>${viDate(t.transactionDate)}</span><span>${esc(t.note)}</span></div>
    </div>
    <p class="font-semibold shrink-0 ${t.type === 'Income' ? 'text-emerald-600' : 'text-rose-600'}">
      ${t.type === 'Income' ? '+' : '−'}${money(t.amount)}
    </p>
    <div class="actions">
      <button data-action="edit" aria-label="Sửa">${EDIT_ICON}</button>
      <button data-action="delete" aria-label="Xóa">${DELETE_ICON}</button>
    </div>
  </article>`;

function fillCategories(type, selected) {
  const select = $('#money-form').elements.category;
  select.innerHTML = Object.entries(CATEGORIES[type])
    .map(([value, label]) => `<option value="${value}">${label}</option>`).join('');
  if (selected) select.value = selected;
}

function openMoney(tx) {
  const form = $('#money-form');
  form.reset();
  showErrors(form, {});
  state.editingId = tx?.id ?? null;
  $('[data-title]', form).textContent = tx ? 'Sửa giao dịch' : 'Thêm giao dịch';
  form.elements.type.value = tx?.type ?? 'Expense';
  fillCategories(form.elements.type.value, tx?.category);
  form.elements.amount.value = tx?.amount ?? '';
  form.elements.transactionDate.value = tx?.transactionDate ?? isoDate(new Date());
  form.elements.note.value = tx?.note ?? '';
  $('#money-dialog').showModal();
}

async function saveMoney(event) {
  event.preventDefault();
  const form = event.target;
  const body = Object.fromEntries(new FormData(form));
  const errors = {};
  if (!(Number(body.amount) > 0)) errors.amount = 'Số tiền phải lớn hơn 0.';
  if (!body.transactionDate) errors.transactionDate = 'Vui lòng chọn ngày.';
  if (Object.keys(errors).length) return showErrors(form, errors);
  body.amount = Number(body.amount);

  const id = state.editingId;
  await submit(form, async () => {
    await api(id ? `/transactions/${id}` : '/transactions', { method: id ? 'PUT' : 'POST', body });
    $('#money-dialog').close();
    toast(id ? 'Đã cập nhật giao dịch.' : 'Đã thêm giao dịch.');
    // Chuyển tới tháng của giao dịch vừa lưu
    const [y, m] = body.transactionDate.split('-').map(Number);
    state.month = new Date(y, m - 1, 1);
    await refresh();
  });
}

async function handleTxList(event) {
  const action = event.target.dataset.action;
  if (!action) return;
  const id = Number(event.target.closest('[data-id]').dataset.id);

  if (action === 'edit') return openMoney(state.tx.find(t => t.id === id));
  if (!confirm('Xóa giao dịch này?')) return;
  try {
    await api(`/transactions/${id}`, { method: 'DELETE' });
    toast('Đã xóa giao dịch.');
  } catch (err) { report(err); }
  await refresh();
}

function changeMonth(delta) {
  state.month = new Date(state.month.getFullYear(), state.month.getMonth() + delta, 1);
  refresh();
}

/* ---------- Sự kiện ---------- */
function bindEvents() {
  $$('[data-auth]').forEach(b => b.onclick = () => setAuthMode(b.dataset.auth));
  $('#auth-form').onsubmit = handleAuth;
  $('#fill-demo').onclick = () => {
    setAuthMode('login');
    $('#auth-form').email.value = 'demo@example.com';
    $('#auth-form').password.value = 'Demo@123456';
  };
  $('#logout').onclick = logout;
  $$('[data-view]').forEach(b => b.onclick = () => navigate(b.dataset.view));

  $$('[data-add]').forEach(b => b.onclick = () => b.dataset.add === 'task' ? openTask() : openMoney());
  $('#fab').onclick = () => state.view === 'tasks' ? openTask() : openMoney();
  $$('[data-close]').forEach(b => b.onclick = () => b.closest('dialog').close());

  let timer;
  $('#task-search').oninput = () => { clearTimeout(timer); timer = setTimeout(refresh, 350); };
  $('#task-priority').onchange = refresh;
  $$('[data-status]').forEach(b => b.onclick = () => {
    state.status = b.dataset.status;
    $$('[data-status]').forEach(x => x.classList.toggle('active', x === b));
    refresh();
  });
  $('#task-form').onsubmit = saveTask;
  $('#board').onclick = handleBoard;

  $('#month-prev').onclick = () => changeMonth(-1);
  $('#month-next').onclick = () => changeMonth(1);
  $('#money-type').onchange = refresh;
  $('#tx-more').onclick = () => loadMoney(true).catch(report);
  $('#tx-list').onclick = handleTxList;
  $('#money-form').onsubmit = saveMoney;
  $('#money-form').elements.type.onchange = e => fillCategories(e.target.value);
}

async function init() {
  bindEvents();
  try {
    showApp(await api('/auth/me'));
  } catch (err) {
    showAuth();
    if (err.status !== 401) report(err);
  }
}

init();
