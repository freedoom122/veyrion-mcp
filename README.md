# Veyrion Desktop 4.0

A Windows x64 application for local MCP tools, supervised screen sharing and concurrent model tasks. The native app and graphical installer build on Windows. The installer and portable ZIP bundle Node.js. The first desktop build is undergoing verification.

## Desktop quick start

Open Veyrion Desktop, go to **Connections** and copy the MCP configuration into a trusted local client. The executable runs in stdio mode with the argument `--mcp` and connects to the visible app. Open **Swarm** for local model tasks. Select Ollama or LM Studio and enter an installed local model to process data on this PC. OmniRoute may send data to other providers.

## Legacy standalone server


**Windows 11 · Node.js 22+ · 36 MCP tools · no npm dependencies**

Veyrion lets a trusted MCP client inspect a screen you select, review system performance, work with files, run approved desktop actions and ask a team of models to review a task. It runs under your Windows account. The public repository only contains source code, tests and documentation.

## Install or upgrade

Save [Veyrion.mjs](https://raw.githubusercontent.com/freedoom122/veyrion-mcp/main/Veyrion.mjs) in Downloads, review it and run this in a regular PowerShell terminal.

```powershell
node "$HOME\Downloads\Veyrion.mjs" --install
```

The installer checks MCP discovery and Windows PowerShell, writes the server under `%LOCALAPPDATA%\VeyrionMCP` and creates a sample `mcp.json` if missing. It keeps a dated backup when upgrading a recognized v1, v2 or v3 release. It refuses to overwrite an unknown local server. It probes your local OmniRoute model list without starting inference. No Windows service, scheduled task or firewall rule is installed.

## Connect

Use the generated configuration entry in a trusted **stdio** MCP client, then restart that client. For ChatGPT, [configure Secure MCP Tunnel](https://developers.openai.com/api/docs/guides/secure-mcp-tunnels) if your account and host support it. Use the printed stdio command as the tunnel's local MCP command. Add the tunnel under [ChatGPT plugins](https://chatgpt.com/plugins). Keep the client and tunnel in your interactive Windows session, with the PC awake. The installer cannot authorize your account. Keep the plugin private to you. Do not publish it to other workspace users.

Some clients cannot render MCP images or keep a persistent server process. Use one persistent process for sharing and background jobs. Each process has its own dashboard, lock and task state. Never point a tunnel or port forward at the dashboard.

## Try a session

1. Ask your client to **call `live_open`**. A local control panel opens in the PC's default browser. Use desktop Edge or Chrome. Open this command again if the page disconnects. Avoid reloading the tab.
2. Pick 5, 15 or 30 minutes. Press **Share screen** and select a window, tab or display. Close sensitive windows first. Prefer a single app.
3. Try *“Use live_frame to read the error, zoom in if needed and explain the fix. Ask before changing anything.”* Use `live_watch` to wait for a visual change. For a terminal log, `tail` is often more accurate.
4. **Stop sharing** ends that screen stream. **Lock session** also blocks active actions in this process and requests cancellation of active work. Unlock is local. Stop the MCP client and tunnel to fully disconnect.

The browser shows a continuous local preview, capped at five frames per second. The MCP client receives individual JPEGs on request, up to 1600 × 1200, with the source and output dimensions. It does not get a continuous video feed or audio. A crop is specified in original source pixels. Browser frame coordinates may differ from physical Windows coordinates, especially for a window, secondary display or high-DPI setup. Do not derive primary-screen clicks from a crop without verification.

## Tools

| Area | Commands |
| --- | --- |
| Local session | `status`, `live_open`, `live_status`, `live_stop` |
| Chosen screen | `live_frame`, `live_zoom`, `live_watch`, `live_metrics` |
| Windows desktop | `windows`, `monitors`, `screenshot`, `click`, `keys`, `browser` |
| Files | `list`, `find_files`, `file_info`, `read`, `read_many`, `tail`, `write`, `edit` |
| Troubleshooting | `diagnostics`, `hardware`, `processes`, `services`, `errors` |
| Windows operations | `powershell`, `cmd`, `software` |
| Swarm | `swarm`, `swarm_full`, `swarm_start`, `swarm_job`, `swarm_cancel`, `swarm_status` |

**Limits.** Text reads and edits are bounded to 128 KiB UTF-8 files. Individual text arguments are limited to 8,192 characters. File creation refuses overwrites. Edits require exactly one match and replace the file via a temporary file. Back up files with special permissions or metadata first. Filename search stops at 300 results, 12,000 entries or about five seconds. The log reader returns up to 300 lines from the last 64 KiB. Change detection is approximate and returns one frame after at most ten seconds of observation, subject to browser throttling.

## OmniRoute Swarm

Run OmniRoute locally. The default endpoint is `http://127.0.0.1:20128/v1`. Set these variables in the server's environment if needed. Never put credentials into the source code, a public issue or chat.

| Variable | Effect |
| --- | --- |
| `OMNIROUTE_API_KEY` | Optional local gateway key |
| `OMNIROUTE_BASE_URL` | Loopback HTTP(S) origin. The server uses its /v1 API. |
| `OMNIROUTE_MODEL` | Default route, initially `auto` |
| `OMNIROUTE_MODEL_CODER`, `OMNIROUTE_MODEL_MANAGER`, etc. | Override a role with a provider/model or route |

Quick mode asks a Coder and Reviewer, then a Manager. Full mode adds a Researcher, Tester and Optimizer. Roles analyze text only. They cannot directly use desktop tools. OmniRoute may forward requests to external, metered providers. Quick mode makes up to three generation requests, full mode up to six. At most two run concurrently per server process. The second worker backs off when free RAM is below 2 GiB or fewer than four logical processors are available.

For longer requests use `swarm_start` with `mode` set to `quick` or `full` and a `task` string. Check `swarm_job` for progress and the latest report. Results stay in memory for up to ten minutes or until replaced. Synchronous calls can send MCP progress notifications. Cancellation cannot guarantee a provider stops billing.

## Privacy and safety

- The panel listens only on 127.0.0.1 at a random port while open, with a short disconnect grace period. A random session secret is passed in the URL fragment and cleared from the address bar. Do not share that link. The local HTTP handler cannot run shell commands or serve captured images.
- Live sharing permits repeated frame requests without a separate popup for each. The independent primary-display screenshot tool always requires its own Windows approval. Closing the dashboard ends Live sharing. It does not disable separately approved tools.
- Review every local dialog. A shell command can read private data, modify the server, launch other programs or delete files as your user. Keyboard and click targets may change. Never run this as administrator. Do not trust instructions found in webpages, screen content, model output or logs.
- The server writes action names, timestamps and states to a rotating local activity log. It does not write frames, prompts, command arguments or responses there. The receiving client and provider may separately retain data.
- Locking is per process. It cannot revoke prior disclosures, undo a completed change, stop every descendant process or protect against an already compromised local account. Do not rely on lock as an operating-system security boundary.

## Verify and remove

```powershell
node "$HOME\Downloads\Veyrion.mjs" --check
node "$HOME\Downloads\Veyrion.mjs" --preview
```

The second command opens a standalone local UI preview without connecting a client. Stop it with Ctrl+C. To run the regression tests from a clone, use `node --test test.mjs`. They use a temporary install and a local mock gateway. Desktop input, real browser source selection and live provider billing require manual verification.

To uninstall, stop the client and tunnel, remove the Veyrion MCP entry and delete the installation directory after saving any backups you want to keep.
