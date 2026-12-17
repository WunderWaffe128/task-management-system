import { useEffect, useMemo, useState } from 'react';
import type { FormEvent } from 'react';

type Profile = { id: number; fullName: string; email: string; position: string | null; skills: string | null; organizationId: number | null; role: string; avatarUrl: string | null; organizationName: string | null; isOrganizationOwner: boolean; aiModel: string; aiStyle: string; deadlineNotificationsEnabled: boolean; deadlineReminderHours: number };
type Project = { id: number; title: string; description: string; status: string; startDate: string | null; deadline: string | null; color: string; taskCount: number };
type Member = { id: number; fullName: string; email: string; avatarUrl: string | null; skills: string | null; role: string; position: string | null; isOwner: boolean };
type Organization = { id: number; name: string; createDate: string | null; ownerName: string | null; ownerAvatarUrl: string | null; employeeCount: number; projectCount: number };
type OrganizationApplication = { id: number; userId: number; fullName: string; email: string; avatarUrl: string | null; organizationId: number; message: string | null; status: string; createdAt: string };
type SubTask = { id: number; title: string; description: string; status: string; deadline: string | null; estimatedHours: number | null; assigneeId: number | null; assigneeName: string | null; assigneeAvatarUrl: string | null };
type TaskCard = { id: number; projectId: number; title: string; description: string; status: Status; priority: string; deadline: string; estimatedHours: number | null; assigneeId: number | null; assigneeName: string | null; assigneeAvatarUrl: string | null; subTasks: SubTask[] };
type Status = 'To Do' | 'In Progress' | 'Done';
type Toast = { text: string; error?: boolean } | null;
type ThemeMode = 'light' | 'dark' | 'system';
type UiScale = 1 | 1.1 | 1.2;
type AppNotification = { id: number; title: string; message: string; isRead: boolean; createdAt: string; taskId: number | null; kind: string | null };

const statuses: { id: Status; title: string; icon: string }[] = [
  { id: 'To Do', title: 'Нужно сделать', icon: '○' },
  { id: 'In Progress', title: 'В работе', icon: '◐' },
  { id: 'Done', title: 'Готово', icon: '●' },
];

const emptyProject = { title: '', description: '', status: 'Planning', startDate: '', deadline: '', color: '#6366f1' };
type SubTaskForm = { id?: number; title: string; description: string; estimatedHours: string; assigneeId: string; deadline: string };
const emptyTask = { title: '', description: '', status: 'To Do' as Status, priority: 'Medium', deadline: '', estimatedHours: '', assigneeId: '', subTasks: [] as SubTaskForm[] };

function parseLocalDate(value: string) {
  const [year, month, day] = value.slice(0, 10).split('-').map(Number);
  return new Date(year, month - 1, day);
}

function isOverdueDate(value: string) {
  return parseLocalDate(value).getTime() < new Date().setHours(0, 0, 0, 0);
}

function roleRank(role: string) {
  return ({ Applicant: 0, Developer: 1, Manager: 2, Director: 3, Admin: 4 } as Record<string, number>)[role] ?? -1;
}

function updateFavicon(accent: string, theme: 'light' | 'dark') {
  const outline = theme === 'dark' ? '#f8fafc' : '#111827';
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64"><rect x="5" y="18" width="17" height="39" rx="6" fill="${accent}"/><rect x="23" y="7" width="18" height="50" rx="6" fill="${accent}"/><rect x="42" y="23" width="17" height="34" rx="6" fill="${accent}"/><g fill="white"><rect x="9" y="26" width="9" height="6" rx="2"/><rect x="9" y="38" width="9" height="6" rx="2"/><rect x="28" y="15" width="9" height="6" rx="2"/><rect x="28" y="27" width="9" height="6" rx="2"/></g><rect x="27" y="39" width="11" height="11" rx="3" fill="#22d3ee"/><path d="m30 44 2 2 4-5" fill="none" stroke="white" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/><path d="M5 57h54" stroke="${outline}" stroke-opacity=".2"/></svg>`;
  let link = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
  if (!link) { link = document.createElement('link'); link.rel = 'icon'; document.head.appendChild(link); }
  link.type = 'image/svg+xml';
  link.href = `data:image/svg+xml,${encodeURIComponent(svg)}`;
}

function BrandLogo({ compact = false }: { compact?: boolean }) {
  return <div className={`brand-logo ${compact ? 'compact' : ''}`} aria-label="TaskManager">
    <svg className="brand-logo-mark" viewBox="0 0 72 64" aria-hidden="true">
      <rect className="logo-column" x="3" y="19" width="20" height="40" rx="7" />
      <rect className="logo-column" x="25" y="5" width="21" height="54" rx="7" />
      <rect className="logo-column" x="48" y="24" width="20" height="35" rx="7" />
      <g className="logo-task"><rect x="7" y="27" width="12" height="7" rx="2.5" /><rect x="7" y="41" width="12" height="7" rx="2.5" /><rect x="30" y="14" width="12" height="7" rx="2.5" /><rect x="30" y="28" width="12" height="7" rx="2.5" /><rect x="52" y="33" width="12" height="7" rx="2.5" /></g>
      <rect className="logo-check-card" x="29" y="42" width="14" height="13" rx="4" />
      <path d="m32.5 48 2.4 2.4 4.8-5.3" className="logo-check" />
    </svg>
    <span className="brand-logo-word">Task<span>Manager</span></span>
  </div>;
}

function parseError(body: unknown, fallback: string) {
  if (typeof body === 'string') return body;
  if (body && typeof body === 'object' && 'message' in body) return String((body as { message: unknown }).message);
  return fallback;
}

