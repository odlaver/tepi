using System;
using System.Collections.Generic;
using System.Text;

namespace Tepi
{
    class AskOption { public string Label = "", Description = ""; }

    // One AskUserQuestion question
    class AskQuestion
    {
        public string Question = "", Header = "";
        public bool Multi;
        public readonly List<AskOption> Options = new List<AskOption>();
    }

    // AskUserQuestion and ExitPlanMode: real answers, not allow/deny
    static class AgentAsk
    {
        // Phone protocol: 2 = kind, questions, plan, answers; 3 = finished, reply, similar, clipboard;
        // 4 = command queue (sessions[].id/agent/commands/queue, queueOn);
        // 5 = sessions[].wait/waitUntil, queue[].state/sentAt, replyOn, chatOn, /phone/decide {chat}
        public const int Protocol = 5;
        // Plan text sent to the phone
        public const int PlanPhoneMax = 6 * 1024;
        // Free text answer, feedback
        public const int AnswerMax = 2000;
        const int QuestionsMax = 4, OptionsMax = 6;

        public static bool Rich(string tool) { return tool == "AskUserQuestion" || tool == "ExitPlanMode"; }

        public static string KindOf(string tool)
        {
            return tool == "AskUserQuestion" ? "question" : tool == "ExitPlanMode" ? "plan" : "permission";
        }

        public static List<AskQuestion> Questions(Dictionary<string, object> input)
        {
            var list = new List<AskQuestion>();
            foreach (var o in Json.Arr(input, "questions"))
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                var q = new AskQuestion
                {
                    Question = Json.Str(d, "question"),
                    Header = Json.Str(d, "header"),
                    Multi = Json.Str(d, "multiSelect") == "True",
                };
                if (q.Question.Length == 0) continue;
                foreach (var x in Json.Arr(d, "options"))
                {
                    var od = x as Dictionary<string, object>;
                    string label = od != null ? Json.Str(od, "label") : x as string;
                    if (string.IsNullOrEmpty(label)) continue;
                    q.Options.Add(new AskOption { Label = label, Description = od != null ? Json.Str(od, "description") : "" });
                    if (q.Options.Count >= OptionsMax) break;
                }
                list.Add(q);
                if (list.Count >= QuestionsMax) break;
            }
            return list;
        }

        // Fill an approval from the raw tool input (hook thread)
        public static void Prepare(Approval a, string tool, Dictionary<string, object> input)
        {
            a.Kind = KindOf(tool);
            a.Input = input ?? new Dictionary<string, object>();
            if (a.Kind == "question")
            {
                a.Questions = Questions(a.Input);
                // Nothing to show: plain allow/deny card
                if (a.Questions.Count == 0) { a.Kind = "permission"; a.Questions = null; return; }
                foreach (var q in a.Questions) { a.Picked.Add(new List<int>()); a.Other.Add(""); }
            }
            else if (a.Kind == "plan") a.Plan = (Json.Str(a.Input, "plan") ?? "").Replace("\r", "");
        }

        // Multi-select and "Other" format, in one place
        public static string Joined(IList<string> labels, string other)
        {
            var parts = new List<string>(labels);
            if (!string.IsNullOrEmpty(other)) parts.Add(other);
            return string.Join(", ", parts.ToArray());
        }

        // Answer for one question, null while unanswered
        public static string Value(AskQuestion q, IList<int> picked, string other)
        {
            other = Clean(other);
            if (!q.Multi)
            {
                if (other.Length > 0) return other;
                return picked.Count > 0 && picked[0] >= 0 && picked[0] < q.Options.Count ? q.Options[picked[0]].Label : null;
            }
            var labels = new List<string>();
            for (int i = 0; i < q.Options.Count; i++) if (picked.Contains(i)) labels.Add(q.Options[i].Label);
            if (labels.Count == 0 && other.Length == 0) return null;
            return Joined(labels, other);
        }

        // Every question answered: question text to value; else null
        public static Dictionary<string, string> Answers(Approval a)
        {
            if (a.Questions == null) return null;
            var map = new Dictionary<string, string>();
            for (int i = 0; i < a.Questions.Count; i++)
            {
                string v = Value(a.Questions[i], a.Picked[i], a.Other[i]);
                if (v == null) return null;
                map[a.Questions[i].Question] = v;
            }
            return map;
        }

        // Answers from the phone; null unless all present
        public static Dictionary<string, string> FromPhone(Approval a, Dictionary<string, object> given)
        {
            if (a.Questions == null || given == null) return null;
            var map = new Dictionary<string, string>();
            foreach (var q in a.Questions)
            {
                string v = Clean(Json.Str(given, q.Question));
                if (v.Length == 0) return null;
                map[q.Question] = v;
            }
            return map;
        }

