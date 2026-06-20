using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CybersecurityChatbot
{
    /// <summary>
    /// Simulates NLP by mapping varied user phrasings to recognised intents.
    /// Uses keyword lists, pattern matching, and synonym expansion (Task 3).
    /// </summary>
    public class NlpProcessor
    {
        // ── Intent definitions ─────────────────────────────────────────────────

        // Each intent has a set of trigger keywords / phrases.
        // The first match wins.
        private readonly List<NlpIntent> _intents = new()
        {
            // ── Task management intents ────────────────────────────────────────
            new NlpIntent("ADD_TASK",
                "add task", "create task", "new task", "add a task",
                "i need to", "create a reminder", "set a task",
                "add to my list", "remind me to", "can you remind me",
                "don't let me forget", "make a note", "note down",
                "set up task", "schedule task", "track task"),

            new NlpIntent("VIEW_TASKS",
                "show tasks", "view tasks", "list tasks", "my tasks",
                "show my tasks", "what are my tasks", "see tasks",
                "display tasks", "show list", "task list",
                "what do i need to do", "pending tasks", "open tasks"),

            new NlpIntent("COMPLETE_TASK",
                "complete task", "mark complete", "done task", "finish task",
                "task done", "mark as done", "i finished", "completed",
                "mark task", "i've done", "i have done"),

            new NlpIntent("DELETE_TASK",
                "delete task", "remove task", "cancel task",
                "get rid of task", "drop task", "erase task",
                "remove from list", "delete from list"),

            new NlpIntent("SET_REMINDER",
                "set reminder", "remind me", "set a reminder",
                "add reminder", "schedule reminder",
                "don't forget", "remind in", "notify me"),

            // ── Quiz intents ───────────────────────────────────────────────────
            new NlpIntent("START_QUIZ",
                "start quiz", "begin quiz", "play quiz", "quiz me",
                "take quiz", "let's quiz", "test my knowledge",
                "cybersecurity quiz", "quiz", "mini game", "minigame",
                "play game", "start game", "test me"),

            new NlpIntent("QUIT_QUIZ",
                "quit quiz", "stop quiz", "exit quiz",
                "end quiz", "leave quiz", "cancel quiz"),

            // ── Activity log intents ───────────────────────────────────────────
            new NlpIntent("SHOW_LOG",
                "show activity log", "activity log", "show log",
                "what have you done", "what have you done for me",
                "show history", "recent actions", "bot history",
                "show recent", "what did you do", "action history",
                "show actions", "log"),

            new NlpIntent("SHOW_FULL_LOG",
                "show full log", "full history", "all actions",
                "show all", "show more", "more history", "full activity"),

            // ── Help / navigation ──────────────────────────────────────────────
            new NlpIntent("HELP",
                "help", "what can you do", "commands", "options",
                "features", "how do i use", "guide", "instructions"),
        };

        // ── Synonym map for topic normalisation ────────────────────────────────
        private readonly Dictionary<string, string> _synonyms = new()
        {
            ["2fa"] = "two-factor authentication",
            ["two factor"] = "two-factor authentication",
            ["mfa"] = "two-factor authentication",
            ["anti virus"] = "antivirus",
            ["anti-virus"] = "antivirus",
            ["pw"] = "password",
            ["pass"] = "password",
            ["hack"] = "malware",
            ["hacker"] = "malware",
            ["virus"] = "malware",
            ["trojan"] = "malware",
            ["spyware"] = "malware",
            ["ransomware"] = "malware",
            ["wi-fi"] = "wifi",
            ["wi fi"] = "wifi",
            ["wireless"] = "wifi",
            ["scammer"] = "scam",
            ["fraud"] = "scam",
            ["con"] = "scam",
            ["encrypt"] = "encryption",
            ["encrypted"] = "encryption",
            ["private network"] = "vpn",
            ["virtual private"] = "vpn",
        };

        // ── Public API ─────────────────────────────────────────────────────────

        /// <summary>
        /// Detects the user's intent from input.
        /// Returns the intent name (e.g. "ADD_TASK") or null if unrecognised.
        /// </summary>
        public string? DetectIntent(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string normalised = Normalise(input);

            foreach (var intent in _intents)
            {
                if (intent.Matches(normalised))
                    return intent.Name;
            }
            return null;
        }

        /// <summary>
        /// Extracts the task title from natural language.
        /// e.g. "add task enable 2fa" → "Enable 2fa"
        /// </summary>
        public string ExtractTaskTitle(string input)
        {
            string lower = input.ToLower();

            // Strip intent phrases to isolate the task subject
            var stripPhrases = new[]
            {
                "add a task to ", "add task to ", "add task ", "create task ",
                "new task ", "remind me to ", "can you remind me to ",
                "set a task to ", "set a reminder to ", "set reminder to ",
                "i need to ", "don't let me forget to ", "make a note to ",
                "schedule task to ", "track task to ", "add a reminder to ",
                "remind me ", "set reminder "
            };

            foreach (string phrase in stripPhrases)
            {
                if (lower.Contains(phrase))
                {
                    int idx = lower.IndexOf(phrase) + phrase.Length;
                    string remainder = input.Substring(idx).Trim().TrimEnd('.', '!', '?');
                    if (!string.IsNullOrWhiteSpace(remainder))
                        return CapitaliseFirst(remainder);
                }
            }

            // Fallback: capitalise what they typed
            return CapitaliseFirst(input.Trim().TrimEnd('.', '!', '?'));
        }

        /// <summary>
        /// Extracts a task number mentioned in input.
        /// e.g. "complete task 2" → 2
        /// </summary>
        public int ExtractTaskNumber(string input)
        {
            var match = Regex.Match(input, @"\b(\d+)\b");
            if (match.Success && int.TryParse(match.Value, out int n))
                return n;
            return -1;
        }

        /// <summary>
        /// Extracts a reminder timeframe from natural language.
        /// e.g. "remind me in 3 days" → ("in 3 days", DateTime.Now + 3 days)
        /// </summary>
        public (string Text, DateTime? Date) ExtractReminder(string input)
        {
            string lower = input.ToLower();

            // "tomorrow"
            if (lower.Contains("tomorrow"))
                return ("tomorrow", DateTime.Now.AddDays(1));

            // "in X days/weeks"
            var daysMatch = Regex.Match(lower, @"in\s+(\d+)\s+(day|days)");
            if (daysMatch.Success && int.TryParse(daysMatch.Groups[1].Value, out int days))
                return ($"in {days} day(s)", DateTime.Now.AddDays(days));

            var weeksMatch = Regex.Match(lower, @"in\s+(\d+)\s+(week|weeks)");
            if (weeksMatch.Success && int.TryParse(weeksMatch.Groups[1].Value, out int weeks))
                return ($"in {weeks} week(s)", DateTime.Now.AddDays(weeks * 7));

            // "next week"
            if (lower.Contains("next week"))
                return ("next week", DateTime.Now.AddDays(7));

            // "on [date]" — try to parse a date
            var onMatch = Regex.Match(lower, @"on\s+(\d{1,2}[\/\-]\d{1,2}(?:[\/\-]\d{2,4})?)");
            if (onMatch.Success && DateTime.TryParse(onMatch.Groups[1].Value, out DateTime parsedDate))
                return ($"on {parsedDate:dd MMM yyyy}", parsedDate);

            return (string.Empty, null);
        }

        /// <summary>Applies synonym normalisation to input for better matching.</summary>
        public string Normalise(string input)
        {
            string lower = input.ToLower();
            foreach (var kv in _synonyms)
                lower = lower.Replace(kv.Key, kv.Value);
            return lower;
        }

        private static string CapitaliseFirst(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }

    /// <summary>Represents a single NLP intent with its trigger phrases.</summary>
    public class NlpIntent
    {
        public string Name { get; }
        private readonly List<string> _triggers;

        public NlpIntent(string name, params string[] triggers)
        {
            Name = name;
            _triggers = triggers.ToList();
        }

        public bool Matches(string normalisedInput) =>
            _triggers.Any(t => normalisedInput.Contains(t));
    }
}