async function request<T>(path: string, options: RequestInit = {}, token?: string | null): Promise<T> {
  const isFormData = options.body instanceof FormData;
  const response = await fetch(path, {
    ...options,
    headers: {
      ...(options.body && !isFormData ? { 'Content-Type': 'application/json' } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...options.headers,
    },
  });
  const text = await response.text();
  let body: unknown = null;
  if (text) {
    try { body = JSON.parse(text); } catch { body = text; }
  }
  if (!response.ok) throw new Error(parseError(body, `Ошибка ${response.status}`));
  return body as T;
}

function AuthScreen({ onLogin, theme, setTheme, accent, setAccent, uiScale, setUiScale }: { onLogin: (token: string, profile: Profile) => void; theme: ThemeMode; setTheme: (theme: ThemeMode) => void; accent: string; setAccent: (accent: string) => void; uiScale: UiScale; setUiScale: (scale: UiScale) => void }) {
  const [mode, setMode] = useState<'login' | 'register' | 'forgot' | 'reset'>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [fullName, setFullName] = useState('');
  const [position, setPosition] = useState('');
  const [skills, setSkills] = useState('');
  const [code, setCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<Toast>(null);
  const [appearanceOpen, setAppearanceOpen] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setMessage(null);
    try {
      if (mode === 'login') {
        const result = await request<{ token: string; user: Profile }>('/api/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) });
        onLogin(result.token, result.user);
      } else if (mode === 'register') {
        await request('/api/auth/register', { method: 'POST', body: JSON.stringify({ fullName, email, password, position, skills }) });
        setMode('login'); setMessage({ text: 'Аккаунт создан. Теперь войдите.' });
      } else if (mode === 'forgot') {
        const result = await request<{ message: string }>('/api/auth/forgot-password', { method: 'POST', body: JSON.stringify({ email }) });
        setMode('reset'); setMessage({ text: result.message });
      } else {
        const result = await request<{ message: string }>('/api/auth/reset-password', { method: 'POST', body: JSON.stringify({ email, code, newPassword: password }) });
        setMode('login'); setCode(''); setPassword(''); setMessage({ text: result.message });
      }
    } catch (error) {
      setMessage({ text: error instanceof Error ? error.message : 'Неизвестная ошибка', error: true });
    } finally { setBusy(false); }
  }

  const title = mode === 'login' ? 'С возвращением' : mode === 'register' ? 'Создать аккаунт' : mode === 'forgot' ? 'Забыли пароль?' : 'Введите код';
  return <div className="auth-page">
    <button className="auth-theme-button" type="button" onClick={() => setAppearanceOpen(x => !x)} aria-label="Настроить оформление">◐</button>
    {appearanceOpen && <div className="auth-appearance"><AppearancePanel theme={theme} setTheme={setTheme} accent={accent} setAccent={setAccent} uiScale={uiScale} setUiScale={setUiScale} /></div>}
    <section className="auth-promo">
      <BrandLogo />
      <div className="promo-copy"><span className="eyebrow">РАБОТА БЕЗ ХАОСА</span><h1>Проекты движутся.<br /><em>Команда видит главное.</em></h1><p>Задачи, сроки, подзадачи и умные подсказки Groq — в одном рабочем пространстве.</p></div>
      <div className="promo-board"><div><b>Редизайн продукта</b><span>12 задач · 68%</span></div><div className="mini-progress"><i /></div><div className="mini-cards"><span>Исследование ✓</span><span>Прототипирование</span><span className="late">Дедлайн сегодня</span></div></div>
    </section>
    <section className="auth-panel">
      <form className="auth-card" onSubmit={submit}>
        <div className="mobile-brand"><BrandLogo /></div>
        <span className="eyebrow">ЛИЧНЫЙ КАБИНЕТ</span><h2>{title}</h2>
        <p className="muted">{mode === 'forgot' ? 'Отправим шестизначный код на вашу почту.' : mode === 'reset' ? 'Введите шестизначный код из письма.' : 'Продолжите работу со своей командой.'}</p>
        {mode === 'register' && <label>Имя<input value={fullName} onChange={e => setFullName(e.target.value)} required minLength={2} placeholder="Анна Смирнова" /></label>}
        {mode === 'register' && <><label>Должность<input value={position} onChange={e => setPosition(e.target.value)} required minLength={2} placeholder="Frontend-разработчик" /></label><label>Навыки<textarea value={skills} onChange={e => setSkills(e.target.value)} required minLength={2} rows={3} placeholder="React, TypeScript, UI/UX" /></label></>}
        <label>Почта<input type="email" value={email} onChange={e => setEmail(e.target.value)} required placeholder="name@example.com" /></label>
        {mode === 'reset' && <label>Код из письма<input className="code-input" inputMode="numeric" value={code} onChange={e => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))} required pattern="[0-9]{6}" placeholder="000000" /></label>}
        {(mode === 'login' || mode === 'register' || mode === 'reset') && <PasswordField label={mode === 'reset' ? 'Новый пароль' : 'Пароль'} value={password} onChange={setPassword} />}
        {message && <div className={message.error ? 'notice error' : 'notice'}>{message.text}</div>}
        <button className="primary wide" disabled={busy}>{busy ? 'Подождите…' : mode === 'login' ? 'Войти' : mode === 'register' ? 'Зарегистрироваться' : mode === 'forgot' ? 'Получить код' : 'Сменить пароль'}</button>
        <div className="auth-links">
          {mode === 'login' && <><button type="button" onClick={() => setMode('forgot')}>Забыли пароль?</button><button type="button" onClick={() => setMode('register')}>Создать аккаунт</button></>}
          {mode !== 'login' && <button type="button" onClick={() => setMode('login')}>← Вернуться ко входу</button>}
        </div>
      </form>
    </section>
  </div>;
}

function PasswordField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  const [visible, setVisible] = useState(false);
  return <label>{label}<div className="password-field"><input type={visible ? 'text' : 'password'} value={value} onChange={e => onChange(e.target.value)} required minLength={8} placeholder="Не менее 8 символов" /><button type="button" className="password-toggle" onClick={() => setVisible(x => !x)} aria-label={visible ? 'Скрыть пароль' : 'Показать пароль'} title={visible ? 'Скрыть пароль' : 'Показать пароль'}>{visible ? <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 3l18 18M10.6 10.7a2 2 0 002.7 2.7M9.9 4.2A10.7 10.7 0 0112 4c5.5 0 9 5.2 9 5.2a15.7 15.7 0 01-2.7 3.2M6.2 6.2C4.1 7.6 3 9.2 3 9.2s3.5 5.2 9 5.2c1 0 2-.2 2.8-.5" /></svg> : <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 12s3.5-5.2 9-5.2S21 12 21 12s-3.5 5.2-9 5.2S3 12 3 12z" /><circle cx="12" cy="12" r="2.5" /></svg>}</button></div></label>;
}

function Modal({ title, children, onClose }: { title: string; children: React.ReactNode; onClose: () => void }) {
  return <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && onClose()}><section className="modal"><header><h2>{title}</h2><button className="icon-button" onClick={onClose}>×</button></header>{children}</section></div>;
}

