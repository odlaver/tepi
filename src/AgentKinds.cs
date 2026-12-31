using System;
using System.Collections.Generic;
using System.Text;

namespace Tepi
{
    // One hook: the agent's event, Tepi's event
    class AgentHook
    {
        public string Event, As;
        public bool Tool, Reply;
        // Tool-less event read as this tool
        public string ToolAs;
        // Stdout the agent expects on success
        public string Pass;
        // Command template for this event only
        public string Cmd;

        public AgentHook(string ev, string tepi) { Event = ev; As = tepi; }
    }

    // Adapter as data: file, shape, events
    class AgentKind
    {
        public string Id, Label, Tag;
        // Config file: <home>\<Dir>\<File>, or <HomeEnv>\<File>
        public string Dir, File, HomeEnv;
        // Event map key; "" = events at root
        public string Group = "hooks";
        // Group is Tepi's own and replaced whole
        public bool Whole;
        // Handlers straight in the event list: all, or tool-less only
        public bool FlatAll, FlatPlain;
        public string Matcher;
        // Templates: $relay $reply $ev $exe $fwd $id
        public string Cmd = "$relay$reply", Bash, CmdKey = "command";
        // Linux side: $exe is the relay prefix
        public string LinuxCmd = "$exe $id$reply";
        // Handler fields; "$cmd" "$bash" "$timeout" filled in
        public object[] Handler = { "type", "command", "command", "$cmd", "timeout", "$timeout" };
        public int Timeout = 10, ReplyTimeout = 130;
        // Root keys a new file needs
        public object[] Seed;
        // cfgdir, cfgfile, dir:<rel>, path:<name>
        public string[] Present;
        public string NeedDir, Note = "pantau saja · berlaku di sesi baru";
        public bool KeepFile, NoQuote, Offered = true, Linux;
        // Payload already in Tepi's schema
        public bool Native;
        // No PostToolUse: count at PreToolUse
        public bool TallyPre;
        public string[] SessionKeys;
        public string ToolKey, InputKey, RootsKey, FailKey, FailValue;
        // Agent tool name, Tepi tool name
        public string[] Tools;
        public AgentHook[] Hooks;

        public AgentHook Hook(string ev)
        {
            foreach (var h in Hooks) if (h.Event == ev) return h;
            return null;
        }

        public string Tool(string name)
        {
            if (Tools != null)
                for (int i = 0; i + 1 < Tools.Length; i += 2) if (Tools[i] == name) return Tools[i + 1];
            return name;
        }
    }

    static class AgentKinds
    {
        static AgentHook H(string ev, string tepi) { return new AgentHook(ev, tepi); }
        static AgentHook T(string ev, string tepi) { return new AgentHook(ev, tepi) { Tool = true }; }