        // One line, no hidden characters, capped
        public static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in Fmt.StripHidden(s ?? "")) sb.Append(char.IsControl(ch) ? ' ' : ch);
            string t = sb.ToString().Trim();
            return t.Length > AnswerMax ? t.Substring(0, AnswerMax) : t;
        }

        // Plan feedback keeps its lines
        public static string CleanFeedback(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in Fmt.StripHidden(s ?? "")) sb.Append(ch == '\n' ? '\n' : char.IsControl(ch) ? ' ' : ch);
            string t = sb.ToString().Trim();
            return t.Length > AnswerMax ? t.Substring(0, AnswerMax) : t;
        }

        // Same request across PreToolUse and PermissionRequest
        public static string Key(string session, string tool, Dictionary<string, object> input)
        {
            var copy = input == null ? new Dictionary<string, object>() : new Dictionary<string, object>(input);
            copy.Remove("answers");
            return Json.Sha256(session + "\n" + tool + "\n" + Json.Canonical(copy));
        }

        // Hook stdout; "" = no decision, the terminal asks
        public static string Output(string ev, string kind, string decision, Dictionary<string, object> input, Dictionary<string, string> answers, string feedback)
        {
            if (decision == null) return "";
            bool pre = ev == "PreToolUse";
            Dictionary<string, object> updated = null;
            string message = null;
            if (decision == "allow")
            {
                if (kind == "question")
                {
                    // Never an empty submit
                    if (answers == null || answers.Count == 0) return "";
                    updated = new Dictionary<string, object>(input ?? new Dictionary<string, object>());
                    var ans = new Dictionary<string, object>();
                    foreach (var kv in answers) ans[kv.Key] = kv.Value;
                    updated["answers"] = ans;
                }
                else if (kind == "plan") updated = new Dictionary<string, object>(input ?? new Dictionary<string, object>());
                else if (pre) return "";
            }
            else if (decision == "deny")
            {
                if (kind == "plan")
                    message = string.IsNullOrEmpty(feedback) ? Lang.T("Rencana belum disetujui. Lanjutkan merencanakan.")
                                                             : Lang.T("Rencana belum disetujui. Masukan: ") + feedback;
                else message = Lang.T("Ditolak dari Tepi.");
            }
            else return "";

            var specific = new Dictionary<string, object>();
            if (pre)
            {
                specific["hookEventName"] = "PreToolUse";
                specific["permissionDecision"] = decision;
                if (updated != null) specific["updatedInput"] = updated;
                if (message != null) specific["permissionDecisionReason"] = message;
            }
            else
            {
                var d = new Dictionary<string, object> { { "behavior", decision } };
                if (updated != null) d["updatedInput"] = updated;
                if (message != null) d["message"] = message;
                specific["hookEventName"] = "PermissionRequest";
                specific["decision"] = d;
            }
            return Json.Encode(new Dictionary<string, object> { { "hookSpecificOutput", specific } });
        }

        // Readable text for old phones and screen readers
        public static string Summary(Approval a)
        {
            if (a.Kind == "plan") return a.Plan;
            var sb = new StringBuilder();
            if (a.Questions == null) return "";
            foreach (var q in a.Questions)
            {
                if (sb.Length > 0) sb.Append("\n\n");
                if (q.Header.Length > 0) sb.Append('[').Append(q.Header).Append("] ");
                sb.Append(q.Question);
                if (q.Multi) sb.Append(Lang.T(" (pilih beberapa)"));
                for (int i = 0; i < q.Options.Count; i++)
                {
                    sb.Append('\n').Append(i + 1).Append(". ").Append(q.Options[i].Label);
                    if (q.Options[i].Description.Length > 0) sb.Append(" — ").Append(q.Options[i].Description);
                }
            }
            return sb.ToString();
        }

        // Phone fields for a rich ask
        public static void Phone(Approval a, Dictionary<string, object> o)
        {
            o["kind"] = a.Kind;
            if (a.Kind == "question" && a.Questions != null)
            {
                var qs = new List<object>();
                foreach (var q in a.Questions)
                {
                    var opts = new List<object>();
                    foreach (var op in q.Options) opts.Add(new Dictionary<string, object> { { "label", op.Label }, { "description", op.Description } });
                    qs.Add(new Dictionary<string, object> { { "question", q.Question }, { "header", q.Header }, { "multiSelect", q.Multi }, { "options", opts } });
                }
                o["questions"] = qs;
            }
            else if (a.Kind == "plan")
            {
                bool cut = a.Plan.Length > PlanPhoneMax;
                o["plan"] = cut ? a.Plan.Substring(0, PlanPhoneMax) + "…" : a.Plan;
                o["planCut"] = cut;
            }
        }
    }

    // A rich ask answered, kept so the later PermissionRequest gets the same answer
    class AskSettled
    {
        public string Decision, Feedback;
        public Dictionary<string, string> Answers;
        public DateTime Utc = DateTime.UtcNow;
    }
}