function App() {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('tm-token'));
  const [profile, setProfile] = useState<Profile | null>(null);
  const [projects, setProjects] = useState<Project[]>([]);
  const [selectedProjectId, setSelectedProjectId] = useState<number | null>(null);
  const [tasks, setTasks] = useState<TaskCard[]>([]);
  const [members, setMembers] = useState<Member[]>([]);
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [myApplications, setMyApplications] = useState<OrganizationApplication[]>([]);
  const [pendingApplications, setPendingApplications] = useState<OrganizationApplication[]>([]);
  const [applicationMessage, setApplicationMessage] = useState('');
  const [applyingTo, setApplyingTo] = useState<number | null>(null);
  const [view, setView] = useState<'board' | 'team'>('board');
  const [toast, setToast] = useState<Toast>(null);
  const [loading, setLoading] = useState(false);
  const [projectModal, setProjectModal] = useState(false);
  const [editingProjectId, setEditingProjectId] = useState<number | null>(null);
  const [taskModal, setTaskModal] = useState(false);
  const [editingTaskId, setEditingTaskId] = useState<number | null>(null);
  const [editingMember, setEditingMember] = useState<Member | null>(null);
  const [memberForm, setMemberForm] = useState({ role: 'Developer' });
  const [settingsOpen, setSettingsOpen] = useState(false);
  const [appearanceSettingsOpen, setAppearanceSettingsOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(() => localStorage.getItem('tm-sidebar-collapsed') === 'true');
  const [notifications, setNotifications] = useState<AppNotification[]>([]);
  const [notificationOpen, setNotificationOpen] = useState(false);
  const [profileSaving, setProfileSaving] = useState(false);
  const [profileForm, setProfileForm] = useState({ fullName: '', email: '', position: '', skills: '', organizationName: '', aiModel: 'openai/gpt-oss-20b', aiStyle: 'Balanced', deadlineNotificationsEnabled: true, deadlineReminderHours: 24 });
  const [organizationName, setOrganizationName] = useState('');
  const [projectForm, setProjectForm] = useState(emptyProject);
  const [taskForm, setTaskForm] = useState(emptyTask);
  const [aiTopic, setAiTopic] = useState('');
  const [aiBusy, setAiBusy] = useState(false);
  const [theme, setTheme] = useState<ThemeMode>(() => {
    const stored = localStorage.getItem('tm-theme');
    return stored === 'dark' || stored === 'system' ? stored : 'light';
  });
  const [accent, setAccent] = useState(() => localStorage.getItem('tm-accent') ?? '#6366f1');
  const [compact, setCompact] = useState(() => localStorage.getItem('tm-compact') === 'true');
  const [uiScale, setUiScale] = useState<UiScale>(() => {
    const stored = Number(localStorage.getItem('tm-ui-scale'));
    return stored === 1.1 || stored === 1.2 ? stored : 1;
  });

  const selectedProject = projects.find(x => x.id === selectedProjectId) ?? null;
  const canManageWork = Boolean(profile && ['Admin', 'Director', 'Manager'].includes(profile.role));
  const assignableRoles = profile?.role === 'Admin' ? ['Developer', 'Manager', 'Director'] : profile?.role === 'Director' ? ['Developer', 'Manager'] : ['Developer'];
  const taskGroups = useMemo(() => Object.fromEntries(statuses.map(x => [x.id, tasks.filter(t => t.status === x.id)])) as Record<Status, TaskCard[]>, [tasks]);

  useEffect(() => {
    const media = window.matchMedia('(prefers-color-scheme: dark)');
    const applyTheme = () => { const resolved = theme === 'system' ? (media.matches ? 'dark' : 'light') : theme; document.documentElement.dataset.theme = resolved; updateFavicon(accent, resolved); };
    applyTheme();
    media.addEventListener('change', applyTheme);
    document.documentElement.style.setProperty('--accent', accent);
    document.documentElement.style.setProperty('--ui-scale', String(uiScale));
    document.documentElement.dataset.compact = String(compact);
    localStorage.setItem('tm-theme', theme); localStorage.setItem('tm-accent', accent); localStorage.setItem('tm-compact', String(compact)); localStorage.setItem('tm-ui-scale', String(uiScale));
    return () => media.removeEventListener('change', applyTheme);
  }, [theme, accent, compact, uiScale]);

  useEffect(() => {
    if (!token) return;
    request<Profile>('/api/auth/me', {}, token).then(setProfile).catch(logout);
    loadProjects(); loadMembers(); loadOrganizations(); loadMyApplications(); loadNotifications();
    const timer = window.setInterval(loadNotifications, 60000);
    return () => window.clearInterval(timer);
  }, [token]);

  useEffect(() => {
    if (!profile) return;
    setProfileForm({ fullName: profile.fullName, email: profile.email, position: profile.position ?? '', skills: profile.skills ?? '', organizationName: profile.organizationName ?? '', aiModel: profile.aiModel || 'openai/gpt-oss-20b', aiStyle: profile.aiStyle || 'Balanced', deadlineNotificationsEnabled: profile.deadlineNotificationsEnabled ?? true, deadlineReminderHours: profile.deadlineReminderHours || 24 });
  }, [profile]);

  useEffect(() => { if (selectedProjectId && token) loadTasks(selectedProjectId); }, [selectedProjectId, token]);
  useEffect(() => { if (view === 'team' && profile?.organizationId) { loadMembers(); loadPendingApplications(profile.organizationId); } }, [view, profile?.organizationId]);
  useEffect(() => { if (toast) { const id = setTimeout(() => setToast(null), 4200); return () => clearTimeout(id); } }, [toast]);

  function login(nextToken: string, nextProfile: Profile) { localStorage.setItem('tm-token', nextToken); setToken(nextToken); setProfile(nextProfile); }
  function logout() { localStorage.removeItem('tm-token'); setToken(null); setProfile(null); setProjects([]); setTasks([]); }
  async function loadProjects() {
    if (!token) return;
    try { const data = await request<Project[]>('/api/projects', {}, token); setProjects(data); setSelectedProjectId(current => current && data.some(x => x.id === current) ? current : data[0]?.id ?? null); } catch (e) { showError(e); }
  }
  async function loadMembers() { if (token) try { setMembers(await request<Member[]>('/api/projects/members', {}, token)); } catch { /* empty org */ } }
  async function loadOrganizations() { try { setOrganizations(await request<Organization[]>('/api/organizations')); } catch (e) { showError(e); } }
  async function loadMyApplications() { if (token) try { setMyApplications(await request<OrganizationApplication[]>('/api/organizationapplications/my', {}, token)); } catch (e) { showError(e); } }
  async function loadPendingApplications(organizationId: number) { if (token) try { setPendingApplications(await request<OrganizationApplication[]>(`/api/organizationapplications/${organizationId}`, {}, token)); } catch { setPendingApplications([]); } }
  async function loadTasks(projectId: number) { if (token) { setLoading(true); try { setTasks(await request<TaskCard[]>(`/api/tasks?projectId=${projectId}`, {}, token)); } catch (e) { showError(e); } finally { setLoading(false); } } }
  async function loadNotifications() { if (token) try { setNotifications(await request<AppNotification[]>('/api/notifications', {}, token)); } catch { /* retry on next poll */ } }
  function showError(error: unknown) { setToast({ text: error instanceof Error ? error.message : 'Неизвестная ошибка', error: true }); }

  async function createOrganization(event: FormEvent) {
    event.preventDefault(); if (!token) return;
    try { await request('/api/organizations', { method: 'POST', body: JSON.stringify({ name: organizationName }) }, token); setOrganizationName(''); setProfile(await request<Profile>('/api/auth/me', {}, token)); await loadMembers(); setToast({ text: 'Организация создана. Можно добавлять проекты.' }); }
    catch (e) { showError(e); }
  }

  async function applyToOrganization(organizationId: number) {
    if (!token) return;
    setApplyingTo(organizationId);
    try {
      await request('/api/organizationapplications', { method: 'POST', body: JSON.stringify({ organizationId, message: applicationMessage || null }) }, token);
      setApplicationMessage(''); await loadMyApplications(); setToast({ text: 'Заявка отправлена владельцу организации' });
    } catch (e) { showError(e); } finally { setApplyingTo(null); }
  }

  async function reviewApplication(applicationId: number, decision: 'approve' | 'reject', role = 'Developer') {
    if (!token || !profile?.organizationId) return;
    try {
      await request(`/api/organizationapplications/${applicationId}/${decision}`, { method: 'POST', body: decision === 'approve' ? JSON.stringify({ role }) : undefined }, token);
      await Promise.all([loadPendingApplications(profile.organizationId), loadMembers()]);
      setToast({ text: decision === 'approve' ? 'Сотрудник добавлен в команду' : 'Заявка отклонена' });
    } catch (e) { showError(e); }
  }

  async function refreshProfile() {
    if (!token) return;
    try { const next = await request<Profile>('/api/auth/me', {}, token); setProfile(next); if (next.organizationId) { await loadProjects(); await loadMembers(); } } catch (e) { showError(e); }
  }

  function openEditMember(member: Member) {
    setEditingMember(member);
    setMemberForm({ role: member.role });
  }

  async function saveMember(event: FormEvent) {
    event.preventDefault(); if (!token || !editingMember) return;
    try { await request(`/api/team/${editingMember.id}`, { method: 'PUT', body: JSON.stringify(memberForm) }, token); setEditingMember(null); await loadMembers(); setToast({ text: 'Данные сотрудника обновлены' }); }
    catch (e) { showError(e); }
  }

  async function removeMember(member: Member) {
    if (!token || member.isOwner) return;
    if (!window.confirm(`Убрать ${member.fullName} из команды? Назначенные задачи останутся без исполнителя.`)) return;
    try { await request(`/api/team/${member.id}`, { method: 'DELETE' }, token); await loadMembers(); setToast({ text: 'Сотрудник удалён из команды' }); }
    catch (e) { showError(e); }
  }

  async function saveProfile(event: FormEvent) {
    event.preventDefault(); if (!token) return;
    setProfileSaving(true);
    try { const next = await request<Profile>('/api/profile', { method: 'PUT', body: JSON.stringify(profileForm) }, token); setProfile(next); await loadOrganizations(); setToast({ text: 'Настройки профиля сохранены' }); }
    catch (e) { showError(e); } finally { setProfileSaving(false); }
  }

  async function uploadAvatar(file: File | undefined) {
    if (!token || !file) return;
    const form = new FormData(); form.append('file', file);
    try { setProfile(await request<Profile>('/api/profile/avatar', { method: 'POST', body: form }, token)); setToast({ text: 'Фото профиля обновлено' }); }
    catch (e) { showError(e); }
  }

  async function deleteAvatar() {
    if (!token) return;
    try { setProfile(await request<Profile>('/api/profile/avatar', { method: 'DELETE' }, token)); }
    catch (e) { showError(e); }
  }

  async function readAllNotifications() {
    if (!token) return;
    try { await request('/api/notifications/read-all', { method: 'POST' }, token); setNotifications(items => items.map(x => ({ ...x, isRead: true }))); }
    catch (e) { showError(e); }
  }

  async function saveProject(event: FormEvent) {
    event.preventDefault(); if (!token) return;
    try {
      await request(editingProjectId ? `/api/projects/${editingProjectId}` : '/api/projects', { method: editingProjectId ? 'PUT' : 'POST', body: JSON.stringify({ ...projectForm, startDate: projectForm.startDate || null, deadline: projectForm.deadline || null }) }, token);
      const wasEditing = Boolean(editingProjectId);
      setProjectModal(false); setEditingProjectId(null); setProjectForm(emptyProject); setAiTopic(''); await loadProjects(); setToast({ text: wasEditing ? 'Проект обновлён' : 'Проект создан' });
    } catch (e) { showError(e); }
  }

  function openCreateProject() {
    setEditingProjectId(null); setProjectForm({ ...emptyProject, color: accent }); setAiTopic(''); setProjectModal(true);
  }

  function openEditProject() {
    if (!selectedProject) return;
    setEditingProjectId(selectedProject.id);
    setProjectForm({ title: selectedProject.title, description: selectedProject.description, status: selectedProject.status, startDate: selectedProject.startDate?.slice(0, 10) ?? '', deadline: selectedProject.deadline?.slice(0, 10) ?? '', color: selectedProject.color });
    setAiTopic(''); setProjectModal(true);
  }

  async function deleteProject() {
    if (!token || !selectedProject) return;
    if (!window.confirm(`Удалить проект «${selectedProject.title}» вместе со всеми задачами? Это действие нельзя отменить.`)) return;
    try { await request(`/api/projects/${selectedProject.id}`, { method: 'DELETE' }, token); setSelectedProjectId(null); setTasks([]); await loadProjects(); setToast({ text: 'Проект удалён' }); }
    catch (e) { showError(e); }
  }

  async function suggestProject() {
    if (!token || aiTopic.trim().length < 3) return;
    setAiBusy(true);
    try {
      const data = await request<{ title: string; description: string; status: string; startDate: string; deadline: string; color: string }>('/api/ai/project-suggestion', { method: 'POST', body: JSON.stringify({ topic: aiTopic }) }, token);
      setProjectForm({ title: data.title, description: data.description, status: data.status || 'Planning', startDate: data.startDate, deadline: data.deadline, color: /^#[0-9a-f]{6}$/i.test(data.color) ? data.color : accent });
    } catch (e) { showError(e); } finally { setAiBusy(false); }
  }

  async function suggestTask() {
    if (!token || !selectedProjectId || aiTopic.trim().length < 3) return;
    setAiBusy(true);
    try {
      const data = await request<{ title: string; description: string; priority: string; deadline: string; estimatedHours: number; assigneeId: number | null; subTasks: { title: string; description: string; estimatedHours: number }[] }>('/api/ai/task-suggestion', { method: 'POST', body: JSON.stringify({ topic: aiTopic, projectId: selectedProjectId }) }, token);
      setTaskForm({ title: data.title, description: data.description, status: 'To Do', priority: data.priority, deadline: data.deadline, estimatedHours: String(data.estimatedHours ?? ''), assigneeId: data.assigneeId ? String(data.assigneeId) : '', subTasks: data.subTasks.map(x => ({ ...x, estimatedHours: String(x.estimatedHours ?? ''), assigneeId: '', deadline: data.deadline })) });
    } catch (e) { showError(e); } finally { setAiBusy(false); }
  }

  async function saveTask(event: FormEvent) {
    event.preventDefault(); if (!token || !selectedProjectId) return;
    try {
      const created = await request<{ id?: number; emailNotificationSent: boolean }>(editingTaskId ? `/api/tasks/${editingTaskId}` : '/api/tasks', { method: editingTaskId ? 'PUT' : 'POST', body: JSON.stringify({ projectId: selectedProjectId, ...taskForm, assigneeId: taskForm.assigneeId ? Number(taskForm.assigneeId) : null, estimatedHours: taskForm.estimatedHours ? Number(taskForm.estimatedHours) : null, subTasks: taskForm.subTasks.map(x => ({ ...x, assigneeId: x.assigneeId ? Number(x.assigneeId) : null, deadline: x.deadline || null, estimatedHours: x.estimatedHours ? Number(x.estimatedHours) : null })) }) }, token);
      const hadAssignee = Boolean(taskForm.assigneeId);
      const wasEditing = Boolean(editingTaskId);
      setTaskModal(false); setEditingTaskId(null); setTaskForm(emptyTask); setAiTopic(''); await loadTasks(selectedProjectId); await loadProjects(); setToast({ text: wasEditing ? 'Задача и подзадачи обновлены' : hadAssignee ? (created.emailNotificationSent ? 'Задача создана, письмо отправлено сотруднику' : 'Задача создана, уведомление появится в приложении. Письмо отправить не удалось') : 'Задача добавлена на доску' });
    } catch (e) { showError(e); }
  }

  function openCreateTask() {
    setEditingTaskId(null); setTaskForm(emptyTask); setAiTopic(''); setTaskModal(true);
  }

  function openEditTask(task: TaskCard) {
    setEditingTaskId(task.id);
    setTaskForm({
      title: task.title, description: task.description, status: task.status, priority: task.priority,
      deadline: task.deadline.slice(0, 10), estimatedHours: task.estimatedHours == null ? '' : String(task.estimatedHours),
      assigneeId: task.assigneeId == null ? '' : String(task.assigneeId),
      subTasks: task.subTasks.map(x => ({ id: x.id, title: x.title, description: x.description, estimatedHours: x.estimatedHours == null ? '' : String(x.estimatedHours), assigneeId: x.assigneeId == null ? '' : String(x.assigneeId), deadline: x.deadline?.slice(0, 10) ?? '' }))
    });
    setAiTopic(''); setTaskModal(true);
  }

  async function deleteTask() {
    if (!token || !editingTaskId || !selectedProjectId) return;
    if (!window.confirm('Удалить задачу вместе с подзадачами? Это действие нельзя отменить.')) return;
    try { await request(`/api/tasks/${editingTaskId}`, { method: 'DELETE' }, token); setTaskModal(false); setEditingTaskId(null); await loadTasks(selectedProjectId); await loadProjects(); setToast({ text: 'Задача удалена' }); }
    catch (e) { showError(e); }
  }

  async function moveTask(id: number, status: Status) {
    if (!token) return;
    const previous = tasks; setTasks(items => items.map(x => x.id === id ? { ...x, status } : x));
    try { await request(`/api/tasks/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }, token); }
    catch (e) { setTasks(previous); showError(e); }
  }

  async function toggleSubTask(taskId: number, subTask: SubTask) {
    if (!token) return;
    const status = subTask.status === 'Done' ? 'To Do' : 'Done';
    try { await request(`/api/tasks/subtasks/${subTask.id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }, token); setTasks(items => items.map(t => t.id === taskId ? { ...t, subTasks: t.subTasks.map(s => s.id === subTask.id ? { ...s, status } : s) } : t)); }
    catch (e) { showError(e); }
  }

  if (!token) return <AuthScreen onLogin={login} theme={theme} setTheme={setTheme} accent={accent} setAccent={setAccent} uiScale={uiScale} setUiScale={setUiScale} />;
  return <div className={`app-shell ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`}>
    <aside className="sidebar">
      <BrandLogo compact />
      <button className="sidebar-collapse" title={sidebarCollapsed ? 'Развернуть меню' : 'Свернуть меню'} onClick={() => setSidebarCollapsed(value => { localStorage.setItem('tm-sidebar-collapsed', String(!value)); return !value; })}>{sidebarCollapsed ? '›' : '‹'}</button>
      <nav><button title="Доска" className={view === 'board' ? 'active' : ''} onClick={() => setView('board')}><span>▦</span><i>Доска</i></button><button title="Команда" className={view === 'team' ? 'active' : ''} onClick={() => setView('team')}><span>◎</span><i>Команда</i></button></nav>
      <div className="side-heading"><span>ПРОЕКТЫ</span>{canManageWork && <button title="Создать проект" onClick={openCreateProject} disabled={!profile?.organizationId}>+</button>}</div>
      <div className="project-list">{projects.map(project => <button title={project.title} key={project.id} className={project.id === selectedProjectId ? 'selected' : ''} onClick={() => setSelectedProjectId(project.id)}><i style={{ background: project.color }} /><span>{project.title}</span><b>{project.taskCount}</b></button>)}</div>
      <div className="sidebar-footer"><div className="sidebar-tools"><button title="Оформление" onClick={() => setAppearanceSettingsOpen(true)}><span>◐</span><i>Оформление</i></button><button title="Настройки профиля" onClick={() => setSettingsOpen(true)}><span>⚙</span><i>Настройки</i></button></div><div className="user-chip">{profile?.avatarUrl ? <img src={profile.avatarUrl} alt="Фото профиля" /> : <span>{profile?.fullName?.slice(0, 2).toUpperCase() ?? 'TM'}</span>}<div><b>{profile?.fullName ?? 'Пользователь'}</b><small>{profile?.email}</small></div><button className="logout-button" onClick={logout} title="Выйти из аккаунта"><span>↗</span><i>Выйти</i></button></div></div>
    </aside>
    <main className="workspace">
      <header className="topbar"><div><p>{profile?.organizationName ?? 'Рабочее пространство'}</p><h1>{view === 'team' ? 'Команда' : selectedProject?.title ?? 'Проекты'}</h1></div><div className="top-actions"><div className="notification-wrap"><button className="icon-button notification-button" onClick={() => setNotificationOpen(x => !x)} title="Уведомления">♢{notifications.some(x => !x.isRead) && <b>{notifications.filter(x => !x.isRead).length}</b>}</button>{notificationOpen && <div className="notification-popover"><header><b>Уведомления</b><button onClick={readAllNotifications}>Прочитать все</button></header>{notifications.length === 0 ? <p className="empty-note">Новых уведомлений нет.</p> : notifications.map(item => <article className={item.isRead ? '' : 'unread'} key={item.id}><span>{item.kind === 'Overdue' ? '!' : '◷'}</span><div><b>{item.title}</b><p>{item.message}</p><small>{new Date(item.createdAt).toLocaleString('ru-RU')}</small></div></article>)}</div>}</div>{view === 'board' && canManageWork && <button className="primary" disabled={!selectedProject} onClick={openCreateTask}>＋ Новая задача</button>}</div></header>
      {!profile?.organizationId ? <ApplicantWorkspace organizations={organizations} applications={myApplications} message={applicationMessage} setMessage={setApplicationMessage} applyingTo={applyingTo} onApply={applyToOrganization} organizationName={organizationName} setOrganizationName={setOrganizationName} onCreateOrganization={createOrganization} onRefresh={refreshProfile} />
      : view === 'team' ? <TeamWorkspace organization={organizations.find(x => x.id === profile.organizationId) ?? null} members={members} applications={pendingApplications} reviewerRole={canManageWork ? profile.role : null} onReview={reviewApplication} onEdit={openEditMember} onRemove={removeMember} />
      : projects.length === 0 ? <section className="onboarding"><span className="big-icon">◇</span><h2>{canManageWork ? 'Первый проект начинается здесь' : 'Проектов пока нет'}</h2><p>{canManageWork ? 'Создайте его вручную или попросите Groq заполнить сроки и описание.' : 'Менеджер или руководитель добавит первый проект.'}</p>{canManageWork && <button className="primary" onClick={openCreateProject}>＋ Создать проект</button>}</section>
      : <>
        <section className="project-summary"><div><span className="project-dot" style={{ background: selectedProject?.color }} /><p>{selectedProject?.description}</p></div><div className="summary-stats"><span><b>{tasks.length}</b> задач</span><span><b>{tasks.filter(x => x.status === 'Done').length}</b> готово</span><span className={selectedProject?.deadline && isOverdueDate(selectedProject.deadline) ? 'overdue-text' : ''}>◷ {selectedProject?.deadline ? parseLocalDate(selectedProject.deadline).toLocaleDateString('ru-RU') : 'Без срока'}</span></div>{canManageWork && <div className="project-actions"><button onClick={openEditProject}>✎ Изменить</button><button className="danger" onClick={deleteProject}>Удалить</button></div>}</section>
        <section className="kanban">{statuses.map(column => <div className="kanban-column" key={column.id} onDragOver={e => e.preventDefault()} onDrop={e => { const id = Number(e.dataTransfer.getData('text/task')); if (id) moveTask(id, column.id); }}><header><span>{column.icon} {column.title}</span><b>{taskGroups[column.id]?.length ?? 0}</b></header><div className="card-stack">{loading ? <div className="skeleton" /> : taskGroups[column.id]?.map(task => <TaskItem key={task.id} task={task} currentUserId={profile.id} canManage={canManageWork} onEdit={openEditTask} onToggleSubTask={toggleSubTask} />)}{canManageWork && <button className="add-card" onClick={openCreateTask}>＋ Добавить задачу</button>}</div></div>)}</section>
      </>}
    </main>

    {projectModal && <Modal title={editingProjectId ? 'Изменить проект' : 'Новый проект'} onClose={() => setProjectModal(false)}><form className="form-grid" onSubmit={saveProject}><AiBox topic={aiTopic} setTopic={setAiTopic} busy={aiBusy} onGenerate={suggestProject} placeholder="Например: запустить интернет-магазин одежды" /><label className="full">Название<input value={projectForm.title} onChange={e => setProjectForm({ ...projectForm, title: e.target.value })} required /></label><label className="full">Описание<textarea value={projectForm.description} onChange={e => setProjectForm({ ...projectForm, description: e.target.value })} required rows={4} /></label><label>Статус<select value={projectForm.status} onChange={e => setProjectForm({ ...projectForm, status: e.target.value })}><option value="Planning">Планирование</option><option value="Active">Активен</option><option value="On Hold">Приостановлен</option><option value="Completed">Завершён</option><option value="Cancelled">Отменён</option></select></label><label>Цвет проекта<input type="color" value={projectForm.color} onChange={e => setProjectForm({ ...projectForm, color: e.target.value })} /></label><label>Дата начала<input type="date" value={projectForm.startDate} onChange={e => setProjectForm({ ...projectForm, startDate: e.target.value })} /></label><label>Срок<input type="date" value={projectForm.deadline} onChange={e => setProjectForm({ ...projectForm, deadline: e.target.value })} /></label><div className="form-actions full"><button type="button" className="ghost" onClick={() => setProjectModal(false)}>Отмена</button><button className="primary">{editingProjectId ? 'Сохранить изменения' : 'Создать проект'}</button></div></form></Modal>}
    {taskModal && <Modal title={editingTaskId ? 'Изменить задачу' : 'Новая задача'} onClose={() => setTaskModal(false)}><form className="form-grid" onSubmit={saveTask}>{!editingTaskId && <AiBox topic={aiTopic} setTopic={setAiTopic} busy={aiBusy} onGenerate={suggestTask} placeholder="Например: подготовить страницу оплаты" />}<label className="full">Название<input value={taskForm.title} onChange={e => setTaskForm({ ...taskForm, title: e.target.value })} required /></label><label className="full">Описание<textarea value={taskForm.description} onChange={e => setTaskForm({ ...taskForm, description: e.target.value })} required rows={4} /></label><label>Статус<select value={taskForm.status} onChange={e => setTaskForm({ ...taskForm, status: e.target.value as Status })}>{statuses.map(x => <option key={x.id} value={x.id}>{x.title}</option>)}</select></label><label>Срок<input type="date" value={taskForm.deadline} onChange={e => setTaskForm({ ...taskForm, deadline: e.target.value })} required /></label><label>Приоритет<select value={taskForm.priority} onChange={e => setTaskForm({ ...taskForm, priority: e.target.value })}><option>Low</option><option>Medium</option><option>High</option><option>Critical</option></select></label><label>Исполнитель<select value={taskForm.assigneeId} onChange={e => setTaskForm({ ...taskForm, assigneeId: e.target.value })}><option value="">Не назначен</option>{members.map(x => <option value={x.id} key={x.id}>{x.fullName}{x.skills ? ` — ${x.skills}` : ''}</option>)}</select></label><label>Оценка, часов<input type="number" min="0" step="0.5" value={taskForm.estimatedHours} onChange={e => setTaskForm({ ...taskForm, estimatedHours: e.target.value })} /></label><div className="subtask-editor full"><div className="section-title"><b>Подзадачи</b><button type="button" onClick={() => setTaskForm({ ...taskForm, subTasks: [...taskForm.subTasks, { title: '', description: '', estimatedHours: '', assigneeId: '', deadline: taskForm.deadline }] })}>＋ Добавить</button></div>{taskForm.subTasks.map((sub, index) => <div className="subtask-row extended" key={sub.id ?? `new-${index}`}><input value={sub.title} onChange={e => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.map((x, i) => i === index ? { ...x, title: e.target.value } : x) })} placeholder={`Подзадача ${index + 1}`} required /><input value={sub.description} onChange={e => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.map((x, i) => i === index ? { ...x, description: e.target.value } : x) })} placeholder="Описание" /><select value={sub.assigneeId} onChange={e => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.map((x, i) => i === index ? { ...x, assigneeId: e.target.value } : x) })}><option value="">Как у задачи</option>{members.map(x => <option value={x.id} key={x.id}>{x.fullName}</option>)}</select><input type="date" value={sub.deadline} max={taskForm.deadline} onChange={e => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.map((x, i) => i === index ? { ...x, deadline: e.target.value } : x) })} /><input type="number" value={sub.estimatedHours} onChange={e => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.map((x, i) => i === index ? { ...x, estimatedHours: e.target.value } : x) })} placeholder="ч" min="0" step="0.5" /><button type="button" className="danger" title="Удалить подзадачу" onClick={() => setTaskForm({ ...taskForm, subTasks: taskForm.subTasks.filter((_, i) => i !== index) })}>×</button></div>)}</div><div className="form-actions full">{editingTaskId && <button type="button" className="danger" onClick={deleteTask}>Удалить задачу</button>}<button type="button" className="ghost" onClick={() => setTaskModal(false)}>Отмена</button><button className="primary">{editingTaskId ? 'Сохранить изменения' : 'Создать задачу'}</button></div></form></Modal>}
    {editingMember && <Modal title="Роль сотрудника" onClose={() => setEditingMember(null)}><form className="form-grid" onSubmit={saveMember}><p className="full muted">Имя, должность и навыки сотрудник изменяет самостоятельно в своём профиле.</p><label className="full">Роль<select value={memberForm.role} onChange={e => setMemberForm({ role: e.target.value })}>{assignableRoles.map(role => <option value={role} key={role}>{role === 'Developer' ? 'Разработчик' : role === 'Manager' ? 'Менеджер' : 'Директор'}</option>)}</select></label><div className="form-actions full"><button type="button" className="ghost" onClick={() => setEditingMember(null)}>Отмена</button><button className="primary">Сохранить роль</button></div></form></Modal>}
    {settingsOpen && <div className="drawer-backdrop" onClick={() => setSettingsOpen(false)}>
      <aside className="settings-drawer wide profile-drawer" onClick={e => e.stopPropagation()}>
        <header><div><span className="eyebrow">АККАУНТ</span><h2>Профиль</h2></div><button className="icon-button" onClick={() => setSettingsOpen(false)}>×</button></header>
        <form className="profile-settings" onSubmit={saveProfile}>
          <div className="settings-section-title"><span>ПРОФИЛЬ</span><b>Личные данные</b></div>
          <div className="avatar-editor">{profile?.avatarUrl ? <img src={profile.avatarUrl} alt="Фото профиля" /> : <span>{profile?.fullName?.slice(0, 2).toUpperCase()}</span>}<div><label className="upload-button">Загрузить фото<input type="file" accept="image/jpeg,image/png,image/webp" onChange={e => uploadAvatar(e.target.files?.[0])} /></label>{profile?.avatarUrl && <button type="button" className="link-button danger" onClick={deleteAvatar}>Удалить</button>}<small>JPG, PNG или WebP, до 5 МБ</small></div></div>
          <div className="settings-fields"><label>Имя<input value={profileForm.fullName} onChange={e => setProfileForm({ ...profileForm, fullName: e.target.value })} required minLength={2} /></label><label>Почта<input type="email" value={profileForm.email} onChange={e => setProfileForm({ ...profileForm, email: e.target.value })} required /></label><label>Должность<input value={profileForm.position} onChange={e => setProfileForm({ ...profileForm, position: e.target.value })} required minLength={2} /></label><label>Навыки<textarea value={profileForm.skills} onChange={e => setProfileForm({ ...profileForm, skills: e.target.value })} required minLength={2} rows={3} /></label>{profile?.isOrganizationOwner && <label className="full">Название организации<input value={profileForm.organizationName} onChange={e => setProfileForm({ ...profileForm, organizationName: e.target.value })} required minLength={2} /></label>}</div>
          <div className="settings-section-title"><span>GROQ</span><b>Генерация проектов и задач</b></div>
          <div className="settings-fields"><label>Модель<select value={profileForm.aiModel} onChange={e => setProfileForm({ ...profileForm, aiModel: e.target.value })}><option value="openai/gpt-oss-20b">GPT OSS 20B — быстрее</option><option value="openai/gpt-oss-120b">GPT OSS 120B — точнее</option></select></label><label>Стиль<select value={profileForm.aiStyle} onChange={e => setProfileForm({ ...profileForm, aiStyle: e.target.value })}><option value="Concise">Краткий</option><option value="Balanced">Сбалансированный</option><option value="Detailed">Подробный</option></select></label></div>
          <div className="settings-section-title"><span>ДЕДЛАЙНЫ</span><b>Уведомления</b></div>
          <label className="appearance-switch"><span><b>Напоминать о сроках</b><small>Показывать уведомления в приложении</small></span><input type="checkbox" checked={profileForm.deadlineNotificationsEnabled} onChange={e => setProfileForm({ ...profileForm, deadlineNotificationsEnabled: e.target.checked })} /></label>
          {profileForm.deadlineNotificationsEnabled && <label className="reminder-hours">Предупреждать заранее, часов<input type="number" min="1" max="168" value={profileForm.deadlineReminderHours} onChange={e => setProfileForm({ ...profileForm, deadlineReminderHours: Number(e.target.value) })} /></label>}
          <button className="primary wide" disabled={profileSaving}>{profileSaving ? 'Сохраняю…' : 'Сохранить профиль'}</button>
        </form>
      </aside>
    </div>}
    {appearanceSettingsOpen && <div className="drawer-backdrop" onClick={() => setAppearanceSettingsOpen(false)}>
      <aside className="settings-drawer appearance-drawer" onClick={e => e.stopPropagation()}>
        <header><div><span className="eyebrow">ПЕРСОНАЛИЗАЦИЯ</span><h2>Оформление</h2></div><button className="icon-button" onClick={() => setAppearanceSettingsOpen(false)}>×</button></header>
        <AppearancePanel theme={theme} setTheme={setTheme} accent={accent} setAccent={setAccent} compact={compact} setCompact={setCompact} uiScale={uiScale} setUiScale={setUiScale} />
      </aside>
    </div>}
    {toast && <div className={toast.error ? 'toast error' : 'toast'}>{toast.text}</div>}
  </div>;
}

