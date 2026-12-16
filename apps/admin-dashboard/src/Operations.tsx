import { trend } from "./metrics";

export type Health = {
  redis: boolean;
  queue: number;
  heap: number;
  gc: number;
  routines: number;
  redisBytes: number;
  restored: number;
  storeFailures: number;
  connections: number;
  apiErrors: number;
  apiRequests: number;
  apiMeanMs: number;
  version: string;
  databaseMs: number;
};

const mib = (bytes: number) => (bytes / 1048576).toFixed(1) + " MiB";

export function Operations({
  data,
  history,
  stale,
}: {
  data: Health;
  history: number[];
  stale: boolean;
}) {
  return (
    <div className="systems grid md:grid-cols-2 gap-4 mb-6">
      <article>
        <h2>Connected players</h2>
        <p>Rolling window · {history.length} of 60 samples</p>
        <svg
          className="trace"
          viewBox="0 0 500 100"
          role="img"
          aria-label={"Connection counts " + history.join(", ")}
        >
          {[4, 34, 64, 94].map((y) => (
            <path key={y} d={"M0 " + y + " h500"} stroke="#26384c" />
          ))}
          <polyline
            points={trend(history)}
            fill="none"
            stroke="#00d4ff"
            strokeWidth="3"
            strokeLinejoin="round"
          />
          {history.length === 1 && (
            <circle cx="3" cy={history[0] ? 4 : 94} r="3" fill="#00d4ff" />
          )}
        </svg>
        <div className="row">
          <span>Peak {Math.max(0, ...history)}</span>
          <span>{data.restored} reconnects</span>
        </div>
        <div className="row">
          <span>Game heap {mib(data.heap)}</span>
          <span>
            {data.routines} goroutines · {data.gc} GC cycles
          </span>
        </div>
      </article>
      <article>
        <h2>Service health</h2>
        <div className="row">
          <span>API and game</span>
          <b>{stale ? "Stale" : "Reachable"}</b>
        </div>
        <div className="row">
          <span>PostgreSQL · {data.connections} sessions</span>
          <b>{data.databaseMs.toFixed(1)} ms</b>
        </div>
        <div className="row">
          <span>Redis</span>
          <b>{data.redis ? mib(data.redisBytes) : "Unavailable"}</b>
        </div>
        <div className="row">
          <span>Queued results {data.queue}</span>
          <span>{data.storeFailures} failed writes</span>
        </div>
        <div className="row">
          <span>API mean {data.apiMeanMs.toFixed(1)} ms</span>
          <span>
            {((100 * data.apiErrors) / Math.max(1, data.apiRequests)).toFixed(
              2,
            )}
            % server errors
          </span>
        </div>
        <p>Build {data.version} · v1 · 5 second polling</p>
      </article>
    </div>
  );
}
