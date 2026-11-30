# Gridforge progress monitor

Read-only dashboard (Indonesian), deployed separately from the Unity game. No game code or workflows change. The site is intended to remain private, inside Vercel deployment protection.

- Overview displays actual GitHub job steps, latest Unity workflow run, artifacts, and commits. Polls every 20 seconds while the tab is visible. The Jobs API does not expose compiler task counters during a running job, so the percentage measures successful job steps, not elapsed time or total migration.
- Circuit QA contains the current 25 actual repository venue keys; a dataset is not an accepted circuit. Bahrain is the first focus according to docs/UNITY_CIRCUIT_ACCEPTANCE.md.
- Feature register has 26 IDs from docs/MASTER_PROMPT.md and audited statuses; update those statuses in public/data.json after evidence is available.
- Asset register documents repo paths, credits, license and candidate status. The file inventory comes from GitHub's tree API while connected; fallback is known verified paths only.
- The browser never receives a provider credential. Vercel API route /api/status reads only the fixed repository and returns selected metadata. A token is mandatory for private repository live data.

## Enable live mode
Create a fine-grained GitHub personal access token for repository dikadwi1005-ai/formula-team-manager only, with **Actions: Read-only, Contents: Read-only, Metadata: Read-only**. Short expiration recommended. Add the token in the Vercel project's environment variables as GITHUB_PROGRESS_TOKEN (Production and Preview as needed), then redeploy. Do not paste the token into chat, game source, public/data.json, or browser URL. The site will display an explicit stale/snapshot state until the token is configured; no false live label. 

Run npm test or npm run build in progress-dashboard to verify normalizer, route-bound read requests, error handling and register completeness. Root directory in Vercel: progress-dashboard. Zero external npm dependencies.
