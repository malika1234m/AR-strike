import { useEffect, useRef, useState, type FormEvent } from "react";
import { createRoot } from "react-dom/client";
import {
  ArrowRight,
  Activity,
  Flag,
  Users,
  RadioTower,
  LogOut,
  LockKeyhole,
  Eye,
  EyeOff,
  ShieldCheck,
  Layers,
  Trophy,
  Timer,
} from "lucide-react";
import { counts, type Room } from "./metrics";
import "@fontsource-variable/space-grotesk";
import "@fontsource/ibm-plex-mono/400.css";
import "./style.css";

type Account = {
  id: string;
  username: string;
  suspended: boolean;
  role: string;
};
import { Operations, type Health } from "./Operations";
type Data = Health & {
  total: number;
  reportTotal: number;
  auditTotal: number;
  audit: {
    id: string;
    actor: string;
    subject: string;
    action: string;
    created: string;
  }[];
  online: number;
  commands: number;
  latency: number;
  rejections: number;
  completed: number;
  rooms: Room[];
  reports: { id: string; reason: string; subject: string }[];
  accounts: Account[];
};
async function api(
  path: string,
  token = "",
  body?: object,
  method = body ? "POST" : "GET",
  signal?: AbortSignal,
) {
  const response = await fetch("/api/v1/" + path, {
    method,
    signal: signal ?? AbortSignal.timeout(10000),
    headers: {
      "Content-Type": "application/json",
      Authorization: token ? "Bearer " + token : "",
    },
    body: JSON.stringify(body),
  });
  if (!response.ok)
    throw Error(
      response.status === 403
        ? "An administrator account is required."
        : response.status === 401
          ? "Check your credentials or sign in again."
          : "Service unavailable. Try again shortly.",
    );
  if (response.status !== 204) return response.json();
}
function Brand() {
  return (
    <div className="brand flex items-center gap-3">
      <svg viewBox="0 0 48 38" height="32" fill="currentColor" aria-hidden>
        <path d="M0 36 19 2h10L10 36zM16 36l7-12h8l-4-7 5-9 16 28H36l-2-4H26l-2 4z" />
      </svg>
      AR STRIKE
    </div>
  );
}
function Field() {
  // Project a synthetic relief grid. It contains no player or location data.
  const point = (x: number, z: number) => {
    const hill = (a: number, b: number, r: number) =>
      Math.exp(-((x - a) ** 2 + (z - b) ** 2) / r);
    const h =
      146 * hill(-19, 7, 80) +
      145 * hill(17, -11, 92) +
      50 * hill(-15, -15, 96) +
      120 * hill(24, 14, 91) +
      5 * Math.sin(x * 0.41 + z * 0.35);
    return [340 + (x - z * 0.53) * 16, 420 + (x * 0.32 + z) * 8.5 - h];
  };
  const lines = Array.from({ length: 97 }, (_, i) => i / 2 - 24);
  return (
    <div className="field" aria-hidden>
      <div className="eyebrow">
        <span /> ARENA NETWORK
      </div>
      <svg viewBox="0 0 680 790" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="mesh" x2="1" y2=".3">
            <stop stopColor="#127bd4" />
            <stop offset=".52" stopColor="#75e4ff" />
            <stop offset="1" stopColor="#1069ef" />
          </linearGradient>
        </defs>
        <g fill="none" stroke="url(#mesh)" strokeWidth=".8">
          {lines.map((z) => (
            <polyline
              key={z}
              points={lines.map((x) => point(x, z).join(",")).join(" ")}
            />
          ))}
          {lines
            .filter((_, i) => i % 2 === 0)
            .map((x) => (
              <polyline
                opacity=".42"
                key={x}
                points={lines.map((z) => point(x, z).join(",")).join(" ")}
              />
            ))}
        </g>
        <g
          stroke="#abf6ff"
          fill="none"
          transform="translate(340 420) scale(1 .52)"
        >
          {[72, 141, 220].map((r) => (
            <circle
              key={r}
              r={r}
              strokeDasharray={r === 141 ? "4 5" : "none"}
              strokeWidth="1.7"
            />
          ))}
          <path d="M-268 0H268M0 -267V267" strokeDasharray="6 6" />
        </g>
        {[
          [340, 420, 180],
          [198, 472, 76],
          [498, 382, 105],
        ].map(([x, y, d], i) => (
          <g key={i} transform={"translate(" + x + " " + y + ")"}>
            <ellipse rx="17" ry="8" fill="#31dfff" stroke="white" />
            <path d={"M0 0V-" + d} stroke="white" />
            <g transform={"translate(0 -" + d + ")"}>
              <circle r="9" fill="#00a8ff" stroke="white" strokeWidth="3" />
              <circle r="19" fill="none" stroke="#fff" opacity=".5" />
            </g>
          </g>
        ))}
      </svg>
      <div className="fieldcopy">
        <strong>
          Private arenas.
          <br />
          Live oversight.
        </strong>
      </div>
    </div>
  );
}
function Login({ enter }: { enter: (token: string) => Promise<void> }) {
  const [error, setError] = useState(""),
    [busy, setBusy] = useState(false),
    [show, setShow] = useState(false);
  async function login(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const credentials = Object.fromEntries(new FormData(e.currentTarget));
    setBusy(true);
    setError("");
    try {
      const user = await api("auth/login", "", credentials);
      await enter(user.accessToken);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <main className="login">
      <section>
        <Brand />
        <form onSubmit={login}>
          <div className="eyebrow flex items-center gap-2">
            <ShieldCheck size={17} /> ADMIN ACCESS
          </div>
          <h1>Sign in</h1>
          <p>Manage matches, players and reports.</p>
          <label htmlFor="username">Username</label>
          <input
            id="username"
            name="username"
            autoComplete="username"
            required
          />
          <label htmlFor="password">Password</label>
          <div className="relative">
            <input
              id="password"
              type={show ? "text" : "password"}
              name="password"
              autoComplete="current-password"
              required
            />
            <button
              type="button"
              className="eye"
              aria-label={show ? "Hide password" : "Show password"}
              onClick={() => setShow(!show)}
            >
              {show ? <EyeOff size={19} /> : <Eye size={19} />}
            </button>
          </div>
          <button
            className="primary flex items-center justify-between"
            disabled={busy}
          >
            {busy ? "Signing in…" : "Sign in"} <ArrowRight size={21} />
          </button>
          <div className="error" role="alert">
            {error}
          </div>
        </form>
        <footer className="flex gap-2 items-center">
          <LockKeyhole size={15} /> Restricted to authorized administrators
        </footer>
      </section>
      <Field />
    </main>
  );
}
const pages = ["Overview", "Players", "Reports", "Audit"];
function App() {
  const [token, setToken] = useState(""),
    [data, setData] = useState<Data>(),
    [error, setError] = useState(""),
    [page, setPage] = useState(0),
    [query, setQuery] = useState(""),
    [index, setIndex] = useState(0),
    [history, setHistory] = useState<number[]>([]),
    [loading, setLoading] = useState(false);
  const request = useRef<AbortController | null>(null);
  async function load(key: string, sample = false) {
    request.current?.abort();
    const ctrl = new AbortController();
    request.current = ctrl;
    const signal = AbortSignal.any([ctrl.signal, AbortSignal.timeout(9000)]);
    setLoading(true);
    try {
      const params = new URLSearchParams({
        q: page === 1 ? query : "",
        page: String(index),
      });
      const [summary, live] = await Promise.all([
        api("admin/summary?" + params, key, undefined, "GET", signal),
        api("admin/live", key, undefined, "GET", signal),
      ]);
      if (ctrl.signal.aborted) return;
      setData({ ...summary, ...live });
      if (sample) setHistory((old) => [...old.slice(-59), live.online]);
      setError("");
    } catch (e) {
      if (!ctrl.signal.aborted) throw e;
    } finally {
      if (!ctrl.signal.aborted) setLoading(false);
    }
  }
  useEffect(() => {
    if (!token) return;
    let timer: ReturnType<typeof setTimeout>,
      active = true;
    async function poll() {
      try {
        await load(token, page === 0);
      } catch (e) {
        if (active) setError((e as Error).message);
      }
      if (active) timer = setTimeout(poll, 5000);
    }
    timer = setTimeout(poll, 200);
    return () => {
      active = false;
      clearTimeout(timer);
      request.current?.abort();
    };
  }, [token, page, index, query]);
  if (!token || !data)
    return (
      <Login
        enter={async (key) => {
          await load(key);
          setToken(key);
        }}
      />
    );
  const { lobbies, active } = counts(data.rooms);
  async function moderate(user: Account) {
    if (
      !confirm((user.suspended ? "Restore " : "Suspend ") + user.username + "?")
    )
      return;
    try {
      await api(
        "admin/accounts/" + user.id,
        token,
        { suspended: !user.suspended },
        "PUT",
      );
      await load(token);
    } catch (e) {
      setError((e as Error).message);
    }
  }
  return (
    <div className="console">
      <header className="flex items-center justify-between">
        <Brand />
        <button
          className="flex gap-2 items-center"
          onClick={() => {
            void api("auth/logout", token, {}, "POST").catch(() => {});
            request.current?.abort();
            setHistory([]);
            setIndex(0);
            setQuery("");
            setToken("");
            setData(undefined);
            setPage(0);
          }}
        >
          <LogOut size={17} /> Sign out
        </button>
      </header>
      <main>
        <nav className="flex gap-7">
          {pages.map((p, i) => (
            <button
              key={p}
              aria-pressed={i === page}
              onClick={() => {
                setIndex(0);
                setQuery("");
                setPage(i);
              }}
            >
              {p}
            </button>
          ))}
        </nav>
        <div className="flex items-center justify-between gap-3 flex-wrap">
          <h1>{pages[page]}</h1>
          <div className="eyebrow flex items-center gap-2">
            <Activity size={16} />
            {error ? "STALE DATA" : loading ? "REFRESHING" : "LIVE  /  5 SEC"}
          </div>
        </div>
        {error && (
          <div className="error" role="alert">
            {error}
          </div>
        )}
        {page === 0 && (
          <>
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
              {(
                [
                  ["Online players", data.online, Users],
                  ["Open lobbies", lobbies, Layers],
                  ["In progress", active, RadioTower],
                  ["Completed", data.completed, Trophy],
                ] as const
              ).map(([label, n, Icon]) => (
                <article key={label}>
                  <Icon color="#44bcff" size={22} />
                  <strong>{n}</strong>
                  <p>{label}</p>
                </article>
              ))}
            </div>
            <Operations data={data} history={history} stale={!!error} />
            <article>
              <h2>Match activity</h2>
              {data.rooms.length === 0 ? (
                <p className="py-8">No rooms are open.</p>
              ) : (
                data.rooms.map((r) => (
                  <div className="row" key={r.id}>
                    <code>{r.id.slice(0, 8)}</code>
                    <span>
                      {r.paused ? "PAUSED" : r.phase.replaceAll("_", " ")}
                    </span>
                    <span>
                      {r.connected} / {r.capacity} players
                    </span>
                    <span>
                      {r.seconds}s · {r.limit} points
                    </span>
                  </div>
                ))
              )}
            </article>
            <article className="mt-6">
              <h2>Game server</h2>
              <div className="row">
                <span className="flex items-center gap-2">
                  <Timer size={18} />
                  {data.latency.toFixed(2)} ms mean processing
                </span>
                <span>{data.commands} room commands</span>
                <span>{(100 * data.rejections).toFixed(2)}% rejected</span>
              </div>
            </article>
          </>
        )}
        {page === 1 && (
          <article>
            <input
              type="search"
              placeholder="Search accounts"
              aria-label="Search accounts"
              value={query}
              maxLength={40}
              onChange={(e) => {
                setIndex(0);
                setQuery(e.target.value);
              }}
            />
            {!data.accounts.length && <p>No accounts found.</p>}
            {data.accounts.map((u) => (
              <div key={u.id} className="row">
                <strong>{u.username}</strong>
                <span>{u.suspended ? "Suspended" : u.role}</span>
                {u.role !== "Admin" && (
                  <button onClick={() => moderate(u)}>
                    {u.suspended ? "Restore" : "Suspend"}
                  </button>
                )}
              </div>
            ))}
          </article>
        )}
        {page === 2 && (
          <article>
            <h2 className="flex gap-3 items-center">
              <Flag size={20} /> Recent reports
            </h2>
            {!data.reports.length && <p>No reports yet.</p>}
            {data.reports.map((r) => (
              <div key={r.id} className="row">
                <strong>
                  {data.accounts.find((a) => a.id === r.subject)?.username ??
                    r.subject}
                </strong>
                <p>{r.reason}</p>
              </div>
            ))}
          </article>
        )}
        {page === 3 && (
          <article>
            <h2>Moderation history</h2>
            {!data.audit.length && <p>No moderation actions yet.</p>}
            {data.audit.map((a) => (
              <div key={a.id} className="row">
                <strong>{a.action}</strong>
                <span>Operator {a.actor.slice(0, 8)}</span>
                <span>Player {a.subject.slice(0, 8)}</span>
                <time>{new Date(a.created).toLocaleString()}</time>
              </div>
            ))}
          </article>
        )}
        {page > 0 && (
          <div className="row">
            <button
              disabled={!index || loading}
              onClick={() => setIndex(index - 1)}
            >
              Previous
            </button>
            <span>Page {index + 1}</span>
            <button
              disabled={
                loading ||
                (index + 1) * 20 >=
                  [0, data.total, data.reportTotal, data.auditTotal][page]
              }
              onClick={() => setIndex(index + 1)}
            >
              Next
            </button>
          </div>
        )}
      </main>
    </div>
  );
}
createRoot(document.getElementById("root")!).render(<App />);
