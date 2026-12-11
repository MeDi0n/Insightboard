# Insightboard

Upload a CSV, Excel or PDF table — an AI model decides which charts make sense, and the app renders them as a dashboard.

The model acts as an **analyst, not an artist**: it returns a JSON description of the charts (type, title, which columns go on which axis). The backend validates that description against a strict schema and against the real columns of the file, retries with the error details if the answer is wrong, and only then the frontend draws the charts.

![A generated dashboard with a bar and a line chart, and the list of past dashboards on the left](docs/screenshot.png)

## How it works

1. The user uploads a file. The backend parses it into a table and rejects empty or unreadable files immediately — before any paid AI call.
2. The upload returns `202 Accepted` with a dashboard id. Generation runs in a background worker fed by a queue.
3. The worker sends only the **column names** to the model, never the data rows.
4. The model's answer goes through a three-layer validator. An invalid answer is sent back to the model with the list of errors, up to three attempts.
5. The frontend polls the dashboard status and renders the charts once it is `done`.
6. Every call to the model is logged with token counts and duration; the `/usage` page shows how many tokens were spent on answers the validator rejected.

A sequence diagram of the flow is in [`docs/flow.md`](docs/flow.md), the REST API in [`docs/api.md`](docs/api.md).

## Tech stack

**Backend** — C# / ASP.NET Core (.NET 10), EF Core + SQLite, `BackgroundService` + `System.Threading.Channels`, Anthropic API, xUnit.
File parsing: ClosedXML (Excel), PdfPig (PDF).

**Frontend** — React + TypeScript, Vite, TanStack Query, React Router, Zod, axios, Recharts.

## Key engineering decisions

**Validating the AI answer.** The model's JSON is never passed to the frontend as is. It goes through three checks: does it parse, are all required fields present, and does it make sense for this file — the chart type is supported and every column the model refers to actually exists in the uploaded table. The last check catches hallucinations: a perfectly valid JSON that points to a column the model invented. If any check fails, the model gets a second request that includes the exact list of errors, so it knows what to fix instead of guessing — up to three attempts, after which the dashboard is marked as failed.

**Replaceable AI provider.** The service never talks to Anthropic directly — it depends on an `IAiProvider` interface that takes a prompt and returns the raw answer plus token counts. Switching to another vendor means writing one new class and changing one registration line in `Program.cs`; the service and the validator stay untouched. The same seam gives a `FakeAiProvider` with a canned answer, so the whole pipeline can be run and debugged repeatedly without spending real tokens. The provider is deliberately dumb: it doesn't parse or check anything — validation lives in one place.

**A background queue instead of fire-and-forget.** Generation used to start with `Task.Run` right inside the service. If the AI call failed there, nobody saw the error and the dashboard stayed in `processing` forever — the user just watched a spinner. Ten uploads in the same second also meant ten parallel paid requests to the model. Now the upload only puts a job into a `Channel`-based queue and returns `202` immediately; a single `BackgroundService` takes jobs one by one, catches any failure, marks the dashboard as `failed` and logs the error. On startup the worker also marks dashboards left in `processing` by a restart as failed, so nothing hangs forever.

**Frontend: trust nothing from the network, tell the truth in the UI.** TypeScript types disappear at build time, so API responses are checked at runtime with Zod — a response of the wrong shape becomes a clear error screen instead of a blank page. The same idea drives the UI states: "loading" (no answer from the server yet) and "generating" (the server confirmed the AI is working) are different screens, so opening a finished dashboard never pretends it is being regenerated. Errors are told apart too — a missing dashboard (`404`) shows "not found" right away and is not retried, while a network failure gets one retry.

**Measuring the cost of bad answers.** Every call to the model is logged — attempt number, model version, input and output tokens, duration, and whether the answer passed validation. The `/usage` page sums this up, including how many tokens were spent on answers the validator rejected. That number turns "the prompt could be better" into something measurable: if the wasted share grows, the prompt needs work, and after changing it you can see whether it actually helped. The totals are calculated in the database (`COUNT`/`SUM`), not by loading every log row into memory.

**The chart count is checked twice — before and after the AI.** The user picks how many charts they want (1–6, two by default). The backend checks this number before any AI call: if it is out of range or the file has too few columns to build that many charts, the request is rejected right away with a clear message, so no tokens are spent on a job that can't succeed. The prompt then asks the model for exactly that many charts — but a model doesn't always follow numeric instructions, so the validator checks the count in the answer too. A wrong count becomes one more validation error, and it goes back to the model in the retry like any other. The number is also stored with the dashboard, so the loading screen shows the right number of placeholders even after a page reload.

**Missing values: show the gap, never invent a number.** An empty cell is not a zero — it can mean "nothing happened" or "nobody wrote it down", and the app can't tell which. So it never guesses: a missing value breaks the line on a line chart, marks the spot with a dashed "no data" area on a bar chart (a zero bar and a missing bar would otherwise look identical), and shows "no data" in the tooltip. A row with an empty category on the X axis is still drawn and labeled "(no value)", so the data doesn't silently disappear. All of this happens only at render time on the frontend: the parsed data stays exactly as it was in the file, and the data table under the charts shows it unchanged.

## Running locally

**Requirements:** .NET 10 SDK, Node.js 20+, an Anthropic API key.

Backend:

```bash
cd backend
dotnet user-secrets set "Anthropic:ApiKey" "<your-key>"
dotnet run
```

The API starts on `http://localhost:5029`. The SQLite database (`insightboard.db`) is created automatically on the first start — migrations are applied at startup. Run the backend from the `backend/` folder: the database path is relative to it.

Frontend:

```bash
cd frontend
cp .env.example .env
npm install
npm run dev
```

The app opens on `http://localhost:5173`.

Tests:

```bash
dotnet test backend.Tests
```

## Project structure

```
backend/
  Ai/            provider abstraction, prompt building, validation of the AI answer
  Background/    generation queue and background worker
  Controllers/   HTTP layer only: accept the request, call a service, pick a status code
  Models/        domain models (dashboards, charts, AI call logs)
  Files/Parsing/ CSV / Excel / PDF parsers behind IFileParser
  Services/      business logic
  Storage/       EF Core context and stores
  Migrations/    database schema history
backend.Tests/   xUnit tests for the validator and parsers
frontend/src/
  api/           single axios client
  hooks/         TanStack Query hooks (queries and mutations)
  models/        Zod schemas — runtime validation of API responses
  pages/         route-level components
  components/    UI
docs/            flow diagram, API contract, design notes
```

## Known limitations

- **No authentication — the most serious one.** Every visitor sees every dashboard in the sidebar, which means other people's uploaded data. Before real users this has to come first: sign-in and dashboards bound to their owner.
- **The generation queue lives in memory.** A job waiting in the queue during a restart is lost; the dashboard is marked as failed on the next start instead of hanging, but the user has to upload the file again. A persistent queue (or a jobs table in the database) would fix it.
- **One SQLite file.** Fine for a single server, but the backend can't be scaled to several instances. The database path also depends on the folder the backend is started from.
- **Only bar and line charts.** Adding a type means extending the enum on both sides, the validator and one chart component.
- **A row with an empty X value still sits between its neighbours.** On a line chart the "(no value)" point is connected to the months around it, so it can read as an extra step in time. It was kept on purpose: hiding the row would lose data without telling the user.
- **Short CSV rows shift left.** The CSV parser fills columns in order, so a row with fewer values than columns puts each value one column too early (`50,3` under `month,sales,awards` becomes month `50`, sales `3`). The parser can't know which value is missing; such rows should be reported as malformed instead of being read.
