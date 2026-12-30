# Veyrion MCP

Windows desktop tools and multi-agent text analysis over MCP stdio. This experimental build uses Node.js 22+ and Windows PowerShell, with no npm dependencies.

Download [Veyrion.mjs](https://raw.githubusercontent.com/freedoom122/veyrion-mcp/main/Veyrion.mjs) to Downloads, review it and run this in a regular PowerShell window.

```powershell
node "$HOME\Downloads\Veyrion.mjs" --install
```

The installer prints the local client configuration path and checks discovery. Use the generated entry in a trusted stdio MCP client. For ChatGPT, [configure a private tunnel](https://developers.openai.com/api/docs/guides/secure-mcp-tunnels) separately if available in your workspace.

Run OmniRoute locally on port 20128 to use Swarm. Set OMNIROUTE_API_KEY in the process environment if required. The default model is auto. Never commit credentials. Specialist and manager requests may use paid providers.

Only approve operations you understand. Shell commands run with your Windows account permissions. Screen captures and command output are shared with the connected client. Keep other apps and documents with sensitive information closed. Do not expose this service publicly or run it as administrator. Stop by disconnecting your client and closing the tunnel.

Windows desktop behavior needs verification on a real PC.
