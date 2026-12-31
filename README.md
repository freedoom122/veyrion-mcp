# Veyrion Desktop

**Windows x64** · Native Windows Forms app · 36 MCP tools · Optional local Swarm

[Download the installer](https://github.com/freedoom122/veyrion-mcp/releases/download/v4.1.0/VeyrionSetup.exe) · [Portable ZIP](https://github.com/freedoom122/veyrion-mcp/releases/download/v4.1.0/VeyrionPortable.zip) · [Checksums](https://github.com/freedoom122/veyrion-mcp/releases/download/v4.1.0/SHA256SUMS.txt)

Veyrion runs in your Windows session. It lets an MCP client request desktop actions, ask for a frame from a source you choose and run model tasks. You can also use Swarm in the app without an MCP client.

## First launch

1. Download **VeyrionSetup.exe**, check its SHA-256 against the [release](https://github.com/freedoom122/veyrion-mcp/releases/tag/v4.1.0) and open it. This build is unsigned. Windows may show a publisher warning. Only install a build you trust.
2. Select **Install Veyrion**, then **Open Veyrion**. It installs per user under `%LOCALAPPDATA%\Programs\Veyrion Desktop`. The shortcut opens a normal desktop window. Node.js is bundled. No admin rights, startup service or separate terminal needed.
3. For the portable edition, extract the **whole ZIP** to a writable folder and double-click **Veyrion.exe**. Keep the included runtime and server next to the executable.

Use **Swarm** for a text task or **Connections** to attach an MCP client. The app does not bundle model weights, an AI subscription or a tunnel account. It does not launch a gateway for you.

### Connect ChatGPT

1. On **Overview**, select **Connect ChatGPT**. Veyrion includes OpenAI's tunnel client. No extra terminal, public URL or router settings are required.
2. On first use, select **Tunnel settings** to [create or select a private tunnel](https://platform.openai.com/settings/organization/tunnels). Link the intended ChatGPT workspace, then enter the full tunnel ID in Veyrion. Avoid sharing a PC-control tunnel with other users. Only use a workspace you trust.
3. Select **Open API keys** and create a restricted [runtime API key](https://platform.openai.com/settings/organization/api-keys) with Tunnels Read + Use. Enter it in Veyrion, never in chat. Leave **Remember on this PC** checked for one-click reconnection. Select **Connect**.
4. After the first successful tunnel poll, Veyrion opens [ChatGPT Plugins](https://chatgpt.com/plugins). Select **+ → Add custom MCP server → Tunnel**, choose the matching tunnel, review permissions and approve your private plugin. Only do this if the tunnel is private to you. Start a new chat with the plugin enabled. Try asking it to call `status`.

**Later sessions** only need **Connect ChatGPT**. Use **Disconnect** or **Lock session** to stop the tunnel. Closing Veyrion also stops the app-managed tunnel. To change the ID or key or to forget them, disconnect and choose **Setup**. A local connection alone does not grant ChatGPT plugin access. If the ChatGPT plugin is removed, use **Plugins** again while connected.

**Optional automatic provisioning for admins.** If you have an authorized Platform admin key and Tunnels Read + Manage, **Create automatically** can provision the tunnel for a specified workspace and optional organization. It calls the official CLI once with a separate management credential. The app does not save that credential. A newly created tunnel may take 30 seconds to become ready. Check Platform before repeating an interrupted request. Prefer the Platform website if you do not want to give an unsigned app any management credential. Never put an admin key in the runtime field.

**Security and scope.** The app checks readiness and successful polling separately. A healthy tunnel does not mean your ChatGPT account has approved the integration. A reported MCP request confirms activity, not client identity. Only one MCP client can attach at a time. Stop any previous client using the same tunnel ID. A managed tunnel forwards MCP tool responses to OpenAI. Cloud access is optional and requires an internet connection. If your account or workspace lacks tunnel or custom plugin access, ask its administrator or use a local MCP client. See [OpenAI's setup and permissions guide](https://developers.openai.com/api/docs/guides/secure-mcp-tunnels).

The optional saved ID and key are encrypted with Windows DPAPI for your current account in `%LOCALAPPDATA%\Veyrion\chatgpt.bin`. This does not isolate them from other software running as you. If no saved profile exists, Veyrion also recognizes the standard `CONTROL_PLANE_TUNNEL_ID` and `CONTROL_PLANE_API_KEY` environment variables at launch. Remembered credentials are shared by portable and installed copies under the same Windows account. Forget removes the saved file. It cannot revoke a key, change environment variables or delete a remote tunnel. Revoke compromised keys in Platform.

### Connect another MCP client

**Connections → Copy JSON** copies a ready-to-merge configuration for clients using the `mcpServers` format. In other clients, choose stdio and set the executable to your full path to `Veyrion.exe`, with one argument, `--mcp`. Keep your existing servers when merging settings. Reload the client to discover tools. One client at a time connects to this app through a local Windows named pipe. It starts the visible app if needed.


The client name is self-reported, not proof of identity. Do not approve a request based on the banner alone. Resetting the provider or disconnecting the client restarts the local runtime and clears active jobs, approvals and sharing. Stop the client and any tunnel before closing the app to prevent the client from launching it again.

### What the pointers mean

| Indicator | What is happening |
| --- | --- |
| Mint edges, pointer and client banner | An approved tool or Live frame request is active. The marker follows the system pointer and lingers briefly for fast calls. |
| Colored role pointers | Each running model request has its own marker. Workers analyze text in parallel. They do not generate simultaneous Windows mouse clicks. |
| Screen sharing | The browser can answer frame requests until you stop or the timer expires. The browser's own sharing indicator remains visible between requests. |
| Lock session | Stops sharing, attempts to cancel active work and blocks new actions in the desktop host. Unlock locally. |

Use **Lock session** or **Ctrl + Alt + F9** when the shortcut is available. You can deny any desktop request. Timeouts default to denial. Lock cannot undo previous actions or stop all child processes.

### Run locally

Under **Connections**, choose a gateway, enter a model ID and select **Apply & restart**. The app connects only to loopback model endpoints.

| Gateway | Default address | Privacy |
| --- | --- | --- |
| OmniRoute | 127.0.0.1:20128 | Your route can forward tasks to external providers. Model calls may cost money. |
| Ollama | 127.0.0.1:11434 | Run a local model and enter its installed tag. No OmniRoute key is sent. |
| LM Studio | 127.0.0.1:1234 | Start the local server with a downloaded model and enter its model ID. No OmniRoute key is sent. |

For offline use choose a downloaded, local-only model, keep the gateway offline and use the built-in Swarm or a local MCP client. Cloud clients such as ChatGPT require a connection. With limited memory start at **one** local request. Desktop supports one to four parallel requests, subject to CPU and memory checks. The manager waits for the specialist reports. Multiple roles can use the same model.

The server forwards approved prompts and peer reports to the selected provider. The Swarm tab can also submit a local task directly when you click Run. Its result is kept out of the MCP job result. Anyone with approved shell access can still access data available to your Windows account.

### Remove or update

Close the client and the app before an update. Use Windows **Settings → Apps → Installed apps → Veyrion Desktop → Uninstall**. The uninstaller removes the saved tunnel credential. Local settings under `%LOCALAPPDATA%\Veyrion` and activity logs are retained. For a portable copy, remove the extracted files after closing the app. Remove the MCP client entry separately.

## Standalone Node edition

This optional script runs independently. Its standalone installation does **not** show the native overlay or share the desktop app's lock. Use the desktop executable as your server for the full experience.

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

**Limits.** The read_many tool reviews up to six paths together and reads UTF-8 files of up to 16 KiB each in parallel. Text reads and edits are bounded to 128 KiB UTF-8 files. Individual text arguments are limited to 8,192 characters. File creation refuses overwrites. Edits require exactly one match and replace the file via a temporary file. Back up files with special permissions or metadata first. Filename search stops at 300 results, 12,000 entries or about five seconds. The log reader returns up to 300 lines from the last 64 KiB. Change detection is approximate and returns one frame after at most ten seconds of observation, subject to browser throttling.

## OmniRoute Swarm

Run OmniRoute locally. The default endpoint is `http://127.0.0.1:20128/v1`. Set these variables in the server's environment if needed. Never put credentials into the source code, a public issue or chat.

| Variable | Effect |
| --- | --- |
| `OMNIROUTE_API_KEY` | Optional local gateway key |
| `OMNIROUTE_BASE_URL` | Loopback HTTP(S) origin. The server uses its /v1 API. |
| `OMNIROUTE_MODEL` | Default route, initially `auto` |
| `OMNIROUTE_MODEL_CODER`, `OMNIROUTE_MODEL_MANAGER`, etc. | Override a role with a provider/model or route |

Quick mode asks a Coder and Reviewer, then a Manager. Full mode adds a Researcher, Tester and Optimizer. Roles analyze text only. They cannot directly use desktop tools. OmniRoute may forward requests to external, metered providers. Quick mode makes up to three generation requests, full mode up to six. The standalone script runs up to two concurrently. The second worker backs off when free RAM is below 2 GiB or fewer than four logical processors are available.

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

## Build the desktop edition

Use an x64 Windows machine with .NET Framework 4.8, the official Node.js 22 x64 distribution and PowerShell. From the repository root run `node --test test.mjs`, then `.\desktop\build.ps1`. The build creates a GUI installer and portable ZIP in `dist`. The build downloads the official [OpenAI tunnel client v0.0.23](https://github.com/openai/tunnel-client/releases/tag/v0.0.23) for Windows x64, verifies the archive and third-party notices against pinned SHA-256 digests, and packages the unmodified client with the Apache 2.0 license and notices. No Cloudflare binary is needed. It includes the Node.js license and downloads that license from the matching Node source tag if missing. The verification step extracts the package into a temporary directory, tests repeat installation and runs the desktop bridge against a temporary client. A loopback test service exercises tunnel creation, polling, initialization and tool discovery with dummy credentials. No actual user account or cloud model key is used by those tests.