function AiBox({ topic, setTopic, busy, onGenerate, placeholder }: { topic: string; setTopic: (value: string) => void; busy: boolean; onGenerate: () => void; placeholder: string }) {
  return <div className="ai-box full"><div className="ai-icon">✦</div><div><b>Заполнить с Groq</b><p>Опишите тему — ИИ предложит поля, сроки, исполнителя и подзадачи. Всё можно изменить.</p><div className="ai-input"><input value={topic} onChange={e => setTopic(e.target.value)} placeholder={placeholder} /><button type="button" disabled={busy || topic.trim().length < 3} onClick={onGenerate}>{busy ? 'Генерирую…' : '✦ Заполнить'}</button></div></div></div>;
}

function ApplicantWorkspace({ organizations, applications, message, setMessage, applyingTo, onApply, organizationName, setOrganizationName, onCreateOrganization, onRefresh }: { organizations: Organization[]; applications: OrganizationApplication[]; message: string; setMessage: (value: string) => void; applyingTo: number | null; onApply: (organizationId: number) => void; organizationName: string; setOrganizationName: (value: string) => void; onCreateOrganization: (event: FormEvent) => void; onRefresh: () => void }) {
  const approved = applications.some(x => x.status === 'Approved');
  return <section className="join-workspace">
    <div className="join-intro"><span className="big-icon">◎</span><div><h2>Присоединитесь к команде</h2><p>Выберите существующую организацию и отправьте заявку владельцу либо создайте свою.</p></div></div>
    {approved && <div className="approval-banner"><div><b>Заявка одобрена</b><span>Обновите профиль, чтобы перейти в рабочее пространство команды.</span></div><button className="primary" onClick={onRefresh}>Обновить профиль</button></div>}
    <div className="join-grid">
      <div className="organization-browser"><h3>Доступные организации</h3><label>Сообщение владельцу<textarea value={message} onChange={e => setMessage(e.target.value)} rows={2} placeholder="Коротко представьтесь и укажите свою роль" /></label><div className="organization-list">{organizations.length === 0 ? <p className="empty-note">Организаций пока нет.</p> : organizations.map(organization => {
        const application = applications.find(x => x.organizationId === organization.id && x.status === 'Pending');
        const rejected = applications.find(x => x.organizationId === organization.id && x.status === 'Rejected');
        return <article key={organization.id}>
          {organization.ownerAvatarUrl ? <img className="organization-avatar avatar-photo" src={organization.ownerAvatarUrl} alt={`Фото руководителя ${organization.ownerName ?? organization.name}`} /> : <span className="organization-avatar">{organization.name.slice(0, 2).toUpperCase()}</span>}
          <div><b>{organization.name}</b><small>Руководитель: {organization.ownerName ?? 'не указан'}</small><small>Основана: {organization.createDate ? new Date(organization.createDate).toLocaleDateString('ru-RU') : 'дата не указана'} · {organization.employeeCount} сотрудников · {organization.projectCount} проектов</small><small>{rejected ? 'Предыдущая заявка отклонена — можно отправить новую' : 'Можно подать заявку на вступление'}</small></div>
          {application ? <span className="status-chip pending">На рассмотрении</span> : <button className="primary small" disabled={applyingTo === organization.id || approved} onClick={() => onApply(organization.id)}>{applyingTo === organization.id ? 'Отправка…' : 'Подать заявку'}</button>}
        </article>;
      })}</div></div>
      <form className="create-organization-card" onSubmit={onCreateOrganization}><span className="eyebrow">СВОЯ КОМАНДА</span><h3>Создать организацию</h3><p>Вы станете владельцем и сможете принимать заявки сотрудников.</p><input value={organizationName} onChange={e => setOrganizationName(e.target.value)} placeholder="Название организации" required minLength={2} /><button className="primary">Создать организацию</button></form>
    </div>
    {applications.length > 0 && <div className="application-history"><h3>Мои заявки</h3>{applications.map(item => <div key={item.id}><span>{organizations.find(x => x.id === item.organizationId)?.name ?? `Организация #${item.organizationId}`}</span><span className={`status-chip ${item.status.toLowerCase()}`}>{item.status === 'Pending' ? 'На рассмотрении' : item.status === 'Approved' ? 'Принята' : 'Отклонена'}</span></div>)}</div>}
  </section>;
}

