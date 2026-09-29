import { useState } from "react";

const pages = [
  { id: "pg-root", title: "Engineering Handbook", depth: 0 },
  { id: "pg-api", title: "API Standards", depth: 1 },
  { id: "pg-oncall", title: "On-call Runbook", depth: 1 }
];

const history = [
  { version: 2, author: "Grace", body: "Use problem details for API errors.\nDocument pagination contracts." },
  { version: 1, author: "Ada", body: "Use problem details for API errors." }
];

export default function App() {
  const [selected, setSelected] = useState("pg-api");
  const [activeVersion, setActiveVersion] = useState(history[0]);

  return (
    <main>
      <aside>
        <h1>Wiki</h1>
        {pages.map((page) => (
          <button key={page.id} style={{ paddingLeft: 12 + page.depth * 18 }} className={selected === page.id ? "active" : ""} onClick={() => setSelected(page.id)}>
            {page.title}
          </button>
        ))}
      </aside>

      <section>
        <header>
          <div>
            <p>Version {activeVersion.version} by {activeVersion.author}</p>
            <h2>{pages.find((page) => page.id === selected)?.title}</h2>
          </div>
          <button>Restore this version</button>
        </header>

        <textarea value={activeVersion.body} onChange={(event) => setActiveVersion({ ...activeVersion, body: event.target.value })} />

        <div className="history">
          {history.map((revision) => (
            <button key={revision.version} onClick={() => setActiveVersion(revision)}>
              v{revision.version} diff and restore
            </button>
          ))}
        </div>
      </section>
    </main>
  );
}