        // Menu order: older agents first
        public static readonly AgentKind[] All =
        {
            new AgentKind
            {
                Id = "codex", Label = "Codex", Tag = "Codex", Dir = ".codex", File = "hooks.json", HomeEnv = "CODEX_HOME",
                Matcher = "*", Present = new[] { "cfgdir" }, NeedDir = "Folder Codex tidak ditemukan", Note = "percayai lewat /hooks di Codex",
                Native = true, TallyPre = true, Linux = true,
                Hooks = new[] { H("SessionStart", "SessionStart"), H("UserPromptSubmit", "UserPromptSubmit"), T("PreToolUse", "PreToolUse"),
                                new AgentHook("PermissionRequest", "PermissionRequest") { Tool = true, Reply = true }, H("Stop", "Stop") },
            },
            new AgentKind
            {
                Id = "antigravity", Label = "Antigravity", Tag = "Antigravity", Dir = @".gemini\config", File = "hooks.json",
                Group = "tepi", Whole = true, FlatPlain = true, Matcher = "*", NoQuote = true,
                // Antigravity adds cmd /c and escapes quotes; {} denies tools
                Cmd = "$relay --json --event $ev || echo {}",
                Present = new[] { @"dir:.gemini\config", @"dir:.gemini\antigravity-cli", @"dir:.gemini\antigravity-ide" },
                SessionKeys = new[] { "conversationId" }, RootsKey = "workspacePaths", FailKey = "terminationReason", FailValue = "error",
                Hooks = new[] { H("SessionStart", "SessionStart"), H("PreInvocation", "UserPromptSubmit"),
                                new AgentHook("PreToolUse", "PreToolUse") { Tool = true, Cmd = "$relay --json --event $ev || exit /b 0" },
                                T("PostToolUse", "PostToolUse"), H("Stop", "Stop") },
            },
            new AgentKind
            {
                Id = "copilot", Label = "Copilot CLI", Tag = "Copilot", Dir = ".copilot", File = "settings.json", HomeEnv = "COPILOT_HOME",
                FlatAll = true, KeepFile = true, CmdKey = "powershell",
                // PowerShell won't wait for GUI exes
                Cmd = "cmd /c $relay --event $ev", Bash = "$fwd --relay $id --event $ev",
                Handler = new object[] { "type", "command", "powershell", "$cmd", "bash", "$bash", "timeoutSec", "$timeout" },
                Present = new[] { "cfgdir", "path:copilot" },
                SessionKeys = new[] { "sessionId" }, ToolKey = "toolName", InputKey = "toolArgs",
                Tools = new[] { "powershell", "Bash", "bash", "Bash", "edit", "Edit", "create", "Write", "view", "Read", "glob", "Glob", "grep", "Grep", "web_fetch", "WebFetch" },
                Hooks = new[] { H("sessionStart", "SessionStart"), H("userPromptSubmitted", "UserPromptSubmit"), H("preToolUse", "PreToolUse"),
                                H("postToolUse", "PostToolUse"), H("agentStop", "Stop"), H("sessionEnd", "SessionEnd") },
            },
            new AgentKind
            {
                Id = "cursor", Label = "Cursor", Tag = "Cursor", Dir = ".cursor", File = "hooks.json",
                FlatAll = true, Seed = new object[] { "version", 1 },
                Cmd = "cmd /c $relay --event $ev", Handler = new object[] { "command", "$cmd", "timeout", "$timeout" },
                Present = new[] { "cfgdir", "path:cursor-agent" },
                SessionKeys = new[] { "conversation_id", "session_id", "sessionId" }, RootsKey = "workspace_roots", FailKey = "status", FailValue = "error",
                TallyPre = true,
                // Permission events left out: empty output blocks them
                Hooks = new[] { H("sessionStart", "SessionStart"), new AgentHook("beforeSubmitPrompt", "UserPromptSubmit") { Pass = "{\"continue\":true}" },
                                new AgentHook("afterShellExecution", "PreToolUse") { ToolAs = "Bash" }, new AgentHook("afterFileEdit", "PreToolUse") { ToolAs = "Edit" },
                                H("stop", "Stop"), H("sessionEnd", "SessionEnd") },
            },
            new AgentKind
            {
                Id = "droid", Label = "Factory Droid", Tag = "Droid", Dir = ".factory", File = "hooks.json",
                Group = "", Matcher = "*", Linux = true, Present = new[] { "cfgdir", "path:droid" },
                SessionKeys = new[] { "session_id" }, ToolKey = "tool_name", InputKey = "tool_input",
                Tools = new[] { "Execute", "Bash", "Create", "Write", "FetchUrl", "WebFetch", "LS", "Glob" },
                Hooks = new[] { H("SessionStart", "SessionStart"), H("UserPromptSubmit", "UserPromptSubmit"), T("PreToolUse", "PreToolUse"),
                                T("PostToolUse", "PostToolUse"), H("Notification", "Notification"), H("Stop", "Stop"), H("SessionEnd", "SessionEnd") },
            },
            // Dropped: old hooks cleared on start
            new AgentKind
            {
                Id = "gemini", Label = "Gemini CLI", Tag = "Claude", Dir = ".gemini", File = "settings.json", Offered = false, KeepFile = true,
                Matcher = ".*", Cmd = "cmd /c $relay --json", Timeout = 5000, ReplyTimeout = 5000,
                Handler = new object[] { "name", "tepi", "type", "command", "command", "$cmd", "timeout", "$timeout" },
                Present = new[] { "cfgfile", "path:gemini" },
                Hooks = new[] { H("SessionStart", "SessionStart"), H("BeforeAgent", "UserPromptSubmit"), T("BeforeTool", "PreToolUse"),
                                T("AfterTool", "PostToolUse"), H("Notification", "Notification"), H("AfterAgent", "Stop"), H("SessionEnd", "SessionEnd") },
            },
            // Windows uses http hooks; WSL and SSH use these
            new AgentKind
            {
                Id = "claude", Label = "Claude Code", Tag = "Claude", Dir = ".claude", File = "settings.json", Offered = false, KeepFile = true,
                Native = true, Linux = true, Present = new[] { "cfgdir" },
                // PreToolUse replies: questions and plans answered from Tepi
                Hooks = new[] { H("UserPromptSubmit", "UserPromptSubmit"), new AgentHook("PreToolUse", "PreToolUse") { Reply = true }, H("PostToolUse", "PostToolUse"),
                                H("PostToolUseFailure", "PostToolUseFailure"), new AgentHook("PermissionRequest", "PermissionRequest") { Reply = true },
                                H("Notification", "Notification"), H("Stop", "Stop"), H("StopFailure", "StopFailure"), H("SessionEnd", "SessionEnd") },
            },
        };

        public static AgentKind Find(string id)
        {
            foreach (var k in All) if (k.Id == id) return k;
            return null;
        }

        public static bool TallyPre(string id)
        {
            var k = Find(id);
            return k != null && k.TallyPre;
        }

        public static string Tag(string id)
        {
            var k = Find(id);
            return k != null ? k.Tag : "Claude";
        }

        // Stdout for a relayed event
        public static string Pass(string id, string ev)
        {
            var k = Find(id);
            var h = k != null && ev != null ? k.Hook(ev) : null;
            return h != null && h.Pass != null ? h.Pass : "";
        }

        // $words replaced once, values never rescanned
        public static string Expand(string template, Dictionary<string, string> vars)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < template.Length; i++)
            {
                if (template[i] == '$')
                {
                    int j = i + 1;
                    while (j < template.Length && char.IsLetter(template[j])) j++;
                    string v;
                    if (j > i + 1 && vars.TryGetValue(template.Substring(i + 1, j - i - 1), out v)) { sb.Append(v); i = j - 1; continue; }
                }
                sb.Append(template[i]);
            }
            return sb.ToString();
        }
    }
}