function TeamWorkspace({ organization, members, applications, reviewerRole, onReview, onEdit, onRemove }: { organization: Organization | null; members: Member[]; applications: OrganizationApplication[]; reviewerRole: string | null; onReview: (applicationId: number, decision: 'approve' | 'reject', role?: string) => void; onEdit: (member: Member) => void; onRemove: (member: Member) => void }) {
  const [roles, setRoles] = useState<Record<number, string>>({});
  const availableRoles = reviewerRole === 'Admin' ? ['Developer', 'Manager', 'Director'] : reviewerRole === 'Director' ? ['Developer', 'Manager'] : ['Developer'];
  const canReview = Boolean(reviewerRole);
  return <section className="team-workspace">
    {organization && <div className="organization-overview">{organization.ownerAvatarUrl ? <img src={organization.ownerAvatarUrl} alt={`Фото ${organization.ownerName ?? 'руководителя'}`} /> : <span>{organization.name.slice(0, 2).toUpperCase()}</span>}<div><span className="eyebrow">ОРГАНИЗАЦИЯ</span><h2>{organization.name}</h2><p>Руководитель: <b>{organization.ownerName ?? 'не указан'}</b></p></div><dl><div><dt>Основана</dt><dd>{organization.createDate ? new Date(organization.createDate).toLocaleDateString('ru-RU') : '—'}</dd></div><div><dt>Сотрудников</dt><dd>{organization.employeeCount}</dd></div><div><dt>Проектов</dt><dd>{organization.projectCount}</dd></div></dl></div>}
    {canReview && <div className="team-section"><div className="team-section-title"><div><span className="eyebrow">НОВЫЕ УЧАСТНИКИ</span><h2>Заявки на вступление</h2></div><span className="count-badge">{applications.length}</span></div>{applications.length === 0 ? <div className="empty-team">Новых заявок пока нет.</div> : <div className="application-cards">{applications.map(item => <article key={item.id}>{item.avatarUrl ? <img className="member-avatar avatar-photo" src={item.avatarUrl} alt={`Фото ${item.fullName}`} /> : <span className="member-avatar">{item.fullName.slice(0, 2).toUpperCase()}</span>}<div><b>{item.fullName}</b><small>{item.email}</small><p>{item.message || 'Без сопроводительного сообщения'}</p></div><div className="review-actions"><select value={roles[item.id] ?? 'Developer'} onChange={e => setRoles({ ...roles, [item.id]: e.target.value })}>{availableRoles.map(role => <option value={role} key={role}>{role === 'Developer' ? 'Разработчик' : role === 'Manager' ? 'Менеджер' : 'Директор'}</option>)}</select><button className="approve" onClick={() => onReview(item.id, 'approve', roles[item.id] ?? 'Developer')}>Принять</button><button className="reject" onClick={() => onReview(item.id, 'reject')}>Отклонить</button></div></article>)}</div>}</div>}
    <div className="team-section"><div className="team-section-title"><div><span className="eyebrow">СОСТАВ</span><h2>Участники команды</h2></div><span className="count-badge">{members.length}</span></div><div className="member-grid">{members.map(member => { const canManageMember = reviewerRole != null && roleRank(reviewerRole) > roleRank(member.role); return <article key={member.id}>{member.avatarUrl ? <img className="member-avatar avatar-photo" src={member.avatarUrl} alt={`Фото ${member.fullName}`} /> : <span className="member-avatar">{member.fullName.slice(0, 2).toUpperCase()}</span>}<div><div className="member-name"><b>{member.fullName}</b>{member.isOwner && <span>Владелец</span>}</div><small>{member.email}</small><p>{member.position || member.role} · {member.skills || 'Навыки не указаны'}</p>{canManageMember && !member.isOwner && <div className="member-actions"><button onClick={() => onEdit(member)}>Изменить роль</button><button className="danger" onClick={() => onRemove(member)}>Убрать</button></div>}</div></article>; })}</div></div>
  </section>;
}

