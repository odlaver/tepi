using System;
using System.Collections.Generic;

namespace Tepi
{
    // Other agents' events as Claude events
    static class AgentAdapters
    {
        public static string Label(string agent) { return AgentKinds.Tag(agent); }

        public static bool Normalize(HookEvent ev)
        {
            var k = AgentKinds.Find(ev.Agent);
            if (k == null) return false;
            if (k.Id == "antigravity") return Antigravity(ev);
            // Same schema as Claude Code
            if (k.Native) return true;
            return FromTable(ev, k);
        }

        // Event, session, tool, cwd from the table
        static bool FromTable(HookEvent ev, AgentKind k)
        {
            var d = ev.Data;
            if (k.SessionKeys != null)
            {
                ev.SessionId = "";
                foreach (var key in k.SessionKeys)
                    if (ev.SessionId.Length == 0) ev.SessionId = Json.Str(d, key);
            }
            var h = k.Hook(ev.Name);
            if (h == null) return false;
            ev.Name = h.As;
            if (h.ToolAs != null)
            {
                // Copy: the payload itself is the input
                d["tool_input"] = new Dictionary<string, object>(d);
                d["tool_name"] = h.ToolAs;
            }
            else if (k.ToolKey != null)
            {
                var args = Json.Obj(d, k.InputKey);
                if (args != null)
                {
                    if (!args.ContainsKey("file_path") && args.ContainsKey("path")) args["file_path"] = args["path"];
                    d["tool_name"] = k.Tool(Json.Str(d, k.ToolKey));
                    d["tool_input"] = args;
                }
            }
            if (k.RootsKey != null && Json.Str(d, "cwd").Length == 0)
            {
                var roots = Json.Arr(d, k.RootsKey);
                if (roots.Length > 0) d["cwd"] = LocalPath(roots[0] as string);
            }
            if (ev.Name == "Stop" && k.FailKey != null && Json.Str(d, k.FailKey) == k.FailValue) ev.Name = "StopFailure";
            d["hook_event_name"] = ev.Name;
            return true;
        }

        // camelCase payload; relay adds event name
        static bool Antigravity(HookEvent ev)
        {
            var d = ev.Data;
            ev.SessionId = Json.Str(d, "conversationId");
            var roots = Json.Arr(d, "workspacePaths");
            if (roots.Length > 0) d["cwd"] = LocalPath(roots[0] as string);
            switch (ev.Name)
            {
                case "SessionStart": break;
                case "PreInvocation": ev.Name = "UserPromptSubmit"; break;
                case "PreToolUse":
                case "PostToolUse":
                    var call = Json.Obj(d, "toolCall");
                    var args = Json.Obj(call, "args") ?? new Dictionary<string, object>();
                    string name = Json.Str(call, "name");
                    if (name == "run_command")
                    {
                        name = "Bash";
                        args["command"] = Json.Str(args, "CommandLine");
                    }
                    d["tool_name"] = name;
                    d["tool_input"] = args;
                    break;
                case "Stop":
                    if (Json.Str(d, "terminationReason") == "error") ev.Name = "StopFailure";
                    break;
                default: return false;
            }
            d["hook_event_name"] = ev.Name;
            return true;
        }

        static string LocalPath(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            Uri u;
            return p.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(p, UriKind.Absolute, out u) ? u.LocalPath : p;
        }
    }
}