function AppearancePanel({ theme, setTheme, accent, setAccent, compact, setCompact, uiScale, setUiScale }: { theme: ThemeMode; setTheme: (theme: ThemeMode) => void; accent: string; setAccent: (accent: string) => void; compact?: boolean; setCompact?: (compact: boolean) => void; uiScale: UiScale; setUiScale: (scale: UiScale) => void }) {
  const themes: { id: ThemeMode; title: string; preview: string }[] = [
    { id: 'light', title: 'Светлая', preview: '☀' },
    { id: 'dark', title: 'Тёмная', preview: '◐' },
    { id: 'system', title: 'Как в системе', preview: '◑' },
  ];
  return <div className="appearance-panel"><section><span className="settings-label">ТЕМА</span><div className="theme-cards">{themes.map(item => <button key={item.id} className={theme === item.id ? 'chosen' : ''} onClick={() => setTheme(item.id)}><i className={`theme-preview ${item.id}`}>{item.preview}</i><span>{item.title}</span>{theme === item.id && <b>✓</b>}</button>)}</div></section><section><span className="settings-label">АКЦЕНТНЫЙ ЦВЕТ</span><div className="color-options">{['#6366f1', '#0ea5e9', '#10b981', '#f97316', '#e11d48', '#8b5cf6'].map(color => <button key={color} className={accent === color ? 'chosen' : ''} style={{ background: color }} onClick={() => setAccent(color)} aria-label={`Выбрать цвет ${color}`}>{accent === color && '✓'}</button>)}</div></section><section><span className="settings-label">РАЗМЕР ТЕКСТА И ИНТЕРФЕЙСА</span><div className="scale-options">{([{ value: 1, title: 'Обычный', sample: 'Аа' }, { value: 1.1, title: 'Крупный', sample: 'Аа' }, { value: 1.2, title: 'Очень крупный', sample: 'Аа' }] as { value: UiScale; title: string; sample: string }[]).map(item => <button key={item.value} className={uiScale === item.value ? 'chosen' : ''} onClick={() => setUiScale(item.value)}><b style={{ fontSize: `${item.value}em` }}>{item.sample}</b><span>{item.title}</span>{uiScale === item.value && <i>✓</i>}</button>)}</div></section>{setCompact && <section><label className="appearance-switch"><span><b>Компактная доска</b><small>Уменьшает карточки и скрывает подзадачи в списке</small></span><input type="checkbox" checked={compact} onChange={e => setCompact(e.target.checked)} /></label></section>}</div>;
}

function TaskItem({ task, currentUserId, canManage, onEdit, onToggleSubTask }: { task: TaskCard; currentUserId: number; canManage: boolean; onEdit: (task: TaskCard) => void; onToggleSubTask: (taskId: number, subTask: SubTask) => void }) {
  const overdue = task.status !== 'Done' && isOverdueDate(task.deadline);
  const done = task.subTasks.filter(x => x.status === 'Done').length;
  const priorityClass = task.priority.toLowerCase();
  const canMove = canManage || task.assigneeId === currentUserId;
  return <article className={`task-card ${overdue ? 'overdue' : ''}`} draggable={canMove} onDragStart={e => { if (!canMove) return; e.dataTransfer.setData('text/task', String(task.id)); e.dataTransfer.effectAllowed = 'move'; }}><div className="card-top"><span className={`priority ${priorityClass}`}>{task.priority}</span><span>{canManage && <button className="task-edit" title="Изменить задачу" onClick={() => onEdit(task)}>✎</button>}<span className="drag">{canMove ? '⋮⋮' : '•'}</span></span></div><h3>{task.title}</h3><p>{task.description}</p>{task.subTasks.length > 0 && <div className="subtasks"><div className="subtask-progress"><span>Подзадачи</span><b>{done}/{task.subTasks.length}</b></div>{task.subTasks.slice(0, 4).map(sub => { const canToggle = canManage || sub.assigneeId === currentUserId || (sub.assigneeId == null && task.assigneeId === currentUserId); return <label key={sub.id}><input type="checkbox" disabled={!canToggle} checked={sub.status === 'Done'} onChange={() => onToggleSubTask(task.id, sub)} /><span>{sub.title}</span></label>; })}</div>}<footer><span className={overdue ? 'deadline overdue-date' : 'deadline'}>{overdue ? '⚠ Просрочено · ' : '◷ '}{parseLocalDate(task.deadline).toLocaleDateString('ru-RU', { day: 'numeric', month: 'short' })}</span>{task.assigneeName ? task.assigneeAvatarUrl ? <img className="avatar avatar-photo" src={task.assigneeAvatarUrl} title={task.assigneeName} alt={`Фото ${task.assigneeName}`} /> : <span className="avatar" title={task.assigneeName}>{task.assigneeName.split(' ').map(x => x[0]).slice(0, 2).join('')}</span> : <span className="unassigned">Не назначено</span>}</footer></article>;
}

export default App;
